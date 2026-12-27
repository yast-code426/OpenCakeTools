using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class MinecraftEncryptedStream : Stream
{
	private readonly Stream transport;

	private readonly Aes aes;

	private readonly byte[] receiveRegister;

	private readonly byte[] sendRegister;

	private readonly SemaphoreSlim writeGate = new SemaphoreSlim(1, 1);

	private readonly bool leaveOpen;

	public override bool CanRead => transport.CanRead;

	public override bool CanWrite => transport.CanWrite;

	public override bool CanSeek => false;

	public override long Length
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override long Position
	{
		get
		{
			throw new NotSupportedException();
		}
		set
		{
			throw new NotSupportedException();
		}
	}

	internal MinecraftEncryptedStream(Stream transport, ReadOnlySpan<byte> secret, bool leaveOpen = false)
	{
		if (secret.Length != 16)
		{
			throw new ArgumentException("Minecraft requires a 16-byte key.");
		}
		this.transport = transport;
		this.leaveOpen = leaveOpen;
		aes = Aes.Create();
		aes.Key = secret.ToArray();
		receiveRegister = secret.ToArray();
		sendRegister = secret.ToArray();
	}

	private void Transform(Span<byte> bytes, byte[] register, bool encrypt)
	{
		Span<byte> span = stackalloc byte[16];
		Span<byte> span2 = bytes;
		for (int i = 0; i < span2.Length; i++)
		{
			ref byte reference = ref span2[i];
			aes.EncryptEcb(register, span, PaddingMode.None);
			byte b = reference;
			reference ^= span[0];
			register.AsSpan(1).CopyTo(register);
			register[15] = (encrypt ? reference : b);
		}
		CryptographicOperations.ZeroMemory(span);
	}

	public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default(CancellationToken))
	{
		int num = await transport.ReadAsync(buffer, cancellationToken);
		Transform(buffer.Span.Slice(0, num), receiveRegister, encrypt: false);
		return num;
	}

	public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default(CancellationToken))
	{
		await writeGate.WaitAsync(cancellationToken);
		byte[] encrypted = buffer.ToArray();
		try
		{
			Transform(encrypted, sendRegister, encrypt: true);
			await transport.WriteAsync(encrypted, cancellationToken);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(encrypted);
			writeGate.Release();
		}
	}

	public override int Read(byte[] buffer, int offset, int count)
	{
		int num = transport.Read(buffer, offset, count);
		Transform(buffer.AsSpan(offset, num), receiveRegister, encrypt: false);
		return num;
	}

	public override void Write(byte[] buffer, int offset, int count)
	{
		WriteAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
	}

	public override void Flush()
	{
		transport.Flush();
	}

	public override Task FlushAsync(CancellationToken cancellationToken)
	{
		return transport.FlushAsync(cancellationToken);
	}

	public override long Seek(long offset, SeekOrigin origin)
	{
		throw new NotSupportedException();
	}

	public override void SetLength(long value)
	{
		throw new NotSupportedException();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			aes.Dispose();
			CryptographicOperations.ZeroMemory(receiveRegister);
			CryptographicOperations.ZeroMemory(sendRegister);
			if (!leaveOpen)
			{
				transport.Dispose();
			}
		}
		base.Dispose(disposing);
	}
}
