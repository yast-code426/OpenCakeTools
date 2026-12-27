using System;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal static class LegacyLocalAuthCipher
{
	private static readonly byte[] Key = Encoding.ASCII.GetBytes("49rgB9ur2B69UWYy");

	private static readonly byte[] Iv = Encoding.ASCII.GetBytes("6743301857221085");

	internal static byte[] Encrypt(ReadOnlySpan<byte> plain)
	{
		if (plain.Length == 0 || plain.Length > 65537)
		{
			throw new ArgumentException("Invalid local packet size.");
		}
		int num = (16 - plain.Length % 16) % 16;
		byte[] array = new byte[plain.Length + num];
		plain.CopyTo(array);
		if (num > 0)
		{
			array.AsSpan(plain.Length).Fill((byte)num);
		}
		try
		{
			using Aes aes = Aes.Create();
			aes.Key = Key;
			return aes.EncryptCbc(array, Iv, PaddingMode.None);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
	}

	internal static byte[] Decrypt(ReadOnlySpan<byte> encrypted)
	{
		if (encrypted.Length == 0 || encrypted.Length > 65552 || encrypted.Length % 16 != 0)
		{
			throw new FormatException("Local ciphertext must contain complete AES blocks.");
		}
		using Aes aes = Aes.Create();
		aes.Key = Key;
		return aes.DecryptCbc(encrypted, Iv, PaddingMode.None);
	}
}
