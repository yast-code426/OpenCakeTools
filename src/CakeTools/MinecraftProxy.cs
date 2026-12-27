using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class MinecraftProxy : IAsyncDisposable
{
	private readonly TcpListener listener;

	private readonly bool allowServerResourcePacks;

	private readonly ProxyTarget target;

	private readonly Func<MinecraftProxyIdentity?>? identityProvider;

	private readonly Action<string>? progress;

	private readonly Action<ConnectionDiagnostic>? diagnostic;

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private readonly HashSet<Task> clients = new HashSet<Task>();

	private readonly SemaphoreSlim loginSession = new SemaphoreSlim(1, 1);

	private Task? loop;

	internal int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

	private void Emit(ConnectionDiagnostic value)
	{
		try
		{
			diagnostic?.Invoke(value);
		}
		catch
		{
		}
	}

	internal MinecraftProxy(ProxyTarget target, int port = 25565, Func<MinecraftProxyIdentity?>? identityProvider = null, Action<string>? progress = null, Action<ConnectionDiagnostic>? diagnostic = null, bool allowServerResourcePacks = true)
	{
		this.allowServerResourcePacks = allowServerResourcePacks;
		this.target = target;
		this.identityProvider = identityProvider;
		this.progress = progress;
		this.diagnostic = diagnostic;
		listener = new TcpListener(IPAddress.Loopback, port);
	}

	internal void Start()
	{
		listener.Start(32);
		loop = Accept();
	}

	private async Task Accept()
	{
		try
		{
			while (!stop.IsCancellationRequested)
			{
				TcpClient tcpClient = await listener.AcceptTcpClientAsync(stop.Token);
				lock (clients)
				{
					clients.RemoveWhere((Task t) => t.IsCompleted);
					if (clients.Count >= 32)
					{
						tcpClient.Dispose();
					}
					else
					{
						clients.Add(Handle(tcpClient));
					}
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
	}

	private async Task Handle(TcpClient client)
	{
		Stopwatch elapsed;
		string correlation;
		string stage;
		int intention;
		int? protocol;
		using (client)
		{
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
			timeout.CancelAfter(TimeSpan.FromSeconds(55.0));
			bool ownsLoginSession = false;
			MinecraftProxyIdentity scopedIdentity = null;
			elapsed = Stopwatch.StartNew();
			correlation = Guid.NewGuid().ToString("N");
			stage = "handshake";
			intention = 0;
			protocol = null;
			bool accepted = false;
			bool disconnectSent = false;
			int downstreamCompression = -1;
			Stream downstream = null;
			try
			{
				try
				{
					downstream = client.GetStream();
					(int Protocol, int Intention) hello = MinecraftWire.ReadHandshake(await MinecraftWire.ReadPacket(downstream, 1024, timeout.Token));
					intention = hello.Intention;
					protocol = hello.Protocol;
					stage = ((intention == 1) ? "status" : "login-start");
					if (hello.Intention == 1)
					{
						using (TcpClient upstreamClient = new TcpClient())
						{
							await upstreamClient.ConnectAsync(target.Host, target.Port, timeout.Token);
							NetworkStream upstream = upstreamClient.GetStream();
							await MinecraftWire.WritePacket(upstream, MinecraftWire.Handshake(hello.Protocol, target, 1), timeout.Token);
							byte[] array = await MinecraftWire.ReadPacket(downstream, 1, timeout.Token);
							if (array.Length != 1 || array[0] != 0)
							{
								throw new FormatException("Invalid status request.");
							}
							await MinecraftWire.WritePacket(upstream, array, timeout.Token);
							byte[] array2 = await MinecraftWire.ReadPacket(upstream, 1048576, timeout.Token);
							int position = 0;
							if (MinecraftWire.VarInt(array2, ref position) != 0)
							{
								throw new FormatException("Invalid status response.");
							}
							MinecraftWire.String(array2, ref position, 32767);
							if (position != array2.Length)
							{
								throw new FormatException("Trailing status data.");
							}
							await MinecraftWire.WritePacket(downstream, array2, timeout.Token);
							byte[] array3 = await MinecraftWire.ReadPacket(downstream, 9, timeout.Token);
							if (array3.Length != 9 || array3[0] != 1)
							{
								throw new FormatException("Invalid ping.");
							}
							await MinecraftWire.WritePacket(upstream, array3, timeout.Token);
							byte[] array4 = await MinecraftWire.ReadPacket(upstream, 9, timeout.Token);
							if (array4.Length != 9 || array4[0] != 1)
							{
								throw new FormatException("Invalid pong.");
							}
							await MinecraftWire.WritePacket(downstream, array4, timeout.Token);
							Event("status.success", "success", "服务器状态查询成功。");
						}
						return;
					}
					if (!allowServerResourcePacks)
					{
						MinecraftResourcePackMapping.For(hello.Protocol);
					}
					MinecraftWire.RequireLoginProtocol(hello.Protocol);
					MinecraftWire.ReadLoginStart(await MinecraftWire.ReadPacket(downstream, 32768, timeout.Token), hello.Protocol);
					MinecraftProxyIdentity identity = identityProvider?.Invoke();
					MinecraftUpstreamLogin upstream2;
					SemaphoreSlim upstreamWrites;
					if (identity != null)
					{
						if (identity.ReleaseAuthentication != null)
						{
							if (!loginSession.Wait(0))
							{
								throw new AuthFailure("当前账号角色已有客户端连接，请先断开旧连接。");
							}
							ownsLoginSession = true;
							scopedIdentity = identity;
						}
						progress?.Invoke("收到原版客户端连接，正在连接目标服务器…");
						stage = "upstream-login";
						upstream2 = await MinecraftUpstreamLogin.Connect(target, identity.RoleName, identity.RoleUuid, identity.Authenticate, timeout.Token, progress, hello.Protocol);
						try
						{
							if (upstream2.CompressionThreshold >= 0)
							{
								await MinecraftWire.WritePacket(downstream, MinecraftLoginRelay.SetCompression(upstream2.CompressionThreshold), timeout.Token);
								downstreamCompression = upstream2.CompressionThreshold;
								progress?.Invoke($"登录压缩已同步：protocol={hello.Protocol}, threshold={downstreamCompression}。");
							}
							timeout.CancelAfter(Timeout.InfiniteTimeSpan);
							CancellationTokenSource relayStop = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
							try
							{
								upstreamWrites = new SemaphoreSlim(1, 1);
								try
								{
									MinecraftResourcePackRelay resourcePackRelay = (allowServerResourcePacks ? null : new MinecraftResourcePackRelay(hello.Protocol));
									Task upload = ((resourcePackRelay == null) ? downstream.CopyToAsync(upstream2.Transport, relayStop.Token) : resourcePackRelay.Relay(downstream, upstream2.Transport, clientbound: false, () => Volatile.Read(in downstreamCompression), relayStop.Token, WriteUpstream));
									stage = "login-result";
									Task download = MinecraftLoginRelay.Download(upstream2.Transport, downstream, progress ?? ((Action<string>)delegate
									{
									}), relayStop.Token, async delegate
									{
										accepted = true;
										Event("login.accepted", "success", "服务器已接受登录。");
										stage = "configuration-play";
										if (identity.ReleaseAuthentication != null)
										{
											await identity.ReleaseAuthentication();
										}
									}, hello.Protocol, delegate(string reason)
									{
										Event("login.disconnect", "rejected", reason);
									}, upstream2.CompressionThreshold, delegate(int threshold)
									{
										Volatile.Write(ref downstreamCompression, threshold);
									}, (resourcePackRelay == null) ? null : ((Func<int, Task>)((int compression) => resourcePackRelay.Relay(upstream2.Transport, downstream, clientbound: true, () => compression, relayStop.Token, null, DeclineResourcePack))));
									Task completed = await Task.WhenAny(upload, download);
									try
									{
										await completed;
										if (completed == upload && !accepted && !download.IsCompleted)
										{
											throw new EndOfStreamException();
										}
									}
									catch (Exception ex) when (((Func<bool>)delegate
									{
										// Could not convert BlockContainer to single expression
										bool flag = !accepted && completed == download;
										if (flag)
										{
											flag = ((ex is IOException || ex is SocketException || ex is FormatException || ex is DecoderFallbackException || ex is CryptographicException) ? true : false);
										}
										return flag;
									}).Invoke())
									{
										ConnectionDiagnostic connectionDiagnostic = ConnectionDiagnostic.Failure(ex, stage, intention, protocol, correlation, elapsed.Elapsed, stop.IsCancellationRequested);
										await MinecraftWire.WritePacket(downstream, MinecraftLoginRelay.Encode(MinecraftWire.LoginDisconnect(connectionDiagnostic.SafeMessage), downstreamCompression), timeout.Token);
										disconnectSent = true;
										throw;
									}
									finally
									{
										relayStop.Cancel();
										try
										{
											await Task.WhenAll(upload, download);
										}
										catch (Exception) when (relayStop.IsCancellationRequested)
										{
										}
									}
								}
								finally
								{
									if (upstreamWrites != null)
									{
										((IDisposable)upstreamWrites).Dispose();
									}
								}
							}
							finally
							{
								if (relayStop != null)
								{
									((IDisposable)relayStop).Dispose();
								}
							}
						}
						finally
						{
							if (upstream2 != null)
							{
								await upstream2.DisposeAsync();
							}
						}
						return;
					}
					throw new AuthFailure("Cake Tools：当前没有可用的认证会话，请先启动代理并选择服务器角色。");
					async Task DeclineResourcePack(byte[] packet, int compression, CancellationToken relayToken)
					{
						byte[] array5 = MinecraftLoginRelay.Encode(packet, compression);
						using MemoryStream frame = new MemoryStream();
						MinecraftWire.VarInt(frame, array5.Length);
						frame.Write(array5);
						await WriteUpstream(frame.ToArray(), relayToken);
					}
					async Task WriteUpstream(byte[] wire, CancellationToken relayToken)
					{
						await upstreamWrites.WaitAsync(relayToken);
						try
						{
							await upstream2.Transport.WriteAsync(wire, relayToken);
						}
						finally
						{
							upstreamWrites.Release();
						}
					}
				}
				catch (AuthFailure error)
				{
					ConnectionDiagnostic connectionDiagnostic2 = ConnectionDiagnostic.Failure(error, stage, intention, protocol, correlation, elapsed.Elapsed, stop.IsCancellationRequested);
					Emit(connectionDiagnostic2);
					if (intention == 2)
					{
						progress?.Invoke(connectionDiagnostic2.SafeMessage);
					}
					try
					{
						if (intention == 2 && !accepted && !disconnectSent && downstream != null)
						{
							await MinecraftWire.WritePacket(downstream, MinecraftLoginRelay.Encode(MinecraftWire.LoginDisconnect(connectionDiagnostic2.SafeMessage), downstreamCompression), timeout.Token);
						}
					}
					catch (Exception ex3) when (((ex3 is IOException || ex3 is SocketException || ex3 is OperationCanceledException || ex3 is InvalidOperationException) ? 1 : 0) != 0)
					{
					}
					goto end_IL_0181;
				}
				catch (Exception ex4) when (((ex4 is IOException || ex4 is SocketException || ex4 is OperationCanceledException || ex4 is FormatException || ex4 is DecoderFallbackException || ex4 is CryptographicException) ? 1 : 0) != 0)
				{
					ConnectionDiagnostic connectionDiagnostic3 = ConnectionDiagnostic.Failure(ex4, stage, intention, protocol, correlation, elapsed.Elapsed, stop.IsCancellationRequested);
					Emit(connectionDiagnostic3);
					if (intention == 2)
					{
						progress?.Invoke(connectionDiagnostic3.SafeMessage);
					}
					try
					{
						if (intention == 2 && !accepted && !disconnectSent && downstream != null)
						{
							await MinecraftWire.WritePacket(downstream, MinecraftLoginRelay.Encode(MinecraftWire.LoginDisconnect(connectionDiagnostic3.SafeMessage), downstreamCompression), timeout.Token);
						}
					}
					catch (Exception ex5) when (((ex5 is IOException || ex5 is SocketException || ex5 is OperationCanceledException || ex5 is InvalidOperationException) ? 1 : 0) != 0)
					{
					}
					goto end_IL_0181;
				}
				end_IL_0181:;
			}
			finally
			{
				if (ownsLoginSession)
				{
					try
					{
						if (scopedIdentity?.ReleaseAuthentication != null)
						{
							await scopedIdentity.ReleaseAuthentication();
						}
					}
					finally
					{
						loginSession.Release();
					}
				}
			}
		}
		void Event(string code, string category, string message)
		{
			Emit(new ConnectionDiagnostic(code, stage, intention, protocol, category, SafeReason.Sanitize(message), correlation, elapsed.Elapsed));
		}
	}

	public async ValueTask DisposeAsync()
	{
		stop.Cancel();
		listener.Stop();
		if (loop != null)
		{
			await loop;
		}
		Task[] tasks;
		lock (clients)
		{
			tasks = clients.ToArray();
		}
		await Task.WhenAll(tasks);
		stop.Dispose();
	}
}
