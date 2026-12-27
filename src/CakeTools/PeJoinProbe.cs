using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;
using CakeTools.BedrockProxy;
using CakeTools.RakNet;

namespace CakeTools;

internal static class PeJoinProbe
{
	private static readonly StringBuilder Journal = new StringBuilder();

	private static readonly object Gate = new object();

	private static void Log(string message)
	{
		string value = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
		lock (Gate)
		{
			Journal.AppendLine(value);
		}
		Console.WriteLine(value);
	}

	internal static async Task<int> RunAsync(string outputPath, string serverId, string mode, string? accountId)
	{
		using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromMinutes(string.Equals(mode, "serve", StringComparison.OrdinalIgnoreCase) ? 60 : 2));
		CancellationToken ct = deadline.Token;
		try
		{
			Log("PE 进服探针: mode=" + mode + " serverId=" + serverId);
			if (string.Equals(mode, "mock", StringComparison.OrdinalIgnoreCase))
			{
				bool num = await RunMockAsync(ct);
				Log(num ? "结果: 网关 mock 链路成功（收到 StartGame）" : "结果: mock 链路失败");
				return (!num) ? 2 : 0;
			}
			if (string.Equals(mode, "raknet", StringComparison.OrdinalIgnoreCase))
			{
				bool num2 = await RakNetProbeAsync(ParseHostPort(serverId), ct);
				Log(num2 ? "结果: RakNet 握手成功" : "结果: RakNet 握手失败");
				return (!num2) ? 2 : 0;
			}
			var (platformAuth, session) = await LoginAsync(accountId, ct);
			Log("平台登录成功: userId=" + session.UserId);
			PeGameLaunch launcher = new PeGameLaunch(platformAuth, new BedrockProxyManager(), null, useG79: true);
			launcher.OnLog += delegate(string msg)
			{
				Log(msg);
			};
			IPEndPoint endpoint = await ResolveEndpointAsync(platformAuth, session, serverId, ct);
			Log($"目标服务器: {endpoint}");
			BedrockAuthData bedrockAuthData = await launcher.ObtainBedrockAuthAsync(serverId, session, ct);
			Log((bedrockAuthData == null) ? "基岩认证失败: 无签名链" : $"基岩认证成功: chainLen={bedrockAuthData.SignedChainJson?.Length}");
			if (string.Equals(mode, "serve", StringComparison.OrdinalIgnoreCase))
			{
				BedrockGateway gateway = new BedrockGateway(endpoint, null, (CancellationToken token) => launcher.ObtainBedrockAuthAsync(serverId, session, token), allowLan: true);
				gateway.OnLog += delegate(string msg)
				{
					Log(msg);
				};
				await gateway.StartAsync(19150, ct);
				Log($"网关已就绪: {gateway.LocalEndpoint} -> {endpoint}（等待客户端接入）");
				try
				{
					await Task.Delay(-1, ct);
				}
				catch (OperationCanceledException)
				{
				}
				await gateway.DisposeAsync();
				Log("网关已停止");
				return 0;
			}
			bool flag = ((!string.Equals(mode, "gateway", StringComparison.OrdinalIgnoreCase)) ? (await RunUpstreamAsync(endpoint, bedrockAuthData, ct)) : (await RunGatewayAsync(endpoint, bedrockAuthData, ct)));
			Log(flag ? "结果: 成功进入服务器（收到 StartGame）" : "结果: 失败（未收到 StartGame）");
			return (!flag) ? 2 : 0;
		}
		catch (Exception ex2)
		{
			Log("探针异常: " + ex2.GetType().Name + ": " + ex2.Message);
			return 1;
		}
		finally
		{
			try
			{
				File.WriteAllText(outputPath, Journal.ToString());
			}
			catch
			{
			}
		}
	}

	private static async Task<(PlatformAuth Platform, PlatformSession Session)> LoginAsync(string? accountId, CancellationToken ct)
	{
		StoredAccount[] source = new WindowsAccountStore().Load();
		StoredAccount storedAccount = ((accountId == null) ? source.FirstOrDefault((StoredAccount a) => a.Provider == "email" && a.Login != null) : source.FirstOrDefault((StoredAccount a) => a.Id == accountId || a.Identifier == accountId)) ?? throw new InvalidOperationException("没有可用账号（需要 email + 保存的密码）。");
		Log($"使用账号: {storedAccount.Name} / {storedAccount.Provider} / {storedAccount.Identifier}");
		HttpClient http = new HttpClient(new NetworkLoggingHandler(new HttpClientHandler()));
		(PlatformAuth Platform, PlatformSession Session) result;
		await using (ChannelLoginFlow flow = new ChannelLoginFlow())
		{
			ChannelLoginStep channelLoginStep = await flow.Begin(storedAccount.Provider, storedAccount.Identifier, storedAccount.Login.Password, ct);
			if (channelLoginStep.Session == null)
			{
				throw new InvalidOperationException("渠道登录需要额外验证: " + channelLoginStep.Challenge?.Kind + " " + channelLoginStep.Challenge?.Message);
			}
			PlatformAuth platform = new PlatformAuth(http);
			result = (Platform: platform, Session: await platform.Login(channelLoginStep.Session, ct));
		}
		return result;
	}

	private static async Task<IPEndPoint> ResolveEndpointAsync(PlatformAuth platform, PlatformSession session, string serverId, CancellationToken ct)
	{
		string address;
		try
		{
			address = await new G79PeNetworkApi(new HttpClient(new NetworkLoggingHandler(new HttpClientHandler()))).GetServerAddressAsync(session, serverId, ct);
			Log("g79 地址: " + address);
		}
		catch (Exception ex)
		{
			Log("g79 地址查询失败: " + ex.Message);
			address = await platform.GetPeServerAddress(session, serverId, ct);
			Log("x19 地址: " + address);
		}
		int num = address.LastIndexOf(':');
		string host = address.Substring(0, num);
		int port = int.Parse(address.Substring(num + 1));
		IPAddress[] addresses = await Dns.GetHostAddressesAsync(host, ct);
		if (IPAddress.TryParse(host, out IPAddress address2))
		{
			return new IPEndPoint(address2, port);
		}
		IPAddress[] array = addresses;
		foreach (IPAddress address3 in array)
		{
			IPEndPoint endpoint = new IPEndPoint(address3, port);
			Log($"尝试上游节点 {endpoint} ...");
			if (await RakNetProbeAsync(endpoint, ct, 3))
			{
				Log($"上游节点可用: {endpoint}");
				return endpoint;
			}
		}
		Log("所有上游节点 RakNet 均未握手，使用第一个地址");
		return new IPEndPoint(addresses[0], port);
	}

	private static async Task<bool> RunUpstreamAsync(IPEndPoint endpoint, BedrockAuthData? auth, CancellationToken ct)
	{
		Log("=== 直连上游 ===");
		return await SpeakBedrockAsync(endpoint, auth, 8, ct);
	}

	private static IPEndPoint ParseHostPort(string value)
	{
		int num = value.LastIndexOf(':');
		string text = ((num < 0) ? value : value.Substring(0, num));
		int port = ((num < 0) ? 19132 : int.Parse(value.Substring(num + 1)));
		if (!IPAddress.TryParse(text, out IPAddress address))
		{
			return new IPEndPoint(Dns.GetHostAddresses(text)[0], port);
		}
		return new IPEndPoint(address, port);
	}

	private static async Task<bool> RakNetProbeAsync(IPEndPoint endpoint, CancellationToken ct, int timeoutSeconds = 12)
	{
		RakNetUdpSocket socket = new RakNetUdpSocket();
		try
		{
			socket.BindAny();
			RakNetSession session = new RakNetSession(socket);
			session.OnLog += delegate(string msg)
			{
				Log("[raknet] " + msg);
			};
			Task receive = Task.Run(async delegate
			{
				_ = 2;
				try
				{
					while (!ct.IsCancellationRequested)
					{
						var (array, sender) = await socket.ReceiveAsync(ct);
						Log($"数据报 {array.Length} 字节 id=0x{((array.Length != 0) ? array[0] : 0):X2}");
						await session.HandleDatagram(array, sender, ct);
						await session.FlushAcks(ct);
					}
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception ex2)
				{
					Log("接收异常: " + ex2.GetType().Name + ": " + ex2.Message);
				}
			}, ct);
			await session.ConnectAsync(endpoint, 8, ct);
			DateTime deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
			while (session.State != RakNetState.Connected && DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
			{
				await Task.Delay(50, ct);
			}
			Log($"RakNet 状态: {session.State}");
			socket.Dispose();
			try
			{
				await receive;
			}
			catch
			{
			}
			return session.State == RakNetState.Connected;
		}
		finally
		{
			if (socket != null)
			{
				((IDisposable)socket).Dispose();
			}
		}
	}

	private static async Task<bool> RunMockAsync(CancellationToken ct)
	{
		Log("=== mock 上游 + 网关 + 软件 Bedrock 客户端 ===");
		bool result;
		await using (MockBedrockUpstream mock = new MockBedrockUpstream())
		{
			mock.OnLog += delegate(string msg)
			{
				Log(msg);
			};
			mock.Start();
			Log($"mock 上游: {mock.Endpoint}");
			bool flag;
			await using (BedrockGateway gateway = new BedrockGateway(mock.Endpoint, null))
			{
				gateway.OnLog += delegate(string msg)
				{
					Log(msg);
				};
				await gateway.StartAsync(0, ct);
				await Task.Delay(300, ct);
				Log($"网关监听: {gateway.LocalEndpoint}");
				flag = await SpeakBedrockAsync(gateway.LocalEndpoint, null, 8, ct);
			}
			result = flag;
		}
		return result;
	}

	private static async Task<bool> RunGatewayAsync(IPEndPoint upstream, BedrockAuthData? auth, CancellationToken ct)
	{
		Log("=== 经 BedrockGateway ===");
		bool result;
		await using (BedrockGateway gateway = new BedrockGateway(upstream, auth))
		{
			gateway.OnLog += delegate(string msg)
			{
				Log(msg);
			};
			await gateway.StartAsync(0, ct);
			await Task.Delay(500, ct);
			Log($"网关监听: {gateway.LocalEndpoint}");
			result = await SpeakBedrockAsync(gateway.LocalEndpoint, null, 8, ct);
		}
		return result;
	}

	private static async Task<bool> SpeakBedrockAsync(IPEndPoint endpoint, BedrockAuthData? auth, byte raknetProtocol, CancellationToken ct)
	{
		RakNetUdpSocket socket = new RakNetUdpSocket();
		try
		{
			socket.BindAny();
			BedrockEncryption encryption = new BedrockEncryption();
			BedrockPacketCodec codec = new BedrockPacketCodec(encryption);
			BedrockLoginSequence login = new BedrockLoginSequence(codec, encryption, auth)
			{
				ServerAddress = endpoint.ToString()
			};
			login.OnLog += delegate(string msg)
			{
				Log("[login] " + msg);
			};
			RakNetSession session = new RakNetSession(socket);
			session.OnLog += delegate(string msg)
			{
				Log("[raknet] " + msg);
			};
			TaskCompletionSource<bool> joined = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			session.OnGamePacket += async delegate(byte[] raw)
			{
				BedrockPacket[] array;
				try
				{
					array = codec.Decode(raw);
				}
				catch (Exception ex)
				{
					Log($"!! 解码失败 {ex.GetType().Name}: {ex.Message} ({raw.Length} 字节)");
					return;
				}
				BedrockPacket[] array2 = array;
				for (int i = 0; i < array2.Length; i++)
				{
					BedrockPacket packet = array2[i];
					Log($"收到 {packet.Name} (0x{packet.Id:X2}) {packet.Payload.Length} 字节");
					if (packet.Id == 11)
					{
						login.HandleStartGame(packet);
						joined.TrySetResult(result: true);
					}
					else
					{
						int id = packet.Id;
						if (((uint)(id - 2) <= 1u || (uint)(id - 5) <= 2u || id == 143) ? true : false)
						{
							login.ProcessPacket(packet, out byte[] response);
							if (response != null)
							{
								Log($"→ 发送 {response.Length} 字节");
								await session.SendGamePacket(response, ct);
							}
						}
					}
				}
			};
			Task receive = Task.Run(async delegate
			{
				_ = 2;
				try
				{
					while (!ct.IsCancellationRequested)
					{
						var (data, sender) = await socket.ReceiveAsync(ct);
						await session.HandleDatagram(data, sender, ct);
						await session.FlushAcks(ct);
					}
				}
				catch (OperationCanceledException)
				{
				}
				catch (Exception ex2)
				{
					Log("接收循环异常: " + ex2.GetType().Name + ": " + ex2.Message);
				}
			}, ct);
			await session.ConnectAsync(endpoint, raknetProtocol, ct);
			DateTime deadline = DateTime.UtcNow.AddSeconds(15.0);
			while (session.State != RakNetState.Connected && DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
			{
				await Task.Delay(50, ct);
			}
			if (session.State != RakNetState.Connected)
			{
				Log($"RakNet 未连接（state={session.State}）");
				return false;
			}
			Log("RakNet 已连接，发送 RequestNetworkSettings");
			await session.SendGamePacket(login.BuildRequestNetworkSettings(898), ct);
			bool ok = await Task.WhenAny(joined.Task, Task.Delay(TimeSpan.FromSeconds(40.0), ct)) == joined.Task && joined.Task.Result;
			if (ok)
			{
				Log("已收到 StartGame");
			}
			socket.Dispose();
			try
			{
				await receive;
			}
			catch
			{
			}
			return ok;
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
