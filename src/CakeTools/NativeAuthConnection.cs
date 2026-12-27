using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class NativeAuthConnection : IAsyncDisposable
{
	private readonly TcpClient socket;

	private readonly NativeChaCha8 outgoing;

	private readonly NativeChaCha8 incoming;

	private readonly SemaphoreSlim exchange = new SemaphoreSlim(1, 1);

	private readonly SemaphoreSlim requestGate = new SemaphoreSlim(1, 1);

	private readonly CancellationTokenSource receiveStop = new CancellationTokenSource();

	private readonly CancellationTokenSource heartbeatStop = new CancellationTokenSource();

	private readonly Task receiveWorker;

	private readonly Task heartbeatWorker;

	private TaskCompletionSource<byte>? pendingAuthentication;

	private readonly object stateLock = new object();

	private JsonObject asyncState = new JsonObject();

	private Exception? heartbeatFailure;

	private volatile bool terminated;

	internal Exception? HeartbeatFailure => Volatile.Read(in heartbeatFailure);

	internal JsonObject AsyncStateSnapshot
	{
		get
		{
			lock (stateLock)
			{
				return (JsonObject)asyncState.DeepClone();
			}
		}
	}

	private NativeAuthConnection(TcpClient socket, byte[] sendKey, byte[] receiveKey, TimeSpan heartbeatInterval)
	{
		this.socket = socket;
		outgoing = new NativeChaCha8(sendKey);
		incoming = new NativeChaCha8(receiveKey);
		receiveWorker = RunReceiveLoop();
		heartbeatWorker = RunHeartbeats(heartbeatInterval);
	}

	internal static Task<NativeAuthConnection> Connect(NativeAuthServer server, PlatformSession session, uint transportUid, CancellationToken ct, TimeSpan? heartbeatInterval = null)
	{
		return Connect(server.Address.ToString(), server.Port, session, transportUid, ct, heartbeatInterval);
	}

	internal static async Task<NativeAuthConnection> Connect(string host, int port, PlatformSession session, uint transportUid, CancellationToken ct, TimeSpan? heartbeatInterval = null, bool useLegacyChallengeReader = false)
	{
		if (heartbeatInterval.HasValue && heartbeatInterval.Value <= TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException("heartbeatInterval");
		}
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
		deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
		ct = deadline.Token;
		byte[] tokenText = Encoding.UTF8.GetBytes(session.Token);
		if (tokenText.Length < 16)
		{
			CryptographicOperations.ZeroMemory(tokenText);
			throw new AuthFailure("native 握手 token 文本长度无效。");
		}
		TcpClient socket = new TcpClient();
		byte[] sendKey = new byte[32];
		byte[] receiveKey = new byte[32];
		string stage = "建立连接";
		try
		{
			await socket.ConnectAsync(host, port, ct);
			NetworkStream stream = socket.GetStream();
			stage = "读取挑战";
			byte[] array = await ReadFrame(stream, ct);
			if (array.Length != 18 && (!useLegacyChallengeReader || array.Length < 18))
			{
				throw new AuthFailure("认证节点挑战不符合已还原的 gray 握手格式。");
			}
			ReadOnlyMemory<byte> nonce = array.AsMemory(2, 16);
			byte[] array2 = Convert.FromHexString("AC249C69C72CB3B44EC0CC6C543A8195");
			for (int i = 0; i < 16; i++)
			{
				tokenText[i] ^= array2[i];
			}
			using Aes aes = Aes.Create();
			aes.Key = tokenText[..16];
			byte[] array3 = new byte[23];
			BinaryPrimitives.WriteUInt16LittleEndian(array3, 21);
			BinaryPrimitives.WriteUInt32LittleEndian(array3.AsSpan(2), new NativeUidCipher().Encrypt(transportUid));
			aes.EncryptEcb(nonce.Span, PaddingMode.None).CopyTo(array3, 6);
			stage = "发送挑战响应";
			await stream.WriteAsync(array3, ct);
			stage = "等待会话确认";
			byte[] array4 = await ReadFrame(stream, ct);
			if (array4.Length != 3 || array4[2] != 0)
			{
				throw new AuthFailure("认证节点未接受平台会话握手。");
			}
			int num = Math.Min(tokenText.Length, 32);
			tokenText.AsSpan(0, num).CopyTo(sendKey);
			if (num < 32)
			{
				nonce.Span.Slice(0, 32 - num).CopyTo(sendKey.AsSpan(num));
			}
			nonce.CopyTo(receiveKey);
			tokenText.AsSpan(0, 16).CopyTo(receiveKey.AsSpan(16));
			return new NativeAuthConnection(socket, sendKey, receiveKey, heartbeatInterval ?? TimeSpan.FromSeconds(30.0));
		}
		catch (EndOfStreamException)
		{
			socket.Dispose();
			throw new AuthFailure("认证节点在" + stage + "阶段关闭连接。");
		}
		catch
		{
			socket.Dispose();
			throw;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(tokenText);
			CryptographicOperations.ZeroMemory(sendKey);
			CryptographicOperations.ZeroMemory(receiveKey);
		}
	}

	internal async Task<byte> Authenticate(NativeAuthRequest request, CancellationToken ct)
	{
		NativeAuthPacketKind kind = request.Kind;
		bool flag = ((kind == NativeAuthPacketKind.SessionOnly || kind == NativeAuthPacketKind.WithVerification) ? true : false);
		if (!flag || (request.Kind == NativeAuthPacketKind.SessionOnly && request.Verification.Length != 0))
		{
			throw new AuthFailure("native 认证请求类型或 verification 组合无效。");
		}
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
		deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
		ct = deadline.Token;
		await requestGate.WaitAsync(ct);
		TaskCompletionSource<byte> completion = new TaskCompletionSource<byte>(TaskCreationOptions.RunContinuationsAsynchronously);
		try
		{
			if (terminated)
			{
				throw new AuthFailure("native 认证连接已关闭。");
			}
			Interlocked.Exchange(ref pendingAuthentication, completion);
			byte[] frame = NativeAuthCodec.EncodePlainRequest(request);
			await SendEncrypted(frame, ct);
			return await completion.Task.WaitAsync(ct);
		}
		catch
		{
			Interlocked.CompareExchange(ref pendingAuthentication, null, completion);
			terminated = true;
			heartbeatStop.Cancel();
			socket.Dispose();
			throw;
		}
		finally
		{
			requestGate.Release();
		}
	}

	internal Task SendHeartbeat(CancellationToken ct)
	{
		return SendControl(heartbeat: true, ct);
	}

	internal Task EndSession(CancellationToken ct)
	{
		return SendControl(heartbeat: false, ct);
	}

	private async Task SendControl(bool heartbeat, CancellationToken ct)
	{
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
		deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
		ct = deadline.Token;
		await exchange.WaitAsync(ct);
		try
		{
			if (terminated)
			{
				if (heartbeat)
				{
					throw new AuthFailure("native 认证连接已关闭。");
				}
				return;
			}
			if (!heartbeat)
			{
				heartbeatStop.Cancel();
			}
			byte[] array = (heartbeat ? new byte[2] : NativeAuthCodec.EncodePlainEndSession());
			if (!heartbeat)
			{
				outgoing.Apply(array.AsSpan(2));
			}
			await socket.GetStream().WriteAsync(array, ct);
			if (!heartbeat)
			{
				terminated = true;
				socket.Dispose();
			}
		}
		catch
		{
			terminated = true;
			heartbeatStop.Cancel();
			socket.Dispose();
			throw;
		}
		finally
		{
			exchange.Release();
		}
	}

	private async Task SendEncrypted(byte[] frame, CancellationToken ct)
	{
		await exchange.WaitAsync(ct);
		try
		{
			if (terminated)
			{
				throw new AuthFailure("native 认证连接已关闭。");
			}
			outgoing.Apply(frame.AsSpan(2));
			await socket.GetStream().WriteAsync(frame, ct);
		}
		finally
		{
			exchange.Release();
		}
	}

	private async Task RunReceiveLoop()
	{
		_ = 1;
		try
		{
			Stream stream = socket.GetStream();
			while (!receiveStop.IsCancellationRequested)
			{
				byte[] array = await ReadFrame(stream, receiveStop.Token);
				if (array.Length != BinaryPrimitives.ReadUInt16LittleEndian(array) + 2 || array.Length < 10)
				{
					throw new AuthFailure("native 认证帧长度无效。");
				}
				incoming.Apply(array.AsSpan(2));
				if (BinaryPrimitives.ReadUInt32LittleEndian(array.AsSpan(2)) != NativeAuthCodec.Crc32(array.AsSpan(6)))
				{
					throw new AuthFailure("native 认证帧校验失败。");
				}
				switch (array[6])
				{
				case 4:
					await SendEncrypted(NativeAuthCodec.EncodePlainAsyncAcknowledgement(), receiveStop.Token);
					break;
				case 5:
					if (array.Length < 10)
					{
						throw new AuthFailure("native 状态帧过短。");
					}
					MergeAsyncState(array.AsSpan(10));
					break;
				case 9:
				{
					if (array.Length < 11)
					{
						throw new AuthFailure("native 认证应答过短。");
					}
					TaskCompletionSource<byte> taskCompletionSource = Interlocked.Exchange(ref pendingAuthentication, null);
					if (taskCompletionSource == null || !taskCompletionSource.TrySetResult(array[10]))
					{
						throw new AuthFailure("收到当前会话无法匹配的 native 认证应答。");
					}
					break;
				}
				default:
					throw new AuthFailure($"native 认证节点返回不支持的 opcode {array[6]}。");
				}
			}
		}
		catch (OperationCanceledException) when (receiveStop.IsCancellationRequested)
		{
		}
		catch (Exception ex2)
		{
			FailConnection((ex2 is AuthFailure) ? ex2 : new AuthFailure("native 认证连接读取失败。"));
		}
	}

	private void FailConnection(Exception error)
	{
		terminated = true;
		heartbeatStop.Cancel();
		socket.Dispose();
		Interlocked.Exchange(ref pendingAuthentication, null)?.TrySetException(error);
	}

	private void MergeAsyncState(ReadOnlySpan<byte> json)
	{
		if (!(JsonNode.Parse(json) is JsonObject jsonObject))
		{
			throw new AuthFailure("native 状态消息不是 JSON 对象。");
		}
		lock (stateLock)
		{
			foreach (var (propertyName, jsonNode2) in jsonObject)
			{
				if (!asyncState.TryGetPropertyValue(propertyName, out JsonNode jsonNode3) || !JsonNode.DeepEquals(jsonNode3, jsonNode2))
				{
					asyncState[propertyName] = jsonNode2?.DeepClone();
				}
			}
		}
	}

	private async Task RunHeartbeats(TimeSpan interval)
	{
		_ = 1;
		try
		{
			using PeriodicTimer timer = new PeriodicTimer(interval);
			while (await timer.WaitForNextTickAsync(heartbeatStop.Token))
			{
				await SendControl(heartbeat: true, heartbeatStop.Token);
			}
		}
		catch (OperationCanceledException) when (heartbeatStop.IsCancellationRequested)
		{
		}
		catch (Exception value)
		{
			Interlocked.CompareExchange(ref heartbeatFailure, value, null);
			FailConnection(new AuthFailure("native 心跳传输失败，连接已关闭。"));
		}
	}

	private static async Task<byte[]> ReadFrame(Stream stream, CancellationToken ct)
	{
		byte[] prefix = new byte[2];
		await stream.ReadExactlyAsync(prefix, ct);
		int num = BinaryPrimitives.ReadUInt16LittleEndian(prefix);
		if (num > 10240)
		{
			throw new AuthFailure("native 认证应答超过协议长度上限。");
		}
		byte[] frame = new byte[num + 2];
		prefix.CopyTo(frame, 0);
		await stream.ReadExactlyAsync(frame.AsMemory(2), ct);
		return frame;
	}

	public ValueTask DisposeAsync()
	{
		return DisposeCore();
	}

	private async ValueTask DisposeCore()
	{
		FailConnection(new AuthFailure("native 认证连接已释放。"));
		receiveStop.Cancel();
		try
		{
			await receiveWorker;
		}
		catch
		{
		}
		try
		{
			await heartbeatWorker;
		}
		catch
		{
		}
		outgoing.Dispose();
		incoming.Dispose();
		exchange.Dispose();
		requestGate.Dispose();
		receiveStop.Dispose();
		heartbeatStop.Dispose();
	}
}
