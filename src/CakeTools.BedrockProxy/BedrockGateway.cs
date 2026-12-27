using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;
using CakeTools.RakNet;

namespace CakeTools.BedrockProxy;

internal sealed class BedrockGateway : IAsyncDisposable
{
	private readonly IPEndPoint upstreamRemote;

	private readonly BedrockProxyServer localServer = new BedrockProxyServer("CakeTools NetEase Gateway");

	private BedrockEncryption clientEncryption = new BedrockEncryption();

	private BedrockPacketCodec clientCodec;

	private RakNetUdpSocket upstreamSocket = new RakNetUdpSocket();

	private RakNetSession upstreamSession;

	private BedrockEncryption upstreamEncryption = new BedrockEncryption();

	private BedrockPacketCodec upstreamCodec;

	private BedrockLoginSequence upstreamLogin;

	private readonly BedrockAuthData? upstreamAuth;

	private long lastUpstreamReceive;

	private long upstreamCreatedAt;

	private readonly SemaphoreSlim upstreamGate = new SemaphoreSlim(1, 1);

	private readonly bool allowLan;

	private readonly CancellationTokenSource lifetime = new CancellationTokenSource();

	private readonly Func<CancellationToken, Task<BedrockAuthData?>>? authFactory;

	private bool relayBedrock = string.Equals(Environment.GetEnvironmentVariable("CAKETOOLS_GW_RELAY"), "1", StringComparison.OrdinalIgnoreCase);

	private bool relayDecided;

	private int upstreamLoginGuard;

	private RakNetSession? clientSession;

	private static IReadOnlyList<byte[]> LastChainIdentityCandidates = Array.Empty<byte[]>();

	private List<(byte[] Shared, byte[] Salt)> clientKeyCombos = new List<(byte[], byte[])>();

	private int clientKeyIndex;

	private byte[]? handshakeSalt;

	private ECDiffieHellman? gatewayKey;

	private IPEndPoint? clientEndpoint;

	private bool clientHandshakeDone;

	private BedrockAuthData? cachedAuth;

	private long cachedAuthAt;

	private long authCooldownUntil;

	private volatile bool clientConnected;

	private RakNetSession? currentClientSession;

	private long lastClientSessionBegin;

	private long lastSilenceDiag;

	private long lastDiagAt;

	private int upPackets;

	private int downPackets;

	private static readonly int MaxClientMtu = ParseClientMtu();

	private static readonly bool ForwardResourcePacks = string.Equals(Environment.GetEnvironmentVariable("CAKETOOLS_GW_FORWARD_PACKS"), "1", StringComparison.OrdinalIgnoreCase);

	private bool clientReady;

	private bool upstreamReady;

	private int datagramLogs;

	private int packetLogs;

	private TaskCompletionSource<bool> clientLoginGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

	private ulong assistRuntimeId;

	private bool resendLoopStarted;

	private readonly Queue<byte[]> pendingUpstream = new Queue<byte[]>();

	private static readonly bool TracePackets = Environment.GetEnvironmentVariable("CAKETOOLS_GW_TRACE") == "1";

	private int verboseLogs;

	internal IPEndPoint LocalEndpoint => localServer.LocalEndpoint;

	internal event Action<string>? OnLog;

	private static int ParseClientMtu()
	{
		if (!int.TryParse(Environment.GetEnvironmentVariable("CAKETOOLS_GW_MTU"), out var result) || result < 400 || result > 1500)
		{
			return 1200;
		}
		return result;
	}

	internal BedrockGateway(IPEndPoint remote, BedrockAuthData? auth, Func<CancellationToken, Task<BedrockAuthData?>>? authFactory = null, bool allowLan = false)
	{
		upstreamRemote = remote;
		this.authFactory = authFactory;
		this.allowLan = allowLan;
		upstreamAuth = auth;
		clientCodec = new BedrockPacketCodec(clientEncryption);
		CreateUpstream();
		localServer.OnLog += delegate(string msg)
		{
			Log(msg);
		};
		localServer.OnClientDatagram += HandleClientDatagram;
		localServer.OnClientSessionBegin += delegate
		{
			ResetClientSession();
		};
	}

	private void CreateUpstream()
	{
		try
		{
			upstreamSocket.Dispose();
		}
		catch
		{
		}
		RakNetUdpSocket rakNetUdpSocket = new RakNetUdpSocket();
		rakNetUdpSocket.BindAny();
		BedrockEncryption encryption = new BedrockEncryption();
		BedrockPacketCodec codec = new BedrockPacketCodec(encryption);
		BedrockLoginSequence bedrockLoginSequence = new BedrockLoginSequence(codec, encryption, upstreamAuth)
		{
			ServerAddress = upstreamRemote.ToString()
		};
		bedrockLoginSequence.OnLog += delegate(string msg)
		{
			Log(msg);
		};
		RakNetSession rakNetSession = new RakNetSession(rakNetUdpSocket);
		rakNetSession.OnLog += delegate(string msg)
		{
			Log("[upstream] " + msg);
		};
		rakNetSession.OnGamePacket += HandleUpstreamGamePacket;
		upstreamSocket = rakNetUdpSocket;
		upstreamSession = rakNetSession;
		upstreamEncryption = encryption;
		upstreamCodec = codec;
		upstreamLogin = bedrockLoginSequence;
		lastUpstreamReceive = Environment.TickCount64;
		upstreamCreatedAt = Environment.TickCount64;
	}

	private void KickUpstream()
	{
		Task.Run(async delegate
		{
			if (!(await upstreamGate.WaitAsync(0)))
			{
				Log("KickUpstream: 已有重建任务在执行，跳过");
			}
			else
			{
				try
				{
					Log("KickUpstream: 重建上游会话");
					CreateUpstream();
					await ConnectUpstreamRakNetAsync(lifetime.Token);
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception ex2)
				{
					Log("重建上游连接失败: " + ex2.Message);
				}
				finally
				{
					upstreamGate.Release();
				}
				Task.Run(() => LoginFlowAsync(lifetime.Token), lifetime.Token);
			}
		}, lifetime.Token);
	}

	private void StartUpstreamWatchdog()
	{
		Task.Run(async delegate
		{
			while (!lifetime.IsCancellationRequested)
			{
				try
				{
					await Task.Delay(5000, lifetime.Token);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				if (!clientConnected)
				{
					Interlocked.Exchange(ref lastUpstreamReceive, Environment.TickCount64);
				}
				else
				{
					long tickCount = Environment.TickCount64;
					if (tickCount - lastDiagAt >= 10000)
					{
						lastDiagAt = tickCount;
						int value = Interlocked.Exchange(ref upPackets, 0);
						int value2 = Interlocked.Exchange(ref downPackets, 0);
						Log($"[diag] 10s 内 客户端->上游 {value} 包, 上游->客户端 {value2} 包");
						try
						{
							Log("[diag] upstream " + upstreamSession.DescribeState());
							if (clientSession != null)
							{
								Log("[diag] client " + clientSession.DescribeState());
							}
						}
						catch (Exception ex2)
						{
							Log("[diag] 采集失败: " + ex2.Message);
						}
					}
					long num = tickCount - Interlocked.Read(in lastUpstreamReceive);
					if (num > 20000 && tickCount - lastSilenceDiag > 20000)
					{
						lastSilenceDiag = tickCount;
						Log($"[diag] 上游 {num / 1000}s 无数据，暂不重建");
						try
						{
							Log("[diag] upstream " + upstreamSession.DescribeState());
							if (clientSession != null)
							{
								Log("[diag] client " + clientSession.DescribeState());
							}
						}
						catch (Exception ex3)
						{
							Log("[diag] 采集失败: " + ex3.Message);
						}
					}
					bool flag = num > 60000;
					bool flag2 = upstreamSession.State != RakNetState.Connected && tickCount - upstreamCreatedAt > 15000;
					if (flag || flag2)
					{
						Log(flag ? "上游 60 秒无数据，重建连接" : "上游未连接，重建连接");
						KickUpstream();
						Interlocked.Exchange(ref lastUpstreamReceive, tickCount);
					}
				}
			}
		}, lifetime.Token);
	}

	internal async Task StartAsync(int localPort, CancellationToken ct)
	{
		await AdoptUpstreamMotdAsync(ct);
		localServer.Start(localPort, upstreamRemote, allowLan);
		ResetClientSession(firstSession: true);
		Log($"本地 Bedrock 端点: {localServer.LocalEndpoint} -> {upstreamRemote}");
		Log("[Gateway] 模式: " + (relayBedrock ? "透明中继（需要客户端自带网易链）" : "网关登录（使用账号 authv2 链）"));
		Task.Run(() => UpstreamReceiveLoop(lifetime.Token), lifetime.Token);
		Log("等待本地客户端接入后再连接上游");
		StartUpstreamWatchdog();
		await Task.CompletedTask;
	}

	private void ResetClientSession(bool firstSession = false)
	{
		if (!firstSession)
		{
			RakNetSession rakNetSession = clientSession;
			if (rakNetSession != null && rakNetSession.State == RakNetState.Connected)
			{
				Log("[Gateway] 重复的 OpenConnectionRequest2（当前会话仍然连接），忽略，不重置客户端会话");
				return;
			}
		}
		RakNetSession fresh = new RakNetSession(localServer.Socket);
		fresh.ServerRole = true;
		string environmentVariable = Environment.GetEnvironmentVariable("CAKETOOLS_GW_CLIENT_ADDR");
		if (!string.IsNullOrWhiteSpace(environmentVariable) && IPAddress.TryParse(environmentVariable, out IPAddress address))
		{
			fresh.ClientAddressOverride = address;
		}
		fresh.OnLog += delegate(string msg)
		{
			Log("[local] " + msg);
		};
		fresh.OnGamePacket += HandleClientGamePacket;
		clientSession = fresh;
		clientEncryption = new BedrockEncryption();
		clientCodec = new BedrockPacketCodec(clientEncryption);
		clientHandshakeDone = false;
		clientReady = false;
		clientEndpoint = null;
		gatewayKey?.Dispose();
		gatewayKey = null;
		fresh.OnDisconnected += delegate
		{
			if (currentClientSession != fresh)
			{
				Log("[Gateway] 旧/探测会话断开，忽略（不影响上游）");
			}
			else
			{
				clientConnected = false;
				Task.Run(async delegate
				{
					try
					{
						await upstreamSession.SendDisconnectionAsync(lifetime.Token);
						Log("[Gateway] upstream disconnect notification sent (client left)");
					}
					catch
					{
					}
				}, lifetime.Token);
				Log("客户端已断开，已向上游发送断开并释放会话");
			}
		};
		clientLoginGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		upstreamLoginGuard = 0;
		currentClientSession = fresh;
		if (!firstSession)
		{
			clientConnected = true;
			long tickCount = Environment.TickCount64;
			if (tickCount - lastClientSessionBegin > 1500)
			{
				Log("新客户端连接：已重置 RakNet 序号/分片与客户端加密状态，开始连接上游");
				KickUpstream();
			}
			else
			{
				Log("[Gateway] 短时间内重复的客户端会话（MTU 探测），复用现有上游");
			}
			lastClientSessionBegin = tickCount;
		}
	}

	private async Task UpstreamReceiveLoop(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			try
			{
				var (array, sender) = await upstreamSocket.ReceiveAsync(ct);
				Interlocked.Exchange(ref lastUpstreamReceive, Environment.TickCount64);
				if (datagramLogs < 40)
				{
					datagramLogs++;
					Log($"上游数据报 {array.Length} 字节 id=0x{((array.Length != 0) ? array[0] : 0):X2}");
				}
				await upstreamSession.HandleDatagram(array, sender, ct);
				await upstreamSession.FlushAcks(ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (ObjectDisposedException)
			{
				await Task.Delay(100, ct);
			}
			catch (SocketException ex3)
			{
				Log($"上游接收 SocketException: {ex3.SocketErrorCode}");
			}
			catch (Exception ex4)
			{
				Log("上游接收异常: " + ex4.GetType().Name + ": " + ex4.Message);
			}
		}
	}

	private async Task AdoptUpstreamMotdAsync(CancellationToken ct)
	{
		_ = 1;
		try
		{
			using RakNetUdpSocket socket = new RakNetUdpSocket();
			socket.BindAny();
			byte[] array = new byte[25];
			array[0] = 1;
			RakNetConstants.WriteLong(array.AsSpan(1), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
			RakNetConstants.WriteMagic(array.AsSpan(9));
			await socket.SendAsync(array, upstreamRemote, ct);
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeout.CancelAfter(TimeSpan.FromSeconds(3.0));
			byte[] item = (await socket.ReceiveAsync(timeout.Token)).Item1;
			if (item.Length < 35)
			{
				return;
			}
			int num = RakNetConstants.ReadUShort(item.AsSpan(33));
			if (35 + num > item.Length)
			{
				return;
			}
			string text = Encoding.UTF8.GetString(item, 35, num);
			string[] array2 = text.Split(';');
			if (array2.Length >= 4 && ushort.TryParse(array2[2], out var result))
			{
				localServer.AdvertisedProtocol = result;
				localServer.AdvertisedVersion = array2[3];
				Log($"MOTD 采用上游协议: {result} ({array2[3]})");
			}
			byte[] array3 = new byte[item.Length - 9];
			Buffer.BlockCopy(item, 9, array3, 0, array3.Length);
			localServer.AdoptPongBody(array3);
			Log($"本地 MOTD 直接采用上游 pong: \"{text}\" ({array3.Length} 字节)");
		}
		catch (Exception ex)
		{
			Log("读取上游 MOTD 失败，使用默认协议: " + ex.Message);
		}
	}

	private async Task ConnectUpstreamAsync(CancellationToken ct)
	{
		if (await ConnectUpstreamRakNetAsync(ct))
		{
			await LoginFlowAsync(ct);
		}
	}

	private async Task AssistClientInitAsync(BedrockPacket startGame)
	{
		_ = 2;
		try
		{
			int off = 0;
			ReadVarLong(startGame.Payload, ref off);
			assistRuntimeId = ReadVarULong(startGame.Payload, ref off);
			Log("[assist] StartGame 头部=" + Convert.ToHexString(startGame.Payload.AsSpan(0, Math.Min(32, startGame.Payload.Length))));
			Log($"[assist] runtimeId=0x{assistRuntimeId:X16}");
			await Task.Delay(400);
			for (int attempt = 1; attempt <= 12; attempt++)
			{
				await SendClientInitAsync($"定时第 {attempt} 次");
				await Task.Delay(1000);
			}
		}
		catch (Exception ex)
		{
			Log("[assist] failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private async Task SendClientInitAsync(string reason)
	{
		if (upstreamSession.State != RakNetState.Connected)
		{
			return;
		}
		try
		{
			using MemoryStream radiusBody = new MemoryStream();
			BedrockPacketCodec.WriteVarInt(radiusBody, 8);
			radiusBody.WriteByte(32);
			await upstreamSession.SendGamePacket(upstreamCodec.EncodeSingle(new BedrockPacket(69, radiusBody.ToArray())), CancellationToken.None);
			await upstreamSession.SendGamePacket(upstreamCodec.EncodeSingle(new BedrockPacket(113, WriteVarULong(assistRuntimeId))), CancellationToken.None);
			Log("[assist] 已发送 RequestChunkRadius + SetLocalPlayerAsInitialized（" + reason + "）");
		}
		catch (Exception ex)
		{
			Log("[assist] 发送失败: " + ex.Message);
		}
	}

	private static long ReadVarLong(byte[] data, ref int off)
	{
		ulong num = ReadVarULong(data, ref off);
		return (long)((num >> 1) ^ (0L - (num & 1)));
	}

	private static ulong ReadVarULong(byte[] data, ref int off)
	{
		ulong num = 0uL;
		int num2 = 0;
		while (off < data.Length && num2 < 64)
		{
			byte b = data[off++];
			num |= (ulong)((long)(b & 0x7F) << num2);
			if ((b & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
		}
		return num;
	}

	private static byte[] WriteVarULong(ulong value)
	{
		List<byte> list = new List<byte>(10);
		do
		{
			byte b = (byte)(value & 0x7F);
			value >>= 7;
			if (value != 0L)
			{
				b |= 0x80;
			}
			list.Add(b);
		}
		while (value != 0L);
		return list.ToArray();
	}

	private void StartClientResendLoop()
	{
		if (resendLoopStarted)
		{
			return;
		}
		resendLoopStarted = true;
		Task.Run(async delegate
		{
			while (!lifetime.IsCancellationRequested)
			{
				try
				{
					await Task.Delay(1200, lifetime.Token);
					if (upstreamReady)
					{
						RakNetSession rakNetSession = clientSession;
						if (rakNetSession != null)
						{
							await rakNetSession.ResendRecentAsync(24, lifetime.Token);
						}
					}
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch
				{
				}
			}
		}, lifetime.Token);
	}

	private async Task<bool> ConnectUpstreamRakNetAsync(CancellationToken ct)
	{
		_ = 2;
		try
		{
			bool flag = false;
			for (int attempt = 1; attempt <= 4; attempt++)
			{
				if (flag)
				{
					break;
				}
				if (ct.IsCancellationRequested)
				{
					break;
				}
				if (attempt > 1)
				{
					Log($"upstream RakNet handshake retry {attempt}/4 ({upstreamRemote})");
					await Task.Delay(1000, ct);
				}
				await upstreamSession.ConnectAsync(upstreamRemote, 8, ct);
				DateTime deadline = DateTime.UtcNow.AddSeconds(2.5);
				while (upstreamSession.State != RakNetState.Connected && DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
				{
					await Task.Delay(50, ct);
				}
				flag = upstreamSession.State == RakNetState.Connected;
			}
			if (!flag)
			{
				Log($"upstream RakNet not connected (state {upstreamSession.State})");
				return false;
			}
			Log("upstream RakNet connected, waiting for the local client handshake");
			StartUpstreamKeepalive();
			return true;
		}
		catch (OperationCanceledException)
		{
			return false;
		}
		catch (Exception ex2)
		{
			Log("upstream connect failed: " + ex2.Message);
			return false;
		}
	}

	private void StartUpstreamKeepalive()
	{
		Task.Run(async delegate
		{
			while (!lifetime.IsCancellationRequested)
			{
				try
				{
					await Task.Delay(5000, lifetime.Token);
					await upstreamSession.SendConnectedPingAsync(lifetime.Token);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch
				{
				}
			}
		}, lifetime.Token);
	}

	private async Task LoginFlowAsync(CancellationToken ct)
	{
		_ = 2;
		try
		{
			if (await Task.WhenAny(clientLoginGate.Task, Task.Delay(TimeSpan.FromMinutes(10.0), ct)) != clientLoginGate.Task)
			{
				Log("local client handshake timed out, upstream login abandoned");
			}
			else
			{
				if (ct.IsCancellationRequested || Interlocked.Exchange(ref upstreamLoginGuard, 1) != 0)
				{
					return;
				}
				if (authFactory != null)
				{
					long nowTicks = Environment.TickCount64;
					if (cachedAuth != null && nowTicks - cachedAuthAt < 60000)
					{
						Log("reusing the cached NetEase chain (<60s old)");
						upstreamLogin.SetAuthData(cachedAuth);
					}
					else
					{
						if (nowTicks < authCooldownUntil)
						{
							Log($"[Gateway] NetEase auth cooldown, {(authCooldownUntil - nowTicks) / 1000}s left, skipping login");
							return;
						}
						Log("client connected, requesting the NetEase auth chain");
						BedrockAuthData bedrockAuthData = await authFactory(ct);
						if (bedrockAuthData == null)
						{
							authCooldownUntil = nowTicks + 300000;
							Log("[Gateway] NetEase auth failed (probably 2100 throttle), cooling down 5 minutes");
							return;
						}
						cachedAuth = bedrockAuthData;
						cachedAuthAt = nowTicks;
						upstreamLogin.SetAuthData(bedrockAuthData);
					}
				}
				Log("local client handshake done, sending upstream RequestNetworkSettings");
				await upstreamSession.SendGamePacket(upstreamLogin.BuildRequestNetworkSettings(898), ct);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Log("upstream login flow failed: " + ex2.Message);
		}
	}

	private async Task HandleClientDatagram(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		clientEndpoint = sender;
		if (datagramLogs < 40)
		{
			datagramLogs++;
			string value = ((data.Length == 0) ? "empty" : $"id=0x{data[0]:X2}");
			Log($"客户端数据报 {data.Length} 字节 {value}（第 {datagramLogs} 个）");
		}
		if (clientSession == null)
		{
			return;
		}
		try
		{
			if (clientSession.RemoteEndpoint == null)
			{
				int num = Math.Min(localServer.NegotiatedMtu, MaxClientMtu);
				Log($"[Gateway] 客户端会话 MTU: 协商={localServer.NegotiatedMtu}, 实际使用={num}");
				clientSession.AcceptAsServer(sender, num);
			}
			await clientSession.HandleDatagram(data, sender, ct);
			await clientSession.FlushAcks(ct);
		}
		catch (Exception ex)
		{
			Log("客户端数据异常: " + ex.Message);
		}
	}

	private async Task FlushPendingUpstreamAsync()
	{
		for (int i = 0; i < 300; i++)
		{
			if (lifetime.IsCancellationRequested)
			{
				break;
			}
			if (upstreamSession.State == RakNetState.Connected)
			{
				break;
			}
			await Task.Delay(100, lifetime.Token);
		}
		if (upstreamSession.State != RakNetState.Connected)
		{
			Log("上游连接超时，丢弃排队的客户端包");
			lock (pendingUpstream)
			{
				pendingUpstream.Clear();
				return;
			}
		}
		while (true)
		{
			byte[] array = null;
			lock (pendingUpstream)
			{
				if (pendingUpstream.Count > 0)
				{
					array = pendingUpstream.Dequeue();
				}
			}
			if (array == null)
			{
				break;
			}
			Log($"补发排队的客户端包 {array.Length} 字节");
			await upstreamSession.SendGamePacket(array, lifetime.Token);
		}
	}

	private static bool ContainsAscii(byte[] data, string needle)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(needle);
		return data.AsSpan().IndexOf(bytes) >= 0;
	}

	private static bool ContainsClientHandshake(BedrockPacket[] packets)
	{
		foreach (BedrockPacket bedrockPacket in packets)
		{
			if (bedrockPacket.Id == 4)
			{
				return true;
			}
		}
		return false;
	}

	private void ResetClientCipher()
	{
		if (clientKeyIndex >= 0 && clientKeyIndex < clientKeyCombos.Count)
		{
			(byte[], byte[]) tuple = clientKeyCombos[clientKeyIndex];
			clientEncryption.Initialize(tuple.Item1, tuple.Item2);
		}
	}

	private async Task HandleClientGamePacket(byte[] rawData)
	{
		Interlocked.Increment(ref upPackets);
		if (relayBedrock)
		{
			if (packetLogs < 40)
			{
				packetLogs++;
				Log($"客户端 -> 上游 游戏包 {rawData.Length} 字节");
			}
			if (upstreamSession.State == RakNetState.Connected)
			{
				await upstreamSession.SendGamePacket(rawData, CancellationToken.None);
				return;
			}
			Log($"上游尚未就绪，排队客户端包 {rawData.Length} 字节");
			lock (pendingUpstream)
			{
				pendingUpstream.Enqueue(rawData);
			}
			Task.Run((Func<Task?>)FlushPendingUpstreamAsync, lifetime.Token);
			return;
		}
		BedrockPacket[] array;
		try
		{
			array = (clientHandshakeDone ? clientCodec.Decode(rawData) : clientCodec.Decode(rawData, decrypt: false));
			if (!clientHandshakeDone && !ContainsClientHandshake(array) && clientEncryption.Enabled)
			{
				ResetClientCipher();
				BedrockPacket[] array2 = Array.Empty<BedrockPacket>();
				try
				{
					array2 = clientCodec.Decode(rawData);
				}
				catch
				{
				}
				if (array2.Length != 0)
				{
					array = array2;
					Log("客户端握手包按加密解码: " + string.Join(",", Array.ConvertAll(array, (BedrockPacket p) => p.Name)));
				}
			}
			if (array.Length == 0 && !clientHandshakeDone)
			{
				array = clientCodec.Decode(rawData);
				if (array.Length == 0)
				{
					byte[] array3 = new byte[rawData.Length + 1];
					array3[0] = 254;
					Buffer.BlockCopy(rawData, 0, array3, 1, rawData.Length);
					array = clientCodec.Decode(array3);
					if (array.Length != 0)
					{
						Log("客户端加密包按包含 0xFE 包裹字节解密成功");
					}
				}
				if (array.Length == 0)
				{
					string value = "n/a";
					try
					{
						if (clientEncryption.Enabled)
						{
							value = Convert.ToHexString(clientEncryption.Decrypt(rawData).AsSpan(0, Math.Min(16, rawData.Length)));
						}
					}
					catch (Exception ex)
					{
						value = "decrypt-error: " + ex.Message;
					}
					Log($"客户端游戏包未解析: raw={Convert.ToHexString(rawData.AsSpan(0, Math.Min(16, rawData.Length)))} 解密后={value} handshakeDone={clientHandshakeDone}");
				}
			}
		}
		catch (Exception ex2)
		{
			if (!clientHandshakeDone)
			{
				byte[] array4 = new byte[rawData.Length + 1];
				array4[0] = 254;
				Buffer.BlockCopy(rawData, 0, array4, 1, rawData.Length);
				BedrockPacket[] array5 = Array.Empty<BedrockPacket>();
				try
				{
					array5 = clientCodec.Decode(array4);
				}
				catch
				{
				}
				if (array5.Length != 0)
				{
					Log("客户端加密包按包含 0xFE 包裹字节解密成功");
					await ProcessClientPackets(array5);
					return;
				}
			}
			if (!clientHandshakeDone && clientKeyIndex == clientKeyCombos.Count - 1)
			{
				try
				{
					JsonObject jsonObject = new JsonObject
					{
						["raw"] = Convert.ToHexString(rawData),
						["salt"] = Convert.ToBase64String(handshakeSalt ?? Array.Empty<byte>()),
						["keys"] = new JsonArray(clientKeyCombos.Select<(byte[], byte[]), JsonNode>(((byte[] Shared, byte[] Salt) c) => JsonValue.Create(Convert.ToBase64String(c.Shared))).ToArray())
					};
					string text = Path.Combine(AppContext.BaseDirectory, "client-handshake.json");
					File.WriteAllText(text, jsonObject.ToJsonString());
					Log("客户端握手包已落盘 " + text);
				}
				catch (Exception ex3)
				{
					Log("落盘失败: " + ex3.Message);
				}
			}
			if (!clientHandshakeDone)
			{
				for (int num = 0; num < clientKeyCombos.Count; num++)
				{
					clientEncryption.Initialize(clientKeyCombos[num].Shared, clientKeyCombos[num].Salt);
					BedrockPacket[] array6 = Array.Empty<BedrockPacket>();
					try
					{
						array6 = clientCodec.DecodeLax(rawData);
					}
					catch
					{
					}
					if (array6.Length != 0)
					{
						clientKeyIndex = num;
						Log($"宽松解密成功（组合 #{num}）：{string.Join(",", array6.Select((BedrockPacket p) => p.Name))}");
						await ProcessClientPackets(array6);
						return;
					}
				}
				(byte[], byte[]) tuple = clientKeyCombos[clientKeyIndex];
				clientEncryption.Initialize(tuple.Item1, tuple.Item2);
			}
			if (!clientHandshakeDone && clientKeyIndex + 1 < clientKeyCombos.Count)
			{
				clientKeyIndex++;
				(byte[], byte[]) tuple2 = clientKeyCombos[clientKeyIndex];
				clientEncryption.Initialize(tuple2.Item1, tuple2.Item2);
				Log($"客户端握手包解码失败({ex2.GetType().Name})，切换密钥组合 -> #{clientKeyIndex} 重试");
				await HandleClientGamePacket(rawData);
			}
			else
			{
				Log($"客户端包解码失败: {ex2.GetType().Name}: {ex2.Message} ({rawData.Length} 字节)");
			}
			return;
		}
		await ProcessClientPackets(array);
	}

	private async Task HandleClientPackResponse(BedrockPacket packet)
	{
		int num = ((packet.Payload.Length != 0) ? packet.Payload[0] : (-1));
		if (num == 4)
		{
			clientReady = true;
		}
		Log($"客户端资源包响应 status={num} -> 转发上游");
		await upstreamSession.SendGamePacket(upstreamCodec.EncodeSingle(packet), CancellationToken.None);
	}

	private async Task ForwardToClient(BedrockPacket packet)
	{
		await SendToClient(clientCodec.EncodeSingle(packet));
	}

	private static byte[] BuildNetworkSettings()
	{
		return new byte[10] { 0, 2, 0, 0, 0, 0, 0, 0, 0, 0 };
	}

	private async Task AnswerLogin(BedrockPacket packet)
	{
		try
		{
			byte[] remotePublicKeyDer = ExtractIdentityKey(packet.Payload, Log);
			(ECDiffieHellman, byte[]) tuple = BedrockEncryption.GenerateKeyPair();
			gatewayKey = tuple.Item1;
			byte[] item = tuple.Item2;
			byte[] shared = BedrockEncryption.ComputeSharedSecret(gatewayKey, remotePublicKeyDer);
			byte[] salt = RandomNumberGenerator.GetBytes(16);
			string s = BuildHandshakeJwt(gatewayKey, item, salt);
			byte[] bytes = Encoding.UTF8.GetBytes(s);
			byte[] array = new byte[BedrockPacketCodec.WriteVarIntBytes(bytes.Length).Length + bytes.Length];
			byte[] array2 = BedrockPacketCodec.WriteVarIntBytes(bytes.Length);
			Buffer.BlockCopy(array2, 0, array, 0, array2.Length);
			Buffer.BlockCopy(bytes, 0, array, array2.Length, bytes.Length);
			Log($"握手 JWT {bytes.Length} 字节, payload 前 24 字节: {Convert.ToHexString(array.AsSpan(0, Math.Min(24, array.Length)))}");
			await SendToClient(clientCodec.EncodeSingle(new BedrockPacket(3, array)));
			clientEncryption.Initialize(shared, salt);
			handshakeSalt = salt;
			byte[] bytes2 = Encoding.UTF8.GetBytes(Convert.ToBase64String(salt));
			clientKeyCombos = new List<(byte[], byte[])>(1) { ((byte[])shared.Clone(), salt) };
			foreach (byte[] lastChainIdentityCandidate in LastChainIdentityCandidates)
			{
				try
				{
					byte[] item2 = BedrockEncryption.ComputeSharedSecret(gatewayKey, lastChainIdentityCandidate);
					clientKeyCombos.Add((item2, salt));
					clientKeyCombos.Add((item2, bytes2));
				}
				catch
				{
				}
			}
			clientKeyIndex = 0;
			Log($"客户端密钥组合数={clientKeyCombos.Count} (chain 候选 {LastChainIdentityCandidates.Count})");
			CryptographicOperations.ZeroMemory(shared);
			Log("已向客户端发送 ServerToClientHandshake");
		}
		catch (Exception ex)
		{
			Log("处理客户端 Login 失败: " + ex.Message);
		}
	}

	private async Task SendToClient(byte[] data)
	{
		if (clientSession != null)
		{
			Log($"→ 客户端 {data.Length} 字节");
			await clientSession.SendGamePacket(data, CancellationToken.None);
		}
	}

	private async Task HandleUpstreamGamePacket(byte[] rawData)
	{
		Interlocked.Increment(ref downPackets);
		if (relayBedrock)
		{
			if (packetLogs < 40)
			{
				packetLogs++;
				Log($"上游 -> 客户端 游戏包 {rawData.Length} 字节");
			}
			if (clientSession != null)
			{
				await clientSession.SendGamePacket(rawData, CancellationToken.None);
			}
			return;
		}
		BedrockPacket[] array;
		try
		{
			array = upstreamCodec.Decode(rawData);
		}
		catch (Exception ex)
		{
			Log($"上游包解码失败: {ex.GetType().Name}: {ex.Message} ({rawData.Length} 字节)");
			return;
		}
		BedrockPacket[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			BedrockPacket packet = array2[i];
			LogPacket("上游包", packet);
			switch (packet.Id)
			{
			case 143:
			{
				byte[] array5 = upstreamLogin.HandleNetworkSettings(packet);
				if (array5 != null)
				{
					Log($"→ 上游 Login {array5.Length} 字节");
					await upstreamSession.SendGamePacket(array5, CancellationToken.None);
				}
				break;
			}
			case 3:
			{
				byte[] array3 = upstreamLogin.HandleServerHandshake(packet);
				if (array3 != null)
				{
					Log($"→ 上游 ClientToServerHandshake {array3.Length} 字节");
					await upstreamSession.SendGamePacket(array3, CancellationToken.None);
				}
				break;
			}
			case 2:
				upstreamLogin.HandlePlayStatus(packet);
				Log($"上游 PlayStatus -> 转发客户端 ({packet.Payload.Length}B)");
				if (packet.Payload.Length >= 4 && BinaryPrimitives.ReadInt32BigEndian(packet.Payload) == 3)
				{
					SendClientInitAsync("PlayStatus=PlayerSpawn");
				}
				await ForwardToClient(packet);
				break;
			case 7:
			{
				if (ForwardResourcePacks)
				{
					Log("上游 ResourcePackStack -> 转发客户端（真实资源包协商）");
					await ForwardToClient(packet);
					break;
				}
				BedrockPacket packet2 = new BedrockPacket(8, new byte[3] { 4, 0, 0 });
				Log("上游 ResourcePackStack -> 不转发，代答 Completed");
				await upstreamSession.SendGamePacket(upstreamCodec.EncodeSingle(packet2), CancellationToken.None);
				break;
			}
			case 6:
			{
				if (ForwardResourcePacks)
				{
					Log("上游 ResourcePacksInfo -> 转发客户端（真实资源包协商）");
					await ForwardToClient(packet);
					break;
				}
				BedrockPacket packet3 = new BedrockPacket(8, new byte[3] { 3, 0, 0 });
				Log("上游 ResourcePacksInfo -> 不转发，代答 HaveAllPacks");
				await upstreamSession.SendGamePacket(upstreamCodec.EncodeSingle(packet3), CancellationToken.None);
				break;
			}
			case 84:
			{
				byte[] array4 = clientCodec.EncodeSingle(packet);
				Log($"[palette] payload={packet.Payload.Length}B encoded={array4.Length}B -> client");
				await SendToClient(array4);
				break;
			}
			case 44:
				LogVerbose("上游 Animate (0x2C) 已丢弃（ViaBedrock 翻译多 1 字节会踢客户端）");
				break;
			case 11:
				upstreamLogin.HandleStartGame(packet);
				upstreamReady = true;
				StartClientResendLoop();
				Task.Run(() => AssistClientInitAsync(packet));
				Log("上游已进入 StartGame，开始转发世界数据");
				await ForwardToClient(packet);
				break;
			case 5:
			{
				upstreamLogin.ProcessPacket(packet, out byte[] _);
				await ForwardToClient(packet);
				break;
			}
			default:
				if (upstreamReady || clientHandshakeDone)
				{
					await ForwardToClient(packet);
				}
				else
				{
					LogVerbose("(上游登录阶段丢弃) " + packet.Name);
				}
				break;
			}
		}
	}

	private void LogPacket(string direction, BedrockPacket packet)
	{
		int num = Interlocked.Increment(ref packetLogs);
		if (TracePackets || num <= 400)
		{
			string value = (direction.Contains('客') ? "C" : "U");
			Log($"PKT {value} {packet.Name} 0x{packet.Id:X2} {packet.Payload.Length}B");
		}
	}

	private void LogVerbose(string message)
	{
		if (Interlocked.Increment(ref verboseLogs) <= 120)
		{
			Log(message);
		}
	}

	private static byte[] ExtractIdentityKey(byte[] payload, Action<string>? log = null)
	{
		log?.Invoke("Login 头部: " + Convert.ToHexString(payload.AsSpan(0, Math.Min(24, payload.Length))));
		string text = Encoding.UTF8.GetString(payload);
		if (text.IndexOf('{') >= 0)
		{
			string text2 = ExtractJsonObject(payload, "{");
			if (text2 != null)
			{
				try
				{
					JsonNode jsonNode = JsonNode.Parse(text2);
					JsonArray jsonArray = jsonNode["chain"]?.AsArray();
					if (jsonArray == null && jsonNode["Certificate"] is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value))
					{
						jsonArray = JsonNode.Parse(value)["chain"]?.AsArray();
					}
					if (jsonArray == null && jsonNode["Certificate"] is JsonObject jsonObject)
					{
						jsonArray = jsonObject["chain"]?.AsArray();
					}
					if (jsonArray != null)
					{
						List<string> list = new List<string>();
						foreach (JsonNode item in jsonArray)
						{
							string value2;
							string text3 = ((item is JsonValue jsonValue2 && jsonValue2.TryGetValue<string>(out value2)) ? value2 : (item?["chain"]?.GetValue<string>() ?? ""));
							if (text3.Length == 0)
							{
								continue;
							}
							string[] array = text3.Split('.');
							if (array.Length < 2)
							{
								continue;
							}
							string text4 = JsonNode.Parse(Encoding.UTF8.GetString(Base64UrlDecode(array[1])))?["identityPublicKey"]?.ToString();
							if (!string.IsNullOrEmpty(text4))
							{
								list.Add(text4);
							}
							try
							{
								string text5 = JsonNode.Parse(Encoding.UTF8.GetString(Base64UrlDecode(array[0])))?["x5u"]?.ToString();
								if (!string.IsNullOrEmpty(text5) && text5.Length > 100)
								{
									list.Add(text5);
								}
							}
							catch
							{
							}
						}
						if (list.Count > 0)
						{
							List<byte[]> list2 = new List<byte[]>();
							list2.AddRange(list.Select(Convert.FromBase64String));
							LastChainIdentityCandidates = new _003C_003Ez__ReadOnlyList<byte[]>(list2);
							string text6 = list[list.Count - 1];
							log?.Invoke($"从 NetEase Login 的 Certificate.chain 提取身份公钥 ({text6.Length} 字符, 候选 {list.Count})");
							return Convert.FromBase64String(text6);
						}
					}
				}
				catch (Exception ex)
				{
					log?.Invoke("解析 Login 外层 JSON 失败: " + ex.Message);
				}
			}
		}
		string[] array2 = new string[3] { "\"IdentityPublicKey\"", "\"identityPublicKey\"", "\"PublicKey\"" };
		foreach (string text7 in array2)
		{
			int num = text.IndexOf(text7, StringComparison.OrdinalIgnoreCase);
			if (num < 0)
			{
				continue;
			}
			int num2 = text.IndexOf(':', num + text7.Length);
			if (num2 < 0)
			{
				continue;
			}
			int num3 = text.IndexOf('"', num2 + 1);
			if (num3 < 0)
			{
				continue;
			}
			int num4 = text.IndexOf('"', num3 + 1);
			if (num4 > num3)
			{
				int num5 = num3 + 1;
				string text8 = text.Substring(num5, num4 - num5);
				if (text8.Length > 100)
				{
					log?.Invoke($"从 NetEase Login 字段 {text7} 提取身份公钥 ({text8.Length} 字符)");
					return Convert.FromBase64String(text8);
				}
			}
		}
		foreach (Match item2 in Regex.Matches(text, "\"([A-Za-z0-9+/=]{150,400})\""))
		{
			try
			{
				byte[] array3 = Convert.FromBase64String(item2.Groups[1].Value);
				if (array3.Length > 90 && array3[0] == 48 && array3[1] == 118 && array3[2] == 2 && array3[3] == 1)
				{
					log?.Invoke($"从 Login JSON 扫描到 P-384 DER 公钥 ({array3.Length} 字节)");
					return array3;
				}
			}
			catch (FormatException)
			{
			}
		}
		log?.Invoke("Login JSON 头部: " + text.Substring(0, Math.Min(600, text.Length)));
		try
		{
			string text9 = Path.Combine(AppContext.BaseDirectory, "login-payload.bin");
			File.WriteAllBytes(text9, payload);
			int num6 = text.IndexOf('{');
			string text10;
			if (num6 < 0)
			{
				text10 = text.Substring(0, Math.Min(400, text.Length));
			}
			else
			{
				int i = num6;
				text10 = text.Substring(i, Math.Min(num6 + 400, text.Length) - i);
			}
			string text11 = text10;
			log?.Invoke("Login JSON 从第一个花括号开始: " + text11);
			log?.Invoke($"Login 原始载荷已写入 {text9} ({payload.Length} 字节)");
		}
		catch (Exception ex3)
		{
			log?.Invoke("写 Login 载荷失败: " + ex3.Message);
		}
		throw new InvalidDataException("identityPublicKey missing");
	}

	private static byte[] Base64UrlDecode(string input)
	{
		string text = input.Replace('-', '+').Replace('_', '/');
		return Convert.FromBase64String((text.Length % 4) switch
		{
			2 => text + "==", 
			3 => text + "=", 
			_ => text, 
		});
	}

	private static string? ExtractJsonObject(byte[] payload, string marker)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(marker);
		int num = payload.AsSpan().IndexOf(bytes);
		if (num < 0)
		{
			return null;
		}
		int num2 = 0;
		bool flag = false;
		bool flag2 = false;
		for (int i = num; i < payload.Length; i++)
		{
			byte b = payload[i];
			if (flag)
			{
				if (flag2)
				{
					flag2 = false;
					continue;
				}
				switch (b)
				{
				case 92:
					flag2 = true;
					break;
				case 34:
					flag = false;
					break;
				}
				continue;
			}
			switch (b)
			{
			case 34:
				flag = true;
				break;
			case 123:
				num2++;
				break;
			case 125:
				num2--;
				if (num2 == 0)
				{
					return Encoding.UTF8.GetString(payload, num, i - num + 1);
				}
				break;
			}
		}
		return null;
	}

	private static string BuildHandshakeJwt(ECDiffieHellman key, byte[] publicKey, byte[] salt)
	{
		string text = Base64Url(Encoding.UTF8.GetBytes(new JsonObject
		{
			["alg"] = "ES384",
			["x5u"] = Convert.ToBase64String(publicKey)
		}.ToJsonString()));
		string text2 = Base64Url(Encoding.UTF8.GetBytes(new JsonObject { ["salt"] = Convert.ToBase64String(salt) }.ToJsonString()));
		string text3 = text + "." + text2;
		byte[] data;
		using (ECDsa eCDsa = ECDsa.Create(key.ExportParameters(includePrivateParameters: true)))
		{
			data = eCDsa.SignData(Encoding.UTF8.GetBytes(text3), HashAlgorithmName.SHA384, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
		}
		return text3 + "." + Base64Url(data);
	}

	private static string Base64Url(byte[] data)
	{
		return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	public async ValueTask DisposeAsync()
	{
		try
		{
			await lifetime.CancelAsync();
		}
		catch
		{
		}
		lifetime.Dispose();
		clientEncryption.Dispose();
		upstreamEncryption.Dispose();
		gatewayKey?.Dispose();
		await localServer.DisposeAsync();
		upstreamSocket.Dispose();
	}

	private void Log(string message)
	{
		this.OnLog?.Invoke("[Gateway] " + message);
	}

	private async Task ProcessClientPackets(BedrockPacket[] packets)
	{
		for (int i = 0; i < packets.Length; i++)
		{
			BedrockPacket packet = packets[i];
			Log($"客户端包: {packet.Name} (0x{packet.Id:X2}) {packet.Payload.Length} 字节");
			switch (packet.Id)
			{
			case 193:
				await SendToClient(clientCodec.EncodeSingle(new BedrockPacket(143, BuildNetworkSettings())));
				clientCodec.EnableCompression(CompressionAlgorithm.Deflate, 1);
				Log("客户端已收到 NetworkSettings（压缩已启用）");
				continue;
			case 1:
				await AnswerLogin(packet);
				continue;
			case 4:
				clientHandshakeDone = true;
				Log("客户端握手完成，放行上游登录");
				clientLoginGate.TrySetResult(result: true);
				continue;
			case 8:
				await HandleClientPackResponse(packet);
				continue;
			case 129:
				if (clientHandshakeDone)
				{
					await upstreamSession.SendGamePacket(upstreamCodec.EncodeSingle(packet), CancellationToken.None);
				}
				else
				{
					LogVerbose("客户端 ClientCacheStatus 早于握手，已忽略");
				}
				continue;
			}
			if (clientHandshakeDone && upstreamSession.State == RakNetState.Connected)
			{
				if (TracePackets)
				{
					Log($"[trace] client->upstream {packet.Name} 0x{packet.Id:X2} {packet.Payload.Length}B");
				}
				await upstreamSession.SendGamePacket(upstreamCodec.EncodeSingle(packet), CancellationToken.None);
			}
			else
			{
				LogVerbose($"(暂不转发) 客户端包 {packet.Name}: clientReady={clientReady} upstreamReady={upstreamReady} handshake={clientHandshakeDone}");
			}
		}
	}
}
