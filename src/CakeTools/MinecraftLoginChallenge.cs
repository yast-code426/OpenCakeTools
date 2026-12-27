using System;
using System.Buffers.Binary;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal sealed record MinecraftLoginChallenge(string ServerId, byte[] PublicKey, byte[] VerifyToken, bool ShouldAuthenticate)
{
	internal static MinecraftLoginChallenge Parse(byte[] packet, int protocol = 772)
	{
		MinecraftWire.RequireLoginProtocol(protocol);
		int position = 0;
		if (MinecraftWire.VarInt(packet, ref position) != 1)
		{
			throw new FormatException("Expected upstream encryption request.");
		}
		string serverId = MinecraftWire.String(packet, ref position, 20);
		byte[] array = ReadBytes(packet, ref position, 4096, protocol);
		byte[] verifyToken = ReadBytes(packet, ref position, 1024, protocol);
		bool shouldAuthenticate = protocol < 766 || MinecraftWire.Boolean(packet, ref position);
		if (position != packet.Length)
		{
			throw new FormatException("Trailing encryption request data.");
		}
		using RSA rSA = RSA.Create();
		rSA.ImportSubjectPublicKeyInfo(array, out var bytesRead);
		if (bytesRead != array.Length || rSA.KeySize < 1024)
		{
			throw new FormatException("Invalid server public key.");
		}
		return new MinecraftLoginChallenge(serverId, array, verifyToken, shouldAuthenticate);
	}

	private static byte[] ReadBytes(byte[] packet, ref int position, int maximum, int protocol)
	{
		int num;
		if (protocol == 5)
		{
			int start = position;
			MinecraftWire.Skip(packet, ref position, 2);
			num = BinaryPrimitives.ReadInt16BigEndian(packet.AsSpan(start, 2));
		}
		else
		{
			num = MinecraftWire.VarInt(packet, ref position);
		}
		if (num <= 0 || num > maximum || num > packet.Length - position)
		{
			throw new FormatException("Invalid encryption request byte array.");
		}
		byte[] result = packet.AsSpan(position, num).ToArray();
		position += num;
		return result;
	}

	internal string ServerHash(ReadOnlySpan<byte> sharedSecret)
	{
		if (sharedSecret.Length != 16)
		{
			throw new ArgumentException("Expected 16-byte shared secret.");
		}
		using IncrementalHash incrementalHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
		incrementalHash.AppendData(Encoding.Latin1.GetBytes(ServerId));
		incrementalHash.AppendData(sharedSecret);
		incrementalHash.AppendData(PublicKey);
		BigInteger value = new BigInteger(incrementalHash.GetHashAndReset(), isUnsigned: false, isBigEndian: true);
		string text = BigInteger.Abs(value).ToString("x").TrimStart('0');
		if (text.Length == 0)
		{
			text = "0";
		}
		return (value.Sign < 0) ? ("-" + text) : text;
	}

	internal byte[] EncryptionResponse(ReadOnlySpan<byte> sharedSecret, int protocol = 772)
	{
		MinecraftWire.RequireLoginProtocol(protocol);
		if (sharedSecret.Length != 16)
		{
			throw new ArgumentException("Expected 16-byte shared secret.");
		}
		using RSA rSA = RSA.Create();
		rSA.ImportSubjectPublicKeyInfo(PublicKey, out var _);
		using MemoryStream memoryStream = new MemoryStream();
		MinecraftWire.VarInt(memoryStream, 1);
		byte[][] array = new byte[2][]
		{
			rSA.Encrypt(sharedSecret.ToArray(), RSAEncryptionPadding.Pkcs1),
			rSA.Encrypt(VerifyToken, RSAEncryptionPadding.Pkcs1)
		};
		Span<byte> span = stackalloc byte[2];
		for (int i = 0; i < array.Length; i++)
		{
			bool flag = i == 1;
			if (flag)
			{
				bool flag2 = (uint)(protocol - 759) <= 1u;
				flag = flag2;
			}
			if (flag)
			{
				memoryStream.WriteByte(1);
			}
			byte[] array2 = array[i];
			if (protocol == 5)
			{
				BinaryPrimitives.WriteInt16BigEndian(span, checked((short)array2.Length));
				memoryStream.Write(span);
			}
			else
			{
				MinecraftWire.VarInt(memoryStream, array2.Length);
			}
			memoryStream.Write(array2);
		}
		return memoryStream.ToArray();
	}
}
