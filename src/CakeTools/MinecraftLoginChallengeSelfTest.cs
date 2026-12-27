using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal static class MinecraftLoginChallengeSelfTest
{
	internal static void Run()
	{
		using RSA rSA = RSA.Create(1024);
		byte[] array = rSA.ExportSubjectPublicKeyInfo();
		byte[] array2 = new byte[4] { 1, 2, 3, 4 };
		byte[] array3 = (from i in Enumerable.Range(0, 16)
			select (byte)i).ToArray();
		using MemoryStream memoryStream = new MemoryStream();
		MinecraftWire.VarInt(memoryStream, 1);
		MinecraftWire.String(memoryStream, "test");
		MinecraftWire.VarInt(memoryStream, array.Length);
		memoryStream.Write(array);
		MinecraftWire.VarInt(memoryStream, array2.Length);
		memoryStream.Write(array2);
		memoryStream.WriteByte(1);
		MinecraftLoginChallenge minecraftLoginChallenge = MinecraftLoginChallenge.Parse(memoryStream.ToArray());
		if (!minecraftLoginChallenge.ShouldAuthenticate)
		{
			throw new Exception("Authentication flag lost.");
		}
		byte[] array4 = minecraftLoginChallenge.EncryptionResponse(array3);
		int position = 0;
		if (MinecraftWire.VarInt(array4, ref position) != 1)
		{
			throw new Exception("Response packet id.");
		}
		byte[][] array5 = new byte[2][] { array3, array2 };
		foreach (byte[] second in array5)
		{
			int num2 = MinecraftWire.VarInt(array4, ref position);
			if (!rSA.Decrypt(array4.AsSpan(position, num2).ToArray(), RSAEncryptionPadding.Pkcs1).SequenceEqual(second))
			{
				throw new Exception("RSA response field mismatch.");
			}
			position += num2;
		}
		if (position != array4.Length)
		{
			throw new Exception("Trailing RSA response bytes.");
		}
		bool flag = false;
		for (int num3 = 0; num3 < 100; num3++)
		{
			array3[0] = (byte)num3;
			byte[] array6 = SHA1.HashData(Encoding.Latin1.GetBytes("test").Concat(array3).Concat(array)
				.ToArray());
			bool flag2 = (array6[0] & 0x80) != 0;
			if (flag2)
			{
				flag = true;
				int num4 = 1;
				for (int num5 = array6.Length - 1; num5 >= 0; num5--)
				{
					int num6 = (array6[num5] ^ 0xFF) + num4;
					array6[num5] = (byte)num6;
					num4 = num6 >> 8;
				}
			}
			string text = (flag2 ? "-" : "") + Convert.ToHexString(array6).TrimStart('0').ToLowerInvariant();
			if (minecraftLoginChallenge.ServerHash(array3) != text)
			{
				throw new Exception("Signed server hash mismatch.");
			}
		}
		if (!flag)
		{
			throw new Exception("Negative server hash coverage missing.");
		}
		int[] array7 = new int[15]
		{
			5, 47, 735, 759, 760, 761, 764, 765, 766, 767,
			768, 772, 773, 774, 775
		};
		foreach (int protocol in array7)
		{
			using MemoryStream memoryStream2 = new MemoryStream();
			MinecraftWire.VarInt(memoryStream2, 1);
			MinecraftWire.String(memoryStream2, "test");
			array5 = new byte[2][] { array, array2 };
			foreach (byte[] array8 in array5)
			{
				if (protocol == 5)
				{
					memoryStream2.WriteByte((byte)(array8.Length >> 8));
					memoryStream2.WriteByte((byte)array8.Length);
				}
				else
				{
					MinecraftWire.VarInt(memoryStream2, array8.Length);
				}
				memoryStream2.Write(array8);
			}
			if (protocol >= 766)
			{
				memoryStream2.WriteByte(1);
			}
			byte[] valid = memoryStream2.ToArray();
			if (!MinecraftLoginChallenge.Parse(valid, protocol).ShouldAuthenticate)
			{
				throw new Exception("Legacy authentication default lost.");
			}
			Reject(delegate
			{
				MinecraftLoginChallenge.Parse(valid[..^1], protocol);
			});
			Reject(delegate
			{
				byte[] array9 = valid;
				int num8 = 0;
				byte[] array10 = new byte[1 + array9.Length];
				ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array9);
				readOnlySpan.CopyTo(new Span<byte>(array10).Slice(num8, readOnlySpan.Length));
				num8 += readOnlySpan.Length;
				array10[num8] = 0;
				MinecraftLoginChallenge.Parse(array10, protocol);
			});
			if (protocol >= 766)
			{
				valid[^1] = 0;
				if (MinecraftLoginChallenge.Parse(valid, protocol).ShouldAuthenticate)
				{
					throw new Exception("Explicit false authentication flag lost.");
				}
				valid[^1] = 2;
				Reject(delegate
				{
					MinecraftLoginChallenge.Parse(valid, protocol);
				});
			}
		}
		byte[] packet = memoryStream.ToArray().Concat(new byte[1]).ToArray();
		try
		{
			MinecraftLoginChallenge.Parse(packet);
		}
		catch (FormatException)
		{
			return;
		}
		throw new Exception("Trailing encryption request accepted.");
	}

	private static void Reject(Action parse)
	{
		try
		{
			parse();
		}
		catch (FormatException)
		{
			return;
		}
		throw new Exception("Malformed versioned encryption request accepted.");
	}
}
