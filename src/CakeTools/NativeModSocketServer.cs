using System;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class NativeModSocketServer : IAsyncDisposable
{
	private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private Task? loop;

	internal int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

	internal string? Token { get; set; }

	internal string? ServerHost { get; set; }

	internal int ServerPort { get; set; } = 25565;

	internal string? ServerName { get; set; }

	internal int GameProcessId { get; set; }

	internal Action<string>? Trace { get; set; }

	private void Log(string message)
	{
		try
		{
			Trace?.Invoke("[mod-socket] " + message);
		}
		catch
		{
		}
	}

	internal void Start()
	{
		listener.Start(16);
		loop = Accept();
	}

	private async Task Accept()
	{
		try
		{
			while (!stop.IsCancellationRequested)
			{
				HandleClient(await listener.AcceptTcpClientAsync(stop.Token));
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (SocketException) when (stop.IsCancellationRequested)
		{
		}
		catch (ObjectDisposedException) when (stop.IsCancellationRequested)
		{
		}
	}

	private async Task HandleClient(TcpClient client)
	{
		NetworkStream stream;
		bool tokenSent;
		using (client)
		{
			_ = 5;
			try
			{
				stream = client.GetStream();
				tokenSent = false;
				bool serverSent = false;
				Log($"accepted {client.Client.RemoteEndPoint}, token={(string.IsNullOrEmpty(Token) ? "<none>" : (Token.Length + " chars"))}");
				while (!stop.IsCancellationRequested)
				{
					byte[] lenBuf = new byte[2];
					int num;
					for (int read = 0; read < 2; read += num)
					{
						num = await stream.ReadAsync(lenBuf.AsMemory(read, 2 - read), stop.Token);
						if (num == 0)
						{
							return;
						}
					}
					ushort frameLen = BitConverter.ToUInt16(lenBuf, 0);
					if (frameLen == 0 || frameLen > 60000)
					{
						continue;
					}
					byte[] payload = new byte[frameLen];
					int num2;
					for (int read = 0; read < frameLen; read += num2)
					{
						num2 = await stream.ReadAsync(payload.AsMemory(read, frameLen - read), stop.Token);
						if (num2 == 0)
						{
							return;
						}
					}
					if (frameLen >= 2)
					{
						ushort msgId = BinaryPrimitives.ReadUInt16BigEndian(payload);
						Log($"recv SMID {msgId} len={frameLen}");
						if (msgId == 512)
						{
							byte[] payload2 = BuildMessage(512, "i'am wpflauncher");
							await WriteFrame(stream, payload2);
							Log("sent SMID 512 identity");
						}
						if (msgId == 4610)
						{
							await WriteFrame(stream, BuildMessage(4610, "[]"));
							Log("sent SMID 4610 empty filter whitelist");
						}
						if (msgId == 261 || msgId == 5121 || (!tokenSent && msgId != 512))
						{
							await PushTokenAsync();
						}
						if (!serverSent && !string.IsNullOrEmpty(ServerHost))
						{
							serverSent = true;
							byte[] payload3 = BuildServerInfoMessage(1031, ServerHost, ServerPort, ServerName ?? "");
							await WriteFrame(stream, payload3);
						}
					}
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is OperationCanceledException || ex is SocketException) ? 1 : 0) != 0)
			{
			}
		}
		async Task PushTokenAsync()
		{
			if (!tokenSent && !string.IsNullOrEmpty(Token))
			{
				tokenSent = true;
				await WriteFrame(stream, BuildMessage(5121, Token));
				Log("sent SMID 5121 UpdateToken");
			}
		}
	}

	private static async Task WriteFrame(NetworkStream stream, byte[] payload)
	{
		byte[] array = new byte[2 + payload.Length];
		BitConverter.TryWriteBytes(array.AsSpan(0, 2), (ushort)payload.Length);
		payload.CopyTo(array, 2);
		await stream.WriteAsync(array);
		await stream.FlushAsync();
	}

	internal static byte[] BuildMessage(ushort msgId, string text)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		byte[] array = new byte[4 + bytes.Length];
		BinaryPrimitives.WriteUInt16BigEndian(array.AsSpan(0, 2), msgId);
		BitConverter.TryWriteBytes(array.AsSpan(2, 2), (ushort)bytes.Length);
		bytes.CopyTo(array, 4);
		return array;
	}

	private static byte[] BuildServerInfoMessage(ushort msgId, string host, int port, string name)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(host);
		byte[] bytes2 = Encoding.UTF8.GetBytes(name);
		MemoryStream memoryStream = new MemoryStream();
		Span<byte> span = stackalloc byte[2];
		BinaryPrimitives.WriteUInt16BigEndian(span, msgId);
		memoryStream.Write(span);
		memoryStream.Write(BitConverter.GetBytes((ushort)bytes.Length));
		memoryStream.Write(bytes);
		memoryStream.Write(BitConverter.GetBytes(port));
		memoryStream.Write(BitConverter.GetBytes((ushort)bytes2.Length));
		memoryStream.Write(bytes2);
		memoryStream.WriteByte(0);
		return memoryStream.ToArray();
	}

	public async ValueTask DisposeAsync()
	{
		stop.Cancel();
		listener.Stop();
		try
		{
			if (loop != null)
			{
				await loop;
			}
		}
		catch
		{
		}
		stop.Dispose();
	}
}
