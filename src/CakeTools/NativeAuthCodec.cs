using System;
using System.Buffers.Binary;

namespace CakeTools;

internal static class NativeAuthCodec
{
	internal static byte[] EncodePlainEndSession()
	{
		byte[] array = new byte[10] { 8, 0, 0, 0, 0, 0, 3, 136, 136, 136 };
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(2), Crc32(array.AsSpan(6)));
		return array;
	}

	internal static byte[] EncodePlainAsyncAcknowledgement()
	{
		byte[] array = new byte[10] { 8, 0, 0, 0, 0, 0, 4, 136, 136, 136 };
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(2), Crc32(array.AsSpan(6)));
		return array;
	}

	internal static byte[] EncodePlainResumeRequest(ulong sessionId, ReadOnlySpan<byte> sessionMaterial, ReadOnlySpan<byte> stateJson)
	{
		if (sessionMaterial.Length != 16)
		{
			throw new ArgumentException("Resume session material must be 16 bytes.");
		}
		int num = checked(32 + stateJson.Length);
		if (num > 65535)
		{
			throw new ArgumentException("Resume frame exceeds native length.");
		}
		byte[] array = new byte[num + 2];
		BinaryPrimitives.WriteUInt16LittleEndian(array, (ushort)num);
		array[6] = 2;
		byte b;
		array[9] = (b = 136);
		array[7] = (array[8] = b);
		BinaryPrimitives.WriteUInt64LittleEndian(array.AsSpan(10), sessionId);
		sessionMaterial.CopyTo(array.AsSpan(18, 16));
		stateJson.CopyTo(array.AsSpan(34));
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(2), Crc32(array.AsSpan(6)));
		return array;
	}

	internal static byte[] EncodePlainRequest(NativeAuthRequest request)
	{
		NativeAuthPacketKind kind = request.Kind;
		if ((kind != NativeAuthPacketKind.SessionOnly && kind != NativeAuthPacketKind.WithVerification) || 1 == 0)
		{
			throw new ArgumentException("Unsupported native request kind.");
		}
		if (request.Kind == NativeAuthPacketKind.SessionOnly && request.Verification.Length != 0)
		{
			throw new ArgumentException("Session-only native request cannot contain verification data.");
		}
		if (request.SessionMark.Length > 255)
		{
			throw new ArgumentException("Session marker exceeds one-byte length.");
		}
		int num = checked(19 + request.SessionMark.Length + request.Verification.Length);
		if (num - 2 > 65535)
		{
			throw new ArgumentException("Frame too large.");
		}
		byte[] array = new byte[num];
		BinaryPrimitives.WriteUInt16LittleEndian(array, (ushort)(num - 2));
		array[6] = (byte)request.Kind;
		byte b;
		array[9] = (b = 136);
		array[7] = (array[8] = b);
		BinaryPrimitives.WriteUInt64LittleEndian(array.AsSpan(10), request.GameId);
		array[18] = (byte)request.SessionMark.Length;
		request.SessionMark.CopyTo(array, 19);
		request.Verification.CopyTo(array, 19 + request.SessionMark.Length);
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(2), Crc32(array.AsSpan(6)));
		return array;
	}

	internal static NativeAuthRequest DecodePlainRequest(ReadOnlySpan<byte> frame)
	{
		if (frame.Length < 19 || frame.Length - 2 > 65535 || BinaryPrimitives.ReadUInt16LittleEndian(frame) != frame.Length - 2)
		{
			throw new FormatException("Invalid native frame length.");
		}
		byte b = frame[6];
		bool flag = ((b == 1 || b == 9) ? true : false);
		if (!flag || frame[7] != 136 || frame[8] != 136 || frame[9] != 136)
		{
			throw new FormatException("Unsupported native frame header.");
		}
		if (BinaryPrimitives.ReadUInt32LittleEndian(frame.Slice(2)) != Crc32(frame.Slice(6)))
		{
			throw new FormatException("Native frame CRC mismatch.");
		}
		int num = frame[18];
		if (num > frame.Length - 19)
		{
			throw new FormatException("Truncated native session marker.");
		}
		if (frame[6] == 1 && frame.Length != 19 + num)
		{
			throw new FormatException("Unexpected verification in session-only native request.");
		}
		return new NativeAuthRequest(BinaryPrimitives.ReadUInt64LittleEndian(frame.Slice(10)), frame.Slice(19, num).ToArray(), frame.Slice(19 + num).ToArray(), (NativeAuthPacketKind)frame[6]);
	}

	internal static uint Crc32(ReadOnlySpan<byte> data)
	{
		uint num = uint.MaxValue;
		ReadOnlySpan<byte> readOnlySpan = data;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			byte b = readOnlySpan[i];
			num ^= b;
			for (int j = 0; j < 8; j++)
			{
				num = (num >> 1) ^ (uint)(((num & 1) != 0) ? (-306674912) : 0);
			}
		}
		return num ^ 0xFFFFFFFFu;
	}
}
