using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LegacyLocalAuthExchange(ulong gameId, uint clientId, Func<NativeAuthRequest, CancellationToken, Task<byte>> authenticate, Func<CancellationToken, Task>? endSession = null)
{
	private int state;

	internal LegacyLocalAuthState State => (LegacyLocalAuthState)Volatile.Read(in state);

	private void SetState(LegacyLocalAuthState value)
	{
		Volatile.Write(ref state, (int)value);
	}

	internal async Task<byte[]> Process(ReadOnlyMemory<byte> ciphertext, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (State == LegacyLocalAuthState.Ended)
		{
			throw new AuthFailure("本地认证会话已结束。");
		}
		byte[] plaintext = LegacyLocalAuthCipher.Decrypt(ciphertext.Span);
		NativeAuthRequest request;
		try
		{
			if (plaintext[2] == 2)
			{
				try
				{
					if (endSession != null)
					{
						await endSession(cancellationToken);
					}
					cancellationToken.ThrowIfCancellationRequested();
					SetState(LegacyLocalAuthState.Ended);
					return Reply(0);
				}
				catch
				{
					SetState(LegacyLocalAuthState.Faulted);
					throw;
				}
			}
			int consumed;
			using LegacyLocalAuthRequest legacyLocalAuthRequest = LegacyLocalAuthRequest.Decode(plaintext, out consumed);
			int num = (16 - consumed % 16) % 16;
			if (plaintext.Length != consumed + num)
			{
				throw new FormatException("Unexpected trailing local authentication data.");
			}
			for (int i = consumed; i < plaintext.Length; i++)
			{
				if (plaintext[i] != num)
				{
					throw new FormatException("Invalid local authentication padding.");
				}
			}
			request = legacyLocalAuthRequest.ToRemote(gameId, clientId);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plaintext);
		}
		try
		{
			SetState(LegacyLocalAuthState.Authenticating);
			bool backendFault = false;
			byte b;
			try
			{
				b = await authenticate(request, cancellationToken);
			}
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
			{
				b = 4;
				backendFault = true;
			}
			catch (Exception ex2) when (((ex2 is AuthFailure || ex2 is IOException || ex2 is SocketException) ? 1 : 0) != 0)
			{
				b = 4;
				backendFault = true;
			}
			cancellationToken.ThrowIfCancellationRequested();
			SetState(backendFault ? LegacyLocalAuthState.Faulted : ((b == 0) ? LegacyLocalAuthState.Authenticated : LegacyLocalAuthState.Rejected));
			return Reply((byte)((b != 0) ? 4 : 0));
		}
		finally
		{
			if (State == LegacyLocalAuthState.Authenticating)
			{
				SetState(LegacyLocalAuthState.Faulted);
			}
			CryptographicOperations.ZeroMemory(request.SessionMark);
			CryptographicOperations.ZeroMemory(request.Verification);
		}
	}

	private static byte[] Reply(byte status)
	{
		return LegacyLocalAuthCipher.Encrypt(new byte[4] { 2, 0, status, 0 });
	}
}
