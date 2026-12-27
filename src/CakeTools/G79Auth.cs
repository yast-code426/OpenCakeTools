using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class G79Auth
{
	private const string ReleaseUrl = "https://g79.update.netease.com/serverlist/adr_release.0.17.json";

	private const string DynamicTokenSalt = "0eGsBkhl";

	private const string DefaultEngineVersion = "3.4.5.273121";

	private static readonly string[] Keys = new string[16]
	{
		"60F1E0D1FD635362430747215CF1C2FF", "EA5B62D27D0338374852C4B9469D7AC6", "17238D55501C5F020B155FB3303591E6", "8C5CEAE0F443E006A050266F73ADD5B0", "1C02CE22FB22F0E72060217418F351F3", "9A01773FEBB0CFE0EBDBF37F4D23C27F", "43F32300BF252CC320E2572ACE766367", "07F161011B3101F1ED0301735631E734", "0454E7707A5F37565601E100406060AF", "647554BAD3100C43C16660F002CC10F3",
		"E157213170F842382032564265B0B043", "914FC59311B04151393EF6896A847636", "0710C0205D224237025323265C145FA1", "054E6F01165267025C3111F562A921E9", "722D1789E792E2CA0D5322211FD0F5AE", "91F7C751FCF671F34943430772341799"
	};

	private static readonly UTF8Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	internal const string PeEngineVersion = "3.10.5.301327";

	internal const string PePatchVersion = "3.10.16.302017";

	internal static string? AuthServerUrl { get; private set; }

	internal static string? ApiGatewayUrl { get; private set; }

	internal static string? CoreServerUrl { get; private set; }

	internal static async Task<(string AuthServer, string ApiGateway)> EnsureServersAsync(HttpClient http, CancellationToken ct)
	{
		if (!string.IsNullOrEmpty(AuthServerUrl) && !string.IsNullOrEmpty(ApiGatewayUrl))
		{
			return (AuthServer: AuthServerUrl, ApiGateway: ApiGatewayUrl);
		}
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "https://g79.update.netease.com/serverlist/adr_release.0.17.json");
		request.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		using HttpResponseMessage response = await http.SendAsync(request, ct);
		response.EnsureSuccessStatusCode();
		JsonNode? jsonNode = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct));
		string text = jsonNode?["AuthServerUrl"]?.GetValue<string>();
		string text2 = jsonNode?["ApiGatewayUrl"]?.GetValue<string>();
		string text3 = jsonNode?["CoreServerUrl"]?.GetValue<string>();
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
		{
			throw new AuthFailure("G79 release JSON 缺少 AuthServerUrl/ApiGatewayUrl。");
		}
		AuthServerUrl = text.TrimEnd('/');
		ApiGatewayUrl = text2.TrimEnd('/');
		CoreServerUrl = ((!string.IsNullOrWhiteSpace(text3)) ? text3.TrimEnd('/') : ApiGatewayUrl);
		return (AuthServer: AuthServerUrl, ApiGateway: ApiGatewayUrl);
	}

	internal static async Task<string> QueryGameServerAddressAsync(HttpClient http, string apiGateway, string itemId, string userId, string userToken, CancellationToken ct)
	{
		string content = "{\"item_id\":\"" + itemId + "\",\"ticket\":null}";
		string value = DynamicToken("/pe-game/query/get-server-address", content, userToken);
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, apiGateway + "/pe-game/query/get-server-address");
		request.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		request.Headers.TryAddWithoutValidation("user-id", userId);
		request.Headers.TryAddWithoutValidation("user-token", value);
		request.Content = new StringContent(content, Encoding.UTF8);
		request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		using HttpResponseMessage response = await http.SendAsync(request, ct);
		string text = await response.Content.ReadAsStringAsync(ct);
		if (!response.IsSuccessStatusCode)
		{
			throw new AuthFailure($"G79 服务器地址 HTTP {response.StatusCode}：{SafeSnippet(text)}");
		}
		return text;
	}

	internal static async Task<string> EnsureAuthServerAsync(HttpClient http, CancellationToken ct)
	{
		if (!string.IsNullOrEmpty(AuthServerUrl))
		{
			return AuthServerUrl;
		}
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "https://g79.update.netease.com/serverlist/adr_release.0.17.json");
		request.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		using HttpResponseMessage response = await http.SendAsync(request, ct);
		response.EnsureSuccessStatusCode();
		string obj = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))?["AuthServerUrl"]?.GetValue<string>();
		if (string.IsNullOrWhiteSpace(obj))
		{
			throw new AuthFailure("G79 release JSON 缺少 AuthServerUrl。");
		}
		AuthServerUrl = obj.TrimEnd('/');
		return AuthServerUrl;
	}

	internal static byte[] Encrypt(byte[] body)
	{
		byte[] array = new byte[(body.Length + 16 + 16 - 1) / 16 * 16];
		body.CopyTo(array, 0);
		string s = RandomAscii(16);
		Encoding.ASCII.GetBytes(s).CopyTo(array, body.Length);
		byte b = (byte)((RandomNumberGenerator.GetInt32(15) << 4) | 0xC);
		byte[] bytes = Encoding.ASCII.GetBytes(RandomAscii(16));
		byte[] key = Convert.FromHexString(Keys[(b >> 4) & 0xF]);
		using Aes aes = Aes.Create();
		aes.Key = key;
		aes.Mode = CipherMode.CBC;
		aes.Padding = PaddingMode.None;
		aes.IV = bytes;
		byte[] array2 = aes.EncryptCbc(array, bytes, PaddingMode.None);
		byte[] array3 = new byte[16 + array2.Length + 1];
		bytes.CopyTo(array3, 0);
		array2.CopyTo(array3, 16);
		array3[^1] = b;
		return array3;
	}

	internal static string Decrypt(ReadOnlySpan<byte> wire)
	{
		if (wire.Length < 18)
		{
			throw new AuthFailure("G79 响应过短。");
		}
		int num = (wire[wire.Length - 1] >> 4) & 0xF;
		if (num >= Keys.Length)
		{
			throw new AuthFailure("G79 响应密钥序号无效。");
		}
		byte[] key = Convert.FromHexString(Keys[num]);
		ReadOnlySpan<byte> iv = wire.Slice(0, 16);
		ReadOnlySpan<byte> ciphertext = wire.Slice(16, wire.Length - 1 - 16);
		if (ciphertext.Length % 16 != 0)
		{
			throw new AuthFailure("G79 响应长度无效。");
		}
		using Aes aes = Aes.Create();
		aes.Key = key;
		byte[] array = aes.DecryptCbc(ciphertext, iv, PaddingMode.None);
		int num2 = array.Length - 1;
		while (num2 >= 0 && array[num2] == 0)
		{
			num2--;
		}
		if (num2 < 0)
		{
			return "";
		}
		byte[] subArray = array[..(num2 + 1)];
		return Utf8.GetString(GetValidJson(subArray));
	}

	private static byte[] GetValidJson(byte[] data)
	{
		int num = 0;
		for (int i = 0; i < data.Length; i++)
		{
			if (data[i] == 123)
			{
				num++;
			}
			else if (data[i] == 125)
			{
				num--;
			}
			if (num == 0 && i != 0)
			{
				return data[..(i + 1)];
			}
		}
		return data;
	}

	internal static string DynamicToken(string path, string content, string token)
	{
		string text = Md(Md(token) + content + "0eGsBkhl" + path.TrimEnd('?'));
		byte[] bytes = Encoding.ASCII.GetBytes(text);
		StringBuilder stringBuilder = new StringBuilder(text.Length * 8);
		string text2 = text;
		foreach (char c in text2)
		{
			stringBuilder.Append(Convert.ToString(c, 2).PadLeft(8, '0'));
		}
		string text3 = stringBuilder.ToString().Substring(6) + stringBuilder.ToString().Substring(0, 6);
		byte[] array = new byte[bytes.Length];
		for (int j = 0; j < array.Length; j++)
		{
			int num = 0;
			for (int k = 0; k < 8; k++)
			{
				if (text3[j * 8 + (7 - k)] == '1')
				{
					num |= 1 << k;
				}
			}
			array[j] = (byte)(num ^ bytes[j]);
		}
		return Convert.ToBase64String(array).Substring(0, 16).Replace('+', 'm')
			.Replace('/', 'o') + "1";
		static string Md(string value)
		{
			return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
		}
	}

	internal static string GenerateClientKey()
	{
		using ECDsa eCDsa = ECDsa.Create(ECCurve.NamedCurves.nistP384);
		return Convert.ToBase64String(eCDsa.ExportSubjectPublicKeyInfo());
	}

	internal static string BuildPcDomainAuthV2(string serverId, string clientKey, string displayName, string userId, string engineVersion = "3.4.5.273121")
	{
		return new JsonObject
		{
			["bit"] = "64",
			["clientKey"] = clientKey,
			["displayName"] = displayName,
			["engineVersion"] = engineVersion,
			["netease_sid"] = serverId + ":DomainGame",
			["os_name"] = "windows",
			["patchVersion"] = "",
			["pcCheck"] = "0",
			["platform"] = "pc",
			["uid"] = long.Parse(userId)
		}.ToJsonString(new JsonSerializerOptions
		{
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		});
	}

	internal static string BuildNetworkGameAuthV2(string roomId, string clientKey, string displayName, string userId, string engineVersion = "3.4.5.273121")
	{
		return new JsonObject
		{
			["bit"] = "64",
			["clientKey"] = clientKey,
			["displayName"] = displayName,
			["engineVersion"] = engineVersion,
			["netease_sid"] = roomId + ":NetworkGame",
			["os_name"] = "windows",
			["patchVersion"] = "",
			["pcCheck"] = "0",
			["platform"] = "pc",
			["uid"] = long.Parse(userId)
		}.ToJsonString(new JsonSerializerOptions
		{
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		});
	}

	internal static string BuildPeNetworkGameAuthV2(string roomId, string clientKey, string displayName, string userId)
	{
		return new JsonObject
		{
			["bit"] = "64",
			["clientKey"] = clientKey,
			["displayName"] = displayName,
			["engineVersion"] = "3.10.5.301327",
			["netease_sid"] = roomId + ":NetworkGame",
			["os_name"] = "android",
			["patchVersion"] = "3.10.16.302017",
			["uid"] = long.Parse(userId)
		}.ToJsonString(new JsonSerializerOptions
		{
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
		});
	}

	internal static async Task<string> SendPeAuthV2Async(HttpClient http, string baseUrl, string? hostOverride, string authv2, string userId, string userToken, CancellationToken ct)
	{
		string text = (authv2.EndsWith('\n') ? authv2 : (authv2 + "\n"));
		string content = Convert.ToHexString(Encrypt(Utf8.GetBytes(text))).ToLowerInvariant();
		string s = DynamicToken("/authentication-v2", text, userToken);
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/authentication-v2");
		request.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		request.Headers.TryAddWithoutValidation("user-id", userId);
		request.Headers.TryAddWithoutValidation("user-token", Convert.ToHexString(Encoding.UTF8.GetBytes(s)));
		if (!string.IsNullOrEmpty(hostOverride))
		{
			request.Headers.Host = new Uri(hostOverride).Host;
		}
		request.Content = new StringContent(content, Encoding.UTF8);
		request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		using HttpResponseMessage response = await http.SendAsync(request, ct);
		string text2 = await response.Content.ReadAsStringAsync(ct);
		if (!response.IsSuccessStatusCode)
		{
			string text3 = ((text2.Length > 500) ? text2.Substring(0, 500) : text2);
			string value = ((text2.Length > 10 && text2.All((char c) => "0123456789abcdefABCDEF".Contains(c))) ? $"[encrypted hex {text2.Length}c]" : text3);
			throw new AuthFailure($"G79 认证 HTTP {response.StatusCode}: {value}");
		}
		return Decrypt(Convert.FromHexString(text2.Trim().Trim('"')));
	}

	internal static async Task<string> SendAuthV2Async(HttpClient http, string authServer, string authv2, string userId, string userToken, CancellationToken ct)
	{
		string content = Convert.ToHexString(Encrypt(Utf8.GetBytes(authv2))).ToLowerInvariant();
		string s = DynamicToken("/authentication-v2", authv2, userToken);
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, authServer + "/authentication-v2");
		request.Headers.TryAddWithoutValidation("User-Agent", "libhttpclient/1.0.0.0");
		request.Headers.TryAddWithoutValidation("user-id", userId);
		request.Headers.TryAddWithoutValidation("user-token", Convert.ToHexString(Encoding.UTF8.GetBytes(s)).ToLowerInvariant());
		request.Content = new StringContent(content, Encoding.UTF8);
		request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		using HttpResponseMessage response = await http.SendAsync(request, ct);
		string text = await response.Content.ReadAsStringAsync(ct);
		if (!response.IsSuccessStatusCode)
		{
			string text2 = ((text.Length > 500) ? text.Substring(0, 500) : text);
			string value = ((text.Length > 10 && text.All((char c) => "0123456789abcdefABCDEF".Contains(c))) ? $"[encrypted hex {text.Length}c]" : text2);
			throw new AuthFailure($"G79 认证 HTTP {response.StatusCode}: {value}");
		}
		return Decrypt(Convert.FromHexString(text.Trim().Trim('"')));
	}

	private static string RandomAscii(int length)
	{
		Span<byte> obj = stackalloc byte[length];
		RandomNumberGenerator.Fill(obj);
		StringBuilder stringBuilder = new StringBuilder(length);
		Span<byte> span = obj;
		for (int i = 0; i < span.Length; i++)
		{
			byte b = span[i];
			stringBuilder.Append("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[b % "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Length]);
		}
		return stringBuilder.ToString();
	}

	internal static string SafeSnippet(string value)
	{
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		foreach (char c in value)
		{
			stringBuilder.Append(char.IsControl(c) ? ' ' : c);
		}
		string text = stringBuilder.ToString();
		if (text.Length <= 160)
		{
			return text;
		}
		return text.Substring(0, 160);
	}

	internal static string Sha256Prefix(string value)
	{
		return Convert.ToHexString(SHA256.HashData(Utf8.GetBytes(value))[..8]).ToLowerInvariant();
	}

	internal static string DescribeJson(string json)
	{
		try
		{
			JsonNode jsonNode = JsonNode.Parse(json);
			if (jsonNode is JsonObject source)
			{
				return string.Join(",", source.Select<KeyValuePair<string, JsonNode>, string>((KeyValuePair<string, JsonNode> pair) => pair.Key));
			}
			return jsonNode?.GetValueKind().ToString() ?? "null";
		}
		catch (JsonException)
		{
			return "not-json";
		}
	}
}
