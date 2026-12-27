using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class TcpRelayProxy : IWebProxy, IAsyncDisposable
{
	private readonly TcpListener listener;

	private readonly CancellationTokenSource stop;

	private readonly HashSet<Task> clients;

	private Task? loop;

	private long connections;

	private long bytes;

	internal int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

	public TcpRelayProxy(ProxyTarget target, int port, Action<string>? progress = null)
	{
		_003Ctarget_003EP = target;
		_003Cprogress_003EP = progress;
		listener = new TcpListener(IPAddress.Loopback, port);
		stop = new CancellationTokenSource();
		clients = new HashSet<Task>();
		base._002Ector();
	}

	public void Start()
	{
		listener.Start(32);
		loop = AcceptAsync();
		_003Cprogress_003EP?.Invoke($"网络重定向中继已监听 127.0.0.1:{Port} → {_003Ctarget_003EP.Host}:{_003Ctarget_003EP.Port}（未注入任何 DLL）。");
	}

	private async Task AcceptAsync()
	{
		try
		{
			while (!stop.IsCancellationRequested)
			{
				TcpClient downstream = await listener.AcceptTcpClientAsync(stop.Token).ConfigureAwait(continueOnCapturedContext: false);
				lock (clients)
				{
					clients.RemoveWhere((Task task) => task.IsCompleted);
					clients.Add(HandleAsync(downstream));
				}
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
		catch (Exception ex4)
		{
			_003Cprogress_003EP?.Invoke("网络重定向中继异常：" + ex4.Message);
		}
	}

	private async Task HandleAsync(TcpClient downstream)
	{
		using (downstream)
		{
			TcpClient upstream = null;
			try
			{
				downstream.NoDelay = true;
				upstream = new TcpClient
				{
					NoDelay = true
				};
				using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
				deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
				await upstream.ConnectAsync(_003Ctarget_003EP.Host, _003Ctarget_003EP.Port, deadline.Token).ConfigureAwait(continueOnCapturedContext: false);
				long value = Interlocked.Increment(ref connections);
				_003Cprogress_003EP?.Invoke($"中继连接 #{value}：{downstream.Client.RemoteEndPoint} → {_003Ctarget_003EP.Host}:{_003Ctarget_003EP.Port}。");
				using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
				Task upload = PumpAsync(downstream.GetStream(), upstream.GetStream(), linked.Token);
				Task download = PumpAsync(upstream.GetStream(), downstream.GetStream(), linked.Token);
				await Task.WhenAny(upload, download).ConfigureAwait(continueOnCapturedContext: false);
				linked.Cancel();
				try
				{
					await Task.WhenAll(upload, download).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is SocketException || ex is OperationCanceledException) ? 1 : 0) != 0)
			{
				_003Cprogress_003EP?.Invoke("中继连接结束：" + ex.Message);
			}
			finally
			{
				try
				{
					upstream?.Dispose();
				}
				catch
				{
				}
			}
		}
	}

	private async Task PumpAsync(NetworkStream from, NetworkStream to, CancellationToken token)
	{
		byte[] buffer = new byte[65536];
		try
		{
			while (true)
			{
				int read = await from.ReadAsync(buffer, token).ConfigureAwait(continueOnCapturedContext: false);
				if (read <= 0)
				{
					break;
				}
				await to.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(continueOnCapturedContext: false);
				Interlocked.Add(ref bytes, read);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is ObjectDisposedException || ex is OperationCanceledException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			try
			{
				to.TryWriteEmptyShutdown();
			}
			catch
			{
			}
		}
	}

	public async ValueTask DisposeAsync()
	{
		stop.Cancel();
		try
		{
			listener.Stop();
		}
		catch
		{
		}
		if (loop != null)
		{
			try
			{
				await loop.ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
			}
		}
		Task[] tasks;
		lock (clients)
		{
			tasks = clients.ToArray();
		}
		try
		{
			await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(3.0)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
		_003Cprogress_003EP?.Invoke($"网络重定向中继已停止（连接 {Interlocked.Read(in connections)} 次，{Interlocked.Read(in bytes)} 字节）。");
		stop.Dispose();
	}
}
