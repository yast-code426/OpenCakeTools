using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CakeTools;

internal static class SafeReason
{
	internal const int MaximumLength = 512;

	private static readonly Regex Sensitive = new Regex("(?i)(?:https?://\\S+|\\b(?:access[_-]?token|token|password|secret|authorization|bearer|sauth|session[_-]?id|sdk[_-]?uid|game[_-]?id|public[_-]?key|private[_-]?key)\\b[\\\"']?\\s*[:=]?\\s*[\\\"']?\\S+|\\b[a-z0-9._%+-]+@[a-z0-9.-]+\\.[a-z]{2,63}\\b|\\b(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\\.)+[a-z]{2,63}\\b(?::\\d{1,5})?|\\b(?:\\d{1,3}\\.){3}\\d{1,3}(?::\\d+)?|\\[[0-9a-f:]+(?:%[^\\]]+)?\\](?::\\d+)?|(?<!\\w)(?:[0-9a-f]{0,4}:){2,}[0-9a-f:]*(?!\\w)|[a-z0-9_+/=.-]{16,})", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50.0));

	internal static string Sanitize(string text)
	{
		if (text.Length > 4096)
		{
			return "服务器拒绝了本次登录（原因过长）。";
		}
		try
		{
			text = Sensitive.Replace(text, "[已隐藏]");
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < text.Length; i++)
			{
				if (stringBuilder.Length >= 512)
				{
					break;
				}
				char c = text[i];
				if (c == '§')
				{
					if (i + 1 < text.Length)
					{
						i++;
					}
				}
				else if (!char.IsControl(c) && !char.IsSurrogate(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format)
				{
					stringBuilder.Append(c);
				}
			}
			return (stringBuilder.Length == 0) ? "服务器拒绝了本次登录。" : stringBuilder.ToString();
		}
		catch (RegexMatchTimeoutException)
		{
			return "服务器拒绝了本次登录。";
		}
	}
}
