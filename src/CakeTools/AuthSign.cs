using System;
using System.Buffers.Binary;
using System.Text;

namespace CakeTools;

internal static class AuthSign
{
	private static readonly uint[] TTable = new uint[20]
	{
		4129170786u, 3225465664u, 643717713u, 3921069994u, 2763975236u, 1272893353u, 4139469664u, 3200236656u, 1700485571u, 2399980690u,
		4293915773u, 2240044497u, 681279174u, 3936430074u, 3572445317u, 76029189u, 568446438u, 3275163606u, 4107603335u, 1163531501u
	};

	private static readonly uint[] ShiftTable = new uint[5] { 218760705u, 235472130u, 51054340u, 84609027u, 235603713u };

	private const uint BufferSize = 512u;

	private const uint SentinelValue = 2882398599u;

	private const byte PadChar = 48;

	private const int DefaultOffset = 2;

	private const int DefaultRounds = 8;

	internal static byte[] CountSign(ReadOnlySpan<byte> input, int offset = 2, int rounds = 8)
	{
		if (input.Length < 3)
		{
			return new byte[16];
		}
		int num = input.Length - 2;
		int num2 = input.Slice(0, num).IndexOf<byte>(0);
		int num3 = ((num2 >= 0) ? num2 : num);
		int num4 = num3;
		if ((num4 & 0xF) != 0)
		{
			num4 = (num4 | 0xF) + 1;
		}
		Span<byte> span = ((num4 > 512) ? ((Span<byte>)new byte[num4]) : stackalloc byte[num4]);
		Span<byte> destination = span;
		input.Slice(0, num3).CopyTo(destination);
		destination.Slice(num3).Fill(48);
		Span<byte> span2 = stackalloc byte[512];
		span2.Clear();
		int num5 = 0;
		for (int i = 0; i < num4; i += 4)
		{
			if (num5 + 8 > 512)
			{
				break;
			}
			int num6 = Math.Min(4, num4 - i);
			for (int j = 0; j < num6; j++)
			{
				span2[num5 + j] = destination[i + num6 - 1 - j];
			}
			num5 += 8;
		}
		for (int k = num4 * 2; k + 4 <= 512; k += 8)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(span2.Slice(k), 2882398599u);
		}
		if (offset < 0 || offset > 4)
		{
			offset = 2;
		}
		uint num7 = TTable[offset * 4];
		uint num8 = TTable[offset * 4 + 1];
		uint num9 = TTable[offset * 4 + 2];
		uint num10 = TTable[offset * 4 + 3];
		uint num11 = ShiftTable[offset];
		int amount = (int)(num11 & 0xFF);
		int amount2 = (int)((num11 >> 8) & 0xFF);
		int amount3 = (int)((num11 >> 16) & 0xFF);
		int amount4 = (int)((num11 >> 24) & 0xFF);
		uint num12 = 1732584193u;
		uint num13 = 4023233417u;
		uint num14 = 2562383102u;
		uint num15 = 271733878u;
		for (int l = 0; l < rounds; l++)
		{
			for (uint num16 = 0u; num16 < 64; num16 += 4)
			{
				uint num17 = BinaryPrimitives.ReadUInt32LittleEndian(span2.Slice((int)(num16 * 8)));
				uint num18 = (~num13 & num15) | (num13 & num14);
				num12 = num17 + num12 + num18 + num7;
				num12 = ShiftLeft(num12, amount);
				num12 += num13;
				uint num19 = (~num15 & num14) | (num15 & num13);
				uint value = num17 + num12 + num19 + num8;
				value = ShiftLeft(value, amount2);
				num13 += value;
				uint num20 = num15 ^ num14 ^ num13;
				value = num17 + num12 + num20 + num9;
				value = ShiftLeft(value, amount3);
				num14 = num13 + value;
				uint num21 = (num15 | num13) ^ num14;
				value = num17 + num10 + num21 + num12;
				value = ShiftLeft(value, amount4);
				num15 = num13 + value;
			}
		}
		byte[] array = new byte[16];
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(0), num12);
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(4), num13);
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(8), num14);
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(12), num15);
		return array;
	}

	internal static string CountSignBase64(string message, int offset = 2, int rounds = 8)
	{
		return Convert.ToBase64String(CountSign(Encoding.UTF8.GetBytes(message), offset, rounds));
	}

	private static uint ShiftLeft(uint value, int amount)
	{
		if (amount >= 64)
		{
			return 0u;
		}
		if (amount >= 32)
		{
			return value;
		}
		return value << amount;
	}
}
