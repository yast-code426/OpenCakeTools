using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class G79PeNetworkApi
{
	private const string PeApiBase = "https://g79apigatewayobt.minecraft.cn";

	private readonly HttpClient http;

	internal G79PeNetworkApi(HttpClient http)
	{
		this.http = http;
	}

	internal async Task<IReadOnlyList<PeServer>> ListNetworkServersAsync(PlatformSession session, string? keyword, CancellationToken ct)
	{
		JsonObject body = new JsonObject
		{
			["channel_id"] = 5,
			["version"] = "3.10",
			["all_platform"] = 0
		};
		JsonObject jsonObject = await PostAsync("/pe-game/query/get-list-v4", body, session, ct);
		List<PeServer> list = new List<PeServer>();
		JsonArray jsonArray = ((jsonObject["entity"] as JsonObject)?["res"] as JsonArray) ?? (jsonObject["res"] as JsonArray);
		if (jsonArray == null)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonNode item in jsonArray)
		{
			if (!(item is JsonObject jsonObject2))
			{
				continue;
			}
			string text = jsonObject2["item_id"]?.ToString() ?? jsonObject2["entity_id"]?.ToString() ?? "";
			string name = jsonObject2["res_name"]?.ToString() ?? jsonObject2["name"]?.ToString() ?? "";
			if (text.Length != 0 && hashSet.Add(text))
			{
				string text2 = jsonObject2["online_num"]?.ToString() ?? "—";
				if (text2 == "-1")
				{
					text2 = "—";
				}
				list.Add(new PeServer(text, name, jsonObject2["brief"]?.ToString() ?? jsonObject2["brief_summary"]?.ToString() ?? "", text2, jsonObject2["title_image_url"]?.ToString() ?? ExtractFirstImage(jsonObject2)));
			}
		}
		return list;
	}

	internal async Task<IReadOnlyList<PeServer>> ListRentalServersAsync(PlatformSession session, string? keyword, CancellationToken ct)
	{
		JsonObject jsonObject = new JsonObject();
		if (!string.IsNullOrEmpty(keyword))
		{
			jsonObject["keyword"] = keyword;
		}
		JsonObject jsonObject2 = await PostAsync("/my-rental-server/query/search-by-user", jsonObject, session, ct);
		List<PeServer> list = new List<PeServer>();
		JsonObject jsonObject3 = jsonObject2["entity"] as JsonObject;
		JsonArray jsonArray = (jsonObject3?["res"] as JsonArray) ?? (jsonObject3?["servers"] as JsonArray) ?? (jsonObject2["res"] as JsonArray) ?? (jsonObject2["servers"] as JsonArray);
		if (jsonArray == null)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonNode item in jsonArray)
		{
			if (item is JsonObject jsonObject4)
			{
				string text = jsonObject4["item_id"]?.ToString() ?? jsonObject4["entity_id"]?.ToString() ?? jsonObject4["server_id"]?.ToString() ?? "";
				string name = jsonObject4["res_name"]?.ToString() ?? jsonObject4["name"]?.ToString() ?? jsonObject4["server_name"]?.ToString() ?? "";
				if (text.Length != 0 && hashSet.Add(text))
				{
					list.Add(new PeServer(text, name, jsonObject4["brief"]?.ToString() ?? jsonObject4["description"]?.ToString() ?? "", jsonObject4["online_num"]?.ToString() ?? "—", jsonObject4["title_image_url"]?.ToString() ?? ExtractFirstImage(jsonObject4)));
				}
			}
		}
		return list;
	}

	internal async Task<PeServerDetail> GetServerDetailAsync(PlatformSession session, string serverId, CancellationToken ct)
	{
		JsonObject body = new JsonObject { ["item_id"] = serverId };
		JsonObject jsonObject = await PostAsync("/pe-game/query/get-server-detail", body, session, ct);
		JsonObject jsonObject2 = (jsonObject["entity"] as JsonObject) ?? jsonObject;
		object obj;
		if (!(jsonObject2["mc_version_list"] is JsonArray source))
		{
			string text = jsonObject2["version"]?.ToString();
			obj = ((text != null && text.Length > 0) ? ((object)new string[1] { text }) : ((object)Array.Empty<string>()));
		}
		else
		{
			obj = (from v in source.OfType<JsonObject>()
				select v["name"]?.ToString() ?? "" into v
				where v.Length > 0
				select v).Distinct().ToArray();
		}
		string[] versions = (string[])obj;
		int result;
		int? gameType = (int.TryParse(jsonObject2["game_type"]?.ToString(), out result) ? new int?(result) : ((int?)null));
		return new PeServerDetail(jsonObject2["item_id"]?.ToString() ?? jsonObject2["entity_id"]?.ToString() ?? serverId, jsonObject2["res_name"]?.ToString() ?? jsonObject2["name"]?.ToString() ?? "", jsonObject2["brief"]?.ToString() ?? jsonObject2["brief_summary"]?.ToString() ?? "", jsonObject2["online_num"]?.ToString() ?? "—", jsonObject2["title_image_url"]?.ToString() ?? ExtractFirstImage(jsonObject2), versions, gameType, null);
	}

	internal async Task<string> GetServerAddressAsync(PlatformSession session, string serverId, CancellationToken ct)
	{
		JsonObject body = new JsonObject
		{
			["item_id"] = serverId,
			["ticket"] = (string?)null
		};
		JsonObject jsonObject = await PostAsync("/pe-game/query/get-server-address", body, session, ct);
		JsonObject jsonObject2 = (jsonObject["entity"] as JsonObject) ?? jsonObject;
		string text = jsonObject2["ip"]?.ToString() ?? jsonObject2["address"]?.ToString() ?? "";
		string s = jsonObject2["port"]?.ToString() ?? "";
		if (text.Length == 0 || !ushort.TryParse(s, out var result) || result == 0)
		{
			throw new AuthFailure("PE 服务器地址或端口无效。");
		}
		return text.Contains(':') ? $"[{text}]:{result}" : $"{text}:{result}";
	}

	private async Task<JsonObject> PostAsync(string path, JsonObject body, PlatformSession session, CancellationToken ct)
	{
		string content = body.ToJsonString();
		string value = G79Auth.DynamicToken(path, content, session.Token);
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://g79apigatewayobt.minecraft.cn" + path);
		request.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		request.Headers.TryAddWithoutValidation("user-id", session.UserId);
		request.Headers.TryAddWithoutValidation("user-token", value);
		request.Content = new StringContent(content, Encoding.UTF8);
		request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		using HttpResponseMessage response = await http.SendAsync(request, ct);
		string text = await response.Content.ReadAsStringAsync(ct);
		if (!response.IsSuccessStatusCode)
		{
			throw new AuthFailure($"G79 PE API {path} HTTP {response.StatusCode}: {G79Auth.SafeSnippet(text)}");
		}
		JsonNode jsonNode;
		try
		{
			jsonNode = JsonNode.Parse(text);
		}
		catch
		{
			throw new AuthFailure("G79 PE API " + path + " 响应无效: " + G79Auth.SafeSnippet(text));
		}
		JsonObject jsonObject = (jsonNode as JsonObject) ?? throw new AuthFailure("G79 PE API " + path + " 响应不是对象。");
		int result;
		int num = (int.TryParse(jsonObject["code"]?.ToString(), out result) ? result : (-1));
		if (num != 0 && num != 200)
		{
			string text2 = jsonObject["message"]?.ToString() ?? jsonObject["msg"]?.ToString() ?? $"code={num}";
			throw new AuthFailure("G79 PE API " + path + " 失败: " + text2);
		}
		return jsonObject;
	}

	private static string? ExtractFirstImage(JsonObject item)
	{
		if (item["pic_url_list"] is JsonArray { Count: >0 } jsonArray)
		{
			return jsonArray[0]?.ToString();
		}
		object obj = item["icon"]?.ToString();
		if (obj == null)
		{
			obj = item["image_url"]?.ToString();
			if (obj == null)
			{
				JsonNode? jsonNode = item["cover"];
				if (jsonNode == null)
				{
					return null;
				}
				obj = jsonNode.ToString();
			}
		}
		return (string?)obj;
	}
}
