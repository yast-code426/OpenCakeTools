using System;
using System.Buffers.Binary;
using System.Linq;
using System.Security.Cryptography;

namespace CakeTools;

internal sealed class LegacyLocalAuthRequest : IDisposable
{
	internal ushort HeaderValue { get; }

	internal uint ClientId { get; }

	internal byte[] Session { get; }

	internal byte[] LocalState { get; }

	internal byte[] Verification { get; }

	private LegacyLocalAuthRequest(ushort headerValue, uint clientId, byte[] session, byte[] localState, byte[] verification)
	{
		HeaderValue = headerValue;
		ClientId = clientId;
		Session = session;
		LocalState = localState;
		Verification = verification;
	}

	internal static LegacyLocalAuthRequest Decode(ReadOnlySpan<byte> plaintext, out int consumed)
	{
		if (plaintext.Length < 19 || plaintext.Length > 65552 || plaintext[2] != 1)
		{
			throw new FormatException("Invalid local authentication request header.");
		}
		ushort headerValue = BinaryPrimitives.ReadUInt16LittleEndian(plaintext);
		uint clientId = BinaryPrimitives.ReadUInt32LittleEndian(plaintext.Slice(3));
		int offset = 7;
		ReadOnlySpan<byte> readOnlySpan = ReadField(plaintext, ref offset);
		ReadOnlySpan<byte> readOnlySpan2 = ReadField(plaintext, ref offset);
		ReadOnlySpan<byte> readOnlySpan3 = ReadField(plaintext, ref offset);
		consumed = offset;
		return new LegacyLocalAuthRequest(headerValue, clientId, readOnlySpan.ToArray(), readOnlySpan2.ToArray(), readOnlySpan3.ToArray());
	}

	private static ReadOnlySpan<byte> ReadField(ReadOnlySpan<byte> plaintext, ref int offset)
	{
		if (plaintext.Length - offset < 4)
		{
			throw new FormatException("Truncated local authentication field length.");
		}
		int num = BinaryPrimitives.ReadInt32LittleEndian(plaintext.Slice(offset));
		offset += 4;
		if (num < 0 || num > plaintext.Length - offset)
		{
			throw new FormatException("Invalid local authentication field length.");
		}
		ReadOnlySpan<byte> result = plaintext.Slice(offset, num);
		offset += num;
		return result;
	}

	internal NativeAuthRequest ToRemote(ulong configuredGameId, uint expectedClientId)
	{
		if (ClientId != expectedClientId)
		{
			throw new AuthFailure("本地认证请求的客户端 ID 不匹配。");
		}
		if (Session.Length > 255)
		{
			throw new AuthFailure("本地认证请求的 session 超过原生协议长度限制。");
		}
		NativeAuthPacketKind kind = ((Verification.Length == 0) ? NativeAuthPacketKind.SessionOnly : NativeAuthPacketKind.WithVerification);
		return new NativeAuthRequest(configuredGameId, Session.ToArray(), Verification.ToArray(), kind);
	}

	public override string ToString()
	{
		return "LegacyLocalAuthRequest{credentials=redacted}";
	}

	public void Dispose()
	{
		CryptographicOperations.ZeroMemory(Session);
		CryptographicOperations.ZeroMemory(LocalState);
		CryptographicOperations.ZeroMemory(Verification);
	}
}
