using System;
using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;

namespace CakeTools;

internal sealed class NativeChaCha8 : IDisposable
{
	private readonly uint[] state = new uint[16];

	private readonly byte[] block = new byte[64];

	private int offset = 64;

	private bool exhausted;

	internal NativeChaCha8(ReadOnlySpan<byte> key)
	{
		if (key.Length != 32)
		{
			throw new ArgumentException("Native ChaCha key must be 32 bytes.");
		}
		state[0] = 1634760805u;
		state[1] = 857760878u;
		state[2] = 2036477234u;
		state[3] = 1797285236u;
		for (int i = 0; i < 8; i++)
		{
			state[i + 4] = BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(i * 4, 4));
		}
		state[13] = 540227121u;
		state[14] = 1165256014u;
		state[15] = 174420833u;
	}

	internal void Apply(Span<byte> data)
	{
		for (int i = 0; i < data.Length; i++)
		{
			if (offset == 64)
			{
				Next();
			}
			data[i] ^= block[offset++];
		}
	}

	private void Next()
	{
		if (exhausted)
		{
			throw new InvalidOperationException("Native cipher counter exhausted.");
		}
		Span<uint> span = stackalloc uint[16];
		state.CopyTo(span);
		for (int i = 0; i < 4; i++)
		{
			Quarter(span, 0, 4, 8, 12);
			Quarter(span, 1, 5, 9, 13);
			Quarter(span, 2, 6, 10, 14);
			Quarter(span, 3, 7, 11, 15);
			Quarter(span, 0, 5, 10, 15);
			Quarter(span, 1, 6, 11, 12);
			Quarter(span, 2, 7, 8, 13);
			Quarter(span, 3, 4, 9, 14);
		}
		for (int j = 0; j < 16; j++)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(j * 4, 4), span[j] + state[j]);
		}
		exhausted = ++state[12] == 0;
		offset = 0;
	}

	private static void Quarter(Span<uint> x, int a, int b, int c, int d)
	{
		x[a] += x[b];
		x[d] = BitOperations.RotateLeft(x[d] ^ x[a], 16);
		x[c] += x[d];
		x[b] = BitOperations.RotateLeft(x[b] ^ x[c], 12);
		x[a] += x[b];
		x[d] = BitOperations.RotateLeft(x[d] ^ x[a], 8);
		x[c] += x[d];
		x[b] = BitOperations.RotateLeft(x[b] ^ x[c], 7);
	}

	public void Dispose()
	{
		Array.Clear(state);
		CryptographicOperations.ZeroMemory(block);
		exhausted = true;
		offset = 64;
	}
}
