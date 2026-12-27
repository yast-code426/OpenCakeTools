using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class ChannelAuth(HttpClient http)
{
	private const string Host = "https://service.mkey.163.com";

	private static Dictionary<string, string> Base()
	{
		return new Dictionary<string, string>
		{
			["app_channel"] = "netease",
			["app_mode"] = "2",
			["app_type"] = "games",
			["arch"] = "win_x64",
			["cv"] = "c4.2.0",
			["mcount_app_key"] = "EEkEEXLymcNjM42yLY3Bn6AO15aGy4yq",
			["mcount_transaction_id"] = "0",
			["process_id"] = "1000",
			["sv"] = "10.0.22621",
			["updater_cv"] = "c1.0.0",
			["game_id"] = "x19",
			["gv"] = "c1.25.0"
		};
	}

	private async Task<JsonObject> Post(string path, Dictionary<string, string> data, CancellationToken ct)
	{
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://service.mkey.163.com" + path);
		request.Headers.UserAgent.ParseAdd("WPFLauncher/0.0.0.0");
		request.Content = new FormUrlEncodedContent(data);
		using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
		if (!response.IsSuccessStatusCode)
		{
			throw new AuthFailure($"渠道 API 返回 HTTP {response.StatusCode}；未创建会话。");
		}
		JsonObject result;
		await using (Stream stream = await response.Content.ReadAsStreamAsync(ct))
		{
			JsonObject jsonObject = (JsonNode.Parse(await ReadBounded(stream, 1048576, ct)) as JsonObject) ?? throw new AuthFailure("渠道 API 返回格式无效。");
			JsonNode jsonNode = jsonObject["code"];
			if (jsonNode != null && jsonNode.ToString() != "0")
			{
				throw new AuthFailure("渠道 API 拒绝请求（code=" + NumericCode(jsonNode.ToString()) + "）。可能需要验证码或重新授权。");
			}
			result = jsonObject;
		}
		return result;
	}

	internal static string NumericCode(string value)
	{
		if (!int.TryParse(value, out var result))
		{
			return "unknown";
		}
		return result.ToString();
	}

	internal static async Task<byte[]> ReadBounded(Stream stream, int max, CancellationToken ct)
	{
		using MemoryStream result = new MemoryStream();
		byte[] buf = new byte[4096];
		int num;
		while ((num = await stream.ReadAsync(buf, ct)) != 0)
		{
			if (result.Length + num > max)
			{
				throw new AuthFailure("响应超过长度限制。");
			}
			result.Write(buf, 0, num);
		}
		return result.ToArray();
	}

	internal async Task<ChannelSession> Email(string email, string password, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(email) || password.Length == 0)
		{
			throw new AuthFailure("请填写邮箱和密码。");
		}
		string unique = Guid.NewGuid().ToString("N");
		Dictionary<string, string> dictionary = Base();
		dictionary["unique_id"] = unique;
		dictionary["brand"] = "Microsoft";
		dictionary["device_model"] = "pc_mode";
		dictionary["device_name"] = "CakeTools-PC";
		dictionary["device_type"] = "Computer";
		dictionary["init_urs_device"] = "0";
		dictionary["mac"] = string.Join(":", from b in RandomNumberGenerator.GetBytes(6)
			select b.ToString("x2"));
		dictionary["resolution"] = "1920x1080";
		dictionary["system_name"] = "windows";
		dictionary["system_version"] = "10.0.22621";
		JsonNode jsonNode = (await Post("/mpay/games/x19/devices", dictionary, ct))["device"];
		string id = jsonNode?["id"]?.ToString() ?? throw new AuthFailure("注册响应缺少 device.id。");
		string s = jsonNode?["key"]?.ToString() ?? throw new AuthFailure("注册响应缺少 device.key。");
		if (id.Length == 0 || id.Any((char c) => !char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_'))
		{
			throw new AuthFailure("渠道设备 ID 无效。");
		}
		Dictionary<string, string> dictionary2 = Base();
		dictionary2["unique_id"] = unique;
		dictionary2["opt_fields"] = "nickname,avatar,realname_status,mobile_bind_status,mask_related_mobile,related_login_status";
		string s2 = new JsonObject
		{
			["username"] = email,
			["password"] = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(password))).ToLowerInvariant(),
			["unique_id"] = unique
		}.ToJsonString();
		byte[] array;
		try
		{
			array = Convert.FromHexString(s);
		}
		catch (FormatException)
		{
			throw new AuthFailure("渠道设备密钥格式无效。");
		}
		try
		{
			using Aes aes = Aes.Create();
			aes.Key = array;
			dictionary2["params"] = Convert.ToHexString(aes.EncryptEcb(Encoding.UTF8.GetBytes(s2), PaddingMode.PKCS7)).ToLowerInvariant();
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
		dictionary2["un"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(email));
		JsonObject obj = await Post("/mpay/games/x19/devices/" + id + "/users", dictionary2, ct);
		string text = obj["user"]?["id"]?.ToString() ?? "";
		string text2 = obj["user"]?["token"]?.ToString() ?? "";
		if (text.Length == 0 || text2.Length == 0)
		{
			throw new AuthFailure("登录响应缺少账号或 token；未创建会话。");
		}
		return new ChannelSession(new JsonObject
		{
			["gameid"] = "x19",
			["login_channel"] = "netease",
			["app_channel"] = "netease",
			["platform"] = "pc",
			["sdkuid"] = text,
			["sessionid"] = text2,
			["sdk_version"] = "4.2.0",
			["udid"] = Guid.NewGuid().ToString("N").ToUpperInvariant(),
			["deviceid"] = id,
			["aim_info"] = "{\"aim\":\"127.0.0.1\",\"country\":\"CN\",\"tz\":\"+0800\",\"tzid\":\"\"}"
		}.ToJsonString(), text, "netease", DateTimeOffset.UtcNow);
	}

	internal async Task<ChannelSession> ExistingSauth(string value, CancellationToken ct)
	{
		JsonObject json;
		try
		{
			json = (JsonNode.Parse(value) as JsonObject) ?? throw new FormatException();
			if (json["sauth_json"] is JsonValue jsonValue)
			{
				json = (JsonNode.Parse(jsonValue.GetValue<string>()) as JsonObject) ?? throw new FormatException();
			}
		}
		catch
		{
			throw new AuthFailure("Sauth 必须是 JSON 对象或包含 sauth_json 字符串的对象。");
		}
		string uid = json["sdkuid"]?.ToString() ?? "";
		string channel = json["login_channel"]?.ToString() ?? "";
		if (uid.Length == 0 || channel.Length == 0 || string.IsNullOrEmpty(json["sessionid"]?.ToString()))
		{
			throw new AuthFailure("Sauth 缺少 sdkuid、sessionid 或 login_channel。");
		}
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://mgbsdk.matrix.netease.com/x19/sdk/uni_sauth");
		request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/129.0.0.0 Safari/537.36");
		request.Content = new StringContent(json.ToJsonString(), Encoding.UTF8, "application/json");
		using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
		if (!response.IsSuccessStatusCode)
		{
			throw new AuthFailure($"Sauth 校验返回 HTTP {response.StatusCode}。");
		}
		ChannelSession result;
		await using (Stream stream = await response.Content.ReadAsStreamAsync(ct))
		{
			if (JsonNode.Parse(await ReadBounded(stream, 1048576, ct))?["code"]?.ToString() != "200")
			{
				throw new AuthFailure("Sauth 校验未明确返回 code=200；不会把不确定的结果当成登录成功。");
			}
			result = new ChannelSession(json.ToJsonString(), uid, channel, DateTimeOffset.UtcNow);
		}
		return result;
	}
}
