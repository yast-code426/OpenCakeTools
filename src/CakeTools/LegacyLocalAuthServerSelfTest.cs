using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class LegacyLocalAuthServerSelfTest
{
	internal static async Task Run()
	{
		using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		byte[] request = LegacyLocalAuthCipher.Encrypt(Convert.FromHexString("17000178563412020000006162010000007F0300000000FF10"));
		int calls = 0;
		await using LegacyLocalAuthServer server = new LegacyLocalAuthServer(42uL, 305419896u, delegate(NativeAuthRequest remote, CancellationToken ct)
		{
			ct.ThrowIfCancellationRequested();
			if (remote.GameId != 42 || !remote.SessionMark.SequenceEqual(new byte[2] { 97, 98 }) || !remote.Verification.SequenceEqual(new byte[3] { 0, 255, 16 }))
			{
				throw new Exception("TCP control request changed identity or verification.");
			}
			return Task.FromResult((byte)((++calls != 1) ? 7u : 0u));
		});
		using (TcpClient broken = new TcpClient())
		{
			await broken.ConnectAsync("127.0.0.1", server.Port, deadline.Token);
			await broken.GetStream().WriteAsync(request.AsMemory(0, 15), deadline.Token);
		}
		for (int attempt = 0; attempt < 2; attempt++)
		{
			using TcpClient broken = new TcpClient();
			await broken.ConnectAsync("127.0.0.1", server.Port, deadline.Token);
			NetworkStream stream = broken.GetStream();
			for (int index = 0; index < request.Length; index++)
			{
				await stream.WriteAsync(request.AsMemory(index, 1), deadline.Token);
			}
			byte[] reply = new byte[16];
			await stream.ReadExactlyAsync(reply, deadline.Token);
			byte[] array = LegacyLocalAuthCipher.Decrypt(reply);
			if (array[0] != 2 || array[1] != 0 || array[2] != ((attempt != 0) ? 4 : 0))
			{
				throw new Exception("TCP control response did not reflect backend result.");
			}
			if (server.State != (LegacyLocalAuthState)((attempt == 0) ? 2 : 3))
			{
				throw new Exception("Local authentication state disagreed with backend result.");
			}
			if (await stream.ReadAsync(new byte[1], deadline.Token) != 0)
			{
				throw new Exception("TCP control connection was not closed after response.");
			}
		}
		if (calls != 2)
		{
			throw new Exception("Incomplete request reached authentication backend.");
		}
		LegacyLocalAuthServer sessionOnlyServer = new LegacyLocalAuthServer(42uL, 305419896u, delegate(NativeAuthRequest remote, CancellationToken ct)
		{
			ct.ThrowIfCancellationRequested();
			if (remote.Kind != NativeAuthPacketKind.SessionOnly || remote.GameId != 42 || !remote.SessionMark.SequenceEqual(new byte[2] { 97, 98 }) || remote.Verification.Length != 0)
			{
				throw new Exception("Empty verification was not mapped to current opcode 1.");
			}
			return Task.FromResult((byte)0);
		});
		await using (sessionOnlyServer)
		{
			using TcpClient broken = new TcpClient();
			await broken.ConnectAsync("127.0.0.1", sessionOnlyServer.Port, deadline.Token);
			byte[] array2 = Convert.FromHexString("14000178563412020000006162010000007F00000000");
			await broken.GetStream().WriteAsync(LegacyLocalAuthCipher.Encrypt(array2), deadline.Token);
			byte[] reply = new byte[16];
			await broken.GetStream().ReadExactlyAsync(reply, deadline.Token);
			if (LegacyLocalAuthCipher.Decrypt(reply)[2] != 0 || sessionOnlyServer.State != LegacyLocalAuthState.Authenticated)
			{
				throw new Exception("Session-only request did not preserve the backend result.");
			}
		}
		byte[] array3 = new byte[16]
		{
			0, 0, 1, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0
		};
		array3.AsSpan(7, 4).Fill(byte.MaxValue);
		using MemoryStream malformed = new MemoryStream(LegacyLocalAuthCipher.Encrypt(array3));
		try
		{
			await LegacyLocalAuthServer.ReadRequest(malformed, deadline.Token);
			throw new Exception("Negative control field length accepted.");
		}
		catch (FormatException)
		{
		}
		int endCalls = 0;
		LegacyLocalAuthExchange idleExchange = new LegacyLocalAuthExchange(42uL, 1u, delegate
		{
			throw new Exception("Termination must not authenticate.");
		}, delegate
		{
			endCalls++;
			return Task.CompletedTask;
		});
		byte[] endRequest = LegacyLocalAuthCipher.Encrypt(new byte[3] { 2, 0, 2 });
		if (LegacyLocalAuthCipher.Decrypt(await idleExchange.Process(endRequest, deadline.Token))[2] != 0 || idleExchange.State != LegacyLocalAuthState.Ended || endCalls != 1)
		{
			throw new Exception("Idle termination reported authentication or failed to close backend.");
		}
		try
		{
			await idleExchange.Process(endRequest, deadline.Token);
			throw new Exception("Ended local exchange was reused.");
		}
		catch (AuthFailure)
		{
		}
		LegacyLocalAuthExchange failedEnd = new LegacyLocalAuthExchange(42uL, 1u, (NativeAuthRequest _, CancellationToken _) => Task.FromResult((byte)0), (CancellationToken _) => Task.FromException(new IOException("synthetic close failure")));
		try
		{
			await failedEnd.Process(endRequest, deadline.Token);
			throw new Exception("Backend close failure was acknowledged as success.");
		}
		catch (IOException)
		{
		}
		if (failedEnd.State != LegacyLocalAuthState.Faulted)
		{
			throw new Exception("Failed termination lost fault state.");
		}
	}
}
