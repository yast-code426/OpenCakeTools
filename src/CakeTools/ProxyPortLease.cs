using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace CakeTools;

internal sealed class ProxyPortLease : IDisposable
{
	private readonly TcpListener listener;

	internal int Port { get; }

	private ProxyPortLease(TcpListener listener, int port)
	{
		this.listener = listener;
		Port = port;
	}

	internal static ProxyPortLease Acquire(int start = 25565, IEnumerable<int>? excluded = null)
	{
		HashSet<int> hashSet = excluded?.ToHashSet() ?? new HashSet<int>();
		for (int i = start; i <= 65535; i++)
		{
			if (!hashSet.Contains(i))
			{
				TcpListener tcpListener = new TcpListener(IPAddress.Loopback, i);
				tcpListener.Server.ExclusiveAddressUse = true;
				try
				{
					tcpListener.Start();
					return new ProxyPortLease(tcpListener, i);
				}
				catch (SocketException)
				{
					tcpListener.Stop();
				}
			}
		}
		throw new WebGuiFailure("没有可用的本地代理端口，请先关闭部分代理。", 409);
	}

	internal static bool IsAvailable(int port)
	{
		TcpListener tcpListener = new TcpListener(IPAddress.Loopback, port);
		tcpListener.Server.ExclusiveAddressUse = true;
		try
		{
			tcpListener.Start();
			return true;
		}
		catch (SocketException)
		{
			return false;
		}
		finally
		{
			tcpListener.Stop();
		}
	}

	public void Dispose()
	{
		listener.Stop();
	}
}
