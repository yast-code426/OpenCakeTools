using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;
using CakeTools.RakNet;

namespace CakeTools.BedrockProxy;

internal sealed class JavaBedrockBridge : IAsyncDisposable
{
	private readonly int javaListenPort;

	private readonly IPEndPoint bedrockRemote;

	private readonly bool mitmEnabled;

	private readonly BedrockAuthData? authData;

	private TcpListener? javaListener;

	private CancellationTokenSource? cts;

	private Task? acceptTask;

	private TcpClient? javaClient;

	private NetworkStream? javaStream;

	private int connSeq;

	private RakNetUdpSocket? upstreamSocket;

	private RakNetSession? upstreamSession;

	private BedrockEncryption upstreamEncryption = new BedrockEncryption();

	private BedrockPacketCodec? upstreamCodec;

	private BedrockLoginSequence? loginSequence;

	private Task? upstreamReceiveTask;

	private bool bedrockLoggedIn;

	private bool javaSpawned;

	private readonly SemaphoreSlim javaWriteGate = new SemaphoreSlim(1, 1);

	private readonly ConcurrentDictionary<(int X, int Z), int[]> javaChunks = new ConcurrentDictionary<(int, int), int[]>();

	private float spawnX;

	private float spawnY;

	private float spawnZ;

	private float spawnYaw;

	private float spawnPitch;

	private int bedrockGameMode;

	private long bedrockEntityRuntimeId;

	private int javaProtocolVersion = 769;

	private int javaTeleportId;

	private const int CB_CHUNK_BATCH_FINISHED = 12;

	private const int CB_CHUNK_BATCH_START = 13;

	private const int CB_DISCONNECT = 29;

	private const int CB_GAME_EVENT = 35;

	private const int CB_KEEP_ALIVE = 39;

	private const int CB_CHUNK_DATA = 40;

	private const int CB_LOGIN = 44;

	private const int CB_SYNC_POSITION = 66;

	private const int CB_RESPAWN = 76;

	private const int CB_SET_CENTER_CHUNK = 88;

	private const int CB_SET_TIME = 107;

	private const int CB_TITLE_TEXT = 108;

	private const int CB_TITLE_SUBTITLE = 106;

	private const int CB_SYSTEM_CHAT = 115;

	private const int SB_TELEPORT_CONFIRM = 0;

	private const int SB_CHAT_MESSAGE = 7;

	private const int SB_KEEP_ALIVE = 26;

	private const int SB_POSITION = 28;

	private const int SB_POSITION_LOOK = 29;

	private const int HandshakeAttempts = 4;

	private static readonly TimeSpan HandshakeAttemptTimeout = TimeSpan.FromSeconds(4.0);

	private volatile bool loginSucceeded;

	private bool cacheStatusSent;

	private int gamePacketCount;

	private static int chunkSamplesDumped;

	private static readonly string[] RegistryFiles = new string[12]
	{
		"minecraft_worldgen_biome.bin", "minecraft_chat_type.bin", "minecraft_trim_pattern.bin", "minecraft_trim_material.bin", "minecraft_wolf_variant.bin", "minecraft_painting_variant.bin", "minecraft_dimension_type.bin", "minecraft_damage_type.bin", "minecraft_banner_pattern.bin", "minecraft_enchantment.bin",
		"minecraft_jukebox_song.bin", "minecraft_instrument.bin"
	};

	private static readonly Dictionary<string, byte[]> registryCache = new Dictionary<string, byte[]>();

	private static byte[]? cachedTags;

	private const string RegistryResourcePrefix = "CakeTools.Registries.";

	private static readonly string DebugLogPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "j2b-bridge-debug.log");

	internal IPEndPoint? JavaEndpoint => javaListener?.LocalEndpoint as IPEndPoint;

	internal IPEndPoint? BedrockEndpoint
	{
		get
		{
			if (upstreamSocket == null)
			{
				return null;
			}
			return new IPEndPoint(IPAddress.Loopback, upstreamSocket.LocalEndpoint.Port);
		}
	}

	internal bool IsJavaClientConnected => javaClient?.Connected ?? false;

	internal static IReadOnlyList<string> RegistryResourceNames => RegistryFiles;

	internal event Action<string>? OnLog;

	internal JavaBedrockBridge(IPEndPoint bedrockRemote, int javaPort = 0, bool mitm = false, BedrockAuthData? authData = null)
	{
		this.bedrockRemote = bedrockRemote;
		javaListenPort = javaPort;
		mitmEnabled = mitm;
		this.authData = authData;
	}

	internal async Task StartAsync(CancellationToken ct)
	{
		cts = new CancellationTokenSource();
		CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, ct);
		int num = ((javaListenPort > 0) ? javaListenPort : 25565);
		for (int i = 0; i < 100; i++)
		{
			try
			{
				javaListener = new TcpListener(IPAddress.Loopback, num);
				javaListener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
				javaListener.Start();
			}
			catch (SocketException)
			{
				javaListener = null;
				num++;
				continue;
			}
			break;
		}
		if (javaListener == null)
		{
			throw new InvalidOperationException("无法在 25565-25664 找到可用端口");
		}
		Log($"Java TCP: {javaListener.LocalEndpoint}");
		await ConnectUpstream(linked.Token);
		acceptTask = AcceptLoop(linked.Token);
	}

	private async Task ConnectUpstream(CancellationToken ct)
	{
		loginSucceeded = false;
		try
		{
			await ConnectAttempt(ct);
			DateTime deadline = DateTime.UtcNow.AddSeconds(5.0);
			while (!loginSucceeded && DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
			{
				await Task.Delay(50, ct);
			}
			if (loginSucceeded)
			{
				Log("基岩登录成功");
			}
			else
			{
				Log("基岩登录未完成");
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Log("上游连接失败: " + ex2.Message);
		}
	}

	private async Task ConnectAttempt(CancellationToken ct)
	{
		upstreamEncryption.Reset();
		upstreamSocket = new RakNetUdpSocket();
		upstreamSocket.BindAny();
		int serverProtocol = await DiscoverProtocolVersion(upstreamSocket, bedrockRemote, ct);
		Log($"服务器协议版本: {serverProtocol}");
		upstreamCodec = new BedrockPacketCodec(upstreamEncryption);
		loginSequence = new BedrockLoginSequence(upstreamCodec, upstreamEncryption, authData)
		{
			ServerAddress = bedrockRemote.ToString()
		};
		loginSequence.OnLog += delegate(string msg)
		{
			Log(msg);
		};
		if (authData?.SignedChainJson != null)
		{
			Log($"已加载网易签名链 (len={authData.SignedChainJson.Length})");
		}
		else
		{
			Log("警告: 无签名链，登录可能被服务器拒绝");
		}
		bool flag = false;
		for (int attempt = 1; attempt <= 4; attempt++)
		{
			if (flag)
			{
				break;
			}
			if (attempt > 1)
			{
				upstreamSocket.Dispose();
				upstreamSocket = new RakNetUdpSocket();
				upstreamSocket.BindAny();
				Log($"RakNet 握手第 {attempt}/{4} 次尝试（本地端口 {upstreamSocket.LocalEndpoint.Port}）");
			}
			RakNetSession session = new RakNetSession(upstreamSocket);
			session.OnGamePacket += delegate(byte[] rawData)
			{
				OnBedrockGamePacket(rawData);
				return Task.CompletedTask;
			};
			session.OnLog += delegate(string msg)
			{
				Log(msg);
			};
			upstreamSession = session;
			await session.ConnectAsync(bedrockRemote, 8, ct);
			upstreamReceiveTask = UpstreamReceiveLoop(upstreamSocket, session, ct);
			DateTime deadline = DateTime.UtcNow + HandshakeAttemptTimeout;
			while (session.State != RakNetState.Connected && DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
			{
				await Task.Delay(50, ct);
			}
			flag = session.State == RakNetState.Connected;
			if (!flag)
			{
				Log($"RakNet 握手第 {attempt}/{4} 次未完成");
			}
		}
		if (!flag)
		{
			Log($"RakNet 握手超时，上游 {bedrockRemote} 未连接");
		}
		else
		{
			Log($"RakNet 已连接 {bedrockRemote}，开始基岩登录");
			byte[] data = loginSequence.BuildRequestNetworkSettings(serverProtocol);
			await upstreamSession.SendGamePacket(data, ct);
			ReportLoginProgress(ct);
		}
	}

	private async Task ReportLoginProgress(CancellationToken ct)
	{
		try
		{
			await Task.Delay(2000, ct);
			RakNetSession rakNetSession = upstreamSession;
			if (rakNetSession != null)
			{
				Log($"Login 后检查：未确认帧 {rakNetSession.PendingSendCount}，累计序号 {rakNetSession.LastSendSequenceNumber}");
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch
		{
		}
	}

	private async Task<int> DiscoverProtocolVersion(RakNetUdpSocket socket, IPEndPoint remote, CancellationToken ct)
	{
		_ = 1;
		try
		{
			byte[] array = new byte[33];
			array[0] = 1;
			BinaryPrimitives.WriteInt64BigEndian(array.AsSpan(1), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
			RakNetConstants.WriteMagic(array.AsSpan(9));
			BinaryPrimitives.WriteInt64BigEndian(array.AsSpan(25), 0L);
			await socket.SendAsync(array, remote, ct);
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3.0));
			using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
			while (!linked.IsCancellationRequested)
			{
				byte[] item = (await socket.ReceiveAsync(linked.Token)).Item1;
				if (item.Length < 35 || item[0] != 28)
				{
					continue;
				}
				int num = 33;
				if (item.Length < num + 2)
				{
					continue;
				}
				int num2 = BinaryPrimitives.ReadInt16BigEndian(item.AsSpan(num));
				int num3 = num + 2;
				if (item.Length >= num3 + num2)
				{
					string text = Encoding.UTF8.GetString(item, num3, num2);
					Log("Pong MOTD: " + text);
					string[] array2 = text.Split(';');
					if (array2.Length >= 3 && int.TryParse(array2[2], out var result) && result > 0)
					{
						Log($"从 Pong 获取协议版本: {result} (游戏版本: {((array2.Length >= 4) ? array2[3] : "?")})");
						return result;
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Log("Ping 失败: " + ex2.Message);
		}
		Log("无法从 Pong 获取协议版本，使用默认 729");
		return 729;
	}

	private async Task UpstreamReceiveLoop(RakNetUdpSocket socket, RakNetSession session, CancellationToken ct)
	{
		_ = 2;
		try
		{
			while (!ct.IsCancellationRequested)
			{
				var (array, iPEndPoint) = await socket.ReceiveAsync(ct);
				if (iPEndPoint.Address.Equals(bedrockRemote.Address) && iPEndPoint.Port == bedrockRemote.Port)
				{
					Log($"UDP recv from {iPEndPoint}: {array.Length} bytes, id=0x{((array.Length != 0) ? array[0] : 0):X2}");
					await session.HandleDatagram(array, iPEndPoint, ct);
					await session.FlushAcks(ct);
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (ObjectDisposedException)
		{
		}
		catch (Exception ex3)
		{
			Log("上游接收异常: " + ex3.Message);
		}
	}

	private void OnBedrockGamePacket(byte[] rawData)
	{
		int num = Interlocked.Increment(ref gamePacketCount);
		try
		{
			if (num <= 20)
			{
				Log($"GamePacket#{num}: {rawData.Length} bytes, first=0x{((rawData.Length != 0) ? rawData[0] : 0):X2}");
			}
			BedrockPacket[] array = upstreamCodec.Decode(rawData);
			if (array.Length != 0)
			{
				BedrockLoginSequence bedrockLoginSequence = loginSequence;
				if (bedrockLoginSequence != null && bedrockLoginSequence.Phase >= LoginPhase.WaitingPlayStatus)
				{
					loginSucceeded = true;
				}
			}
			BedrockPacket[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				BedrockPacket pkt = array2[i];
				if (num <= 200)
				{
					Log($"  Decoded: {pkt.Name} (0x{pkt.Id:X2}) payload={pkt.Payload.Length}b");
				}
				HandleBedrockPacket(pkt).ContinueWith(delegate(Task t)
				{
					if (t.IsFaulted)
					{
						Log("处理基岩包异常: " + t.Exception?.GetBaseException().GetType().Name + ": " + t.Exception?.GetBaseException().Message);
					}
				}, TaskScheduler.Default);
			}
		}
		catch (Exception ex)
		{
			Log($"基岩包解码异常#{num}: {ex.GetType().Name}: {ex.Message} rawLen={rawData.Length}");
			if (num <= 5 && rawData.Length != 0)
			{
				Log("  raw hex (first 64): " + Convert.ToHexString(rawData.AsSpan(0, Math.Min(64, rawData.Length))));
			}
		}
	}

	private async Task HandleBedrockPacket(BedrockPacket pkt)
	{
		if (!bedrockLoggedIn && loginSequence != null)
		{
			if (loginSequence.ProcessPacket(pkt, out byte[] response))
			{
				bedrockLoggedIn = true;
				Log("基岩登录完成，等待 StartGame");
				if (pkt.Id == 11)
				{
					ParseStartGame(pkt.Payload);
				}
			}
			else if (response != null)
			{
				BedrockLoginSequence bedrockLoginSequence = loginSequence;
				if (bedrockLoginSequence != null && bedrockLoginSequence.Phase == LoginPhase.WaitingServerHandshake && !cacheStatusSent)
				{
					cacheStatusSent = true;
					await SendToUpstream(upstreamCodec.EncodeSingle(new BedrockPacket(129, new byte[1])));
					Log("已发送 ClientCacheStatus(false)：声明不支持区块缓存");
				}
				await SendToUpstream(response);
			}
			return;
		}
		switch (pkt.Id)
		{
		case 11:
			ParseStartGame(pkt.Payload);
			break;
		case 2:
			HandleBedrockPlayStatus(pkt.Payload);
			break;
		case 9:
			await ForwardBedrockChat(pkt.Payload);
			break;
		case 5:
			await ForwardBedrockDisconnect(pkt.Payload);
			break;
		case 19:
			await ForwardBedrockMovePlayer(pkt.Payload);
			break;
		case 58:
			HandleBedrockLevelChunk(pkt.Payload);
			break;
		case 84:
		{
			List<string> list = BedrockChunkTranslator.ParseBlockPalette(pkt.Payload);
			if (list != null)
			{
				BedrockChunkTranslator.SetRuntimePalette(list);
				Log($"BlockPalette: 已加载 {list.Count} 个方块状态（运行时 ID 表）");
			}
			else
			{
				Log("BlockPalette 解析失败");
			}
			break;
		}
		case 10:
			await ForwardBedrockSetTime(pkt.Payload);
			break;
		case 61:
			await ForwardBedrockChangeDimension(pkt.Payload);
			break;
		case 88:
			await ForwardBedrockTitle(pkt.Payload);
			break;
		case 85:
			await ForwardBedrockTransfer(pkt.Payload);
			break;
		case 70:
			Log($"ChunkRadiusUpdated ({pkt.Payload.Length} bytes)");
			break;
		}
	}

	private void ParseStartGame(byte[] payload)
	{
		try
		{
			int offset = 0;
			bedrockEntityRuntimeId = ReadVarLong(payload, ref offset);
			ReadUVarLong(payload, ref offset);
			bedrockGameMode = ReadBedrockVarInt(payload, ref offset);
			spawnX = ReadFloatLE(payload, ref offset);
			spawnY = ReadFloatLE(payload, ref offset);
			spawnZ = ReadFloatLE(payload, ref offset);
			spawnYaw = ReadFloatLE(payload, ref offset);
			spawnPitch = ReadFloatLE(payload, ref offset);
			Log($"StartGame: pos=({spawnX:F1},{spawnY:F1},{spawnZ:F1}) mode={bedrockGameMode} eid={bedrockEntityRuntimeId}");
		}
		catch (Exception ex)
		{
			Log("StartGame 解析部分失败: " + ex.Message + "，使用默认值");
		}
		SendRequestChunkRadius();
	}

	private void SendRequestChunkRadius()
	{
		try
		{
			using MemoryStream memoryStream = new MemoryStream();
			WriteBedrockVarInt(memoryStream, 8);
			memoryStream.WriteByte(32);
			byte[] encoded = upstreamCodec.EncodeSingle(new BedrockPacket(69, memoryStream.ToArray()));
			SendToUpstream(encoded);
			Log("已发送 RequestChunkRadius");
		}
		catch (Exception ex)
		{
			Log("发送 RequestChunkRadius 失败: " + ex.Message);
		}
	}

	private void HandleBedrockPlayStatus(byte[] payload)
	{
		if (payload.Length >= 4)
		{
			int num = BinaryPrimitives.ReadInt32BigEndian(payload);
			Log($"PlayStatus: {num}");
			if (num == 3 && !javaSpawned)
			{
				Log("收到 PlayerSpawn，触发 Java 客户端生成");
				TriggerJavaSpawn();
			}
		}
	}

	private async Task TriggerJavaSpawn()
	{
		if (javaStream == null || javaSpawned)
		{
			return;
		}
		javaSpawned = true;
		try
		{
			if (bedrockLoggedIn)
			{
				SendSetLocalPlayerAsInitialized();
			}
			await SendJavaSyncPosition(spawnX, spawnY, spawnZ, spawnYaw, spawnPitch);
			await SendJavaGameEvent(13, 0f);
			int cx = (int)Math.Floor(spawnX) >> 4;
			int cz = (int)Math.Floor(spawnZ) >> 4;
			await SendJavaSetCenterChunk(cx, cz);
			await SendJavaChunkBatchStart();
			for (int dx = -2; dx <= 2; dx++)
			{
				for (int dz = -2; dz <= 2; dz++)
				{
					await SendJavaChunk(cx + dx, cz + dz, javaChunks.TryGetValue((cx + dx, cz + dz), out int[] value) ? value : null);
				}
			}
			await SendJavaChunkBatchEnd();
			Log("Java 生成序列完成");
		}
		catch (Exception ex)
		{
			Log("Java 生成序列异常: " + ex.Message);
		}
	}

	private void SendSetLocalPlayerAsInitialized()
	{
		try
		{
			using MemoryStream memoryStream = new MemoryStream();
			WriteUVarLong(memoryStream, (ulong)bedrockEntityRuntimeId);
			byte[] encoded = upstreamCodec.EncodeSingle(new BedrockPacket(113, memoryStream.ToArray()));
			SendToUpstream(encoded);
			Log("已发送 SetLocalPlayerAsInitialized");
		}
		catch (Exception ex)
		{
			Log("发送初始化包失败: " + ex.Message);
		}
	}

	private async Task ForwardBedrockChat(byte[] payload)
	{
		if (javaStream == null)
		{
			return;
		}
		try
		{
			int offset = 0;
			int num = payload[offset++];
			_ = payload[offset++];
			if ((uint)(num - 1) <= 1u)
			{
				string text = ReadBedrockString(payload, ref offset);
				string text2 = ReadBedrockString(payload, ref offset);
				string chatJson = JsonSerializer.Serialize(new
				{
					text = "<" + text + "> " + text2
				});
				await SendJavaSystemChat(chatJson, overlay: false);
			}
			else if (num == 0 || num >= 3)
			{
				string chatJson2 = JsonSerializer.Serialize(new
				{
					text = ReadBedrockString(payload, ref offset)
				});
				await SendJavaSystemChat(chatJson2, overlay: false);
			}
		}
		catch
		{
		}
	}

	private async Task ForwardBedrockDisconnect(byte[] payload)
	{
		if (javaStream == null)
		{
			return;
		}
		try
		{
			int offset = 0;
			int value = ReadBedrockVarInt(payload, ref offset);
			string reasonJson = JsonSerializer.Serialize(new
			{
				text = (((payload.Length <= offset || payload[offset++] == 0) && offset < payload.Length) ? ReadBedrockString(payload, ref offset) : $"服务器断开连接 (reason={value})")
			});
			await SendJavaDisconnect(reasonJson);
		}
		catch
		{
		}
	}

	private async Task ForwardBedrockMovePlayer(byte[] payload)
	{
		if (javaStream == null || !javaSpawned)
		{
			return;
		}
		try
		{
			int offset = 0;
			if (ReadUVarLong(payload, ref offset) == (ulong)bedrockEntityRuntimeId)
			{
				float x = ReadFloatLE(payload, ref offset);
				float y = ReadFloatLE(payload, ref offset);
				float z = ReadFloatLE(payload, ref offset);
				float pitch = ReadFloatLE(payload, ref offset);
				float yaw = ReadFloatLE(payload, ref offset);
				ReadFloatLE(payload, ref offset);
				await SendJavaSyncPosition(x, y, z, yaw, pitch);
			}
		}
		catch
		{
		}
	}

	private async Task ForwardBedrockSetTime(byte[] payload)
	{
		if (javaStream == null)
		{
			return;
		}
		try
		{
			int offset = 0;
			int num = ReadBedrockVarInt(payload, ref offset);
			using MemoryStream ms = new MemoryStream();
			byte[] array = new byte[8];
			BinaryPrimitives.WriteInt64BigEndian(array, 0L);
			ms.Write(array);
			BinaryPrimitives.WriteInt64BigEndian(array, num);
			ms.Write(array);
			ms.WriteByte(0);
			await WriteJavaPacket(107, ms.ToArray());
		}
		catch
		{
		}
	}

	private async Task ForwardBedrockChangeDimension(byte[] payload)
	{
		if (javaStream == null)
		{
			return;
		}
		try
		{
			Log("ChangeDimension 收到，发送 Java Respawn");
			javaSpawned = false;
			using MemoryStream ms = new MemoryStream();
			ms.Write(WVI(0));
			ms.Write(EncStr("minecraft:overworld"));
			ms.Write(new byte[8]);
			ms.WriteByte((byte)((bedrockGameMode <= 3) ? ((uint)bedrockGameMode) : 0u));
			ms.WriteByte(byte.MaxValue);
			ms.WriteByte(0);
			ms.WriteByte(0);
			ms.WriteByte(0);
			ms.Write(WVI(0));
			ms.WriteByte(0);
			await WriteJavaPacket(76, ms.ToArray());
		}
		catch
		{
		}
	}

	private async Task ForwardBedrockTitle(byte[] payload)
	{
		if (javaStream == null)
		{
			return;
		}
		try
		{
			int offset = 0;
			int num = ReadBedrockVarInt(payload, ref offset);
			string text = ReadBedrockString(payload, ref offset);
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			int num2 = num switch
			{
				0 => 0, 
				1 => 1, 
				4 => 2, 
				_ => -1, 
			};
			if (num2 >= 0)
			{
				string v = JsonSerializer.Serialize(new { text });
				switch (num2)
				{
				case 0:
					await WriteJavaPacket(108, EncStr(v));
					break;
				case 1:
					await WriteJavaPacket(106, EncStr(v));
					break;
				case 2:
					await WriteJavaPacket(106, EncStr(v));
					break;
				}
			}
		}
		catch
		{
		}
	}

	private async Task ForwardBedrockTransfer(byte[] payload)
	{
		if (javaStream == null)
		{
			return;
		}
		try
		{
			int offset = 0;
			string value = ReadBedrockString(payload, ref offset);
			int value2 = ((payload.Length > offset + 1) ? BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(offset)) : 19132);
			string chatJson = JsonSerializer.Serialize(new
			{
				text = $"§e服务器要求转移到 {value}:{value2}"
			});
			await SendJavaSystemChat(chatJson, overlay: false);
		}
		catch
		{
		}
	}

	private async Task SendToUpstream(byte[] encoded)
	{
		RakNetSession? rakNetSession = upstreamSession;
		if (rakNetSession != null && rakNetSession.State == RakNetState.Connected)
		{
			try
			{
				await upstreamSession.SendGamePacket(encoded, cts?.Token ?? CancellationToken.None);
				Log($"→ 已发送 {encoded.Length} 字节 (发送计数 {upstreamEncryption.SendCounter})");
				return;
			}
			catch (Exception ex)
			{
				Log("上游发送失败: " + ex.GetType().Name + ": " + ex.Message);
				return;
			}
		}
		Log($"→ 丢弃发送：RakNet 状态 {upstreamSession?.State}");
	}

	private async Task AcceptLoop(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			TcpClient client;
			try
			{
				client = await javaListener.AcceptTcpClientAsync(ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (Exception ex2)
			{
				Log("accept err: " + ex2.Message);
				continue;
			}
			int id = Interlocked.Increment(ref connSeq);
			Log($"Java #{id} from {client.Client.RemoteEndPoint}");
			javaClient = client;
			Task.Run(() => HandleSession(client, id, ct), ct);
		}
	}

	private async Task HandleSession(TcpClient client, int id, CancellationToken ct)
	{
		using (client)
		{
			client.NoDelay = true;
			NetworkStream stream = (javaStream = client.GetStream());
			try
			{
				byte[] array = await ReadPacket(stream, ct);
				if (array == null)
				{
					return;
				}
				var (num, array2) = Parse(array);
				if (num != 0)
				{
					return;
				}
				int br;
				int num2 = (javaProtocolVersion = ReadVarInt(array2, out br));
				int tb;
				string value = ReadStr(array2.AsSpan(br), out tb);
				ushort value2 = BinaryPrimitives.ReadUInt16BigEndian(array2.AsSpan(br + tb));
				int br2;
				int num3 = ReadVarInt(array2.AsSpan(br + tb + 2), out br2);
				Log($"#{id} handshake v{num2} {value}:{value2} next={num3}");
				switch (num3)
				{
				case 1:
					await DoStatus(stream, id, num2, ct);
					return;
				case 2:
					await DoLogin(stream, id, num2, ct);
					return;
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (IOException)
			{
			}
			catch (Exception ex3)
			{
				Log($"#{id} err: {ex3.GetType().Name}: {ex3.Message}");
			}
			finally
			{
				javaStream = null;
				javaSpawned = false;
			}
		}
	}

	private async Task DoStatus(NetworkStream s, int id, int protVer, CancellationToken ct)
	{
		await ReadPacket(s, ct);
		string v = JsonSerializer.Serialize(new
		{
			version = new
			{
				name = "CakeTools Bridge",
				protocol = protVer
			},
			players = new
			{
				max = 1,
				online = 0,
				sample = Array.Empty<object>()
			},
			description = new
			{
				text = $"§bBedrock Proxy §7{bedrockRemote}\n§aCakeTools Java-Bedrock Bridge"
			},
			enforcesSecureChat = false,
			preventsChatReports = true
		});
		await s.WriteAsync(Encode(0, EncStr(v)), ct);
		byte[] array = await ReadPacket(s, ct);
		if (array != null)
		{
			var (num, array2) = Parse(array);
			if (num == 1 && array2.Length >= 8)
			{
				await s.WriteAsync(Encode(1, array2), ct);
			}
		}
	}

	private async Task DoLogin(NetworkStream s, int id, int protVer, CancellationToken ct)
	{
		byte[] array = await ReadPacket(s, ct);
		if (array == null)
		{
			return;
		}
		byte[] item = Parse(array).Payload;
		int tb;
		string name = ReadStr(item, out tb);
		Guid guid = ((item.Length >= tb + 16) ? new Guid(item.AsSpan(tb, 16)) : Guid.NewGuid());
		Log($"#{id} login: {name}");
		using MemoryStream succ = new MemoryStream();
		succ.Write(guid.ToByteArray());
		succ.Write(EncStr(name));
		succ.Write(WVI(0));
		await s.WriteAsync(Encode(2, succ.ToArray()), ct);
		await ReadPacket(s, ct);
		Log($"#{id} -> config");
		await DoConfig(s, id, protVer, ct);
		await DoPlay(s, id, name, protVer, ct);
	}

	private async Task DoConfig(NetworkStream s, int id, int protVer, CancellationToken ct)
	{
		await s.WriteAsync(Encode(14, WVI(0)), ct);
		Log($"#{id} sent Known Packs (0 packs, forcing server-sent registries)");
		bool gotKnownPacks = false;
		bool gotFinish = false;
		byte[] clientKpPayload = Array.Empty<byte>();
		for (int i = 0; i < 30; i++)
		{
			if (gotKnownPacks)
			{
				break;
			}
			byte[] array = await ReadPacket(s, ct);
			if (array == null)
			{
				Log($"#{id} kp: client disconnected");
				return;
			}
			var (num, array2) = Parse(array);
			Log($"#{id} pre-kp recv pid=0x{num:X2}");
			if (num == 7)
			{
				gotKnownPacks = true;
				clientKpPayload = array2;
			}
		}
		int num2 = 0;
		if (clientKpPayload.Length != 0)
		{
			num2 = ReadVarInt(clientKpPayload, out var br);
			for (int j = 0; j < num2; j++)
			{
				if (br >= clientKpPayload.Length)
				{
					break;
				}
				int tb;
				string value = ReadStr(clientKpPayload.AsSpan(br), out tb);
				br += tb;
				int tb2;
				string value2 = ReadStr(clientKpPayload.AsSpan(br), out tb2);
				br += tb2;
				int tb3;
				string value3 = ReadStr(clientKpPayload.AsSpan(br), out tb3);
				br += tb3;
				Log($"#{id} client pack: {value}:{value2} v{value3}");
			}
		}
		Log($"#{id} client knows {num2} packs");
		Log($"#{id} sending captured registries");
		await SendAllRegistries(s, ct);
		await s.WriteAsync(Encode(3, Array.Empty<byte>()), ct);
		Log($"#{id} sent finish config");
		for (int i = 0; i < 50; i++)
		{
			if (gotFinish)
			{
				break;
			}
			byte[] array3 = await ReadPacket(s, ct);
			if (array3 == null)
			{
				Log($"#{id} config: client disconnected");
				break;
			}
			int item = Parse(array3).Id;
			Log($"#{id} config recv pid=0x{item:X2}");
			if (item == 3)
			{
				gotFinish = true;
			}
		}
		Log($"#{id} config done (gotFinish={gotFinish})");
	}

	private async Task DoPlay(NetworkStream s, int id, string name, int protVer, CancellationToken ct)
	{
		int gameMode = ((bedrockGameMode <= 3) ? bedrockGameMode : 0);
		using MemoryStream jg = new MemoryStream();
		byte[] array = new byte[4];
		BinaryPrimitives.WriteInt32BigEndian(array, 1);
		jg.Write(array);
		jg.WriteByte(0);
		jg.Write(WVI(1));
		jg.Write(EncStr("minecraft:overworld"));
		jg.Write(WVI(20));
		jg.Write(WVI(10));
		jg.Write(WVI(10));
		jg.WriteByte(0);
		jg.WriteByte(1);
		jg.WriteByte(0);
		jg.Write(WVI(0));
		jg.Write(EncStr("minecraft:overworld"));
		byte[] array2 = new byte[8];
		jg.Write(array2);
		jg.WriteByte((byte)(gameMode & 0xFF));
		jg.WriteByte(byte.MaxValue);
		jg.WriteByte(0);
		jg.WriteByte(0);
		jg.WriteByte(0);
		jg.Write(WVI(0));
		jg.Write(WVI(63));
		jg.WriteByte(0);
		byte[] array3 = jg.ToArray();
		Log($"#{id} login payload ({array3.Length} bytes): {Convert.ToHexString(array3)}");
		await s.WriteAsync(Encode(44, array3), ct);
		Log($"#{id} sent JoinGame mode={gameMode}");
		await TriggerJavaSpawn();
		await RelayLoop(s, id, ct);
	}

	private async Task RelayLoop(NetworkStream s, int id, CancellationToken ct)
	{
		_ = 4;
		try
		{
			while (!ct.IsCancellationRequested)
			{
				byte[] array = await ReadPacket(s, ct);
				if (array == null)
				{
					break;
				}
				var (num, array2) = Parse(array);
				switch (num)
				{
				case 26:
					await s.WriteAsync(Encode(39, array2), ct);
					break;
				case 0:
					await HandleJavaTeleportConfirm(array2);
					break;
				case 28:
				case 29:
					await HandleJavaPosition(array2, num);
					break;
				case 7:
					await HandleJavaChat(array2);
					break;
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (IOException)
		{
		}
		catch (Exception ex3)
		{
			Log($"#{id} relay: {ex3.Message}");
		}
	}

	private Task HandleJavaTeleportConfirm(byte[] payload)
	{
		int br;
		int value = ReadVarInt(payload, out br);
		Log($"TeleportConfirm id={value}");
		return Task.CompletedTask;
	}

	private async Task HandleJavaPosition(byte[] payload, int packetId)
	{
		RakNetSession? rakNetSession = upstreamSession;
		if (rakNetSession == null || rakNetSession.State != RakNetState.Connected || !bedrockLoggedIn)
		{
			return;
		}
		try
		{
			double num = BinaryPrimitives.ReadDoubleBigEndian(payload);
			double num2 = BinaryPrimitives.ReadDoubleBigEndian(payload.AsSpan(8));
			double num3 = BinaryPrimitives.ReadDoubleBigEndian(payload.AsSpan(16));
			float value = 0f;
			float value2 = 0f;
			int num4 = 24;
			if (packetId == 29)
			{
				value = BinaryPrimitives.ReadSingleBigEndian(payload.AsSpan(num4));
				num4 += 4;
				value2 = BinaryPrimitives.ReadSingleBigEndian(payload.AsSpan(num4));
			}
			using MemoryStream ms = new MemoryStream();
			WriteFloatLE(ms, value2);
			WriteFloatLE(ms, value);
			WriteFloatLE(ms, value);
			WriteFloatLE(ms, (float)num);
			WriteFloatLE(ms, (float)num2);
			WriteFloatLE(ms, (float)num3);
			byte[] array = new byte[4];
			ms.Write(array);
			ms.Write(array);
			WriteUVarLong(ms, 0uL);
			WriteUVarLong(ms, (ulong)bedrockEntityRuntimeId);
			byte[] array2 = new byte[8];
			ms.Write(array2);
			byte[] encoded = upstreamCodec.EncodeSingle(new BedrockPacket(144, ms.ToArray()));
			await SendToUpstream(encoded);
		}
		catch
		{
		}
	}

	private async Task HandleJavaChat(byte[] payload)
	{
		RakNetSession? rakNetSession = upstreamSession;
		if (rakNetSession == null || rakNetSession.State != RakNetState.Connected || !bedrockLoggedIn)
		{
			return;
		}
		try
		{
			int tb;
			string text = ReadStr(payload, out tb);
			if (text.StartsWith('/'))
			{
				using (MemoryStream ms = new MemoryStream())
				{
					WriteBedrockString(ms, text);
					WriteBedrockVarInt(ms, 0);
					ms.WriteByte(0);
					byte[] encoded = upstreamCodec.EncodeSingle(new BedrockPacket(77, ms.ToArray()));
					await SendToUpstream(encoded);
				}
				return;
			}
			using MemoryStream ms = new MemoryStream();
			ms.WriteByte(1);
			ms.WriteByte(0);
			WriteBedrockString(ms, "");
			WriteBedrockString(ms, text);
			WriteBedrockString(ms, "");
			WriteBedrockString(ms, "");
			WriteBedrockString(ms, "");
			byte[] encoded2 = upstreamCodec.EncodeSingle(new BedrockPacket(9, ms.ToArray()));
			await SendToUpstream(encoded2);
		}
		catch
		{
		}
	}

	private async Task WriteJavaPacket(int id, byte[] payload)
	{
		if (javaStream == null)
		{
			return;
		}
		await javaWriteGate.WaitAsync();
		try
		{
			await javaStream.WriteAsync(Encode(id, payload));
		}
		catch
		{
		}
		finally
		{
			javaWriteGate.Release();
		}
	}

	private async Task SendJavaSystemChat(string chatJson, bool overlay)
	{
		using MemoryStream ms = new MemoryStream();
		ms.Write(EncStr(chatJson));
		ms.WriteByte(overlay ? ((byte)1) : ((byte)0));
		await WriteJavaPacket(115, ms.ToArray());
	}

	private async Task SendJavaDisconnect(string reasonJson)
	{
		await WriteJavaPacket(29, EncStr(reasonJson));
	}

	private async Task SendJavaSyncPosition(float x, float y, float z, float yaw, float pitch)
	{
		int v = Interlocked.Increment(ref javaTeleportId);
		using MemoryStream ms = new MemoryStream();
		ms.Write(WVI(v));
		byte[] array = new byte[8];
		byte[] array2 = new byte[4];
		BinaryPrimitives.WriteDoubleBigEndian(array, x);
		ms.Write(array);
		BinaryPrimitives.WriteDoubleBigEndian(array, y);
		ms.Write(array);
		BinaryPrimitives.WriteDoubleBigEndian(array, z);
		ms.Write(array);
		BinaryPrimitives.WriteDoubleBigEndian(array, 0.0);
		ms.Write(array);
		BinaryPrimitives.WriteDoubleBigEndian(array, 0.0);
		ms.Write(array);
		BinaryPrimitives.WriteDoubleBigEndian(array, 0.0);
		ms.Write(array);
		BinaryPrimitives.WriteSingleBigEndian(array2, yaw);
		ms.Write(array2);
		BinaryPrimitives.WriteSingleBigEndian(array2, pitch);
		ms.Write(array2);
		BinaryPrimitives.WriteInt32BigEndian(array2, 0);
		ms.Write(array2);
		await WriteJavaPacket(66, ms.ToArray());
	}

	private async Task SendJavaSetCenterChunk(int chunkX, int chunkZ)
	{
		using MemoryStream ms = new MemoryStream();
		ms.Write(WVI(chunkX));
		ms.Write(WVI(chunkZ));
		await WriteJavaPacket(88, ms.ToArray());
	}

	private async Task SendJavaEmptyChunk(int chunkX, int chunkZ)
	{
		await SendJavaChunk(chunkX, chunkZ, null);
	}

	private async Task SendJavaChunk(int chunkX, int chunkZ, int[]? blocks)
	{
		using MemoryStream ms = new MemoryStream();
		byte[] array = new byte[4];
		BinaryPrimitives.WriteInt32BigEndian(array, chunkX);
		ms.Write(array);
		BinaryPrimitives.WriteInt32BigEndian(array, chunkZ);
		ms.Write(array);
		ms.Write((blocks == null) ? BuildEmptyHeightmapNbt() : BuildHeightmapNbt(blocks));
		using MemoryStream sections = new MemoryStream();
		for (int i = 0; i < 24; i++)
		{
			WriteChunkSection(sections, blocks, i);
		}
		byte[] array2 = sections.ToArray();
		ms.Write(WVI(array2.Length));
		ms.Write(array2);
		ms.Write(WVI(0));
		WriteLightData(ms);
		await WriteJavaPacket(40, ms.ToArray());
	}

	private static void WriteChunkSection(MemoryStream ms, int[]? blocks, int section)
	{
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		int num = 0;
		int num2 = section * 4096;
		if (blocks != null)
		{
			for (int i = 0; i < 4096; i++)
			{
				int num3 = blocks[num2 + i];
				if (num3 != 0)
				{
					num++;
					dictionary.TryGetValue(num3, out var value);
					dictionary[num3] = value + 1;
				}
			}
		}
		byte[] array = new byte[2];
		BinaryPrimitives.WriteInt16BigEndian(array, (short)Math.Min(num, 32767));
		ms.Write(array);
		if (num == 0)
		{
			ms.WriteByte(0);
			WriteJavaVarInt(ms, 0);
			WriteJavaVarInt(ms, 0);
		}
		else
		{
			List<int> list = new List<int>(Math.Min(dictionary.Count, 256));
			Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
			foreach (int key2 in dictionary.Keys)
			{
				if (list.Count >= 256)
				{
					break;
				}
				dictionary2[key2] = list.Count;
				list.Add(key2);
			}
			int j;
			for (j = 4; 1 << j < list.Count && j < 8; j++)
			{
			}
			ms.WriteByte((byte)j);
			WriteJavaVarInt(ms, list.Count);
			foreach (int item in list)
			{
				WriteJavaVarInt(ms, item);
			}
			int num4 = 64 / j;
			int num5 = (4096 + num4 - 1) / num4;
			WriteJavaVarInt(ms, num5);
			byte[] array2 = new byte[8];
			_ = new int[num4];
			for (int k = 0; k < num5; k++)
			{
				ulong num6 = 0uL;
				for (int l = 0; l < num4; l++)
				{
					int num7 = k * num4 + l;
					int key = ((num7 < 4096) ? blocks[num2 + num7] : 0);
					int value2;
					int num8 = (dictionary2.TryGetValue(key, out value2) ? value2 : 0);
					num6 |= (ulong)(uint)num8 << l * j;
				}
				BinaryPrimitives.WriteUInt64BigEndian(array2, num6);
				ms.Write(array2);
			}
		}
		ms.WriteByte(0);
		WriteJavaVarInt(ms, 0);
		WriteJavaVarInt(ms, 0);
	}

	private static byte[] BuildHeightmapNbt(int[] blocks)
	{
		int[] array = new int[256];
		for (int i = 0; i < 16; i++)
		{
			for (int j = 0; j < 16; j++)
			{
				int num = 0;
				for (int num2 = 383; num2 >= 0; num2--)
				{
					int num3 = num2 >> 4;
					if (blocks[num3 * 4096 + (((num2 & 0xF) << 8) | (j << 4) | i)] != 0)
					{
						num = num2 + 1;
						break;
					}
				}
				array[i * 16 + j] = num;
			}
		}
		long[] array2 = new long[37];
		for (int k = 0; k < 256; k++)
		{
			int num4 = k / 7;
			int num5 = k % 7 * 9;
			array2[num4] |= (long)(((ulong)array[k] & 0x1FFuL) << num5);
		}
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.WriteByte(10);
		memoryStream.WriteByte(12);
		WriteNbtName(memoryStream, "MOTION_BLOCKING");
		WriteNbtInt32Raw(memoryStream, array2.Length);
		long[] array3 = array2;
		foreach (long value in array3)
		{
			byte[] array4 = new byte[8];
			BinaryPrimitives.WriteInt64BigEndian(array4, value);
			memoryStream.Write(array4);
		}
		memoryStream.WriteByte(0);
		return memoryStream.ToArray();
	}

	private void DumpChunkSample(byte[] payload)
	{
		if (Interlocked.Increment(ref chunkSamplesDumped) > 3)
		{
			return;
		}
		try
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "chunk-samples");
			Directory.CreateDirectory(text);
			string text2 = Path.Combine(text, $"levelchunk-{chunkSamplesDumped}-{payload.Length}.bin");
			File.WriteAllBytes(text2, payload);
			Log($"已保存区块样本 {text2} ({payload.Length} 字节)");
		}
		catch (Exception ex)
		{
			Log("保存区块样本失败: " + ex.Message);
		}
	}

	private void HandleBedrockLevelChunk(byte[] payload)
	{
		DumpChunkSample(payload);
		BedrockChunkTranslator.ParsedChunk parsedChunk;
		try
		{
			parsedChunk = BedrockChunkTranslator.TryParse(payload, Log);
		}
		catch (Exception ex)
		{
			Log("LevelChunk 翻译失败: " + ex.GetType().Name + ": " + ex.Message);
			return;
		}
		if (!(parsedChunk == null))
		{
			javaChunks[(parsedChunk.ChunkX, parsedChunk.ChunkZ)] = parsedChunk.Blocks;
			if (javaSpawned && parsedChunk.NonAir > 0)
			{
				SendJavaChunkSafe(parsedChunk);
			}
		}
	}

	private async Task SendJavaChunkSafe(BedrockChunkTranslator.ParsedChunk chunk)
	{
		try
		{
			await SendJavaChunk(chunk.ChunkX, chunk.ChunkZ, chunk.Blocks);
		}
		catch (Exception ex)
		{
			Log($"发送区块 ({chunk.ChunkX},{chunk.ChunkZ}) 失败: {ex.Message}");
		}
	}

	private async Task SendJavaChunkBatchStart()
	{
		await WriteJavaPacket(13, Array.Empty<byte>());
	}

	private async Task SendJavaChunkBatchEnd()
	{
		using MemoryStream ms = new MemoryStream();
		ms.Write(WVI(25));
		await WriteJavaPacket(12, ms.ToArray());
	}

	private async Task SendJavaGameEvent(int eventId, float value)
	{
		using MemoryStream ms = new MemoryStream();
		ms.WriteByte((byte)eventId);
		byte[] array = new byte[4];
		BinaryPrimitives.WriteSingleBigEndian(array, value);
		ms.Write(array);
		await WriteJavaPacket(35, ms.ToArray());
	}

	internal static byte[] LoadRegistryResource(string filename)
	{
		using Stream stream = typeof(JavaBedrockBridge).Assembly.GetManifestResourceStream("CakeTools.Registries." + filename) ?? throw new InvalidOperationException("内嵌注册表资源缺失: " + filename);
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	private async Task SendAllRegistries(NetworkStream s, CancellationToken ct)
	{
		int sent = 0;
		string[] registryFiles = RegistryFiles;
		foreach (string file in registryFiles)
		{
			try
			{
				if (!registryCache.TryGetValue(file, out byte[] value))
				{
					value = LoadRegistryResource(file);
					registryCache[file] = value;
					Log($"Loaded {file}: {value.Length} bytes");
				}
				await s.WriteAsync(Encode(7, value), ct);
				sent++;
			}
			catch (Exception ex)
			{
				Log("Failed to load " + file + ": " + ex.Message);
			}
		}
		Log($"Sent {sent} registry packets");
		try
		{
			if (cachedTags == null)
			{
				cachedTags = LoadRegistryResource("tags.bin");
			}
			await s.WriteAsync(Encode(13, cachedTags), ct);
			Log("Sent Update Tags");
		}
		catch (Exception ex2)
		{
			Log("Tags not sent: " + ex2.Message);
		}
	}

	private static void WriteLightData(MemoryStream ms)
	{
		WriteJavaVarInt(ms, 0);
		WriteJavaVarInt(ms, 0);
		WriteJavaVarInt(ms, 0);
		WriteJavaVarInt(ms, 0);
		WriteJavaVarInt(ms, 0);
		WriteJavaVarInt(ms, 0);
	}

	private static byte[] BuildEmptyHeightmapNbt()
	{
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.WriteByte(10);
		memoryStream.WriteByte(12);
		WriteNbtName(memoryStream, "MOTION_BLOCKING");
		long[] array = new long[37];
		WriteNbtInt32Raw(memoryStream, array.Length);
		long[] array2 = array;
		foreach (long value in array2)
		{
			byte[] array3 = new byte[8];
			BinaryPrimitives.WriteInt64BigEndian(array3, value);
			memoryStream.Write(array3);
		}
		memoryStream.WriteByte(0);
		return memoryStream.ToArray();
	}

	private static byte[] BuildEmptyChunkSections()
	{
		using MemoryStream memoryStream = new MemoryStream();
		for (int i = 0; i < 24; i++)
		{
			byte[] array = new byte[2];
			BinaryPrimitives.WriteInt16BigEndian(array, 0);
			memoryStream.Write(array);
			memoryStream.WriteByte(0);
			WriteJavaVarInt(memoryStream, 0);
			WriteJavaVarInt(memoryStream, 0);
			memoryStream.WriteByte(0);
			WriteJavaVarInt(memoryStream, 0);
			WriteJavaVarInt(memoryStream, 0);
		}
		return memoryStream.ToArray();
	}

	private static void WriteDimensionNbt(Stream s)
	{
		s.WriteByte(10);
		WriteNbtByte(s, "has_skylight", 1);
		WriteNbtByte(s, "has_ceiling", 0);
		WriteNbtByte(s, "ultrawarm", 0);
		WriteNbtByte(s, "natural", 1);
		WriteNbtDouble(s, "coordinate_scale", 1.0);
		WriteNbtByte(s, "bed_works", 1);
		WriteNbtByte(s, "respawn_anchor_works", 0);
		WriteNbtInt(s, "min_y", -64);
		WriteNbtInt(s, "height", 384);
		WriteNbtInt(s, "logical_height", 384);
		WriteNbtString(s, "infiniburn", "#minecraft:infiniburn_overworld");
		WriteNbtString(s, "effects", "minecraft:overworld");
		WriteNbtFloat(s, "ambient_light", 0f);
		WriteNbtByte(s, "piglin_safe", 0);
		WriteNbtByte(s, "has_raids", 1);
		WriteNbtInt(s, "monster_spawn_light_level", 0);
		WriteNbtInt(s, "monster_spawn_block_light_limit", 0);
		s.WriteByte(0);
	}

	private static void WriteBiomeNbt(Stream s)
	{
		s.WriteByte(10);
		WriteNbtByte(s, "has_precipitation", 1);
		WriteNbtFloat(s, "temperature", 0.8f);
		WriteNbtFloat(s, "downfall", 0.4f);
		s.WriteByte(10);
		WriteNbtName(s, "effects");
		WriteNbtInt(s, "sky_color", 7907327);
		WriteNbtInt(s, "water_fog_color", 329011);
		WriteNbtInt(s, "fog_color", 12638463);
		WriteNbtInt(s, "water_color", 4159204);
		s.WriteByte(10);
		WriteNbtName(s, "mood_sound");
		WriteNbtString(s, "sound", "minecraft:ambient.cave");
		WriteNbtInt(s, "tick_delay", 6000);
		WriteNbtDouble(s, "offset", 2.0);
		WriteNbtInt(s, "block_search_extent", 8);
		s.WriteByte(0);
		s.WriteByte(0);
		s.WriteByte(0);
	}

	private static void WriteChatTypeNbt(Stream s)
	{
		s.WriteByte(10);
		s.WriteByte(10);
		WriteNbtName(s, "chat");
		s.WriteByte(9);
		WriteNbtName(s, "parameters");
		s.WriteByte(8);
		WriteNbtInt32Raw(s, 2);
		WriteNbtStringRaw(s, "sender");
		WriteNbtStringRaw(s, "content");
		WriteNbtString(s, "translation_key", "chat.type.text");
		s.WriteByte(0);
		s.WriteByte(10);
		WriteNbtName(s, "narration");
		s.WriteByte(9);
		WriteNbtName(s, "parameters");
		s.WriteByte(8);
		WriteNbtInt32Raw(s, 2);
		WriteNbtStringRaw(s, "sender");
		WriteNbtStringRaw(s, "content");
		WriteNbtString(s, "translation_key", "chat.type.text.narrate");
		s.WriteByte(0);
		s.WriteByte(0);
	}

	private static void WritePaintingVariantNbt(Stream s)
	{
		s.WriteByte(10);
		WriteNbtString(s, "asset_id", "minecraft:kebab");
		WriteNbtInt(s, "width", 1);
		WriteNbtInt(s, "height", 1);
		s.WriteByte(0);
	}

	private static void WriteEmptyCompound(Stream s)
	{
		s.WriteByte(10);
		s.WriteByte(0);
	}

	private static void WriteNbtName(Stream s, string name)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(name);
		s.WriteByte((byte)(bytes.Length >> 8));
		s.WriteByte((byte)bytes.Length);
		s.Write(bytes);
	}

	private static void WriteNbtByte(Stream s, string name, byte value)
	{
		s.WriteByte(1);
		WriteNbtName(s, name);
		s.WriteByte(value);
	}

	private static void WriteNbtInt(Stream s, string name, int value)
	{
		s.WriteByte(3);
		WriteNbtName(s, name);
		Span<byte> span = stackalloc byte[4];
		BinaryPrimitives.WriteInt32BigEndian(span, value);
		s.Write(span);
	}

	private static void WriteNbtFloat(Stream s, string name, float value)
	{
		s.WriteByte(5);
		WriteNbtName(s, name);
		Span<byte> span = stackalloc byte[4];
		BinaryPrimitives.WriteSingleBigEndian(span, value);
		s.Write(span);
	}

	private static void WriteNbtDouble(Stream s, string name, double value)
	{
		s.WriteByte(6);
		WriteNbtName(s, name);
		Span<byte> span = stackalloc byte[8];
		BinaryPrimitives.WriteDoubleBigEndian(span, value);
		s.Write(span);
	}

	private static void WriteNbtString(Stream s, string name, string value)
	{
		s.WriteByte(8);
		WriteNbtName(s, name);
		WriteNbtStringRaw(s, value);
	}

	private static void WriteNbtStringRaw(Stream s, string value)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(value);
		s.WriteByte((byte)(bytes.Length >> 8));
		s.WriteByte((byte)bytes.Length);
		s.Write(bytes);
	}

	private static void WriteNbtInt32Raw(Stream s, int value)
	{
		Span<byte> span = stackalloc byte[4];
		BinaryPrimitives.WriteInt32BigEndian(span, value);
		s.Write(span);
	}

	private static async Task<byte[]?> ReadPacket(NetworkStream s, CancellationToken ct)
	{
		int len = await ReadVarIntStream(s, ct);
		if (len <= 0 || len > 2097152)
		{
			return null;
		}
		byte[] buf = new byte[len];
		int num;
		for (int off = 0; off < len; off += num)
		{
			num = await s.ReadAsync(buf.AsMemory(off, len - off), ct);
			if (num <= 0)
			{
				return null;
			}
		}
		return buf;
	}

	private static async Task<int> ReadVarIntStream(NetworkStream s, CancellationToken ct)
	{
		int r = 0;
		int sh = 0;
		byte[] b = new byte[1];
		for (int i = 0; i < 5; i++)
		{
			if (await s.ReadAsync(b, ct) <= 0)
			{
				return -1;
			}
			r |= (b[0] & 0x7F) << sh;
			if ((b[0] & 0x80) == 0)
			{
				return r;
			}
			sh += 7;
		}
		return -1;
	}

	private static (int Id, byte[] Payload) Parse(byte[] d)
	{
		int br;
		return (Id: ReadVarInt(d, out br), Payload: d[br..]);
	}

	private static byte[] Encode(int id, byte[] p)
	{
		byte[] array = WVI(id);
		byte[] array2 = WVI(array.Length + p.Length);
		byte[] array3 = new byte[array2.Length + array.Length + p.Length];
		array2.CopyTo(array3, 0);
		array.CopyTo(array3, array2.Length);
		p.CopyTo(array3, array2.Length + array.Length);
		return array3;
	}

	private static int ReadVarInt(ReadOnlySpan<byte> d, out int br)
	{
		int num = 0;
		br = 0;
		for (int i = 0; i < 5 && i < d.Length; i++)
		{
			num |= (d[i] & 0x7F) << 7 * i;
			br++;
			if ((d[i] & 0x80) == 0)
			{
				return num;
			}
		}
		return num;
	}

	private static int ReadVarInt(byte[] d, out int br)
	{
		return ReadVarInt(d.AsSpan(), out br);
	}

	private static byte[] WVI(int v)
	{
		List<byte> list = new List<byte>();
		uint num;
		for (num = (uint)v; num >= 128; num >>= 7)
		{
			list.Add((byte)(num | 0x80));
		}
		list.Add((byte)num);
		return list.ToArray();
	}

	private static string ReadStr(ReadOnlySpan<byte> d, out int tb)
	{
		int br;
		int num = ReadVarInt(d, out br);
		tb = br + num;
		return Encoding.UTF8.GetString(d.Slice(br, num));
	}

	private static byte[] EncStr(string v)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(v);
		byte[] array = WVI(bytes.Length);
		byte[] array2 = new byte[array.Length + bytes.Length];
		array.CopyTo(array2, 0);
		bytes.CopyTo(array2, array.Length);
		return array2;
	}

	private static void WriteJavaVarInt(Stream s, int value)
	{
		uint num;
		for (num = (uint)value; num >= 128; num >>= 7)
		{
			s.WriteByte((byte)(num | 0x80));
		}
		s.WriteByte((byte)num);
	}

	private static int ReadBedrockVarInt(ReadOnlySpan<byte> data, ref int offset)
	{
		int num = 0;
		int num2 = 0;
		while (offset < data.Length)
		{
			byte b = data[offset++];
			num |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
		}
		int num3 = num;
		return (num3 >> 1) ^ -(num3 & 1);
	}

	private static void WriteBedrockVarInt(Stream s, int value)
	{
		uint num;
		for (num = (uint)((value << 1) ^ (value >> 31)); num >= 128; num >>= 7)
		{
			s.WriteByte((byte)(num | 0x80));
		}
		s.WriteByte((byte)num);
	}

	private static long ReadVarLong(ReadOnlySpan<byte> data, ref int offset)
	{
		long num = 0L;
		int num2 = 0;
		while (offset < data.Length)
		{
			byte b = data[offset++];
			num |= (long)(b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
		}
		return (num >> 1) ^ -(num & 1);
	}

	private static ulong ReadUVarLong(ReadOnlySpan<byte> data, ref int offset)
	{
		ulong num = 0uL;
		int num2 = 0;
		while (offset < data.Length)
		{
			byte b = data[offset++];
			num |= (ulong)((long)(b & 0x7F) << num2);
			if ((b & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
		}
		return num;
	}

	private static void WriteUVarLong(Stream s, ulong value)
	{
		while (value >= 128)
		{
			s.WriteByte((byte)(value | 0x80));
			value >>= 7;
		}
		s.WriteByte((byte)value);
	}

	private static float ReadFloatLE(ReadOnlySpan<byte> data, ref int offset)
	{
		float result = BinaryPrimitives.ReadSingleLittleEndian(data.Slice(offset));
		offset += 4;
		return result;
	}

	private static void WriteFloatLE(Stream s, float value)
	{
		Span<byte> span = stackalloc byte[4];
		BinaryPrimitives.WriteSingleLittleEndian(span, value);
		s.Write(span);
	}

	private static string ReadBedrockString(ReadOnlySpan<byte> data, ref int offset)
	{
		int num = 0;
		int num2 = 0;
		while (offset < data.Length)
		{
			byte b = data[offset++];
			num |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
		}
		if (num <= 0 || offset + num > data.Length)
		{
			return "";
		}
		string result = Encoding.UTF8.GetString(data.Slice(offset, num));
		offset += num;
		return result;
	}

	private static void WriteBedrockString(Stream s, string value)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(value);
		uint num;
		for (num = (uint)bytes.Length; num >= 128; num >>= 7)
		{
			s.WriteByte((byte)(num | 0x80));
		}
		s.WriteByte((byte)num);
		s.Write(bytes);
	}

	public async ValueTask DisposeAsync()
	{
		if (cts != null)
		{
			await cts.CancelAsync();
			if (acceptTask != null)
			{
				try
				{
					await acceptTask;
				}
				catch
				{
				}
			}
			cts.Dispose();
		}
		try
		{
			javaListener?.Stop();
		}
		catch
		{
		}
		try
		{
			javaClient?.Dispose();
		}
		catch
		{
		}
		if (upstreamReceiveTask != null)
		{
			try
			{
				await upstreamReceiveTask;
			}
			catch
			{
			}
		}
		upstreamSocket?.Dispose();
		upstreamEncryption.Dispose();
	}

	private void Log(string msg)
	{
		string text = $"[{DateTime.Now:HH:mm:ss.fff}] [J2BBridge] {msg}";
		this.OnLog?.Invoke(text);
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(DebugLogPath));
			File.AppendAllText(DebugLogPath, text + Environment.NewLine);
		}
		catch
		{
		}
	}
}
