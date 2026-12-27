using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.RakNet;

namespace CakeTools.BedrockProxy;

internal sealed class BedrockProxyServer : IAsyncDisposable
{
	private readonly RakNetUdpSocket listener = new RakNetUdpSocket();

	private CancellationTokenSource? cts;

	private Task? listenTask;

	private IPEndPoint? clientEndpoint;

	private IPEndPoint remoteServer;

	private long serverGuid = Random.Shared.NextInt64();

	private readonly string motd;

	private int mtu = 1492;

	private bool handshakeComplete;

	private byte[]? adoptedPongBody;

	internal RakNetUdpSocket Socket => listener;

	internal ushort AdvertisedProtocol { get; set; } = 898;

	internal string AdvertisedVersion { get; set; } = "1.21.130";

	internal IPEndPoint LocalEndpoint => listener.LocalEndpoint;

	internal bool IsClientConnected => clientEndpoint != null;

	internal IPEndPoint? ClientEndpoint => clientEndpoint;

	internal int NegotiatedMtu => mtu;

	internal event Func<byte[], IPEndPoint, CancellationToken, Task>? OnClientDatagram;

	internal event Action<IPEndPoint>? OnClientSessionBegin;

	internal event Action<string>? OnLog;

	internal BedrockProxyServer(string motd = "CakeTools Bedrock Proxy")
	{
		this.motd = motd;
	}

	internal void AdoptPongBody(byte[] body)
	{
		if (body.Length >= 26)
		{
			adoptedPongBody = body;
			serverGuid = RakNetConstants.ReadLong(body.AsSpan(0));
		}
	}

	internal void Start(int localPort, IPEndPoint remote, bool anyInterface = false)
	{
		remoteServer = remote;
		listener.Bind(anyInterface ? new IPEndPoint(IPAddress.Any, localPort) : new IPEndPoint(IPAddress.Loopback, localPort));
		cts = new CancellationTokenSource();
		listenTask = ListenLoop(cts.Token);
		Log($"监听 {listener.LocalEndpoint}");
	}

	internal void StartAnyPort(IPEndPoint remote)
	{
		remoteServer = remote;
		listener.BindAny();
		cts = new CancellationTokenSource();
		listenTask = ListenLoop(cts.Token);
		Log($"监听 {listener.LocalEndpoint}");
	}

	internal async Task SendToClient(byte[] data, CancellationToken ct)
	{
		if (clientEndpoint != null)
		{
			await listener.SendAsync(data, clientEndpoint, ct);
		}
	}

	private async Task ListenLoop(CancellationToken ct)
	{
		_ = 4;
		try
		{
			while (!ct.IsCancellationRequested)
			{
				byte[] array;
				IPEndPoint iPEndPoint;
				try
				{
					(array, iPEndPoint) = await listener.ReceiveAsync(ct);
				}
				catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionReset)
				{
					Log("忽略 ICMP 端口不可达（对端已关闭）");
					continue;
				}
				if (array.Length < 1)
				{
					continue;
				}
				switch (array[0])
				{
				case 1:
				case 2:
					await HandlePing(array, iPEndPoint, ct);
					continue;
				case 5:
					await HandleOpenConnectionRequest1(array, iPEndPoint, ct);
					continue;
				case 7:
					await HandleOpenConnectionRequest2(array, iPEndPoint, ct);
					continue;
				}
				if (handshakeComplete && this.OnClientDatagram != null)
				{
					await this.OnClientDatagram(array, iPEndPoint, ct);
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex3)
		{
			Log("监听异常: " + ex3.Message);
		}
	}

	private async Task HandlePing(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		if (data.Length >= 25)
		{
			long value = RakNetConstants.ReadLong(data.AsSpan(1));
			byte[] array;
			if (adoptedPongBody != null)
			{
				array = new byte[9 + adoptedPongBody.Length];
				array[0] = 28;
				RakNetConstants.WriteLong(array.AsSpan(1), value);
				Buffer.BlockCopy(adoptedPongBody, 0, array, 9, adoptedPongBody.Length);
			}
			else
			{
				string s = $"MCPE;{motd};{AdvertisedProtocol};{AdvertisedVersion};0;10;{serverGuid};CakeTools;Survival;1;{listener.LocalEndpoint.Port};";
				byte[] bytes = Encoding.UTF8.GetBytes(s);
				array = new byte[35 + bytes.Length];
				array[0] = 28;
				RakNetConstants.WriteLong(array.AsSpan(1), value);
				RakNetConstants.WriteLong(array.AsSpan(9), serverGuid);
				RakNetConstants.WriteMagic(array.AsSpan(17));
				RakNetConstants.WriteUShort(array.AsSpan(33), (ushort)bytes.Length);
				Buffer.BlockCopy(bytes, 0, array, 35, bytes.Length);
			}
			await listener.SendAsync(array, sender, ct);
		}
	}

	private async Task HandleOpenConnectionRequest1(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		if (data.Length >= 18 && RakNetConstants.IsMagic(data.AsSpan(1)))
		{
			byte protocolVersion = data[17];
			int num = data.Length + 28;
			if (num < 400)
			{
				num = 400;
			}
			if (num > 1500)
			{
				num = 1500;
			}
			mtu = num;
			if (protocolVersion != 8 && protocolVersion != 11)
			{
				byte[] array = new byte[26];
				array[0] = 25;
				RakNetConstants.WriteMagic(array.AsSpan(1));
				array[17] = 11;
				RakNetConstants.WriteLong(array.AsSpan(18), serverGuid);
				await listener.SendAsync(array, sender, ct);
				Log($"协议版本不兼容: v{protocolVersion}");
			}
			else
			{
				byte[] array2 = new byte[28];
				array2[0] = 6;
				RakNetConstants.WriteMagic(array2.AsSpan(1));
				RakNetConstants.WriteLong(array2.AsSpan(17), serverGuid);
				array2[25] = 0;
				RakNetConstants.WriteUShort(array2.AsSpan(26), (ushort)mtu);
				await listener.SendAsync(array2, sender, ct);
				Log($"客户端握手1: {sender} v{protocolVersion} MTU={mtu}");
			}
		}
	}

	private async Task HandleOpenConnectionRequest2(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		if (data.Length >= 26 && RakNetConstants.IsMagic(data.AsSpan(1)))
		{
			ushort num = RakNetConstants.ReadUShort(data.AsSpan(data.Length - 10));
			if (num >= 400 && num <= 1500)
			{
				mtu = num;
			}
			byte[] array = new byte[35];
			array[0] = 8;
			RakNetConstants.WriteMagic(array.AsSpan(1));
			RakNetConstants.WriteLong(array.AsSpan(17), serverGuid);
			RakNetConstants.WriteAddress(array.AsSpan(25), sender, out var _);
			RakNetConstants.WriteUShort(array.AsSpan(32), (ushort)mtu);
			array[34] = 0;
			clientEndpoint = sender;
			handshakeComplete = true;
			await listener.SendAsync(array, sender, ct);
			Log($"客户端握手2完成: {sender} MTU={mtu}");
			this.OnClientSessionBegin?.Invoke(sender);
		}
	}

	public async ValueTask DisposeAsync()
	{
		if (cts != null)
		{
			await cts.CancelAsync();
			if (listenTask != null)
			{
				try
				{
					await listenTask;
				}
				catch
				{
				}
			}
			cts.Dispose();
		}
		listener.Dispose();
	}

	private void Log(string msg)
	{
		this.OnLog?.Invoke("[BedrockProxy] " + msg);
	}
}
