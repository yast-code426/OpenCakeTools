using System;
using System.Security.Cryptography;
using System.Threading;

namespace CakeTools;

internal sealed class ShieldDll : IDisposable
{
	private byte[]? bytes;

	private string? digested;

	private int disposed;

	internal string Name { get; }

	internal int Length
	{
		get
		{
			byte[]? array = bytes;
			if (array == null)
			{
				return 0;
			}
			return array.Length;
		}
	}

	internal byte[] Bytes => bytes ?? throw new ObjectDisposedException("ShieldDll");

	internal string Sha256
	{
		get
		{
			if (digested != null)
			{
				return digested;
			}
			byte[] array = SHA256.HashData(bytes ?? throw new ObjectDisposedException("ShieldDll"));
			try
			{
				return digested = Convert.ToHexString(array);
			}
			finally
			{
				CryptographicOperations.ZeroMemory(array);
			}
		}
	}

	internal ShieldDll(string name, byte[] bytes)
	{
		Name = name;
		this.bytes = bytes;
	}

	public void Dispose()
	{
		if (Interlocked.Exchange(ref disposed, 1) == 0)
		{
			byte[] array = Interlocked.Exchange(ref bytes, null);
			if (array != null)
			{
				CryptographicOperations.ZeroMemory(array);
			}
		}
	}
}
