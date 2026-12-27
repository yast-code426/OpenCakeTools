using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class PlatformAuth(HttpClient http)
{
	internal const string CapturedVersion = "1.15.30.18895";

	private const string DiscoveryUrl = "https://x19.update.netease.com/serverlist/release.json";

	internal async Task<IReadOnlyList<NetworkGame>> ListNetworkGames(PlatformSession session, CancellationToken ct)
	{
		List<NetworkGame> games = new List<NetworkGame>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		int offset = 0;
		while (offset < 2000)
		{
			JsonObject jsonObject = await PostGateway(session, "/item/query/available", new JsonObject
			{
				["available_mc_versions"] = new JsonArray(),
				["item_type"] = 1,
				["length"] = 20,
				["offset"] = offset,
				["master_type_id"] = "2",
				["secondary_type_id"] = ""
			}, ct);
			RequireApiSuccess(jsonObject, "网络游戏列表");
			if (!(jsonObject["entities"] is JsonArray { Count: <=20 } jsonArray))
			{
				throw new AuthFailure("服务器列表格式无效。");
			}
			int num = 0;
			foreach (JsonNode item in jsonArray)
			{
				if (!(item is JsonObject jsonObject2))
				{
					throw new AuthFailure("服务器条目格式无效。");
				}
				string text = Required(jsonObject2, "entity_id", "服务器列表");
				string name = Required(jsonObject2, "name", "服务器列表");
				if (!ulong.TryParse(text, out var result) || result == 0L)
				{
					throw new AuthFailure("服务器 gameid 无效。");
				}
				if (seen.Add(text))
				{
					games.Add(new NetworkGame(text, name, jsonObject2["online_count"]?.ToString() ?? "—", jsonObject2["brief_summary"]?.ToString() ?? ""));
					num++;
				}
			}
			offset += jsonArray.Count;
			if (jsonArray.Count < 20)
			{
				return games;
			}
			if (int.TryParse(jsonObject["total"]?.ToString(), out var result2) && offset >= result2)
			{
				return games;
			}
			if (num == 0)
			{
				throw new AuthFailure("服务器列表分页重复，请刷新重试。");
			}
		}
		throw new AuthFailure("服务器列表超出分页上限，未将不完整列表当作全部服务器。");
	}

	internal async Task<Uri?> NetworkGameArtwork(PlatformSession session, NetworkGame game, CancellationToken ct)
	{
		JsonObject jsonObject = SuccessEntity(await PostGateway(session, "/item-details/get_v2", new JsonObject { ["item_id"] = game.Id }, ct), "服务器详情");
		JsonNode jsonNode = jsonObject["entity_id"];
		if (jsonNode != null && jsonNode.ToString() != game.Id)
		{
			throw new AuthFailure("服务器详情不匹配。");
		}
		if (!(jsonObject["brief_image_urls"] is JsonArray source))
		{
			return null;
		}
		foreach (JsonNode item in source.Take(8))
		{
			if (Uri.TryCreate(item?.ToString(), UriKind.Absolute, out Uri result) && result.Scheme == "https")
			{
				return result;
			}
		}
		return null;
	}

	internal async Task<NetworkGameAddress> ResolveNetworkGame(PlatformSession session, NetworkGame game, CancellationToken ct)
	{
		JsonObject detail = SuccessEntity(await PostGateway(session, "/item-details/get_v2", new JsonObject { ["item_id"] = game.Id }, ct), "服务器详情");
		JsonNode jsonNode = detail["entity_id"];
		if (jsonNode != null && jsonNode.ToString() != game.Id)
		{
			throw new AuthFailure("服务器详情与所选 gameid 不一致。");
		}
		string[] versions = ((detail["mc_version_list"] is JsonArray source) ? (from v in source.OfType<JsonObject>()
			select v["name"]?.ToString() ?? "" into v
			where v.Length > 0
			select v).Distinct().ToArray() : Array.Empty<string>());
		JsonObject jsonObject = SuccessEntity(await PostGateway(session, "/item-address/get", new JsonObject { ["item_id"] = game.Id }, ct), "服务器地址");
		string text = Required(jsonObject, "ip", "服务器地址");
		if (!ushort.TryParse(jsonObject["port"]?.ToString(), out var result) || result == 0)
		{
			throw new AuthFailure("服务器返回的端口无效。");
		}
		string value = (text.Contains(':') ? $"[{text}]:{result}" : $"{text}:{result}");
		int? gameType = null;
		if (detail["game_type"] != null)
		{
			if (!int.TryParse(detail["game_type"].ToString(), out var result2) || result2 < 0)
			{
				throw new AuthFailure("服务器详情中的 GameType 无效。");
			}
			gameType = result2;
		}
		return new NetworkGameAddress(game, ProxyTarget.Parse(value), versions)
		{
			GameType = gameType
		};
	}

	internal async Task<IReadOnlyList<PeServer>> ListPeNetworkServers(PlatformSession session, string? keyword, CancellationToken ct)
	{
		List<PeServer> servers = new List<PeServer>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		int offset = 0;
		while (offset < 2000)
		{
			JsonObject jsonObject = new JsonObject
			{
				["available_mc_versions"] = new JsonArray(),
				["item_type"] = 1,
				["length"] = 20,
				["offset"] = offset,
				["master_type_id"] = "2",
				["secondary_type_id"] = ""
			};
			if (!string.IsNullOrEmpty(keyword))
			{
				jsonObject["keyword"] = keyword;
			}
			JsonObject jsonObject2 = await PostGateway(session, "/item/query/available", jsonObject, ct);
			RequireApiSuccess(jsonObject2, "PE服务器列表");
			if (!(jsonObject2["entities"] is JsonArray jsonArray))
			{
				break;
			}
			int num = 0;
			foreach (JsonNode item in jsonArray)
			{
				if (item is JsonObject jsonObject3)
				{
					string text = jsonObject3["entity_id"]?.ToString() ?? "";
					string name = jsonObject3["name"]?.ToString() ?? "";
					if (text.Length != 0 && seen.Add(text))
					{
						servers.Add(new PeServer(text, name, jsonObject3["brief_summary"]?.ToString() ?? "", jsonObject3["online_count"]?.ToString() ?? "—", (jsonObject3["brief_image_urls"] as JsonArray)?[0]?.ToString()));
						num++;
					}
				}
			}
			offset += jsonArray.Count;
			if (jsonArray.Count < 20 || num == 0 || (int.TryParse(jsonObject2["total"]?.ToString(), out var result) && offset >= result))
			{
				break;
			}
		}
		return servers;
	}

	internal async Task<IReadOnlyList<PeServer>> ListPeRentalServers(PlatformSession session, string? keyword, CancellationToken ct)
	{
		List<PeServer> servers = new List<PeServer>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		int offset = 0;
		while (offset < 2000)
		{
			JsonObject jsonObject = new JsonObject
			{
				["available_mc_versions"] = new JsonArray(),
				["item_type"] = 1,
				["length"] = 20,
				["offset"] = offset,
				["master_type_id"] = "6",
				["secondary_type_id"] = ""
			};
			if (!string.IsNullOrEmpty(keyword))
			{
				jsonObject["keyword"] = keyword;
			}
			JsonObject jsonObject2 = await PostGateway(session, "/item/query/available", jsonObject, ct);
			RequireApiSuccess(jsonObject2, "PE租赁服列表");
			if (!(jsonObject2["entities"] is JsonArray jsonArray))
			{
				break;
			}
			int num = 0;
			foreach (JsonNode item in jsonArray)
			{
				if (item is JsonObject jsonObject3)
				{
					string text = jsonObject3["entity_id"]?.ToString() ?? "";
					string name = jsonObject3["name"]?.ToString() ?? "";
					if (text.Length != 0 && seen.Add(text))
					{
						servers.Add(new PeServer(text, name, jsonObject3["brief_summary"]?.ToString() ?? "", jsonObject3["online_count"]?.ToString() ?? "—", (jsonObject3["brief_image_urls"] as JsonArray)?[0]?.ToString()));
						num++;
					}
				}
			}
			offset += jsonArray.Count;
			if (jsonArray.Count < 20 || num == 0 || (int.TryParse(jsonObject2["total"]?.ToString(), out var result) && offset >= result))
			{
				break;
			}
		}
		return servers;
	}

	internal async Task<PeServerDetail> GetPeServerDetail(PlatformSession session, string serverId, CancellationToken ct)
	{
		JsonObject jsonObject = SuccessEntity(await PostGateway(session, "/item-details/get_v2", new JsonObject { ["item_id"] = serverId }, ct), "PE服务器详情");
		string[] versions = ((jsonObject["mc_version_list"] is JsonArray source) ? (from v in source.OfType<JsonObject>()
			select v["name"]?.ToString() ?? "" into v
			where v.Length > 0
			select v).Distinct().ToArray() : Array.Empty<string>());
		int result;
		int? gameType = (int.TryParse(jsonObject["game_type"]?.ToString(), out result) ? new int?(result) : ((int?)null));
		string imageUrl = (jsonObject["brief_image_urls"] as JsonArray)?[0]?.ToString();
		return new PeServerDetail(jsonObject["entity_id"]?.ToString() ?? serverId, jsonObject["name"]?.ToString() ?? "", jsonObject["brief_summary"]?.ToString() ?? "", jsonObject["online_count"]?.ToString() ?? "—", imageUrl, versions, gameType, null);
	}

	internal async Task<string> GetPeServerAddress(PlatformSession session, string serverId, CancellationToken ct)
	{
		JsonObject jsonObject = SuccessEntity(await PostGateway(session, "/item-address/get", new JsonObject { ["item_id"] = serverId }, ct), "PE服务器地址");
		string text = Required(jsonObject, "ip", "PE服务器地址");
		if (!ushort.TryParse(jsonObject["port"]?.ToString(), out var result) || result == 0)
		{
			throw new AuthFailure("PE服务器端口无效。");
		}
		return text.Contains(':') ? $"[{text}]:{result}" : $"{text}:{result}";
	}

	internal async Task<IReadOnlyList<PeRole>> ListPeRoles(PlatformSession session, string serverId, CancellationToken ct)
	{
		JsonObject obj = await PostGateway(session, "/pe-role/list", new JsonObject { ["item_id"] = serverId }, ct);
		RequireApiSuccess(obj, "PE角色列表");
		List<PeRole> list = new List<PeRole>();
		if (obj["roles"] is JsonArray jsonArray)
		{
			foreach (JsonNode item in jsonArray)
			{
				if (item is JsonObject jsonObject)
				{
					string text = jsonObject["role_id"]?.ToString() ?? "";
					string name = jsonObject["name"]?.ToString() ?? "";
					if (text.Length > 0)
					{
						list.Add(new PeRole(text, name));
					}
				}
			}
		}
		return list;
	}

	internal async Task<PeRole> CreatePeRole(PlatformSession session, string serverId, string roleName, CancellationToken ct)
	{
		JsonObject obj = await PostGateway(session, "/pe-role/create", new JsonObject
		{
			["item_id"] = serverId,
			["name"] = roleName
		}, ct);
		RequireApiSuccess(obj, "PE创建角色");
		return new PeRole(obj["role_id"]?.ToString() ?? throw new AuthFailure("创建角色后未返回 role_id。"), roleName);
	}

	internal async Task StartGame(PlatformSession session, string gameId, CancellationToken ct)
	{
		await StartGame(session, gameId, GameTypeProfile.Default.Value, ct);
	}

	internal async Task StartGame(PlatformSession session, string gameId, int gameType, CancellationToken ct)
	{
		GameTypeProfile.For(gameType).RequireManagedAuthentication();
		ValidateRoleGameId(gameId);
		string text = "/interconn/web/game-play-v2/start";
		JsonObject jsonObject = new JsonObject();
		jsonObject["game_id"] = gameId;
		jsonObject["game_type"] = gameType.ToString(CultureInfo.InvariantCulture);
		jsonObject["item_list"] = new JsonArray("10000");
		string text2 = jsonObject.ToJsonString();
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri(session.CoreServer, text));
		request.Headers.UserAgent.ParseAdd("WPFLauncher/0.0.0.0");
		request.Headers.TryAddWithoutValidation("user-id", session.UserId);
		request.Headers.TryAddWithoutValidation("user-token", X19HttpCodec.DynamicToken(text, text2, session.Token));
		request.Content = new StringContent(text2, Encoding.UTF8, "application/json");
		RequireApiSuccess(Parse(await Send(request, "游戏启动", ct), "游戏启动"), "游戏启动");
	}

	private async Task<byte[]> Send(HttpRequestMessage request, string stage, CancellationToken ct)
	{
		using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
		if (!response.IsSuccessStatusCode)
		{
			throw new AuthFailure($"{stage}返回 HTTP {response.StatusCode}。");
		}
		byte[] result;
		await using (Stream stream = await response.Content.ReadAsStreamAsync(ct))
		{
			result = await ChannelAuth.ReadBounded(stream, 1048576, ct);
		}
		return result;
	}

	internal async Task<PlatformSession> Login(ChannelSession channel, CancellationToken ct)
	{
		(Uri, Uri, IReadOnlyList<NativeAuthServer>) tuple = await DiscoverServersAsync(ct);
		Uri core = tuple.Item1;
		Uri apiGateway = tuple.Item2;
		IReadOnlyList<NativeAuthServer> authServers = tuple.Item3;
		JsonObject jsonObject = SuccessEntity(await Post(core, "/login-otp", new JsonObject { ["sauth_json"] = channel.Sauth }, encrypted: false, ct), "登录预验证");
		string otpToken = Required(jsonObject, "otp_token", "登录预验证");
		string aid = Required(jsonObject, "aid", "登录预验证");
		if (jsonObject["otp"]?.ToString() != "0")
		{
			throw new AuthFailure("账号需要额外 OTP 验证；当前界面尚未接入该验证步骤。");
		}
		if (!long.TryParse(jsonObject["lock_time"]?.ToString(), out var result) || result > 0)
		{
			throw new AuthFailure("账号预验证返回锁定状态，未继续登录。");
		}
		JsonObject body = BuildRequest(channel, aid, otpToken);
		JsonObject jsonObject2 = SuccessEntity(await Post(core, "/authentication-otp", body, encrypted: true, ct), "平台认证");
		if (!string.Equals(Required(jsonObject2, "aid", "平台认证"), aid, StringComparison.Ordinal))
		{
			throw new AuthFailure("平台认证返回的账号与本次预验证不一致。");
		}
		return new PlatformSession(Required(jsonObject2, "entity_id", "平台认证"), Required(jsonObject2, "token", "平台认证"), aid, jsonObject2["sdkuid"]?.ToString() ?? "", core, apiGateway, authServers, DateTimeOffset.UtcNow)
		{
			ChannelSauth = channel.Sauth
		};
	}

	internal async Task<PlatformSession?> RestoreSession(CachedSession cached, CancellationToken ct)
	{
		(Uri, Uri, IReadOnlyList<NativeAuthServer>) obj = await DiscoverServersAsync(ct);
		Uri item = obj.Item1;
		Uri item2 = obj.Item2;
		IReadOnlyList<NativeAuthServer> item3 = obj.Item3;
		PlatformSession session = new PlatformSession(cached.UserId, cached.Token, cached.Aid, cached.SdkUserId, item, item2, item3, DateTimeOffset.UtcNow)
		{
			ChannelSauth = cached.ChannelSauth
		};
		return (await ValidateSession(session, ct)) ? session : null;
	}

	private async Task<bool> ValidateSession(PlatformSession session, CancellationToken ct)
	{
		try
		{
			JsonObject body = new JsonObject
			{
				["offset"] = 0,
				["length"] = 1,
				["user_id"] = session.UserId,
				["game_id"] = "4681661234761148225",
				["game_type"] = GameTypeProfile.Default.Value
			};
			RequireApiSuccess(await PostGateway(session, "/game-character/query/user-game-characters", body, ct), "令牌校验");
			return true;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (AuthFailure)
		{
			return false;
		}
		catch
		{
			return false;
		}
	}

	private async Task<(Uri Core, Uri ApiGateway, IReadOnlyList<NativeAuthServer> AuthServers)> DiscoverServersAsync(CancellationToken ct)
	{
		using HttpRequestMessage discovery = new HttpRequestMessage(HttpMethod.Get, "https://x19.update.netease.com/serverlist/release.json");
		JsonObject jsonObject = Parse(await Send(discovery, "认证节点发现", ct), "认证节点发现");
		if (!Uri.TryCreate(jsonObject["CoreServerUrl"]?.ToString(), UriKind.Absolute, out Uri core) || core.Scheme != "https" || core.UserInfo.Length != 0 || core.Query.Length != 0 || core.Fragment.Length != 0 || core.AbsolutePath != "/" || !core.IdnHost.EndsWith(".netease.com", StringComparison.OrdinalIgnoreCase))
		{
			throw new AuthFailure("官方配置返回的认证地址无效。");
		}
		if (!Uri.TryCreate(jsonObject["ApiGatewayUrl"]?.ToString(), UriKind.Absolute, out Uri apiGateway) || apiGateway.Scheme != "https" || apiGateway.UserInfo.Length != 0 || apiGateway.Query.Length != 0 || apiGateway.Fragment.Length != 0 || apiGateway.AbsolutePath != "/" || !apiGateway.IdnHost.EndsWith(".netease.com", StringComparison.OrdinalIgnoreCase))
		{
			throw new AuthFailure("官方配置返回的 API 网关地址无效。");
		}
		if (!Uri.TryCreate(jsonObject["AuthServerUrl"]?.ToString(), UriKind.Absolute, out Uri result) || result.Scheme != "https" || result.UserInfo.Length != 0 || result.Query.Length != 0 || result.Fragment.Length != 0 || !result.IdnHost.EndsWith(".netease.com", StringComparison.OrdinalIgnoreCase))
		{
			throw new AuthFailure("官方配置返回的原生认证节点列表地址无效。");
		}
		using HttpRequestMessage authListRequest = new HttpRequestMessage(HttpMethod.Get, result);
		IReadOnlyList<NativeAuthServer> item = ParseAuthServers(await Send(authListRequest, "原生认证节点列表", ct));
		return (Core: core, ApiGateway: apiGateway, AuthServers: item);
	}

	private static IReadOnlyList<NativeAuthServer> ParseAuthServers(byte[] bytes)
	{
		JsonArray jsonArray;
		try
		{
			jsonArray = (JsonNode.Parse(bytes) as JsonArray) ?? throw new JsonException();
		}
		catch (JsonException)
		{
			throw new AuthFailure("原生认证节点列表不是有效 JSON 数组。");
		}
		int count = jsonArray.Count;
		if ((count < 1 || count > 32) ? true : false)
		{
			throw new AuthFailure("原生认证节点列表数量无效。");
		}
		List<NativeAuthServer> list = new List<NativeAuthServer>(jsonArray.Count);
		IPAddress address = default(IPAddress);
		int result = default(int);
		foreach (JsonNode item in jsonArray)
		{
			JsonObject jsonObject = item as JsonObject;
			bool flag = jsonObject == null || !IPAddress.TryParse(jsonObject["IP"]?.ToString(), out address) || address.AddressFamily != AddressFamily.InterNetwork || !int.TryParse(jsonObject["Port"]?.ToString(), out result);
			if (!flag)
			{
				bool flag2 = ((result < 1 || result > 65535) ? true : false);
				flag = flag2;
			}
			if (flag || string.IsNullOrWhiteSpace(jsonObject["ServerType"]?.ToString()))
			{
				throw new AuthFailure("原生认证节点列表包含格式无效的节点。");
			}
			list.Add(new NativeAuthServer(address, result, jsonObject["ServerType"].ToString()));
		}
		return list.DistinctBy((NativeAuthServer x) => (Address: x.Address, Port: x.Port)).ToArray();
	}

	internal async Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, CancellationToken ct)
	{
		return await ListRoles(session, "4681661234761148225", GameTypeProfile.Default.Value, ct);
	}

	internal async Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, CancellationToken ct)
	{
		return await ListRoles(session, gameId, GameTypeProfile.Default.Value, ct);
	}

	internal async Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, int gameType, CancellationToken ct)
	{
		GameTypeProfile.For(gameType).RequireManagedAuthentication();
		ValidateRoleGameId(gameId);
		List<GameRole> roles = new List<GameRole>();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		int offset = 0;
		int? total = null;
		int valueOrDefault;
		do
		{
			JsonObject body = new JsonObject
			{
				["offset"] = offset,
				["length"] = 10,
				["user_id"] = session.UserId,
				["game_id"] = gameId,
				["game_type"] = gameType
			};
			JsonObject obj = await PostGateway(session, "/game-character/query/user-game-characters", body, ct);
			RequireApiSuccess(obj, "查询角色");
			if (!(obj["entities"] is JsonArray jsonArray))
			{
				throw new AuthFailure("角色查询响应缺少 entities 列表。");
			}
			if (!int.TryParse(obj["total"]?.ToString(), out var result) || result < 0)
			{
				throw new AuthFailure("角色查询响应的 total 无效。");
			}
			total.GetValueOrDefault();
			if (!total.HasValue)
			{
				int value = result;
				total = value;
			}
			if (total != result || result > 200 || jsonArray.Count > 10 || jsonArray.Count > result - offset)
			{
				throw new AuthFailure("角色列表分页数量无效或查询期间发生变化，请刷新后重试。");
			}
			foreach (JsonNode item in jsonArray)
			{
				GameRole gameRole = ParseRole((item as JsonObject) ?? throw new AuthFailure("角色列表包含格式无效的角色。"), "角色查询");
				if (gameRole.GameId != gameId || gameRole.GameType != gameType || gameRole.UserId != session.UserId)
				{
					throw new AuthFailure("角色列表包含不属于当前账号或游戏的角色。");
				}
				if (gameRole.EntityId == "0" || !seen.Add(gameRole.EntityId))
				{
					throw new AuthFailure("角色列表包含无效或重复的角色 ID。");
				}
				roles.Add(gameRole);
			}
			if (jsonArray.Count == 0 && offset < result)
			{
				throw new AuthFailure("角色列表分页提前结束，请刷新后重试。");
			}
			offset += jsonArray.Count;
			if (!total.HasValue)
			{
				break;
			}
			valueOrDefault = total.GetValueOrDefault();
		}
		while (offset < valueOrDefault);
		return roles;
	}

	internal async Task<GameRole> CreateRole(PlatformSession session, string name, CancellationToken ct)
	{
		return await CreateRole(session, "4681661234761148225", GameTypeProfile.Default.Value, name, ct);
	}

	internal async Task<GameRole> CreateRole(PlatformSession session, string gameId, string name, CancellationToken ct)
	{
		return await CreateRole(session, gameId, GameTypeProfile.Default.Value, name, ct);
	}

	internal async Task<GameRole> CreateRole(PlatformSession session, string gameId, int gameType, string name, CancellationToken ct)
	{
		GameTypeProfile.For(gameType).RequireManagedAuthentication();
		ValidateRoleGameId(gameId);
		if (string.IsNullOrWhiteSpace(name) || name.Length > 24 || name.Any(char.IsControl))
		{
			throw new AuthFailure("角色名不能为空、不能超过 24 个字符，也不能包含控制字符。");
		}
		JsonObject body = new JsonObject
		{
			["entity_id"] = "0",
			["game_id"] = gameId,
			["game_type"] = gameType,
			["user_id"] = session.UserId,
			["name"] = name,
			["create_time"] = 555555
		};
		JsonObject obj = await PostGateway(session, "/game-character", body, ct);
		RequireApiSuccess(obj, "创建角色");
		GameRole gameRole = ParseRole((obj["entity"] as JsonObject) ?? throw new AuthFailure("创建角色响应缺少 entity。"), "创建角色");
		if (gameRole.GameId != gameId || gameRole.GameType != gameType || gameRole.UserId != session.UserId || gameRole.EntityId == "0")
		{
			throw new AuthFailure("创建角色返回了不匹配的账号、游戏或角色 ID。");
		}
		return gameRole;
	}

	private static void ValidateRoleGameId(string gameId)
	{
		if (string.IsNullOrEmpty(gameId) || gameId.Any((char c) => c < '0' || c > '9') || !ulong.TryParse(gameId, out var result) || result == 0L)
		{
			throw new AuthFailure("服务器 gameid 必须是有效的非零十进制 ID。");
		}
	}

	private async Task<JsonObject> PostGateway(PlatformSession session, string path, JsonObject body, CancellationToken ct)
	{
		string text = body.ToJsonString();
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri(session.ApiGateway, path));
		request.Headers.TryAddWithoutValidation("user-id", session.UserId);
		request.Headers.TryAddWithoutValidation("user-token", X19HttpCodec.DynamicToken(path, text, session.Token));
		request.Headers.TryAddWithoutValidation("X_TRACE_ID", Guid.NewGuid().ToString("N"));
		request.Headers.UserAgent.ParseAdd("WPFLauncher/0.0.0.0");
		request.Content = new StringContent(text, Encoding.UTF8);
		return Parse(await Send(request, path, ct), path);
	}

	private static void RequireApiSuccess(JsonObject result, string stage)
	{
		if (result["code"]?.ToString() != "0")
		{
			throw new AuthFailure(stage + "失败（code=" + ChannelAuth.NumericCode(result["code"]?.ToString() ?? "") + "）。");
		}
	}

	private static GameRole ParseRole(JsonObject role, string stage)
	{
		if (!int.TryParse(role["game_type"]?.ToString(), out var result) || !long.TryParse(role["create_time"]?.ToString(), out var result2) || !long.TryParse(role["expire_time"]?.ToString(), out var result3))
		{
			throw new AuthFailure(stage + "响应中的角色字段格式无效。");
		}
		return new GameRole(Required(role, "entity_id", stage), Required(role, "name", stage), Required(role, "game_id", stage), result, Required(role, "user_id", stage), result2, result3);
	}

	internal static JsonObject BuildRequest(ChannelSession channel, string aid, string otpToken)
	{
		JsonObject obj = (JsonNode.Parse(channel.Sauth) as JsonObject) ?? throw new AuthFailure("渠道凭据格式无效。");
		SpoofedHardwareIdentity current = SpoofedHardwareIdentity.Current;
		string text = obj["udid"]?.ToString() ?? "";
		if (string.IsNullOrEmpty(text))
		{
			text = current.Udid;
		}
		JsonObject jsonObject = new JsonObject
		{
			["os_name"] = "windows",
			["os_ver"] = "Microsoft Windows 10 专业版",
			["mac_addr"] = current.MacAddress,
			["udid"] = text,
			["app_ver"] = "1.15.30.18895",
			["sdk_ver"] = "",
			["network"] = "",
			["disk"] = current.DiskSerial,
			["is64bit"] = "1",
			["video_card1"] = "",
			["video_card2"] = "",
			["video_card3"] = current.VideoCard,
			["video_card4"] = "",
			["launcher_type"] = "PC_java",
			["pay_channel"] = channel.Channel,
			["dotnet_ver"] = "4.8.0",
			["cpu_type"] = current.CpuType,
			["ram_size"] = current.RamSize,
			["device_width"] = "1920",
			["device_height"] = "1080",
			["os_detail"] = "10.0.19045"
		};
		return new JsonObject
		{
			["sa_data"] = jsonObject.ToJsonString(),
			["sauth_json"] = channel.Sauth,
			["version"] = new JsonObject
			{
				["version"] = "1.15.30.18895",
				["launcher_md5"] = "",
				["updater_md5"] = ""
			},
			["sdkuid"] = channel.UserId,
			["aid"] = aid,
			["hasMessage"] = false,
			["hasGmail"] = false,
			["otp_token"] = otpToken,
			["otp_pwd"] = null,
			["lock_time"] = 0,
			["env"] = null,
			["min_engine_version"] = null,
			["min_patch_version"] = null,
			["verify_status"] = 0,
			["unisdk_login_json"] = null,
			["token"] = null,
			["is_register"] = true,
			["entity_id"] = null
		};
	}

	private async Task<JsonObject> Post(Uri core, string path, JsonObject body, bool encrypted, CancellationToken ct)
	{
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri(core, path));
		request.Headers.UserAgent.ParseAdd("WPFLauncher/0.0.0.0");
		request.Headers.TryAddWithoutValidation("X_TRACE_ID", Guid.NewGuid().ToString("N"));
		string text = body.ToJsonString();
		request.Content = new ByteArrayContent(encrypted ? X19HttpCodec.Encrypt(text) : Encoding.UTF8.GetBytes(text));
		byte[] array = await Send(request, path, ct);
		if (!encrypted)
		{
			return Parse(array, path);
		}
		int num = 0;
		while (true)
		{
			bool flag = num < array.Length;
			if (flag)
			{
				byte b = array[num];
				bool flag2 = (((uint)(b - 9) <= 1u || b == 13 || b == 32) ? true : false);
				flag = flag2;
			}
			if (!flag)
			{
				break;
			}
			num++;
		}
		if (num < array.Length && array[num] == 123)
		{
			try
			{
				return Parse(array, path);
			}
			catch (AuthFailure)
			{
			}
		}
		try
		{
			return Parse(Encoding.UTF8.GetBytes(X19HttpCodec.Decrypt(array)), path);
		}
		catch (Exception ex) when (((ex is CryptographicException || ex is DecoderFallbackException) ? 1 : 0) != 0)
		{
			throw new AuthFailure("平台认证响应无法解码。");
		}
	}

	internal static JsonObject Parse(byte[] bytes, string stage)
	{
		try
		{
			return (JsonNode.Parse(bytes) as JsonObject) ?? throw new JsonException();
		}
		catch (JsonException)
		{
			throw new AuthFailure(stage + "响应不是有效 JSON 对象。");
		}
	}

	private static JsonObject SuccessEntity(JsonObject result, string stage)
	{
		if (result["code"]?.ToString() != "0")
		{
			throw new AuthFailure(stage + "未成功（code=" + ChannelAuth.NumericCode(result["code"]?.ToString() ?? "") + "）。");
		}
		return (result["entity"] as JsonObject) ?? throw new AuthFailure(stage + "缺少 entity。");
	}

	private static string Required(JsonObject obj, string name, string stage)
	{
		string obj2 = obj[name]?.ToString() ?? "";
		if (string.IsNullOrWhiteSpace(obj2))
		{
			throw new AuthFailure(stage + "缺少 " + name + "。");
		}
		return obj2;
	}
}
