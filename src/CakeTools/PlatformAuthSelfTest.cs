using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class PlatformAuthSelfTest
{
	private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handle) : HttpMessageHandler()
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			return handle(request);
		}
	}

	private const string Discovery = "{\"CoreServerUrl\":\"https://test-auth.netease.com:8443/\",\"ApiGatewayUrl\":\"https://test-api.netease.com/\",\"AuthServerUrl\":\"https://test-auth.netease.com/authserver.list\"}";

	private const string AuthServers = "[{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"test\"},{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"duplicate\"}]";

	private const string Challenge = "{\"code\":0,\"entity\":{\"aid\":123,\"otp_token\":\"fake-otp-token\",\"open_otp\":1,\"otp\":0,\"lock_time\":-1}}";

	private const string Success = "{\"code\":0,\"entity\":{\"aid\":123,\"entity_id\":\"fake-platform-user\",\"token\":\"fake-platform-token\",\"sdkuid\":\"fake-channel-user\"}}";

	private const string EncryptedSuccess = "e3Rlc3QtdmVjdG9yLUlWfSOfPnVyg10STJNxRCuoCLFtlJqTSP0/Piq9F4oG+4Ay5sXcRkpxYkGObXk2ClJuuQO6WQPZsPsGYZEJDNmsyfIUNJZ/Yc8lKwQvXrRylIZA9yhdRipK60GArvySp84ujSPgIWgeKABY5Sy+fUIdEUgijoavJvu2xW/Nv/v9yZvOX9KfNbOvX1zI3RsIYGcWwAI=";

	private static readonly ChannelSession Channel = new ChannelSession("{\"sessionid\":\"fake-channel-token\",\"udid\":\"fake-device\"}", "fake-channel-user", "netease", DateTimeOffset.UnixEpoch);

	private static HttpResponseMessage Json(string text, HttpStatusCode status = HttpStatusCode.OK)
	{
		return new HttpResponseMessage(status)
		{
			Content = new StringContent(text)
		};
	}

	private static void Check(bool condition, string message)
	{
		if (!condition)
		{
			throw new Exception("Platform auth: " + message);
		}
	}

	private static async Task MustFail(Func<Task> action, string expected)
	{
		try
		{
			await action();
		}
		catch (AuthFailure authFailure)
		{
			Check(authFailure.Message.Contains(expected, StringComparison.Ordinal), "wrong rejection reason: " + authFailure.Message);
			Check(!authFailure.Message.Contains("fake-platform-token") && !authFailure.Message.Contains("fake-channel-token"), "failure leaks credentials");
			return;
		}
		throw new Exception("Platform auth: rejected response accepted: " + expected);
	}

	internal static async Task Run()
	{
		Check(X19HttpCodec.Decrypt(Convert.FromBase64String("e3Rlc3QtdmVjdG9yLUlWfSOfPnVyg10STJNxRCuoCLFtlJqTSP0/Piq9F4oG+4Ay5sXcRkpxYkGObXk2ClJuuQO6WQPZsPsGYZEJDNmsyfIUNJZ/Yc8lKwQvXrRylIZA9yhdRipK60GArvySp84ujSPgIWgeKABY5Sy+fUIdEUgijoavJvu2xW/Nv/v9yZvOX9KfNbOvX1zI3RsIYGcWwAI=")) == "{\"code\":0,\"entity\":{\"aid\":123,\"entity_id\":\"fake-platform-user\",\"token\":\"fake-platform-token\",\"sdkuid\":\"fake-channel-user\"}}", "independent encrypted response fixture");
		int[] array = new int[5] { 0, 16, 32, 34, 48 };
		foreach (int length in array)
		{
			await MustFail(() => Task.FromResult(X19HttpCodec.Decrypt(new byte[length])), "长度无效");
		}
		int count = 0;
		using HttpClient client = new HttpClient(new Handler(async delegate(HttpRequestMessage request)
		{
			int num2 = count + 1;
			count = num2;
			if (count == 1)
			{
				Check(request.Method == HttpMethod.Get && request.RequestUri.AbsoluteUri == "https://x19.update.netease.com/serverlist/release.json", "node discovery endpoint");
				return Json("{\"CoreServerUrl\":\"https://test-auth.netease.com:8443/\",\"ApiGatewayUrl\":\"https://test-api.netease.com/\",\"AuthServerUrl\":\"https://test-auth.netease.com/authserver.list\"}");
			}
			if (count == 2)
			{
				Check(request.Method == HttpMethod.Get && request.RequestUri.AbsoluteUri == "https://test-auth.netease.com/authserver.list", "native auth server list endpoint");
				return new HttpResponseMessage(HttpStatusCode.OK)
				{
					Content = new StringContent("[{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"test\"},{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"duplicate\"}]")
				};
			}
			Check(request.Method == HttpMethod.Post && request.RequestUri.Host == "test-auth.netease.com" && request.RequestUri.Port == 8443, "authentication follows discovered HTTPS node");
			Check(request.Headers.Authorization == null && !request.Headers.Contains("user-token"), "login must not reuse an old platform credential");
			byte[] array4 = await request.Content.ReadAsByteArrayAsync();
			if (count == 3)
			{
				Check(request.RequestUri.AbsolutePath == "/login-otp", "first platform stage");
				Check(request.Content.Headers.ContentType == null, "login-otp preserves the captured missing Content-Type");
				Check(JsonNode.Parse(array4)?["sauth_json"]?.ToString() == Channel.Sauth, "real channel credential forwarded without replacement");
				return Json("{\"code\":0,\"entity\":{\"aid\":123,\"otp_token\":\"fake-otp-token\",\"open_otp\":1,\"otp\":0,\"lock_time\":-1}}");
			}
			Check(count == 4 && request.RequestUri.AbsolutePath == "/authentication-otp", "second platform stage");
			Check(array4.Length > 33 && (array4.Length - 17) % 16 == 0, "second request has encrypted wire framing");
			JsonNode jsonNode = JsonNode.Parse(X19HttpCodec.Decrypt(array4));
			Check(jsonNode?["aid"]?.ToString() == "123" && jsonNode?["otp_token"]?.ToString() == "fake-otp-token", "authentication uses the current OTP challenge");
			Check(jsonNode?["sdkuid"]?.ToString() == Channel.UserId && jsonNode?["sauth_json"]?.ToString() == Channel.Sauth, "authentication retains configured channel identity");
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new ByteArrayContent(Convert.FromBase64String("e3Rlc3QtdmVjdG9yLUlWfSOfPnVyg10STJNxRCuoCLFtlJqTSP0/Piq9F4oG+4Ay5sXcRkpxYkGObXk2ClJuuQO6WQPZsPsGYZEJDNmsyfIUNJZ/Yc8lKwQvXrRylIZA9yhdRipK60GArvySp84ujSPgIWgeKABY5Sy+fUIdEUgijoavJvu2xW/Nv/v9yZvOX9KfNbOvX1zI3RsIYGcWwAI="))
			};
		}));
		PlatformSession session = await new PlatformAuth(client).Login(Channel, CancellationToken.None);
		Check(count == 4 && session.UserId == "fake-platform-user" && session.Aid == "123" && session.Token == "fake-platform-token", "successful OTP challenge and encrypted authentication response");
		Check(session.AuthServers.Count == 1 && session.AuthServers[0].Port == 10801, "native auth server list parsing and duplicate elimination");
		Check(!session.ToString().Contains(session.Token), "session diagnostic redaction");
		int stage = 1;
		while (stage <= 4)
		{
			int calls = 0;
			HttpClient rejected = new HttpClient(new Handler(delegate
			{
				int num2 = calls + 1;
				calls = num2;
				return Task.FromResult((calls == stage) ? Json("{\"token\":\"fake-platform-token\"}", HttpStatusCode.Unauthorized) : Json((calls == 1) ? "{\"CoreServerUrl\":\"https://test-auth.netease.com:8443/\",\"ApiGatewayUrl\":\"https://test-api.netease.com/\",\"AuthServerUrl\":\"https://test-auth.netease.com/authserver.list\"}" : ((calls == 2) ? "[{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"test\"},{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"duplicate\"}]" : "{\"code\":0,\"entity\":{\"aid\":123,\"otp_token\":\"fake-otp-token\",\"open_otp\":1,\"otp\":0,\"lock_time\":-1}}")));
			}));
			try
			{
				await MustFail(() => new PlatformAuth(rejected).Login(Channel, CancellationToken.None), "HTTP 401");
				Check(calls == stage, "continued after HTTP stage failure");
			}
			finally
			{
				if (rejected != null)
				{
					((IDisposable)rejected).Dispose();
				}
			}
			int num = stage + 1;
			stage = num;
		}
		(string, string)[] array2 = new(string, string)[4]
		{
			("{\"code\":0,\"entity\":{\"aid\":123,\"otp_token\":\"fake-otp-token\",\"open_otp\":1,\"otp\":0,\"lock_time\":-1}}".Replace("\"otp\":0", "\"otp\":1"), "额外 OTP"),
			("{\"code\":0,\"entity\":{\"aid\":123,\"otp_token\":\"fake-otp-token\",\"open_otp\":1,\"otp\":0,\"lock_time\":-1}}".Replace("\"lock_time\":-1", "\"lock_time\":120"), "锁定状态"),
			("{\"code\":403,\"entity\":{}}", "code=403"),
			("{\"code\":0,\"entity\":{\"aid\":123}}", "otp_token")
		};
		for (int i = 0; i < array2.Length; i++)
		{
			(string, string) tuple = array2[i];
			string body = tuple.Item1;
			string item = tuple.Item2;
			int calls2 = 0;
			HttpClient gated = new HttpClient(new Handler(delegate
			{
				int num2 = calls2 + 1;
				calls2 = num2;
				return Task.FromResult(Json((calls2 == 1) ? "{\"CoreServerUrl\":\"https://test-auth.netease.com:8443/\",\"ApiGatewayUrl\":\"https://test-api.netease.com/\",\"AuthServerUrl\":\"https://test-auth.netease.com/authserver.list\"}" : ((calls2 == 2) ? "[{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"test\"},{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"duplicate\"}]" : body)));
			}));
			try
			{
				await MustFail(() => new PlatformAuth(gated).Login(Channel, CancellationToken.None), item);
				Check(calls2 == 3, "OTP gate allowed final authentication");
			}
			finally
			{
				if (gated != null)
				{
					((IDisposable)gated).Dispose();
				}
			}
		}
		array2 = new(string, string)[4]
		{
			("{\"code\":0,\"entity\":{\"aid\":123,\"entity_id\":\"fake-platform-user\",\"token\":\"fake-platform-token\",\"sdkuid\":\"fake-channel-user\"}}".Replace("\"aid\":123", "\"aid\":456"), "账号与本次预验证不一致"),
			("{\"code\":0,\"entity\":{\"aid\":123,\"entity_id\":\"fake-platform-user\",\"token\":\"fake-platform-token\",\"sdkuid\":\"fake-channel-user\"}}".Replace("\"fake-platform-token\"", "\"\""), "token"),
			("{\"code\":403,\"message\":\"fake-platform-token\"}", "code=403"),
			("{\"code\":0,\"entity\":null}", "缺少 entity")
		};
		for (int i = 0; i < array2.Length; i++)
		{
			(string, string) tuple = array2[i];
			string body2 = tuple.Item1;
			string item2 = tuple.Item2;
			int calls3 = 0;
			HttpClient invalid = new HttpClient(new Handler(delegate
			{
				int num2 = calls3 + 1;
				calls3 = num2;
				return Task.FromResult(Json((calls3 == 1) ? "{\"CoreServerUrl\":\"https://test-auth.netease.com:8443/\",\"ApiGatewayUrl\":\"https://test-api.netease.com/\",\"AuthServerUrl\":\"https://test-auth.netease.com/authserver.list\"}" : ((calls3 == 2) ? "[{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"test\"},{\"IP\":\"192.0.2.10\",\"Port\":10801,\"ServerType\":\"duplicate\"}]" : ((calls3 == 3) ? "{\"code\":0,\"entity\":{\"aid\":123,\"otp_token\":\"fake-otp-token\",\"open_otp\":1,\"otp\":0,\"lock_time\":-1}}" : body2))));
			}));
			try
			{
				await MustFail(() => new PlatformAuth(invalid).Login(Channel, CancellationToken.None), item2);
				Check(calls3 == 4, "unexpected retry of rejected authentication");
			}
			finally
			{
				if (invalid != null)
				{
					((IDisposable)invalid).Dispose();
				}
			}
		}
		string[] array3 = new string[4] { "http://test-auth.netease.com/", "https://netease.com.evil.invalid/", "https://test-auth.netease.com/other", "https://user@test-auth.netease.com/" };
		foreach (string address in array3)
		{
			int calls4 = 0;
			HttpClient invalid2 = new HttpClient(new Handler(delegate
			{
				int num2 = calls4 + 1;
				calls4 = num2;
				return Task.FromResult(Json(new JsonObject
				{
					["CoreServerUrl"] = address,
					["ApiGatewayUrl"] = "https://test-api.netease.com/",
					["AuthServerUrl"] = "https://test-auth.netease.com/authserver.list"
				}.ToJsonString()));
			}));
			try
			{
				await MustFail(() => new PlatformAuth(invalid2).Login(Channel, CancellationToken.None), "认证地址无效");
				Check(calls4 == 1, "credentials sent to invalid discovered endpoint");
			}
			finally
			{
				if (invalid2 != null)
				{
					((IDisposable)invalid2).Dispose();
				}
			}
		}
		await CheckRoles(session);
		await CheckServerRoleScope(session);
		await CheckLocalContract(session);
	}

	private static async Task CheckServerRoleScope(PlatformSession session)
	{
		int calls = 0;
		bool returnForeignRole = false;
		using HttpClient client = new HttpClient(new Handler(async delegate(HttpRequestMessage request)
		{
			int num2 = calls + 1;
			calls = num2;
			Check(JsonNode.Parse(await request.Content.ReadAsStringAsync())["game_id"].ToString() == "1234567890123456789", "explicit server gameid forwarded");
			JsonObject jsonObject = Role(session, 1);
			if (!returnForeignRole)
			{
				jsonObject["game_id"] = "1234567890123456789";
			}
			return Json(new JsonObject
			{
				["code"] = 0,
				["total"] = 1,
				["entities"] = new JsonArray(jsonObject)
			}.ToJsonString());
		}));
		PlatformAuth api = new PlatformAuth(client);
		Check((await api.ListRoles(session, "1234567890123456789", CancellationToken.None)).Single().GameId == "1234567890123456789", "selected server role retained");
		returnForeignRole = true;
		await MustFail(() => api.ListRoles(session, "1234567890123456789", CancellationToken.None), "不属于当前账号或游戏");
		int before = calls;
		string[] array = new string[5] { "", "0", "-1", "abc", "18446744073709551616" };
		foreach (string invalid in array)
		{
			await MustFail(() => api.ListRoles(session, invalid, CancellationToken.None), "gameid");
		}
		Check(calls == before, "invalid gameid rejected before network");
	}

	private static JsonObject Role(PlatformSession session, int id)
	{
		return new JsonObject
		{
			["entity_id"] = id.ToString(),
			["name"] = "Test" + id,
			["game_id"] = "4681661234761148225",
			["game_type"] = 2,
			["user_id"] = session.UserId,
			["create_time"] = 0,
			["expire_time"] = 0
		};
	}

	private static async Task CheckRoles(PlatformSession session)
	{
		int requests = 0;
		using HttpClient client = new HttpClient(new Handler(async delegate(HttpRequestMessage request)
		{
			int num2 = requests + 1;
			requests = num2;
			Check(request.RequestUri.Host == "test-api.netease.com" && request.RequestUri.AbsolutePath == "/game-character/query/user-game-characters", "role query destination");
			Check(request.Headers.GetValues("user-id").Single() == session.UserId, "role account binding");
			JsonNode jsonNode = JsonNode.Parse(await request.Content.ReadAsStringAsync());
			int value = jsonNode["offset"].GetValue<int>();
			Check(value == (requests - 1) * 10 && jsonNode["length"].GetValue<int>() == 10, "role pagination offsets");
			Check(jsonNode["user_id"].ToString() == session.UserId, "role query identity");
			JsonArray jsonArray = new JsonArray();
			for (int i = value; i < Math.Min(value + 10, 11); i++)
			{
				jsonArray.Add((JsonNode?)Role(session, i + 1));
			}
			return Json(new JsonObject
			{
				["code"] = 0,
				["total"] = 11,
				["entities"] = jsonArray
			}.ToJsonString());
		}));
		IReadOnlyList<GameRole> readOnlyList = await new PlatformAuth(client).ListRoles(session, CancellationToken.None);
		int condition;
		if (requests == 2 && readOnlyList.Count == 11)
		{
			condition = ((readOnlyList[readOnlyList.Count - 1].EntityId == "11") ? 1 : 0);
		}
		else
		{
			condition = 0;
		}
		Check((byte)condition != 0, "complete multi-page role list");
		string[] array = new string[6] { "empty", "malformed", "foreign", "duplicate", "overflow", "changing" };
		foreach (string scenario in array)
		{
			int calls = 0;
			HttpClient invalid = new HttpClient(new Handler(delegate
			{
				int num2 = calls + 1;
				calls = num2;
				JsonArray jsonArray = new JsonArray();
				int num3 = ((!(scenario == "overflow")) ? 1 : 201);
				switch (scenario)
				{
				case "malformed":
					jsonArray.Add(JsonValue.Create("invalid-role"));
					break;
				case "foreign":
				{
					JsonObject jsonObject = Role(session, 1);
					jsonObject["user_id"] = "other-account";
					jsonArray.Add((JsonNode?)jsonObject);
					break;
				}
				case "duplicate":
					num3 = 2;
					jsonArray.Add((JsonNode?)Role(session, 1));
					jsonArray.Add((JsonNode?)Role(session, 1));
					break;
				case "changing":
					num3 = ((calls == 1) ? 2 : 3);
					jsonArray.Add(Role(session, calls));
					break;
				default:
					jsonArray.Add((JsonNode?)Role(session, 1));
					break;
				case "empty":
					break;
				}
				return Task.FromResult(Json(new JsonObject
				{
					["code"] = 0,
					["total"] = num3,
					["entities"] = jsonArray
				}.ToJsonString()));
			}));
			try
			{
				string expected = scenario switch
				{
					"empty" => "提前结束", 
					"malformed" => "格式无效", 
					"foreign" => "不属于", 
					"duplicate" => "重复", 
					_ => "分页数量", 
				};
				await MustFail(() => new PlatformAuth(invalid).ListRoles(session, CancellationToken.None), expected);
				Check(calls == ((!(scenario == "changing")) ? 1 : 2), "invalid role pages must stop immediately");
			}
			finally
			{
				if (invalid != null)
				{
					((IDisposable)invalid).Dispose();
				}
			}
		}
	}

	private static async Task CheckLocalContract(PlatformSession platform)
	{
		await using LocalService server = new LocalService(Channel, platform);
		server.Start();
		using HttpClient http = new HttpClient(new HttpClientHandler
		{
			UseProxy = false
		})
		{
			Timeout = TimeSpan.FromSeconds(10.0)
		};
		string address = $"http://127.0.0.1:{server.Port}";
		string text = await http.GetStringAsync(address + "/health");
		JsonNode? jsonNode = JsonNode.Parse(text);
		Check(jsonNode != null && jsonNode["platformTokenReady"]?.GetValue<bool>() == true && !text.Contains(platform.Token), "health exposes readiness without credentials");
		string?[] array = new string[2] { null, "wrong-secret" };
		foreach (string text2 in array)
		{
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, address + "/v1/platform-session");
			if (text2 != null)
			{
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", text2);
			}
			using HttpResponseMessage response = await http.SendAsync(request);
			bool flag = response.StatusCode == HttpStatusCode.Unauthorized;
			if (flag)
			{
				flag = !(await response.Content.ReadAsStringAsync()).Contains(platform.Token);
			}
			Check(flag, "platform credentials exposed without valid local authorization");
		}
		using HttpRequestMessage authorized = new HttpRequestMessage(HttpMethod.Get, address + "/v1/platform-session");
		authorized.Headers.Authorization = new AuthenticationHeaderValue("Bearer", server.Secret);
		using HttpResponseMessage reply = await http.SendAsync(authorized);
		JsonNode jsonNode2 = JsonNode.Parse(await reply.Content.ReadAsStringAsync());
		Check(reply.IsSuccessStatusCode && jsonNode2?["kind"]?.ToString() == "platform_session" && jsonNode2?["entity_id"]?.ToString() == platform.UserId && jsonNode2?["token"]?.ToString() == platform.Token, "authorized platform session contract");
		Check(jsonNode2 != null && jsonNode2["nativeLauncherCompatible"]?.GetValue<bool>() == false, "HTTP session must not claim native protocol compatibility");
		Check(reply.Headers.CacheControl?.NoStore ?? false, "credential response must not be cached");
		using HttpRequestMessage origin = new HttpRequestMessage(HttpMethod.Get, address + "/v1/platform-session");
		origin.Headers.Authorization = new AuthenticationHeaderValue("Bearer", server.Secret);
		origin.Headers.Add("Origin", "https://example.invalid");
		using HttpResponseMessage rejected = await http.SendAsync(origin);
		bool flag = rejected.StatusCode == HttpStatusCode.Forbidden;
		if (flag)
		{
			flag = !(await rejected.Content.ReadAsStringAsync()).Contains(platform.Token);
		}
		Check(flag, "browser-origin platform access");
		await using LocalService unavailable = new LocalService(Channel);
		unavailable.Start();
		using HttpRequestMessage missing = new HttpRequestMessage(HttpMethod.Get, $"http://127.0.0.1:{unavailable.Port}/v1/platform-session");
		missing.Headers.Authorization = new AuthenticationHeaderValue("Bearer", unavailable.Secret);
		using HttpResponseMessage httpResponseMessage = await http.SendAsync(missing);
		Check(httpResponseMessage.StatusCode == HttpStatusCode.ServiceUnavailable, "channel credentials cannot stand in for missing platform credentials");
	}
}
