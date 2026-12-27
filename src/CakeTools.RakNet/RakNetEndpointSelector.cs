using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools.RakNet;

internal static class RakNetEndpointSelector
{
	internal static async Task<IPEndPoint> SelectAsync(string host, int port, CancellationToken ct)
	{
		IPAddress[] addresses;
		try
		{
			IPAddress address;
			IPAddress[] array = ((!IPAddress.TryParse(host, out address)) ? (await Dns.GetHostAddressesAsync(host, ct)) : new IPAddress[1] { address });
			addresses = array;
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			throw new AuthFailure("无法解析服务器地址: " + host);
		}
		if (addresses.Length == 0)
		{
			throw new AuthFailure("无法解析服务器地址: " + host);
		}
		IPAddress[] array2 = addresses;
		foreach (IPAddress address2 in array2)
		{
			IPEndPoint endpoint = new IPEndPoint(address2, port);
			if (await IsReachableAsync(endpoint, 3000, ct))
			{
				return endpoint;
			}
		}
		return new IPEndPoint(addresses[0], port);
	}

	internal static async Task<bool> IsReachableAsync(IPEndPoint endpoint, int timeoutMs, CancellationToken ct)
	{
		RakNetUdpSocket socket = new RakNetUdpSocket();
		try
		{
			socket.BindAny();
			RakNetSession session = new RakNetSession(socket);
			CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
			try
			{
				Task receive = Task.Run(async delegate
				{
					_ = 2;
					try
					{
						while (!linked.IsCancellationRequested)
						{
							var (data, sender) = await socket.ReceiveAsync(linked.Token);
							await session.HandleDatagram(data, sender, linked.Token);
							await session.FlushAcks(linked.Token);
						}
					}
					catch (OperationCanceledException)
					{
					}
					catch (ObjectDisposedException)
					{
					}
					catch (SocketException)
					{
					}
				}, linked.Token);
				bool result;
				try
				{
					_ = 1;
					try
					{
						await session.ConnectAsync(endpoint, 8, linked.Token);
						DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
						while (session.State != RakNetState.Connected && DateTime.UtcNow < deadline && !linked.IsCancellationRequested)
						{
							await Task.Delay(50, linked.Token);
						}
						result = session.State == RakNetState.Connected;
					}
					catch (OperationCanceledException)
					{
						result = false;
					}
				}
				finally
				{
					linked.Cancel();
					socket.Dispose();
					try
					{
						await receive;
					}
					catch
					{
					}
				}
				return result;
			}
			finally
			{
				if (linked != null)
				{
					((IDisposable)linked).Dispose();
				}
			}
		}
		finally
		{
			if (socket != null)
			{
				((IDisposable)socket).Dispose();
			}
		}
	}
}
