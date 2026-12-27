using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class NetworkLoggingHandler : DelegatingHandler
{
	private const int MaxCapturedTextBytes = 8388608;

	private static long sequence;

	public NetworkLoggingHandler(HttpMessageHandler inner)
		: base(inner)
	{
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		long id = Interlocked.Increment(ref sequence);
		string target = SafeTarget(request.RequestUri);
		Stopwatch timer = Stopwatch.StartNew();
		try
		{
			HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
			timer.Stop();
			string response2 = await CaptureResponse(response, cancellationToken);
			NetworkLog.WriteResponse(target, (int)response.StatusCode, SafeText(response.ReasonPhrase, 80), timer.ElapsedMilliseconds, response2);
			return response;
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			NetworkLog.Write($"[HTTP {id}] {target} <- canceled {timer.ElapsedMilliseconds}ms");
			throw;
		}
		catch (Exception ex2)
		{
			NetworkLog.Write($"[HTTP {id}] {target} <- error={ex2.GetType().Name} {timer.ElapsedMilliseconds}ms");
			throw;
		}
	}

	private static async Task<string> CaptureResponse(HttpResponseMessage response, CancellationToken ct)
	{
		if (!NetworkLog.Enabled || response.Content == null)
		{
			return "<logging-off>";
		}
		string text = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant() ?? "";
		long? contentLength = response.Content.Headers.ContentLength;
		bool flag = text.StartsWith("text/", StringComparison.Ordinal);
		if (!flag)
		{
			bool flag2 = ((text == "application/json" || text == "application/problem+json") ? true : false);
			flag = flag2;
		}
		if (!flag || (contentLength.HasValue && contentLength.GetValueOrDefault() > 8388608))
		{
			return "<body-omitted; non-text-or-too-large>";
		}
		byte[] array;
		try
		{
			array = await response.Content.ReadAsByteArrayAsync(ct);
		}
		catch
		{
			return "<body-unreadable>";
		}
		if (array.Length > 8388608)
		{
			return "<body-omitted; too-large>";
		}
		ByteArrayContent byteArrayContent = new ByteArrayContent(array);
		foreach (KeyValuePair<string, IEnumerable<string>> header in response.Content.Headers)
		{
			byteArrayContent.Headers.TryAddWithoutValidation(header.Key, header.Value);
		}
		response.Content.Dispose();
		response.Content = byteArrayContent;
		return SanitizePayload(array);
	}

	private static string SanitizePayload(byte[] bytes)
	{
		if (bytes.Length == 0)
		{
			return "<empty>";
		}
		string text = Encoding.UTF8.GetString(bytes);
		try
		{
			JsonNode jsonNode = JsonNode.Parse(text);
			return (jsonNode == null) ? "<empty>" : SanitizeNode(jsonNode).ToJsonString();
		}
		catch (JsonException)
		{
			return SafeMessage(text);
		}
	}

	private static JsonNode SanitizeNode(JsonNode node, string? key = null)
	{
		if (IsSensitiveKey(key))
		{
			return JsonValue.Create("<redacted>");
		}
		if (node is JsonObject jsonObject)
		{
			JsonObject jsonObject2 = new JsonObject();
			{
				foreach (KeyValuePair<string, JsonNode> item in jsonObject)
				{
					jsonObject2[item.Key] = ((item.Value == null) ? null : SanitizeNode(item.Value, item.Key));
				}
				return jsonObject2;
			}
		}
		if (node is JsonArray jsonArray)
		{
			JsonArray jsonArray2 = new JsonArray();
			{
				foreach (JsonNode item2 in jsonArray)
				{
					jsonArray2.Add((item2 == null) ? null : SanitizeNode(item2));
				}
				return jsonArray2;
			}
		}
		if (node is JsonValue jsonValue && IsSafeResponseKey(key))
		{
			if (jsonValue.TryGetValue<string>(out string value))
			{
				return JsonValue.Create(SafeMessage(value));
			}
			return JsonNode.Parse(jsonValue.ToJsonString());
		}
		return JsonValue.Create("<redacted>");
	}

	private static bool IsSafeResponseKey(string? key)
	{
		switch (key?.ToLowerInvariant())
		{
		case "message":
		case "subcode":
		case "error":
		case "popup":
		case "code":
		case "status":
		case "msg":
		case "error_code":
		case "error_msg":
			return true;
		default:
			return false;
		}
	}

	private static bool IsSensitiveKey(string? key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		string text = key.ToLowerInvariant();
		bool flag = text.Contains("cookie", StringComparison.Ordinal) || text.Contains("sauth", StringComparison.Ordinal) || text.Contains("password", StringComparison.Ordinal) || text.Contains("token", StringComparison.Ordinal) || text.Contains("secret", StringComparison.Ordinal) || text.Contains("auth", StringComparison.Ordinal) || text.Contains("session", StringComparison.Ordinal) || text.Contains("signature", StringComparison.Ordinal) || text.Contains("credential", StringComparison.Ordinal);
		if (!flag)
		{
			bool flag2;
			switch (text)
			{
			case "uid":
			case "state":
			case "deviceid":
			case "udid":
			case "captcha":
			case "verify_url":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	private static string SafeMessage(string? value)
	{
		return Regex.Replace(Regex.Replace(SafeText(value, 4096), "https?://[^\\s\"'<>]+", "<url-redacted>", RegexOptions.IgnoreCase), "(?i)(cookie|sauth|password|token|secret|session|signature|authorization|uid|state)=([^&\\s]+)", "$1=<redacted>");
	}

	private static string SafeText(string? value, int maxLength)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(Math.Min(value.Length, maxLength));
		foreach (char c in value)
		{
			if (stringBuilder.Length >= maxLength)
			{
				stringBuilder.Append('…');
				break;
			}
			StringBuilder stringBuilder2 = stringBuilder;
			bool flag = ((c == '\n' || c == '\r') ? true : false);
			stringBuilder2.Append(flag ? ' ' : c);
		}
		return stringBuilder.ToString();
	}

	internal static string SafeTarget(Uri? uri)
	{
		if (uri == null)
		{
			return "<unknown>";
		}
		string text = (uri.IsDefaultPort ? "" : (":" + uri.Port.ToString(CultureInfo.InvariantCulture)));
		string text2 = ((uri.AbsolutePath.Length <= 256) ? uri.AbsolutePath : (uri.AbsolutePath.Substring(0, 256) + "…"));
		return uri.Scheme + "://" + uri.Host + text + text2;
	}
}
