using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;
using CakeTools.BedrockProxy;
using CakeTools.RakNet;

namespace CakeTools;

internal sealed class PeGameLaunch
{
	private sealed record G79Credentials(string UserId, string Token, string? DisplayName);

	private readonly PlatformAuth platformAuth;

	private readonly BedrockProxyManager proxyManager;

	private readonly Func<string, CancellationToken, Task<YggdrasilOptions>>? yggdrasilOptions;

	private readonly bool useG79;

	private readonly HttpClient http;

	internal static BedrockGateway? ActiveGateway;

	private static readonly string AuthLogPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "j2b-bridge-debug.log");

	private static readonly ConcurrentQueue<string> AuthLogQueue = new ConcurrentQueue<string>();

	private static int AuthLogPending;

	private static int AuthLogWriterStarted;

	internal event Action<string>? OnLog;

	internal PeGameLaunch(PlatformAuth platformAuth, BedrockProxyManager proxyManager, Func<string, CancellationToken, Task<YggdrasilOptions>>? yggdrasilOptions = null, bool useG79 = false, HttpClient? http = null)
	{
		this.platformAuth = platformAuth;
		this.proxyManager = proxyManager;
		this.yggdrasilOptions = yggdrasilOptions;
		this.useG79 = useG79;
		this.http = http ?? new HttpClient(new NetworkLoggingHandler(new HttpClientHandler()));
	}

	internal async Task<PeProxyInstance> LaunchAsync(PlatformSession session, PeProxyRequest request, CancellationToken ct)
	{
		Log($"开始 PE 启动流程: serverId={request.ServerId} g79={useG79}");
		string text;
		if (useG79)
		{
			G79PeNetworkApi g79 = new G79PeNetworkApi(http);
			PeServerDetail peServerDetail = await g79.GetServerDetailAsync(session, request.ServerId, ct);
			_ = peServerDetail.Name;
			if (peServerDetail.Versions.Length != 0)
			{
				_ = peServerDetail.Versions[0];
			}
			Log("服务器: " + peServerDetail.Name + " (g79)");
			text = await g79.GetServerAddressAsync(session, request.ServerId, ct);
			Log("服务器地址: " + text + " (g79)");
		}
		else
		{
			PeServerDetail peServerDetail2 = await platformAuth.GetPeServerDetail(session, request.ServerId, ct);
			_ = peServerDetail2.Name;
			if (peServerDetail2.Versions.Length != 0)
			{
				_ = peServerDetail2.Versions[0];
			}
			Log("服务器: " + peServerDetail2.Name + " (x19)");
			text = await platformAuth.GetPeServerAddress(session, request.ServerId, ct);
			Log("服务器地址: " + text + " (x19)");
		}
		IPEndPoint endpoint = await ParseEndpointAsync(text, ct);
		if (request.BedrockGateway)
		{
			Log("创建 Bedrock 网关（供 ViaBedrock/ViaProxy 连接）");
			string serverId = request.ServerId;
			BedrockGateway gateway = new BedrockGateway(endpoint, null, (CancellationToken token) => ObtainBedrockAuthAsync(serverId, session, token), request.AllowLan);
			gateway.OnLog += Log;
			await gateway.StartAsync(request.BedrockGatewayPort, ct);
			ActiveGateway = gateway;
			Log($"Bedrock 网关已就绪: {gateway.LocalEndpoint} -> {endpoint}");
			return new PeProxyInstance(Guid.NewGuid().ToString("N"), "bedrock-gateway", gateway.LocalEndpoint.ToString(), endpoint.ToString(), HasClient: false, null, null, MitmEnabled: false, AllowLan: true, DateTimeOffset.Now, null);
		}
		PeProxyInstance peProxyInstance;
		if (request.JavaBridge)
		{
			Log("创建 Java-Bedrock 桥接代理");
			BedrockAuthData authData = await ObtainBedrockAuth(session, request, ct);
			peProxyInstance = await proxyManager.CreateProxyWithJavaBridgeAsync(endpoint, request, ct, authData);
		}
		else
		{
			Log($"创建代理: MITM={request.MitmEnabled}");
			peProxyInstance = await proxyManager.CreateProxyAsync(endpoint, request, ct);
		}
		Log("代理已就绪: " + peProxyInstance.ListenEndpoint);
		return peProxyInstance;
	}

	private static void AuthLog(string msg)
	{
		if (Interlocked.Increment(ref AuthLogPending) > 50000)
		{
			Interlocked.Decrement(ref AuthLogPending);
			return;
		}
		AuthLogQueue.Enqueue($"[{DateTime.Now:HH:mm:ss.fff}] [PeAuth] {msg}");
		if (Interlocked.CompareExchange(ref AuthLogWriterStarted, 1, 0) == 0)
		{
			Task.Run((Func<Task?>)AuthLogWriterLoop);
		}
	}

	private static async Task AuthLogWriterLoop()
	{
		StringBuilder buffer = new StringBuilder();
		while (true)
		{
			await Task.Delay(200).ConfigureAwait(continueOnCapturedContext: false);
			int i;
			for (i = 0; i < 2000; i++)
			{
				if (!AuthLogQueue.TryDequeue(out string result))
				{
					break;
				}
				buffer.AppendLine(result);
				Interlocked.Decrement(ref AuthLogPending);
			}
			if (i != 0)
			{
				try
				{
					Directory.CreateDirectory(Path.GetDirectoryName(AuthLogPath));
					File.AppendAllText(AuthLogPath, buffer.ToString());
				}
				catch
				{
				}
				buffer.Clear();
			}
		}
	}

	private async Task<string?> GetPeDisplayNameAsync(string userId, string token, CancellationToken ct)
	{
		_ = 1;
		try
		{
			string text = G79Auth.ApiGatewayUrl ?? G79Auth.CoreServerUrl ?? "";
			if (string.IsNullOrEmpty(text))
			{
				return null;
			}
			string value = G79Auth.DynamicToken("/pe-user-detail/get", "{}", token);
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, text + "/pe-user-detail/get");
			request.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
			request.Headers.TryAddWithoutValidation("user-id", userId);
			request.Headers.TryAddWithoutValidation("user-token", value);
			request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
			using HttpResponseMessage response = await http.SendAsync(request, ct);
			string json = await response.Content.ReadAsStringAsync(ct);
			if (!response.IsSuccessStatusCode)
			{
				return null;
			}
			string text2 = (JsonNode.Parse(json) as JsonObject)?["entity"]?["name"]?.ToString();
			AuthLog("pe-user-detail name=" + text2);
			return string.IsNullOrWhiteSpace(text2) ? null : text2;
		}
		catch (Exception ex)
		{
			AuthLog("pe-user-detail failed: " + ex.Message);
			return null;
		}
	}

	private async Task<G79Credentials> ObtainG79Credentials(string channelSauth, string coreUrl, CancellationToken ct)
	{
		AuthLog("Step 1: uni_sauth to get access_token...");
		JsonObject jsonObject = (JsonNode.Parse(channelSauth) as JsonObject) ?? throw new AuthFailure("ChannelSauth 格式无效");
		jsonObject.TryAdd("gameid", "x19");
		jsonObject.TryAdd("platform", "ad");
		jsonObject.TryAdd("app_channel", jsonObject["login_channel"]?.ToString() ?? "netease");
		jsonObject.TryAdd("client_login_sn", (jsonObject["login_channel"]?.ToString() ?? "netease") + "_Gen");
		jsonObject.TryAdd("udid", Guid.NewGuid().ToString("N").Substring(0, 16));
		AuthLog("uni_sauth payload fields: " + string.Join(",", jsonObject.Select<KeyValuePair<string, JsonNode>, string>((KeyValuePair<string, JsonNode> x) => x.Key)));
		using HttpRequestMessage sauthReq = new HttpRequestMessage(HttpMethod.Post, "https://mgbsdk.matrix.netease.com/x19/sdk/uni_sauth");
		sauthReq.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		sauthReq.Content = new StringContent(jsonObject.ToJsonString(), Encoding.UTF8, "application/json");
		using HttpResponseMessage sauthResp = await http.SendAsync(sauthReq, ct);
		string text = await sauthResp.Content.ReadAsStringAsync(ct);
		AuthLog($"uni_sauth: {sauthResp.StatusCode} body={text.Substring(0, Math.Min(300, text.Length))}");
		if (!sauthResp.IsSuccessStatusCode)
		{
			throw new AuthFailure($"uni_sauth HTTP {sauthResp.StatusCode}");
		}
		JsonObject jsonObject2 = JsonNode.Parse(text) as JsonObject;
		if (jsonObject2?["code"]?.ToString() != "200")
		{
			throw new AuthFailure($"uni_sauth code={jsonObject2?["code"]}");
		}
		string text2 = jsonObject2["sdkuid"]?.ToString() ?? "";
		string text3 = jsonObject2["unisdk_login_json"]?.ToString();
		string text4 = "";
		if (!string.IsNullOrEmpty(text3))
		{
			try
			{
				text4 = (JsonNode.Parse(Convert.FromBase64String(text3)) as JsonObject)?["access_token"]?.ToString() ?? "";
			}
			catch
			{
			}
		}
		AuthLog("Got sdkuid=" + text2 + " accessToken=" + ((text4.Length > 0) ? (text4.Substring(0, Math.Min(20, text4.Length)) + "...") : "empty"));
		AuthLog("Step 2: pe-authentication (using ChannelSauth as sauth_json)...");
		string text5 = Guid.NewGuid().ToString();
		JsonObject jsonObject3 = JsonNode.Parse(channelSauth) as JsonObject;
		string text6 = $"3.10.5.301327{"393dfdf6f78831f80a7e6aa305b21227"}3.10.16.302017{"741daafcbdbee57ee1526cee9a8c4e142b3e7ca013bb30a74d822579860c042b"}{text5}";
		string text7 = AuthSign.CountSignBase64(text6);
		AuthLog($"Sign computed: {text7} (message len={text6.Length})");
		JsonObject jsonObject4 = new JsonObject
		{
			["engine_version"] = "3.10.5.301327",
			["extra_param"] = "extra",
			["message"] = text6,
			["patch_version"] = "3.10.16.302017",
			["pay_channel"] = "dashen_cloudgame",
			["sa_data"] = new JsonObject
			{
				["app_channel"] = "netease",
				["app_ver"] = "3.10.16.302017",
				["core_num"] = "4",
				["cpu_digit"] = "64",
				["cpu_hz"] = "3200000",
				["cpu_name"] = "placeholder",
				["device_height"] = "1920",
				["device_model"] = "CakeTools Bridge",
				["device_width"] = "1080",
				["disk"] = "",
				["emulator"] = 0,
				["first_udid"] = Guid.NewGuid().ToString("N").Substring(0, 16),
				["is_guest"] = 0,
				["launcher_type"] = "PE_C++",
				["mac_addr"] = "02:00:00:00:00:00",
				["network"] = "CHANNEL_UNKNOW",
				["os_name"] = "android",
				["os_ver"] = "12",
				["ram"] = "4131274752",
				["rom"] = "134208294912",
				["root"] = false,
				["sdk_ver"] = "5.16.0",
				["start_type"] = "default",
				["tdid"] = "",
				["udid"] = jsonObject3?["udid"]?.ToString() ?? Guid.NewGuid().ToString("N").Substring(0, 16)
			}.ToJsonString(),
			["sauth_json"] = jsonObject3?.DeepClone() ?? new JsonObject(),
			["seed"] = text5,
			["sign"] = text7
		};
		string content = Convert.ToHexString(G79Auth.Encrypt(Encoding.UTF8.GetBytes(jsonObject4.ToJsonString(new JsonSerializerOptions
		{
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		})))).ToLowerInvariant();
		using HttpRequestMessage peReq = new HttpRequestMessage(HttpMethod.Post, coreUrl + "/pe-authentication");
		peReq.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		peReq.Content = new StringContent(content, Encoding.UTF8);
		peReq.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		using HttpResponseMessage peResp = await http.SendAsync(peReq, ct);
		string text8 = await peResp.Content.ReadAsStringAsync(ct);
		if (!peResp.IsSuccessStatusCode)
		{
			throw new AuthFailure($"pe-authentication HTTP {peResp.StatusCode}: {text8.Substring(0, Math.Min(200, text8.Length))}");
		}
		string text9 = G79Auth.Decrypt(Convert.FromHexString(text8.Trim().Trim('"')));
		AuthLog("pe-authentication response: " + text9.Substring(0, Math.Min(300, text9.Length)));
		JsonObject jsonObject5 = JsonNode.Parse(text9) as JsonObject;
		string entityId = jsonObject5?["entity"]?["entity_id"]?.ToString() ?? jsonObject5?["entity_id"]?.ToString() ?? "";
		string token = jsonObject5?["entity"]?["token"]?.ToString() ?? jsonObject5?["token"]?.ToString() ?? "";
		if (string.IsNullOrEmpty(entityId) || string.IsNullOrEmpty(token))
		{
			throw new AuthFailure("pe-authentication 未返回 entity_id/token");
		}
		return new G79Credentials(entityId, token, await GetPeDisplayNameAsync(entityId, token, ct));
	}

	private static string Md5Hex(string input)
	{
		return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
	}

	private async Task<BedrockAuthData?> ObtainBedrockAuth(PlatformSession session, PeProxyRequest request, CancellationToken ct)
	{
		return await ObtainBedrockAuthAsync(request.ServerId, session, ct);
	}

	internal async Task<BedrockAuthData?> ObtainBedrockAuthAsync(string serverId, PlatformSession session, CancellationToken ct)
	{
		AuthLog($"ObtainBedrockAuth: serverId={serverId} useG79={useG79} userId={session.UserId}");
		try
		{
			(ECDiffieHellman, byte[]) tuple = BedrockEncryption.GenerateKeyPair();
			ECDiffieHellman keyPair = tuple.Item1;
			byte[] publicKeyDer = tuple.Item2;
			string clientKeyBase64 = Convert.ToBase64String(publicKeyDer);
			string displayName = session.SelectedRole?.Name ?? "CakeTools";
			Log("获取基岩认证: serverId=" + serverId + " user=" + session.UserId);
			await G79Auth.EnsureServersAsync(http, ct);
			string coreUrl = G79Auth.CoreServerUrl ?? G79Auth.ApiGatewayUrl ?? "";
			AuthLog($"Servers: core={coreUrl} hasSauth={!string.IsNullOrEmpty(session.ChannelSauth)}");
			string authUserId = session.UserId;
			string authToken = session.Token;
			if (!string.IsNullOrEmpty(session.ChannelSauth))
			{
				try
				{
					G79Credentials g79Credentials = await ObtainG79Credentials(session.ChannelSauth, coreUrl, ct);
					authUserId = g79Credentials.UserId;
					authToken = g79Credentials.Token;
					if (!string.IsNullOrEmpty(g79Credentials.DisplayName))
					{
						displayName = g79Credentials.DisplayName;
					}
					AuthLog("Using G79 credentials: userId=" + authUserId + " displayName=" + displayName);
				}
				catch (Exception ex)
				{
					AuthLog("G79 credentials failed: " + ex.GetType().Name + ": " + ex.Message);
				}
			}
			string text = G79Auth.ApiGatewayUrl ?? "";
			string[] array = new string[2] { text, coreUrl };
			foreach (string baseUrl in array)
			{
				if (string.IsNullOrEmpty(baseUrl))
				{
					continue;
				}
				try
				{
					AuthLog("Session init: pe-user-login-after @ " + baseUrl + "...");
					string value = G79Auth.DynamicToken("/pe-user-login-after", "{\"client_type\": \"cocos\"}", authToken);
					using (HttpRequestMessage loginReq = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/pe-user-login-after"))
					{
						loginReq.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
						loginReq.Headers.TryAddWithoutValidation("user-id", authUserId);
						loginReq.Headers.TryAddWithoutValidation("user-token", value);
						loginReq.Content = new StringContent("{\"client_type\": \"cocos\"}", Encoding.UTF8, "application/json");
						using HttpResponseMessage loginResp = await http.SendAsync(loginReq, ct);
						string text2 = await loginResp.Content.ReadAsStringAsync(ct);
						AuthLog($"pe-user-login-after@{baseUrl}: {loginResp.StatusCode} body={text2.Substring(0, Math.Min(2000, text2.Length))}");
						if (loginResp.IsSuccessStatusCode)
						{
							break;
						}
					}
					continue;
				}
				catch (Exception ex2)
				{
					AuthLog("pe-user-login-after@" + baseUrl + " failed: " + ex2.Message);
					continue;
				}
			}
			string text3 = G79Auth.AuthServerUrl ?? "";
			string authPayload = G79Auth.BuildPeNetworkGameAuthV2(serverId, clientKeyBase64, displayName, authUserId);
			AuthLog("authv2 payload: " + authPayload);
			(string, string?)[] array2 = new(string, string)[2]
			{
				(coreUrl, text3),
				(text3, null)
			};
			for (int i = 0; i < array2.Length; i++)
			{
				var (baseUrl, text4) = array2[i];
				if (!string.IsNullOrEmpty(baseUrl))
				{
					try
					{
						AuthLog($"PE authv2 @ {baseUrl} host={text4 ?? "-"} userId={authUserId}");
						string text5 = await G79Auth.SendPeAuthV2Async(http, baseUrl, text4, authPayload, authUserId, authToken, ct);
						AuthLog($"AUTH SUCCESS: chainLen={text5.Length} fields={G79Auth.DescribeJson(text5)}");
						Log($"基岩认证成功: chainLen={text5.Length}");
						return new BedrockAuthData(keyPair, publicKeyDer, text5, displayName);
					}
					catch (Exception ex3)
					{
						AuthLog($"AUTH @ {baseUrl} FAILED: {ex3.GetType().Name}: {ex3.Message}");
					}
				}
			}
			AuthLog("All auth attempts failed");
			Log("基岩认证失败: 所有尝试均失败，使用未签名链");
			return null;
		}
		catch (Exception ex4)
		{
			AuthLog("AUTH FATAL: " + ex4.GetType().Name + ": " + ex4.Message);
			Log("基岩认证失败: " + ex4.Message);
			return null;
		}
	}

	private static async Task<IPEndPoint> ParseEndpointAsync(string address, CancellationToken ct)
	{
		if (address.StartsWith('['))
		{
			int num = address.IndexOf(']');
			if (num < 0)
			{
				throw new AuthFailure("服务器地址格式无效。");
			}
			string text = address.Substring(1, num - 1);
			int port = int.Parse(address.Substring(num + 2));
			if (IPAddress.TryParse(text, out IPAddress address2))
			{
				return new IPEndPoint(address2, port);
			}
			return await RakNetEndpointSelector.SelectAsync(text, port, ct);
		}
		int num2 = address.LastIndexOf(':');
		if (num2 < 0)
		{
			throw new AuthFailure("服务器地址缺少端口。");
		}
		string text2 = address.Substring(0, num2);
		int port2 = int.Parse(address.Substring(num2 + 1));
		if (IPAddress.TryParse(text2, out IPAddress address3))
		{
			return new IPEndPoint(address3, port2);
		}
		return await RakNetEndpointSelector.SelectAsync(text2, port2, ct);
	}

	private void Log(string msg)
	{
		this.OnLog?.Invoke("[PeLaunch] " + msg);
		AuthLog(msg);
	}
}
