using System;
using System.IO;
using System.IO.Compression;

namespace CakeTools.BedrockProtocol;

internal static class BedrockCompression
{
	internal const int DefaultThreshold = 256;

	internal static byte[] Compress(byte[] data, CompressionAlgorithm algorithm, int threshold)
	{
		if (algorithm == (CompressionAlgorithm)2)
		{
			algorithm = CompressionAlgorithm.Deflate;
		}
		switch (algorithm)
		{
		case CompressionAlgorithm.None:
			return data;
		default:
			throw new NotSupportedException($"Unsupported compression: {algorithm}");
		case CompressionAlgorithm.Deflate:
		{
			using MemoryStream memoryStream = new MemoryStream();
			memoryStream.WriteByte(0);
			using (DeflateStream deflateStream = new DeflateStream(memoryStream, CompressionLevel.Fastest, leaveOpen: true))
			{
				deflateStream.Write(data);
			}
			return memoryStream.ToArray();
		}
		}
	}

	internal static byte[] Decompress(ReadOnlySpan<byte> data, CompressionAlgorithm algorithm)
	{
		if (algorithm == (CompressionAlgorithm)2)
		{
			algorithm = CompressionAlgorithm.Deflate;
		}
		if (algorithm == CompressionAlgorithm.None)
		{
			return data.ToArray();
		}
		if (data.Length < 1)
		{
			throw new InvalidDataException("Empty compressed payload.");
		}
		if (data[0] != 0)
		{
			return data.ToArray();
		}
		byte[] array = data.Slice(1).ToArray();
		try
		{
			using MemoryStream stream = new MemoryStream(array);
			using DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress);
			using MemoryStream memoryStream = new MemoryStream();
			deflateStream.CopyTo(memoryStream);
			return memoryStream.ToArray();
		}
		catch (InvalidDataException)
		{
			return ZlibDecompress(array);
		}
	}

	private static byte[] Prepend(byte[] body, int declaredLength)
	{
		using MemoryStream memoryStream = new MemoryStream();
		WriteVarint(memoryStream, declaredLength);
		memoryStream.Write(body);
		return memoryStream.ToArray();
	}

	private static byte[] ZlibCompress(byte[] data)
	{
		using MemoryStream memoryStream = new MemoryStream();
		using (ZLibStream zLibStream = new ZLibStream(memoryStream, CompressionLevel.Fastest, leaveOpen: true))
		{
			zLibStream.Write(data);
		}
		return memoryStream.ToArray();
	}

	private static byte[] ZlibDecompress(ReadOnlySpan<byte> data)
	{
		using MemoryStream stream = new MemoryStream(data.ToArray());
		using ZLibStream zLibStream = new ZLibStream(stream, CompressionMode.Decompress);
		using MemoryStream memoryStream = new MemoryStream();
		zLibStream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	private static byte[] SnappyCompressBody(byte[] data)
	{
		byte[] array = new byte[SnappyMaxCompressedLength(data.Length)];
		int num = SnappyEncode(data, array);
		return array[..num];
	}

	private static int SnappyMaxCompressedLength(int length)
	{
		return 32 + length + length / 6;
	}

	private static int SnappyEncode(ReadOnlySpan<byte> input, Span<byte> output)
	{
		int num = 0;
		num += WriteVarint(output.Slice(num), input.Length);
		int num2;
		for (int i = 0; i < input.Length; i += num2)
		{
			num2 = Math.Min(input.Length - i, 60);
			if (num2 <= 60)
			{
				output[num++] = (byte)(num2 - 1 << 2);
			}
			input.Slice(i, num2).CopyTo(output.Slice(num));
			num += num2;
		}
		return num;
	}

	private static byte[] SnappyDecode(ReadOnlySpan<byte> input)
	{
		int offset = 0;
		int num = ReadVarint(input, ref offset);
		if (num < 0 || num > 16777216)
		{
			throw new InvalidDataException($"Snappy uncompressed length out of range: {num}");
		}
		byte[] array = new byte[num];
		int num2 = 0;
		while (offset < input.Length && num2 < num)
		{
			byte b = input[offset++];
			switch (b & 3)
			{
			case 0:
			{
				int num5 = (b >> 2) + 1;
				if (num5 == 61 && offset < input.Length)
				{
					num5 = input[offset++] + 1;
				}
				else if (num5 == 62 && offset + 1 < input.Length)
				{
					num5 = (input[offset] | (input[offset + 1] << 8)) + 1;
					offset += 2;
				}
				else if (num5 == 63 && offset + 2 < input.Length)
				{
					num5 = (input[offset] | (input[offset + 1] << 8) | (input[offset + 2] << 16)) + 1;
					offset += 3;
				}
				else if (num5 == 64 && offset + 3 < input.Length)
				{
					num5 = (input[offset] | (input[offset + 1] << 8) | (input[offset + 2] << 16) | (input[offset + 3] << 24)) + 1;
					offset += 4;
				}
				if (offset + num5 <= input.Length && num2 + num5 <= num)
				{
					input.Slice(offset, num5).CopyTo(array.AsSpan(num2));
					offset += num5;
					num2 += num5;
					continue;
				}
				break;
			}
			case 1:
			{
				int num6 = ((b >> 2) & 7) + 4;
				int num7 = (b >> 5 << 8) | ((offset < input.Length) ? input[offset++] : 0);
				if (num7 == 0)
				{
					break;
				}
				for (int j = 0; j < num6; j++)
				{
					if (num2 >= num)
					{
						break;
					}
					array[num2++] = array[num2 - 1 - num7 + 1];
				}
				continue;
			}
			case 2:
			{
				int num3 = (b >> 2) + 1;
				if (offset + 2 > input.Length)
				{
					break;
				}
				int num4 = input[offset] | (input[offset + 1] << 8);
				offset += 2;
				if (num4 == 0)
				{
					break;
				}
				for (int i = 0; i < num3; i++)
				{
					if (num2 >= num)
					{
						break;
					}
					array[num2++] = array[num2 - 1 - num4 + 1];
				}
				continue;
			}
			default:
				continue;
			}
			break;
		}
		return array;
	}

	private static void WriteVarint(Stream output, int value)
	{
		uint num;
		for (num = (uint)value; num >= 128; num >>= 7)
		{
			output.WriteByte((byte)(num | 0x80));
		}
		output.WriteByte((byte)num);
	}

	private static int WriteVarint(Span<byte> output, int value)
	{
		int result = 0;
		uint num;
		for (num = (uint)value; num >= 128; num >>= 7)
		{
			output[result++] = (byte)(num | 0x80);
		}
		output[result++] = (byte)num;
		return result;
	}

	private static int ReadVarint(ReadOnlySpan<byte> input, ref int offset)
	{
		int num = 0;
		int num2 = 0;
		while (offset < input.Length)
		{
			byte b = input[offset++];
			num |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				return num;
			}
			num2 += 7;
			if (num2 > 35)
			{
				throw new InvalidDataException("Varint too long.");
			}
		}
		return num;
	}
}
