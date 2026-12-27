using System;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal static class X19HttpCodec
{
	private static readonly string[] Keys = new string[16]
	{
		"MK6mipwmOUedplb6", "OtEylfId6dyhrfdn", "VNbhn5mvUaQaeOo9", "bIEoQGQYjKd02U0J", "fuaJrPwaH2cfXXLP", "LEkdyiroouKQ4XN1", "jM1h27H4UROu427W", "DhReQada7gZybTDk", "ZGXfpSTYUvcdKqdY", "AZwKf7MWZrJpGR5W",
		"amuvbcHw38TcSyPU", "SI4QotspbjhyFdT0", "VP4dhjKnDGlSJtbB", "UXDZx4KhZywQ2tcn", "NIK73ZNvNqzva4kd", "WeiW7qU766Q1YQZI"
	};

	private static readonly UTF8Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	internal static byte[] Encrypt(string json)
	{
		byte[] bytes = Utf8.GetBytes(json);
		byte[] array;
		checked
		{
			array = new byte[unchecked(checked(bytes.Length + 16 + 15) / 16) * 16];
		}
		try
		{
			bytes.CopyTo(array, 0);
			Encoding.ASCII.GetBytes(Convert.ToHexString(RandomNumberGenerator.GetBytes(8))).CopyTo(array, bytes.Length);
			byte b = (byte)((RandomNumberGenerator.GetInt32(16) << 4) | 2);
			byte[] bytes2 = Encoding.ASCII.GetBytes(Convert.ToHexString(RandomNumberGenerator.GetBytes(8)));
			using Aes aes = Aes.Create();
			aes.Key = Encoding.ASCII.GetBytes(Keys[b >> 4]);
			byte[] array2 = aes.EncryptCbc(array, bytes2, PaddingMode.None);
			byte[] array3 = new byte[16 + array2.Length + 1];
			bytes2.CopyTo(array3, 0);
			array2.CopyTo(array3, 16);
			array3[^1] = b;
			return array3;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(bytes);
			CryptographicOperations.ZeroMemory(array);
		}
	}

	internal static string Decrypt(ReadOnlySpan<byte> wire)
	{
		if (wire.Length < 33 || (wire.Length - 17) % 16 != 0)
		{
			throw new AuthFailure("X19 加密响应的长度无效。");
		}
		using Aes aes = Aes.Create();
		aes.Key = Encoding.ASCII.GetBytes(Keys[wire[wire.Length - 1] >> 4]);
		byte[] array = aes.DecryptCbc(wire.Slice(16, wire.Length - 17), wire.Slice(0, 16), PaddingMode.None);
		try
		{
			int num = array.Length;
			int num2 = 0;
			while (num > 0 && num2 < 16)
			{
				if (array[--num] != 0)
				{
					num2++;
				}
			}
			if (num2 != 16)
			{
				throw new AuthFailure("X19 加密响应的尾部无效。");
			}
			return Utf8.GetString(array, 0, num);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
	}

	internal static string DynamicToken(string path, string body, string platformToken)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(Md(Md(platformToken) + body + "0eGsBkhl" + path.TrimEnd('?')));
		byte[] array = new byte[bytes.Length];
		for (int i = 0; i < bytes.Length; i++)
		{
			array[i] = (byte)(((bytes[i] << 6) | (bytes[(i + 1) % bytes.Length] >> 2)) ^ bytes[i]);
		}
		return Convert.ToBase64String(array).Substring(0, 16).Replace('+', 'm')
			.Replace('/', 'o') + "1";
		static string Md(string value)
		{
			return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
		}
	}
}
