using System;
using System.Collections.Generic;
using System.IO;

namespace CakeTools.BedrockProtocol;

internal sealed class BedrockPacketCodec
{
	private readonly BedrockEncryption encryption;

	private CompressionAlgorithm compressionAlgorithm;

	private int compressionThreshold = 256;

	private bool compressionEnabled;

	internal BedrockPacketCodec(BedrockEncryption encryption)
	{
		this.encryption = encryption;
	}

	internal void EnableCompression(CompressionAlgorithm algorithm, int threshold = 256)
	{
		compressionAlgorithm = algorithm;
		compressionThreshold = ((threshold > 0) ? threshold : 256);
		compressionEnabled = true;
	}

	internal BedrockPacket[] Decode(byte[] rawGameData)
	{
		return Decode(rawGameData, decrypt: true);
	}

	internal BedrockPacket[] DecodeLax(byte[] rawGameData)
	{
		return Decode(rawGameData, decrypt: true, verifyTrailer: false);
	}

	internal BedrockPacket[] Decode(byte[] rawGameData, bool decrypt)
	{
		return Decode(rawGameData, decrypt, verifyTrailer: true);
	}

	private BedrockPacket[] Decode(byte[] rawGameData, bool decrypt, bool verifyTrailer)
	{
		byte[] array = rawGameData;
		if (decrypt && encryption.Enabled)
		{
			array = encryption.Decrypt(array, verifyTrailer);
		}
		if (compressionEnabled)
		{
			array = BedrockCompression.Decompress(array, compressionAlgorithm);
		}
		List<BedrockPacket> list = ParsePackets(array, 0);
		if (list.Count == 0 && array.Length >= 3)
		{
			list = ParsePackets(array, 1);
		}
		return list.ToArray();
	}

	private static List<BedrockPacket> ParsePackets(byte[] data, int startOffset)
	{
		List<BedrockPacket> list = new List<BedrockPacket>();
		int offset = startOffset;
		while (offset < data.Length)
		{
			int num = ReadVarInt(data, ref offset);
			if (num <= 0 || offset + num > data.Length)
			{
				break;
			}
			int num2 = offset;
			int id = ReadVarInt(data, ref offset) & 0x3FF;
			int num3 = num - (offset - num2);
			if (num3 < 0)
			{
				break;
			}
			byte[] array = new byte[num3];
			if (num3 > 0)
			{
				Buffer.BlockCopy(data, offset, array, 0, num3);
			}
			offset = num2 + num;
			list.Add(new BedrockPacket(id, array));
		}
		return list;
	}

	internal byte[] Encode(BedrockPacket[] packets)
	{
		using MemoryStream memoryStream = new MemoryStream();
		for (int i = 0; i < packets.Length; i++)
		{
			BedrockPacket bedrockPacket = packets[i];
			using MemoryStream memoryStream2 = new MemoryStream();
			WriteVarInt(memoryStream2, bedrockPacket.Id & 0x3FF);
			memoryStream2.Write(bedrockPacket.Payload);
			byte[] array = memoryStream2.ToArray();
			WriteVarInt(memoryStream, array.Length);
			memoryStream.Write(array);
		}
		byte[] array2 = memoryStream.ToArray();
		if (compressionEnabled)
		{
			array2 = BedrockCompression.Compress(array2, compressionAlgorithm, compressionThreshold);
		}
		if (encryption.Enabled)
		{
			array2 = encryption.Encrypt(array2);
		}
		return array2;
	}

	internal byte[] EncodeSingle(BedrockPacket packet)
	{
		return Encode(new BedrockPacket[1] { packet });
	}

	internal byte[] EncodeSingleUncompressed(BedrockPacket packet)
	{
		using MemoryStream memoryStream = new MemoryStream();
		using MemoryStream memoryStream2 = new MemoryStream();
		WriteVarInt(memoryStream2, packet.Id & 0x3FF);
		memoryStream2.Write(packet.Payload);
		byte[] array = memoryStream2.ToArray();
		WriteVarInt(memoryStream, array.Length);
		memoryStream.Write(array);
		byte[] array2 = memoryStream.ToArray();
		if (encryption.Enabled)
		{
			array2 = encryption.Encrypt(array2);
		}
		byte[] array3 = new byte[1 + array2.Length];
		array3[0] = 0;
		Buffer.BlockCopy(array2, 0, array3, 1, array2.Length);
		return array3;
	}

	internal static int ReadVarInt(ReadOnlySpan<byte> data, ref int offset)
	{
		int num = 0;
		int num2 = 0;
		while (offset < data.Length)
		{
			byte b = data[offset++];
			num |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				return num;
			}
			num2 += 7;
			if (num2 > 35)
			{
				throw new InvalidDataException("VarInt 超出范围。");
			}
		}
		return num;
	}

	internal static void WriteVarInt(Stream output, int value)
	{
		uint num;
		for (num = (uint)value; num >= 128; num >>= 7)
		{
			output.WriteByte((byte)(num | 0x80));
		}
		output.WriteByte((byte)num);
	}

	internal static byte[] WriteVarIntBytes(int value)
	{
		using MemoryStream memoryStream = new MemoryStream(5);
		WriteVarInt(memoryStream, value);
		return memoryStream.ToArray();
	}
}
