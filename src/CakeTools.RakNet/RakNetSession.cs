using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools.RakNet;

internal sealed class RakNetSession
{
	private readonly RakNetUdpSocket socket;

	private readonly RakNetReliability reliability = new RakNetReliability();

	private readonly RakNetFragmentation fragmentation = new RakNetFragmentation();

	private readonly long guid;

	private bool hasCookie;

	private int cookie;

	private int controlLogs;

	private readonly SemaphoreSlim sendGate = new SemaphoreSlim(1, 1);

	private int dropLogs;

	private bool reliabilityTimerStarted;

	private int frameSetCount;

	private readonly Queue<(int Seq, byte[] Datagram)> recentSends = new Queue<(int, byte[])>();

	private int verboseLogs;

	internal IPEndPoint? RemoteEndpoint { get; private set; }

	internal RakNetState State { get; private set; }

	internal int Mtu { get; private set; } = 1492;

	internal int PendingSendCount => reliability.PendingSendCount;

	internal int LastSendSequenceNumber => reliability.LastSendSequenceNumber;

	internal bool ServerRole { get; set; }

	internal IPAddress? ClientAddressOverride { get; set; }

	internal event Func<byte[], Task>? OnGamePacket;

	internal event Action<string>? OnLog;

	internal event Action? OnDisconnected;

	internal RakNetSession(RakNetUdpSocket socket)
	{
		this.socket = socket;
		guid = Random.Shared.NextInt64();
	}

	internal async Task ConnectAsync(IPEndPoint remote, byte protocolVersion, CancellationToken ct)
	{
		RemoteEndpoint = remote;
		State = RakNetState.Connecting;
		await SendOpenConnectionRequest1(protocolVersion, ct);
	}

	internal void AcceptAsServer(IPEndPoint remote, int mtu)
	{
		RemoteEndpoint = remote;
		Mtu = ((mtu > 0) ? mtu : 1492);
	}

	internal async Task SendRawAsync(byte[] data, CancellationToken ct)
	{
		if (RemoteEndpoint != null)
		{
			await socket.SendAsync(data, RemoteEndpoint, ct);
		}
	}

	private async Task HandleConnectionRequestServer(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		RemoteEndpoint = sender;
		long value = ((data.Length >= 17) ? RakNetConstants.ReadLong(data.AsSpan(9)) : 0);
		byte[] buffer = new byte[96];
		buffer[0] = 16;
		IPEndPoint endpoint = ((ClientAddressOverride == null) ? sender : new IPEndPoint(ClientAddressOverride, sender.Port));
		RakNetConstants.WriteAddress(buffer.AsSpan(1), endpoint, out var written);
		RakNetConstants.WriteUShort(buffer.AsSpan(8), 0);
		int num = 10;
		for (int i = 0; i < 10; i++)
		{
			RakNetConstants.WriteAddress(buffer.AsSpan(num), new IPEndPoint((i == 0) ? IPAddress.Loopback : IPAddress.Any, 0), out written);
			num += 7;
		}
		RakNetConstants.WriteLong(buffer.AsSpan(num), value);
		RakNetConstants.WriteLong(buffer.AsSpan(num + 8), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		State = RakNetState.Connected;
		StartReliabilityTimer();
		await SendUnreliable(buffer, ct);
		if (controlLogs <= 5)
		{
			Log("ConnectionRequestAccepted 发送: " + Convert.ToHexString(buffer));
		}
		Log("已接受客户端连接");
		if (Environment.GetEnvironmentVariable("CAKETOOLS_GW_SERVER_PING") == "1")
		{
			byte[] array = new byte[9] { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
			RakNetConstants.WriteLong(array.AsSpan(1), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
			await SendUnreliable(array, ct);
		}
	}

	internal async Task HandleDatagram(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		if (data.Length < 1)
		{
			return;
		}
		if (RemoteEndpoint == null)
		{
			RemoteEndpoint = sender;
		}
		byte b = data[0];
		if ((b & 0xF0) == 192)
		{
			reliability.HandleAck(data.AsSpan(1));
			return;
		}
		if ((b & 0xF0) == 160)
		{
			List<byte[]> list = reliability.HandleNak(data.AsSpan(1));
			foreach (byte[] item in list)
			{
				await socket.SendAsync(item, RemoteEndpoint, ct);
			}
			return;
		}
		if ((b & 0x80) != 0)
		{
			await HandleFrameSet(data, ct);
			return;
		}
		switch (b)
		{
		case 28:
			Log("收到 UnconnectedPong");
			break;
		case 6:
			await HandleOpenConnectionReply1(data, ct);
			break;
		case 8:
			await HandleOpenConnectionReply2(data, ct);
			break;
		case 9:
			if (controlLogs < 5)
			{
				controlLogs++;
				Log("ConnectionRequest 原始字节: " + Convert.ToHexString(data));
			}
			await HandleConnectionRequestServer(data, sender, ct);
			break;
		case 0:
			if (data.Length >= 9)
			{
				byte[] array = new byte[17]
				{
					3, 0, 0, 0, 0, 0, 0, 0, 0, 0,
					0, 0, 0, 0, 0, 0, 0
				};
				Buffer.BlockCopy(data, 1, array, 1, 8);
				RakNetConstants.WriteLong(array.AsSpan(9), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
				if (State == RakNetState.Connected)
				{
					await SendUnreliable(array, ct);
				}
				else
				{
					await SendRawAsync(array, ct);
				}
			}
			break;
		case 19:
			State = RakNetState.Connected;
			StartReliabilityTimer();
			StartReliabilityTimer();
			break;
		case 25:
			Log("协议版本不兼容");
			State = RakNetState.Disconnected;
			break;
		}
	}

	internal async Task SendConnectedPingAsync(CancellationToken ct)
	{
		if (RemoteEndpoint != null && State == RakNetState.Connected)
		{
			byte[] array = new byte[9] { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
			RakNetConstants.WriteLong(array.AsSpan(1), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
			await SendUnreliable(array, ct);
		}
	}

	internal async Task SendPing(CancellationToken ct)
	{
		byte[] array = new byte[25];
		array[0] = 1;
		RakNetConstants.WriteLong(array.AsSpan(1), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		RakNetConstants.WriteMagic(array.AsSpan(9));
		if (RemoteEndpoint != null)
		{
			await socket.SendAsync(array, RemoteEndpoint, ct);
		}
	}

	internal async Task SendUnreliable(byte[] payload, CancellationToken ct)
	{
		if (RemoteEndpoint == null || State != RakNetState.Connected)
		{
			return;
		}
		await sendGate.WaitAsync(ct);
		try
		{
			await SendFrame(new RakNetFrame(0, payload, 0, 0, HasSplit: false, 0, 0, 0), ct);
		}
		finally
		{
			sendGate.Release();
		}
	}

	internal async Task SendReliable(byte[] payload, int orderingChannel, CancellationToken ct)
	{
		if (RemoteEndpoint == null || State != RakNetState.Connected)
		{
			return;
		}
		await sendGate.WaitAsync(ct);
		try
		{
			int orderingIndex = reliability.NextOrderingIndex(orderingChannel);
			if (payload.Length + 60 > Mtu)
			{
				int splitId = fragmentation.NextSplitId();
				RakNetFrame[] array = RakNetFragmentation.Split(payload, Mtu, 3, orderingChannel, orderingIndex, splitId);
				Log($"分片发送 {payload.Length} 字节 -> {array.Length} 帧 (MTU {Mtu})");
				int sent = 0;
				RakNetFrame[] array2 = array;
				foreach (RakNetFrame frame in array2)
				{
					await SendFrame(frame, ct);
					int num = sent + 1;
					sent = num;
					if (num % 8 == 0)
					{
						await Task.Delay(4, ct);
					}
				}
			}
			else
			{
				await SendFrame(new RakNetFrame(3, payload, orderingChannel, orderingIndex, HasSplit: false, 0, 0, 0), ct);
			}
		}
		finally
		{
			sendGate.Release();
		}
	}

	private void StartReliabilityTimer()
	{
		if (reliabilityTimerStarted)
		{
			return;
		}
		reliabilityTimerStarted = true;
		Task.Run(async delegate
		{
			while (State == RakNetState.Connected)
			{
				try
				{
					await FlushAcks(CancellationToken.None);
				}
				catch
				{
				}
				try
				{
					await Task.Delay(100);
				}
				catch
				{
					break;
				}
			}
		});
	}

	internal async Task FlushAcks(CancellationToken ct)
	{
		if (RemoteEndpoint == null)
		{
			return;
		}
		if (reliability.HasPendingAcks)
		{
			byte[] array = reliability.BuildAck();
			await socket.SendAsync(array, RemoteEndpoint, ct);
		}
		byte[] array2 = reliability.BuildNak();
		if (array2 != null)
		{
			await socket.SendAsync(array2, RemoteEndpoint, ct);
		}
		List<byte[]> list = reliability.TakeTimedOutFrames(300L);
		if (list.Count <= 0)
		{
			return;
		}
		Log($"重传未确认帧 {list.Count} 个");
		foreach (byte[] item in list)
		{
			await socket.SendAsync(item, RemoteEndpoint, ct);
		}
	}

	internal string DescribeState()
	{
		return $"state={State} mtu={Mtu} {reliability.Describe()}";
	}

	internal async Task SendDisconnectionAsync(CancellationToken ct)
	{
		try
		{
			await SendUnreliable(new byte[1] { 21 }, ct);
		}
		catch
		{
		}
		Disconnect();
	}

	internal void Disconnect()
	{
		State = RakNetState.Disconnected;
		reliability.Clear();
		fragmentation.Clear();
	}

	private async Task SendOpenConnectionRequest1(byte protocolVersion, CancellationToken ct)
	{
		int num = Mtu - 18;
		if (num < 0)
		{
			num = 0;
		}
		byte[] array = new byte[18 + num];
		array[0] = 5;
		RakNetConstants.WriteMagic(array.AsSpan(1));
		array[17] = protocolVersion;
		Log($"发送 OpenConnectionRequest1 MTU={Mtu}");
		await socket.SendAsync(array, RemoteEndpoint, ct);
	}

	private async Task HandleOpenConnectionReply1(byte[] data, CancellationToken ct)
	{
		if (data.Length < 28)
		{
			return;
		}
		int num = 25;
		bool flag = data[num++] != 0;
		if (flag && num + 4 <= data.Length)
		{
			cookie = (data[num] << 24) | (data[num + 1] << 16) | (data[num + 2] << 8) | data[num + 3];
			num += 4;
			hasCookie = true;
			Log($"收到 cookie: 0x{cookie:X8}");
		}
		if (num + 2 <= data.Length)
		{
			Mtu = RakNetConstants.ReadUShort(data.AsSpan(num));
			if (Mtu < 400)
			{
				Mtu = 400;
			}
			if (Mtu > 1500)
			{
				Mtu = 1500;
			}
		}
		Log($"收到 OpenConnectionReply1 security={flag} MTU={Mtu}");
		await SendOpenConnectionRequest2(ct);
	}

	private async Task SendOpenConnectionRequest2(CancellationToken ct)
	{
		int num = (hasCookie ? 5 : 0);
		byte[] array = new byte[17 + num + 7 + 2 + 8];
		int num2 = 0;
		array[num2++] = 7;
		RakNetConstants.WriteMagic(array.AsSpan(num2));
		num2 += 16;
		if (hasCookie)
		{
			array[num2++] = (byte)(cookie >> 24);
			array[num2++] = (byte)(cookie >> 16);
			array[num2++] = (byte)(cookie >> 8);
			array[num2++] = (byte)cookie;
			array[num2++] = 0;
		}
		RakNetConstants.WriteAddress(array.AsSpan(num2), RemoteEndpoint, out var _);
		num2 += 7;
		RakNetConstants.WriteUShort(array.AsSpan(num2), (ushort)Mtu);
		num2 += 2;
		RakNetConstants.WriteLong(array.AsSpan(num2), guid);
		Log($"发送 OpenConnectionRequest2 MTU={Mtu} cookie={hasCookie} -> {RemoteEndpoint} ({array.Length} bytes) hex={Convert.ToHexString(array)}");
		await socket.SendAsync(array, RemoteEndpoint, ct);
	}

	private async Task HandleOpenConnectionReply2(byte[] data, CancellationToken ct)
	{
		if (data.Length >= 21)
		{
			Log("收到 OpenConnectionReply2，发送 ConnectionRequest");
			State = RakNetState.Connected;
			StartReliabilityTimer();
			await SendConnectionRequest(ct);
		}
	}

	private async Task SendConnectionRequest(CancellationToken ct)
	{
		byte[] array = new byte[18]
		{
			9, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0
		};
		RakNetConstants.WriteLong(array.AsSpan(1), guid);
		RakNetConstants.WriteLong(array.AsSpan(9), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		array[17] = 0;
		await SendReliable(array, 0, ct);
	}

	private async Task HandleFrameSet(byte[] data, CancellationToken ct)
	{
		if (data.Length < 4)
		{
			return;
		}
		int sequenceNumber = RakNetConstants.ReadUInt24LE(data.AsSpan(1));
		reliability.RecordReceived(sequenceNumber);
		int fsIdx = Interlocked.Increment(ref frameSetCount);
		bool trace = fsIdx <= 40;
		if (trace)
		{
			Log($"fs#{fsIdx} seq={sequenceNumber} {data.Length} 字节");
		}
		int offset = 4;
		int frameIdx = 0;
		while (offset < data.Length && offset + 3 <= data.Length)
		{
			byte num = data[offset];
			int num2 = (((data[offset + 1] << 8) | data[offset + 2]) + 7) / 8;
			offset += 3;
			byte b = (byte)((num >> 5) & 7);
			bool flag = (num & 0x10) != 0;
			int num3 = 0;
			if (b >= 2 && b <= 4)
			{
				if (offset + 3 > data.Length)
				{
					break;
				}
				num3 = RakNetConstants.ReadUInt24LE(data.AsSpan(offset));
				offset += 3;
			}
			int num4 = 0;
			if ((b == 1 || b == 4) ? true : false)
			{
				if (offset + 3 > data.Length)
				{
					break;
				}
				num4 = RakNetConstants.ReadUInt24LE(data.AsSpan(offset));
				offset += 3;
			}
			int num5 = 0;
			int num6 = 0;
			if ((b == 1 || (uint)(b - 3) <= 1u) ? true : false)
			{
				if (offset + 4 > data.Length)
				{
					break;
				}
				num5 = RakNetConstants.ReadUInt24LE(data.AsSpan(offset));
				offset += 3;
				num6 = data[offset++];
			}
			int num7 = 0;
			int num8 = 0;
			int num9 = 0;
			if (flag)
			{
				if (offset + 10 > data.Length)
				{
					break;
				}
				num7 = (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
				offset += 4;
				num8 = (data[offset] << 8) | data[offset + 1];
				offset += 2;
				num9 = (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
				offset += 4;
			}
			if (offset + num2 > data.Length)
			{
				if (trace)
				{
					Log($"fs#{fsIdx} f#{frameIdx}: bodyLen={num2} 超出剩余 {data.Length - offset}，放弃该帧");
				}
				break;
			}
			byte[] array = new byte[num2];
			Buffer.BlockCopy(data, offset, array, 0, num2);
			offset += num2;
			frameIdx++;
			if (trace)
			{
				Log($"fs#{fsIdx} f#{frameIdx}: rel={b} ri={num3} ch={num6} oi={num5} split={(flag ? $"{num9 + 1}/{num7}#{num8}" : "-")} bodyLen={num2} id=0x{((array.Length != 0) ? array[0] : 0):X2}");
			}
			if (b >= 2 && !reliability.ShouldProcessReliable(num3))
			{
				LogDrop($"fs#{fsIdx} 跳过重复 reliable#{num3} (seq={sequenceNumber})");
				continue;
			}
			byte[] array2 = array;
			if (flag)
			{
				byte[] array3 = fragmentation.HandleSplit(num8, num9, num7, array);
				if (array3 == null)
				{
					LogDrop($"fs#{fsIdx} 分片 {num9 + 1}/{num7} 等待其它分片 (#{num8}, oi={num5})");
					continue;
				}
				array2 = array3;
				Log($"fs#{fsIdx} 分片重组完成: {array2.Length} 字节 (oi={num5})");
			}
			bool flag2;
			switch (b)
			{
			case 3:
			{
				int value = reliability.ExpectedOrderingIndex(num6);
				List<byte[]> list = reliability.HandleOrdered(num6, num5, array2);
				if (list.Count == 0)
				{
					LogDrop($"fs#{fsIdx} 有序帧排队 oi={num5} 期望={value} 频道={num6}");
					continue;
				}
				if (list.Count > 1)
				{
					Log($"fs#{fsIdx} 有序队列放行 {list.Count} 个包 (起始 oi={num5})");
				}
				foreach (byte[] item in list)
				{
					LogVerbose($"→ 处理载荷 {item.Length} 字节 id=0x{((item.Length != 0) ? item[0] : 0):X2}");
					await ProcessPayload(item, ct);
				}
				continue;
			}
			case 1:
			case 4:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			if (flag2 && !reliability.HandleSequenced(num6, num4))
			{
				LogDrop($"fs#{fsIdx} 丢弃过期 sequenced {num4}");
			}
			else
			{
				LogVerbose($"→ 处理载荷 {array2.Length} 字节 id=0x{((array2.Length != 0) ? array2[0] : 0):X2}");
				await ProcessPayload(array2, ct);
			}
		}
	}

	private async Task ProcessPayload(byte[] payload, CancellationToken ct)
	{
		if (payload.Length < 1)
		{
			return;
		}
		byte b = payload[0];
		switch (b)
		{
		case 9:
			if (controlLogs < 5)
			{
				controlLogs++;
				Log("ConnectionRequest(帧内) 原始字节: " + Convert.ToHexString(payload));
			}
			await HandleConnectionRequestServer(payload, RemoteEndpoint, ct);
			break;
		case 19:
			State = RakNetState.Connected;
			StartReliabilityTimer();
			StartReliabilityTimer();
			break;
		case 16:
		{
			Log("连接已被接受");
			long value = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			byte[] array3 = new byte[164];
			array3[0] = 19;
			int num = 1;
			RakNetConstants.WriteAddress(array3.AsSpan(num), RemoteEndpoint, out var written);
			num += 7;
			for (int i = 0; i < 20; i++)
			{
				RakNetConstants.WriteAddress(array3.AsSpan(num), new IPEndPoint(IPAddress.Any, 0), out written);
				num += 7;
			}
			RakNetConstants.WriteLong(array3.AsSpan(num), value);
			RakNetConstants.WriteLong(array3.AsSpan(num + 8), value);
			await SendReliable(array3, 0, ct);
			break;
		}
		case 21:
			Log("远端断开连接");
			Disconnect();
			try
			{
				this.OnDisconnected?.Invoke();
				break;
			}
			catch
			{
				break;
			}
		case 0:
			if (payload.Length >= 9)
			{
				byte[] array2 = new byte[17]
				{
					3, 0, 0, 0, 0, 0, 0, 0, 0, 0,
					0, 0, 0, 0, 0, 0, 0
				};
				Buffer.BlockCopy(payload, 1, array2, 1, 8);
				RakNetConstants.WriteLong(array2.AsSpan(9), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
				await SendUnreliable(array2, ct);
			}
			break;
		case 254:
		{
			byte[] array = new byte[payload.Length - 1];
			Buffer.BlockCopy(payload, 1, array, 0, array.Length);
			if (this.OnGamePacket != null)
			{
				await this.OnGamePacket(array);
			}
			break;
		}
		default:
			LogVerbose($"未识别的 RakNet 载荷 id=0x{b:X2} ({payload.Length} 字节)");
			break;
		}
	}

	internal async Task SendGamePacket(byte[] data, CancellationToken ct)
	{
		byte[] array = new byte[1 + data.Length];
		array[0] = 254;
		Buffer.BlockCopy(data, 0, array, 1, data.Length);
		await SendReliable(array, 0, ct);
	}

	private async Task SendFrame(RakNetFrame frame, CancellationToken ct)
	{
		int num = reliability.NextSendSequenceNumber();
		int value = reliability.NextReliableIndex();
		int num2 = 7;
		if (frame.Reliability >= 2)
		{
			num2 += 3;
		}
		byte b = frame.Reliability;
		if ((b == 1 || (uint)(b - 3) <= 1u) ? true : false)
		{
			num2 += 4;
		}
		b = frame.Reliability;
		if ((b == 1 || b == 4) ? true : false)
		{
			num2 += 3;
		}
		if (frame.HasSplit)
		{
			num2 += 10;
		}
		byte[] array = new byte[num2 + frame.Body.Length];
		array[0] = 132;
		RakNetConstants.WriteUInt24LE(array.AsSpan(1), num);
		int num3 = 4;
		byte b2 = (byte)(frame.Reliability << 5);
		if (frame.HasSplit)
		{
			b2 |= 0x10;
		}
		if (ServerRole)
		{
			b2 |= 4;
		}
		array[num3++] = b2;
		int num4 = frame.Body.Length * 8;
		array[num3++] = (byte)(num4 >> 8);
		array[num3++] = (byte)num4;
		if (frame.Reliability >= 2)
		{
			RakNetConstants.WriteUInt24LE(array.AsSpan(num3), value);
			num3 += 3;
		}
		b = frame.Reliability;
		if ((b == 1 || b == 4) ? true : false)
		{
			RakNetConstants.WriteUInt24LE(array.AsSpan(num3), reliability.NextSequencingIndex());
			num3 += 3;
		}
		b = frame.Reliability;
		if ((b == 1 || (uint)(b - 3) <= 1u) ? true : false)
		{
			RakNetConstants.WriteUInt24LE(array.AsSpan(num3), frame.OrderingIndex);
			num3 += 3;
			array[num3++] = (byte)frame.OrderingChannel;
		}
		if (frame.HasSplit)
		{
			array[num3++] = (byte)(frame.SplitCount >> 24);
			array[num3++] = (byte)(frame.SplitCount >> 16);
			array[num3++] = (byte)(frame.SplitCount >> 8);
			array[num3++] = (byte)frame.SplitCount;
			array[num3++] = (byte)(frame.SplitId >> 8);
			array[num3++] = (byte)frame.SplitId;
			array[num3++] = (byte)(frame.SplitIndex >> 24);
			array[num3++] = (byte)(frame.SplitIndex >> 16);
			array[num3++] = (byte)(frame.SplitIndex >> 8);
			array[num3++] = (byte)frame.SplitIndex;
		}
		Buffer.BlockCopy(frame.Body, 0, array, num3, frame.Body.Length);
		reliability.RecordSent(num, array);
		lock (recentSends)
		{
			recentSends.Enqueue((num, array));
			while (recentSends.Count > 96)
			{
				recentSends.Dequeue();
			}
		}
		await socket.SendAsync(array, RemoteEndpoint, ct);
	}

	internal async Task ResendRecentAsync(int count, CancellationToken ct)
	{
		if (RemoteEndpoint == null || State != RakNetState.Connected)
		{
			return;
		}
		byte[][] array;
		lock (recentSends)
		{
			if (recentSends.Count == 0)
			{
				return;
			}
			array = (from x in recentSends.Skip(Math.Max(0, recentSends.Count - count))
				select x.Datagram).ToArray();
		}
		try
		{
			byte[][] array2 = array;
			foreach (byte[] array3 in array2)
			{
				await socket.SendAsync(array3, RemoteEndpoint, ct);
			}
		}
		catch
		{
		}
	}

	private void Log(string message)
	{
		this.OnLog?.Invoke("[RakNet] " + message);
	}

	private void LogDrop(string message)
	{
		if (Interlocked.Increment(ref dropLogs) <= 60)
		{
			Log("[丢弃] " + message);
		}
	}

	private void LogVerbose(string message)
	{
		if (Interlocked.Increment(ref verboseLogs) <= 80)
		{
			Log(message);
		}
	}
}
