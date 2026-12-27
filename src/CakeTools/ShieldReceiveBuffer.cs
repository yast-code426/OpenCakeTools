using System;
using System.Security.Cryptography;
using System.Threading;

namespace CakeTools;

internal sealed class ShieldReceiveBuffer : IDisposable
{
	private readonly byte[] buffer;

	private int length;

	private int disposed;

	internal int Length => Volatile.Read(in length);

	internal ReadOnlySpan<byte> Written => buffer.AsSpan(0, length);

	internal ShieldReceiveBuffer(long capacityHint = 0L)
	{
		buffer = GC.AllocateUninitializedArray<byte>((int)((capacityHint > 0 && capacityHint <= 33554432) ? capacityHint : 33554432));
	}

	internal void Write(ReadOnlySpan<byte> source)
	{
		if (Volatile.Read(in disposed) != 0)
		{
			throw new ObjectDisposedException("ShieldReceiveBuffer");
		}
		if (source.Length > buffer.Length - length)
		{
			throw new ShieldPayloadException("服务器返回的 DLL 超过 " + buffer.Length / 1048576 + "MB 上限。");
		}
		source.CopyTo(buffer.AsSpan(length));
		Volatile.Write(ref length, length + source.Length);
	}

	public void Dispose()
	{
		if (Interlocked.Exchange(ref disposed, 1) == 0)
		{
			CryptographicOperations.ZeroMemory(buffer);
			Volatile.Write(ref length, 0);
			GC.SuppressFinalize(this);
		}
	}
}
