using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal static class LaunchToken
{
	private static readonly byte[] Key = Encoding.ASCII.GetBytes("debbde3548928fab");

	private const string Iv = "afd4c5c5a7c456a1";

	private const string Alphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

	internal static string Encrypt(string userToken)
	{
		ArgumentException.ThrowIfNullOrEmpty(userToken, "userToken");
		string s = RandomNumberGenerator.GetString("abcdefghijklmnopqrstuvwxyz0123456789", 8) + userToken + RandomNumberGenerator.GetString("abcdefghijklmnopqrstuvwxyz0123456789", 8);
		byte[] bytes = Encoding.ASCII.GetBytes(s);
		using Aes aes = Aes.Create();
		aes.Mode = CipherMode.CBC;
		aes.Padding = PaddingMode.Zeros;
		aes.Key = Key;
		aes.IV = Encoding.ASCII.GetBytes("afd4c5c5a7c456a1");
		return Convert.ToHexString(aes.EncryptCbc(bytes, aes.IV, PaddingMode.Zeros));
	}

	internal static bool TryUnwrap(string? hex, out string userToken)
	{
		userToken = "";
		if (string.IsNullOrWhiteSpace(hex) || hex.Length < 64 || hex.Length % 32 != 0 || !hex.All(Uri.IsHexDigit))
		{
			return false;
		}
		try
		{
			using Aes aes = Aes.Create();
			aes.Mode = CipherMode.CBC;
			aes.Padding = PaddingMode.None;
			aes.Key = Key;
			aes.IV = Encoding.ASCII.GetBytes("afd4c5c5a7c456a1");
			byte[] bytes = aes.DecryptCbc(Convert.FromHexString(hex), aes.IV, PaddingMode.None);
			string text = Encoding.ASCII.GetString(bytes).TrimEnd('\0');
			if (text.Length < 32 || text.Any((char c) => c < ' ' || c > '~'))
			{
				return false;
			}
			string text2 = text;
			userToken = text2.Substring(8, text2.Length - 8 - 8);
			return userToken.Length > 0;
		}
		catch
		{
			return false;
		}
	}
}
