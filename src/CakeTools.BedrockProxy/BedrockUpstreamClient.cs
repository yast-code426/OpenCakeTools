using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.RakNet;

namespace CakeTools.BedrockProxy;

internal sealed class BedrockUpstreamClient : IAsyncDisposable
{
	private readonly RakNetUdpSocket socket = new RakNetUdpSocket();

	private readonly RakNetSession session;

	private CancellationTokenSource? cts;

	private Task? receiveTask;

	internal IPEndPoint RemoteEndpoint { get; }

	internal RakNetState State => session.State;

	internal event Action<byte[]>? OnGamePacket;

	internal event Action<string>? OnLog;

	internal BedrockUpstreamClient(IPEndPoint remote)
	{
		RemoteEndpoint = remote;
		session = new RakNetSession(socket);
		session.OnGamePacket += delegate(byte[] data)
		{
			this.OnGamePacket?.Invoke(data);
			return Task.CompletedTask;
		};
		session.OnLog += delegate(string msg)
		{
			this.OnLog?.Invoke(msg);
		};
	}

	internal async Task ConnectAsync(byte protocolVersion, CancellationToken ct)
	{
		socket.BindAny();
		cts = new CancellationTokenSource();
		CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, ct);
		await session.ConnectAsync(RemoteEndpoint, protocolVersion, linked.Token);
		receiveTask = ReceiveLoop(linked.Token);
		DateTime deadline = DateTime.UtcNow.AddSeconds(10.0);
		while (session.State != RakNetState.Connected && DateTime.UtcNow < deadline)
		{
			await Task.Delay(50, linked.Token);
		}
		if (session.State != RakNetState.Connected)
		{
			throw new InvalidOperationException("无法连接到基岩版服务器。");
		}
		Log($"已连接 {RemoteEndpoint}");
	}

	internal async Task SendGamePacket(byte[] data, CancellationToken ct)
	{
		await session.SendGamePacket(data, ct);
	}

	private async Task ReceiveLoop(CancellationToken ct)
	{
		_ = 2;
		try
		{
			while (!ct.IsCancellationRequested)
			{
				var (data, iPEndPoint) = await socket.ReceiveAsync(ct);
				if (iPEndPoint.Equals(RemoteEndpoint))
				{
					await session.HandleDatagram(data, iPEndPoint, ct);
					await session.FlushAcks(ct);
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Log("上游接收异常: " + ex2.Message);
		}
	}

	internal void Disconnect()
	{
		session.Disconnect();
	}

	public async ValueTask DisposeAsync()
	{
		if (cts != null)
		{
			await cts.CancelAsync();
			if (receiveTask != null)
			{
				try
				{
					await receiveTask;
				}
				catch
				{
				}
			}
			cts.Dispose();
		}
		socket.Dispose();
	}

	private void Log(string msg)
	{
		this.OnLog?.Invoke("[Upstream] " + msg);
	}
}
