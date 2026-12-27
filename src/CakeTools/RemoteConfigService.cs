using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class RemoteConfigService
{
	internal const string BaseAddress = "https://api.ctcake.gay/";

	private const string ClientSecret = "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f";

	private readonly HttpClient http;

	internal RemoteConfigService(HttpClient? http = null)
	{
		this.http = http ?? new HttpClient(new NetworkLoggingHandler(new HttpClientHandler()))
		{
			BaseAddress = new Uri("https://api.ctcake.gay/"),
			Timeout = TimeSpan.FromSeconds(15.0)
		};
	}

	internal async Task<YggdrasilOptions> FetchAuthenticationOptions(string version, CancellationToken token)
	{
		using HttpResponseMessage response = await Send("/api/v1/auth-manifest", token);
		using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
		JsonElement rootElement = jsonDocument.RootElement;
		string text = rootElement.GetProperty("salt").GetString() ?? "";
		string text2 = rootElement.GetProperty("launcherVersion").GetString() ?? "";
		string text3 = rootElement.GetProperty("channel").GetString() ?? "";
		if (!Regex.IsMatch(text, "^[A-Fa-f0-9]{32}$") || text2.Length == 0 || text3.Length == 0 || !rootElement.GetProperty("gameVersions").EnumerateArray().Any((JsonElement x) => x.GetString() == version))
		{
			throw new AuthFailure("当前服务器协议暂不支持");
		}
		return new YggdrasilOptions(text2, text3, text.ToUpperInvariant());
	}

	internal async Task<ForwardingPreset[]> FetchForwardingPresets(CancellationToken token)
	{
		using HttpResponseMessage response = await Send("/api/v1/forwarding-presets", token);
		using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
		JsonElement property = jsonDocument.RootElement.GetProperty("presets");
		if (property.ValueKind != JsonValueKind.Array || property.GetArrayLength() > 100)
		{
			throw new AuthFailure("包转发预设无效。");
		}
		List<ForwardingPreset> list = new List<ForwardingPreset>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JsonElement item in property.EnumerateArray())
		{
			string text = item.GetProperty("id").GetString() ?? "";
			string text2 = item.GetProperty("name").GetString() ?? "";
			string text3 = item.GetProperty("version").GetString() ?? "";
			string text4 = item.GetProperty("keyword").GetString() ?? "";
			bool flag = !Regex.IsMatch(text, "^[a-z0-9][a-z0-9_-]{0,63}$") || text == "custom" || !hashSet.Add(text);
			if (!flag)
			{
				int length = text2.Length;
				bool flag2 = ((length < 1 || length > 80) ? true : false);
				flag = flag2;
			}
			bool flag3 = flag || text2.Any(char.IsControl);
			if (!flag3)
			{
				bool flag2;
				switch (text3)
				{
				case "1.20.1":
				case "1.21.8":
				case "1.21.11":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag3 = !flag2;
			}
			bool flag4 = flag3;
			if (!flag4)
			{
				int length = text4.Length;
				bool flag2 = ((length < 1 || length > 100) ? true : false);
				flag4 = flag2;
			}
			if (flag4 || text4.Any(char.IsControl) || text4.StartsWith("@window:", StringComparison.Ordinal))
			{
				throw new AuthFailure("包转发预设无效。");
			}
			list.Add(new ForwardingPreset(text, text2, text3, text4));
		}
		return list.ToArray();
	}

	internal async Task<UpdateManifest?> CheckForUpdate(string currentVersion, CancellationToken token)
	{
		using HttpResponseMessage response = await Send("/api/v1/update-manifest", token, throwOnError: false);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}
		using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
		JsonElement rootElement = jsonDocument.RootElement;
		string text = rootElement.GetProperty("version").GetString() ?? "";
		if (string.CompareOrdinal(text, currentVersion) <= 0)
		{
			return null;
		}
		return new UpdateManifest(text, rootElement.GetProperty("mandatory").GetBoolean(), rootElement.GetProperty("notesMarkdown").GetString() ?? "", new Uri(new Uri("https://api.ctcake.gay/"), rootElement.GetProperty("url").GetString() ?? ""), rootElement.GetProperty("sha256").GetString() ?? "", rootElement.GetProperty("size").GetInt64());
	}

	internal async Task<Announcement?> CheckAnnouncement(CancellationToken token)
	{
		using HttpResponseMessage response = await Send("/api/v1/announcement", token, throwOnError: false);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}
		using JsonDocument jsonDocument = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
		JsonElement rootElement = jsonDocument.RootElement;
		string? obj = rootElement.GetProperty("id").GetString() ?? "";
		string text = rootElement.GetProperty("title").GetString() ?? "";
		string text2 = rootElement.GetProperty("body").GetString() ?? "";
		int length = obj.Length;
		bool flag = ((length < 1 || length > 64) ? true : false);
		bool flag2 = flag;
		if (!flag2)
		{
			int length2 = text.Length;
			bool flag3 = ((length2 < 1 || length2 > 160) ? true : false);
			flag2 = flag3;
		}
		bool flag4 = flag2;
		if (!flag4)
		{
			int length2 = text2.Length;
			bool flag3 = ((length2 < 1 || length2 > 12000) ? true : false);
			flag4 = flag3;
		}
		if (flag4)
		{
			throw new AuthFailure("公告清单无效。");
		}
		return new Announcement(obj, text, text2);
	}

	internal async Task ReportTelemetry(string eventName, CancellationToken token)
	{
		if ((!(eventName == "app_start") && !(eventName == "game_start")) || 1 == 0)
		{
			return;
		}
		string text = TelemetryIdentity.TryGet();
		if (text == null)
		{
			return;
		}
		JsonObject jsonObject = new JsonObject
		{
			["event"] = eventName,
			["installationId"] = text,
			["version"] = UpdateInstaller.CurrentVersion
		};
		using StringContent content = new StringContent(jsonObject.ToJsonString(), Encoding.UTF8, "application/json");
		using (await Send("/api/v1/telemetry", token, throwOnError: false, HttpMethod.Post, content))
		{
		}
	}

	private async Task<HttpResponseMessage> Send(string path, CancellationToken token, bool throwOnError = true, HttpMethod? method = null, HttpContent? content = null)
	{
		if ((object)method == null)
		{
			method = HttpMethod.Get;
		}
		long num = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		string text = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
		string s = method.Method + "\n" + path + "\n" + num + "\n" + text;
		string requestUri = "/index.php?route=" + Uri.EscapeDataString(path) + "&ts=" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
		using HttpRequestMessage request = new HttpRequestMessage(method, requestUri)
		{
			Content = content
		};
		request.Headers.Add("X-Cake-Timestamp", num.ToString());
		request.Headers.Add("X-Cake-Nonce", text);
		request.Headers.Add("X-Cake-Signature", Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f"), Encoding.UTF8.GetBytes(s))).ToLowerInvariant());
		HttpResponseMessage httpResponseMessage = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
		if (throwOnError && !httpResponseMessage.IsSuccessStatusCode)
		{
			httpResponseMessage.Dispose();
			throw new AuthFailure("配置服务暂时不可用。");
		}
		return httpResponseMessage;
	}
}
