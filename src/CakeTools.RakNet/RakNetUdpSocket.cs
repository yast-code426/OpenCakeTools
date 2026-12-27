using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools.RakNet;

internal sealed class RakNetUdpSocket : IDisposable
{
	private readonly Socket socket;

	private IPEndPoint? boundEndpoint;

	private bool disposed;

	internal IPEndPoint LocalEndpoint => boundEndpoint ?? throw new InvalidOperationException("Socket not bound.");

	internal RakNetUdpSocket()
	{
		socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
		socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: false);
		try
		{
			socket.ReceiveBufferSize = 8388608;
		}
		catch
		{
		}
		try
		{
			socket.SendBufferSize = 8388608;
		}
		catch
		{
		}
	}

	internal void Bind(IPEndPoint local)
	{
		ObjectDisposedException.ThrowIf(disposed, this);
		socket.Bind(local);
		boundEndpoint = (IPEndPoint)socket.LocalEndPoint;
	}

	internal void BindAny()
	{
		Bind(new IPEndPoint(IPAddress.Any, 0));
	}

	internal async ValueTask<(byte[] Data, IPEndPoint Remote)> ReceiveAsync(CancellationToken ct)
	{
		ObjectDisposedException.ThrowIf(disposed, this);
		byte[] buffer = new byte[2048];
		IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
		SocketReceiveFromResult socketReceiveFromResult = await socket.ReceiveFromAsync(buffer, SocketFlags.None, remoteEndPoint, ct);
		byte[] array = new byte[socketReceiveFromResult.ReceivedBytes];
		Buffer.BlockCopy(buffer, 0, array, 0, socketReceiveFromResult.ReceivedBytes);
		return (array, (IPEndPoint)socketReceiveFromResult.RemoteEndPoint);
	}

	internal async ValueTask SendAsync(ReadOnlyMemory<byte> data, IPEndPoint remote, CancellationToken ct)
	{
		ObjectDisposedException.ThrowIf(disposed, this);
		await socket.SendToAsync(data, SocketFlags.None, remote, ct);
	}

	internal void SetReceiveTimeout(int milliseconds)
	{
		socket.ReceiveTimeout = milliseconds;
	}

	internal void SetSendBufferSize(int size)
	{
		socket.SendBufferSize = size;
	}

	internal void SetReceiveBufferSize(int size)
	{
		socket.ReceiveBufferSize = size;
	}

	public void Dispose()
	{
		if (!disposed)
		{
			disposed = true;
			try
			{
				socket.Close();
			}
			catch
			{
			}
			socket.Dispose();
		}
	}
}
