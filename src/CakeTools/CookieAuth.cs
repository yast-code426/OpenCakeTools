using System;
using System.Linq;
using System.Text.Json.Nodes;

namespace CakeTools;

internal static class CookieAuth
{
	internal static string Normalize(string value)
	{
		if (string.IsNullOrWhiteSpace(value) || value.Length > 16384 || value.Any(char.IsControl))
		{
			throw new AuthFailure("Cookie / Sauth 内容无效或过长。");
		}
		try
		{
			JsonObject jsonObject = (JsonNode.Parse(value) as JsonObject) ?? throw new FormatException();
			if (jsonObject["sauth_json"] is JsonValue jsonValue)
			{
				jsonObject = (JsonNode.Parse(jsonValue.GetValue<string>()) as JsonObject) ?? throw new FormatException();
			}
			Require(jsonObject, "sdkuid");
			Require(jsonObject, "sessionid");
			Require(jsonObject, "login_channel");
			return jsonObject.ToJsonString();
		}
		catch (AuthFailure)
		{
			throw;
		}
		catch
		{
			throw new AuthFailure("Cookie / Sauth 必须是包含 sdkuid、sessionid 和 login_channel 的 JSON。");
		}
	}

	private static void Require(JsonObject root, string name)
	{
		string text = root[name]?.ToString() ?? "";
		int length = text.Length;
		bool flag = ((length < 1 || length > 4096) ? true : false);
		if (flag || text.Any(char.IsControl))
		{
			throw new AuthFailure("Cookie / Sauth 缺少必要字段。");
		}
	}
}
