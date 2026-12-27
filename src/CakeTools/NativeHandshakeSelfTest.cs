using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class NativeHandshakeSelfTest
{
	internal static async Task Run()
	{
		CheckResumeRequestCodec();
		await RunScheduledHeartbeat();
		await RunOne("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", 0);
		await RunOne("test-platform-16", 0);
		await RunOne("test-platform-16", 7);
		await RunOne("test-platform-16", 0, sessionOnly: true);
		await RejectUnknownHandshake(274, new byte[3] { 1, 0, 0 });
		await RejectUnknownHandshake(18, new byte[5] { 3, 0, 0, 0, 0 });
		await RejectUnknownHandshake(18, new byte[3] { 1, 0, 4 });
	}

	private static void CheckResumeRequestCodec()
	{
		byte[] array = NativeAuthCodec.EncodePlainResumeRequest(72623859790382856uL, (from value in Enumerable.Range(0, 16)
			select (byte)value).ToArray(), Encoding.ASCII.GetBytes("{\"x\":1}"));
		string s = "270052a502e6028888880807060504030201000102030405060708090a0b0c0d0e0f7b2278223a317d";
		if (!array.SequenceEqual(Convert.FromHexString(s)))
		{
			throw new Exception("Native opcode 2 resume frame byte layout mismatch.");
		}
		byte[] array2 = (from value in Enumerable.Range(32, 32)
			select (byte)value).ToArray();
		byte[] array3 = array.ToArray();
		using (NativeChaCha8 nativeChaCha = new NativeChaCha8(array2))
		{
			nativeChaCha.Apply(array3.AsSpan(2));
		}
		using (NativeChaCha8 nativeChaCha2 = new NativeChaCha8(array2))
		{
			nativeChaCha2.Apply(array3.AsSpan(2));
		}
		if (!array3.SequenceEqual(array))
		{
			throw new Exception("Native opcode 2 resume frame did not round-trip over the complete encrypted payload.");
		}
	}

	private static async Task RunScheduledHeartbeat()
	{
		CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		try
		{
			TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
			try
			{
				listener.Start();
				byte[] nonce = (from value in Enumerable.Range(16, 16)
					select (byte)value).ToArray();
				TaskCompletionSource heartbeatsRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
				PlatformSession session = new PlatformSession("test", "test-platform-16", "test", "test", new Uri("https://example.invalid/"), new Uri("https://example.invalid/"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
				Task peer = Task.Run(async delegate
				{
					using TcpClient client = await listener.AcceptTcpClientAsync(deadline.Token);
					NetworkStream stream = client.GetStream();
					byte[] array = new byte[18];
					BinaryPrimitives.WriteUInt16LittleEndian(array, 16);
					nonce.CopyTo(array, 2);
					await stream.WriteAsync(array, deadline.Token);
					byte[] array2 = new byte[23];
					await stream.ReadExactlyAsync(array2, deadline.Token);
					await stream.WriteAsync(new byte[3] { 1, 0, 0 }, deadline.Token);
					for (int index = 0; index < 2; index++)
					{
						byte[] heartbeat = new byte[2];
						await stream.ReadExactlyAsync(heartbeat, deadline.Token);
						if (!heartbeat.SequenceEqual(new byte[2]))
						{
							throw new Exception("Scheduled native heartbeat must be an unencrypted zero-length frame.");
						}
					}
					heartbeatsRead.TrySetResult();
					byte[] end = new byte[10];
					await stream.ReadExactlyAsync(end, deadline.Token);
					byte[] array3 = Encoding.ASCII.GetBytes(session.Token).Concat(nonce).ToArray();
					byte[] array4 = Convert.FromHexString("AC249C69C72CB3B44EC0CC6C543A8195");
					for (int i = 0; i < 16; i++)
					{
						array3[i] ^= array4[i];
					}
					using NativeChaCha8 nativeChaCha = new NativeChaCha8(array3.AsSpan(0, 32));
					nativeChaCha.Apply(end.AsSpan(2));
					CryptographicOperations.ZeroMemory(array3);
					if (BinaryPrimitives.ReadUInt16LittleEndian(end) != 8 || end[6] != 3 || BinaryPrimitives.ReadUInt32LittleEndian(end.AsSpan(2)) != NativeAuthCodec.Crc32(end.AsSpan(6)))
					{
						throw new Exception("Scheduled heartbeat advanced the native cipher before end-session.");
					}
				}, deadline.Token);
				try
				{
					await using NativeAuthConnection connection = await NativeAuthConnection.Connect("127.0.0.1", ((IPEndPoint)listener.LocalEndpoint).Port, session, 123456u, deadline.Token, TimeSpan.FromMilliseconds(200.0));
					await heartbeatsRead.Task.WaitAsync(deadline.Token);
					await connection.EndSession(deadline.Token);
					await peer;
					if (connection.HeartbeatFailure != null)
					{
						throw new Exception("Scheduled heartbeat worker failed.", connection.HeartbeatFailure);
					}
				}
				finally
				{
					deadline.Cancel();
					try
					{
						await peer;
					}
					catch (OperationCanceledException)
					{
					}
				}
			}
			finally
			{
				if (listener != null)
				{
					((IDisposable)listener).Dispose();
				}
			}
		}
		finally
		{
			if (deadline != null)
			{
				((IDisposable)deadline).Dispose();
			}
		}
	}

	private static async Task RunOne(string token, byte authenticationStatus = 0, bool sessionOnly = false)
	{
		CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		try
		{
			TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
			try
			{
				listener.Start();
				int port = ((IPEndPoint)listener.LocalEndpoint).Port;
				PlatformSession session = new PlatformSession("different-platform-identity", token, "test-aid", "test-sdk", new Uri("https://example.invalid/"), new Uri("https://example.invalid/"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
				byte[] nonce = (from value in Enumerable.Range(0, 16)
					select (byte)value).ToArray();
				Task server = Task.Run(async delegate
				{
					using TcpClient peer = await listener.AcceptTcpClientAsync(deadline.Token);
					NetworkStream stream = peer.GetStream();
					byte[] challenge = new byte[18];
					BinaryPrimitives.WriteUInt16LittleEndian(challenge, 16);
					nonce.CopyTo(challenge, 2);
					await stream.WriteAsync(challenge.AsMemory(0, 1), deadline.Token);
					await stream.WriteAsync(challenge.AsMemory(1, 8), deadline.Token);
					await stream.WriteAsync(challenge.AsMemory(9), deadline.Token);
					byte[] response = new byte[23];
					await stream.ReadExactlyAsync(response, deadline.Token);
					if (BinaryPrimitives.ReadUInt16LittleEndian(response) != 21 || response[22] != 0)
					{
						throw new Exception("Native handshake response framing mismatch.");
					}
					uint value = BinaryPrimitives.ReadUInt32LittleEndian(response.AsSpan(2));
					if (new NativeUidCipher().Decrypt(value) != 123456)
					{
						throw new Exception("Native handshake identity mismatch.");
					}
					byte[] bytes = Encoding.ASCII.GetBytes(token.Substring(0, 16));
					byte[] mask = Convert.FromHexString("AC249C69C72CB3B44EC0CC6C543A8195");
					for (int i = 0; i < bytes.Length; i++)
					{
						bytes[i] ^= mask[i];
					}
					using Aes aes = Aes.Create();
					aes.Key = bytes;
					byte[] first = aes.DecryptEcb(response.AsSpan(6, 16), PaddingMode.None);
					CryptographicOperations.ZeroMemory(bytes);
					if (!first.SequenceEqual(nonce))
					{
						throw new Exception("Native handshake challenge response mismatch.");
					}
					await stream.WriteAsync(new byte[3] { 1, 0, 0 }, deadline.Token);
					byte[] prefix = new byte[2];
					await stream.ReadExactlyAsync(prefix, deadline.Token);
					byte[] request = new byte[BinaryPrimitives.ReadUInt16LittleEndian(prefix) + 2];
					prefix.CopyTo(request, 0);
					await stream.ReadExactlyAsync(request.AsMemory(2), deadline.Token);
					byte[] array3 = Encoding.ASCII.GetBytes(token).Concat(nonce).ToArray();
					for (int j = 0; j < 16; j++)
					{
						array3[j] ^= mask[j];
					}
					using NativeChaCha8 clientCipher = new NativeChaCha8(array3.AsSpan(0, 32));
					clientCipher.Apply(request.AsSpan(2));
					NativeAuthRequest nativeAuthRequest = NativeAuthCodec.DecodePlainRequest(request);
					if (nativeAuthRequest.GameId != 42 || !nativeAuthRequest.SessionMark.SequenceEqual(new byte[2] { 1, 2 }) || !nativeAuthRequest.Verification.SequenceEqual(sessionOnly ? ((IEnumerable<byte>)Array.Empty<byte>()) : ((IEnumerable<byte>)new byte[3] { 3, 4, 5 })) || (int)nativeAuthRequest.Kind != (sessionOnly ? 1 : 9))
					{
						throw new Exception("Native encrypted request mismatch.");
					}
					byte[] array4 = new byte[32];
					nonce.CopyTo(array4, 0);
					array3.AsSpan(0, 16).CopyTo(array4.AsSpan(16));
					using NativeChaCha8 serverCipher = new NativeChaCha8(array4);
					byte[] array5 = new byte[10];
					BinaryPrimitives.WriteUInt16LittleEndian(array5, 8);
					array5[6] = 4;
					byte b;
					array5[9] = (b = 136);
					array5[7] = (array5[8] = b);
					BinaryPrimitives.WriteUInt32LittleEndian(array5.AsSpan(2), NativeAuthCodec.Crc32(array5.AsSpan(6)));
					serverCipher.Apply(array5.AsSpan(2));
					await stream.WriteAsync(array5, deadline.Token);
					byte[] ackPrefix = new byte[2];
					await stream.ReadExactlyAsync(ackPrefix, deadline.Token);
					byte[] asyncAck = new byte[BinaryPrimitives.ReadUInt16LittleEndian(ackPrefix) + 2];
					ackPrefix.CopyTo(asyncAck, 0);
					await stream.ReadExactlyAsync(asyncAck.AsMemory(2), deadline.Token);
					clientCipher.Apply(asyncAck.AsSpan(2));
					if (asyncAck.Length != 10 || asyncAck[6] != 4 || !asyncAck.AsSpan(7).SequenceEqual(new byte[3] { 136, 136, 136 }) || BinaryPrimitives.ReadUInt32LittleEndian(asyncAck.AsSpan(2)) != NativeAuthCodec.Crc32(asyncAck.AsSpan(6)))
					{
						throw new Exception("Native asynchronous opcode 4 acknowledgement mismatch.");
					}
					await stream.WriteAsync(MakeServerFrame(5, Encoding.UTF8.GetBytes("{\"session\":\"old\",\"nested\":{\"keep\":true}}"), serverCipher), deadline.Token);
					await stream.WriteAsync(MakeServerFrame(5, Encoding.UTF8.GetBytes("{\"session\":\"new\",\"flag\":false}"), serverCipher), deadline.Token);
					byte[] array6 = new byte[11];
					BinaryPrimitives.WriteUInt16LittleEndian(array6, 9);
					array6[6] = 9;
					array6[10] = authenticationStatus;
					BinaryPrimitives.WriteUInt32LittleEndian(array6.AsSpan(2), NativeAuthCodec.Crc32(array6.AsSpan(6)));
					serverCipher.Apply(array6.AsSpan(2));
					await stream.WriteAsync(array6, deadline.Token);
					byte[] heartbeat = new byte[2];
					await stream.ReadExactlyAsync(heartbeat, deadline.Token);
					if (!heartbeat.SequenceEqual(new byte[2]))
					{
						throw new Exception("Native heartbeat must remain unencrypted.");
					}
					byte[] ended = new byte[10];
					await stream.ReadExactlyAsync(ended, deadline.Token);
					clientCipher.Apply(ended.AsSpan(2));
					if (BinaryPrimitives.ReadUInt16LittleEndian(ended) != 8 || ended[6] != 3 || !ended.AsSpan(7).SequenceEqual(new byte[3] { 136, 136, 136 }) || BinaryPrimitives.ReadUInt32LittleEndian(ended.AsSpan(2)) != NativeAuthCodec.Crc32(ended.AsSpan(6)))
					{
						throw new Exception("Native end-session framing or cipher position mismatch.");
					}
					if (await stream.ReadAsync(new byte[1], deadline.Token) != 0)
					{
						throw new Exception("Native session remained open after termination.");
					}
				}, deadline.Token);
				try
				{
					await using NativeAuthConnection connection = await NativeAuthConnection.Connect("127.0.0.1", port, session, 123456u, deadline.Token);
					try
					{
						await connection.Authenticate(new NativeAuthRequest(42uL, new byte[2] { 1, 2 }, Array.Empty<byte>(), (NativeAuthPacketKind)255), deadline.Token);
						throw new Exception("Current request accepted by legacy handshake profile.");
					}
					catch (AuthFailure)
					{
					}
					await using LegacyLocalAuthServer control = new LegacyLocalAuthServer(42uL, 305419896u, connection.Authenticate, 0, connection.EndSession);
					using TcpClient localClient = new TcpClient();
					await localClient.ConnectAsync("127.0.0.1", control.Port, deadline.Token);
					byte[] array = LegacyLocalAuthCipher.Encrypt(Convert.FromHexString(sessionOnly ? "14000178563412020000000102010000007F00000000" : "17000178563412020000000102010000007F03000000030405"));
					await localClient.GetStream().WriteAsync(array, deadline.Token);
					byte[] localReply = new byte[16];
					await localClient.GetStream().ReadExactlyAsync(localReply, deadline.Token);
					byte[] array2 = LegacyLocalAuthCipher.Decrypt(localReply);
					if (array2[0] != 2 || array2[1] != 0 || array2[2] != ((authenticationStatus != 0) ? 4 : 0))
					{
						throw new Exception("Local-to-native encrypted response status mismatch.");
					}
					JsonObject asyncStateSnapshot = connection.AsyncStateSnapshot;
					if (asyncStateSnapshot["session"]?.GetValue<string>() != "new")
					{
						goto IL_065a;
					}
					JsonNode? jsonNode = asyncStateSnapshot["nested"];
					if (jsonNode == null || jsonNode["keep"]?.GetValue<bool>() != true || (asyncStateSnapshot["flag"]?.GetValue<bool>() ?? true))
					{
						goto IL_065a;
					}
					if (control.State != (LegacyLocalAuthState)((authenticationStatus == 0) ? 2 : 3))
					{
						throw new Exception("Local service did not record actual native authentication.");
					}
					await connection.SendHeartbeat(deadline.Token);
					using (TcpClient endClient = new TcpClient())
					{
						await endClient.ConnectAsync("127.0.0.1", control.Port, deadline.Token);
						await endClient.GetStream().WriteAsync(LegacyLocalAuthCipher.Encrypt(new byte[3] { 2, 0, 2 }), deadline.Token);
						byte[] endReply = new byte[16];
						await endClient.GetStream().ReadExactlyAsync(endReply, deadline.Token);
						if (LegacyLocalAuthCipher.Decrypt(endReply)[2] != 0)
						{
							throw new Exception("Local termination acknowledgement mismatch.");
						}
						await control.Completion.WaitAsync(deadline.Token);
						if (control.State != LegacyLocalAuthState.Ended)
						{
							throw new Exception("Termination was mistaken for authentication.");
						}
						await connection.EndSession(deadline.Token);
						try
						{
							await connection.SendHeartbeat(deadline.Token);
							throw new Exception("Ended native connection accepted a heartbeat.");
						}
						catch (AuthFailure)
						{
						}
						await server;
					}
					goto end_IL_03c3;
					IL_065a:
					throw new Exception("Native opcode 5 state updates were not merged by key.");
					end_IL_03c3:;
				}
				finally
				{
					deadline.Cancel();
					try
					{
						await server;
					}
					catch (OperationCanceledException)
					{
					}
				}
			}
			finally
			{
				if (listener != null)
				{
					((IDisposable)listener).Dispose();
				}
			}
		}
		finally
		{
			if (deadline != null)
			{
				((IDisposable)deadline).Dispose();
			}
		}
	}

	private static byte[] MakeServerFrame(byte opcode, byte[] body, NativeChaCha8 cipher)
	{
		byte[] array = new byte[10 + body.Length];
		BinaryPrimitives.WriteUInt16LittleEndian(array, (ushort)(array.Length - 2));
		array[6] = opcode;
		byte b;
		array[9] = (b = 136);
		array[7] = (array[8] = b);
		body.CopyTo(array, 10);
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(2), NativeAuthCodec.Crc32(array.AsSpan(6)));
		cipher.Apply(array.AsSpan(2));
		return array;
	}

	private static async Task RejectUnknownHandshake(int challengeLength, byte[] acknowledgement)
	{
		CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		try
		{
			TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
			try
			{
				listener.Start();
				PlatformSession session = new PlatformSession("test", "test-platform-16", "test", "test", new Uri("https://example.invalid/"), new Uri("https://example.invalid/"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
				Task peer = Task.Run(async delegate
				{
					using TcpClient client = await listener.AcceptTcpClientAsync(deadline.Token);
					NetworkStream stream = client.GetStream();
					byte[] array = new byte[challengeLength];
					BinaryPrimitives.WriteUInt16LittleEndian(array, (ushort)(challengeLength - 2));
					await stream.WriteAsync(array, deadline.Token);
					if (challengeLength == 18)
					{
						await stream.ReadExactlyAsync(new byte[23], deadline.Token);
						await stream.WriteAsync(acknowledgement, deadline.Token);
					}
					if (await stream.ReadAsync(new byte[1], deadline.Token) != 0)
					{
						throw new Exception("Unsupported handshake received credentials or authentication data.");
					}
				}, deadline.Token);
				try
				{
					try
					{
						await using (await NativeAuthConnection.Connect("127.0.0.1", ((IPEndPoint)listener.LocalEndpoint).Port, session, 1u, deadline.Token))
						{
							throw new Exception("Unsupported native handshake accepted.");
						}
					}
					catch (AuthFailure)
					{
					}
					await peer;
				}
				finally
				{
					deadline.Cancel();
					try
					{
						await peer;
					}
					catch (OperationCanceledException)
					{
					}
				}
			}
			finally
			{
				if (listener != null)
				{
					((IDisposable)listener).Dispose();
				}
			}
		}
		finally
		{
			if (deadline != null)
			{
				((IDisposable)deadline).Dispose();
			}
		}
	}
}
