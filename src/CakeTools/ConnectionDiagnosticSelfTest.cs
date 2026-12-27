using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class ConnectionDiagnosticSelfTest
{
	private static void Check(bool value, string message)
	{
		if (!value)
		{
			throw new Exception(message);
		}
	}

	internal static async Task Run()
	{
		int[] array = new int[7] { 5, 47, 764, 765, 766, 772, 775 };
		foreach (int protocol in array)
		{
			byte[] array2 = MinecraftWire.LoginDisconnect("Version mismatch 测试");
			Check(MinecraftWire.ReadLoginDisconnect(array2, protocol) == "Version mismatch 测试", "LOGIN reason must stay JSON.");
			byte[][] array3 = new byte[4][]
			{
				array2[..^1],
				array2.Concat(new byte[1]).ToArray(),
				new byte[3] { 0, 1, 10 },
				new byte[5] { 0, 2, 123, 125, 0 }
			};
			foreach (byte[] packet in array3)
			{
				try
				{
					MinecraftWire.ReadLoginDisconnect(packet, protocol);
					throw new Exception("Malformed reason accepted.");
				}
				catch (FormatException)
				{
				}
			}
		}
		string text = SafeReason.Sanitize("token=private-value 192.168.1.1 [2001:db8::1] ABCDEFGHIJKLMNOPQRSTUVWXYZ https://host.invalid/key");
		Check(!text.Contains("private-value") && !text.Contains("192.168") && !text.Contains("2001:") && !text.Contains("ABCDEFGHIJKLMNOPQRSTUVWXYZ") && !text.Contains("host.invalid"), "Diagnostic leaked secret/address.");
		string text2 = SafeReason.Sanitize("mc.foo.com internal.local a@b.io sauth=abc sessionid: def sdkuid=123 gameid=456 \"token\": \"tiny\"");
		string[] array4 = new string[8] { "mc.foo.com", "internal.local", "a@b.io", "abc", "def", "123", "456", "tiny" };
		foreach (string text3 in array4)
		{
			Check(!text2.Contains(text3), "Short address/credential leaked: " + text3);
		}
		Check(SafeReason.Sanitize("Version 1.21.8 protocol 772 status-0x42") == "Version 1.21.8 protocol 772 status-0x42", "Useful version/status was redacted.");
		Check(SafeReason.Sanitize(new string('x', 5000)).Length <= 512, "Unbounded reason.");
		byte[] array5 = new byte[4] { 0, 16, 136, 255 };
		foreach (byte b in array5)
		{
			byte[] array6 = new byte[2] { 0, 16 };
			foreach (byte b2 in array6)
			{
				byte[] array7 = new byte[9] { 0, 0, 0, 0, 9, b, b, b, b2 };
				BinaryPrimitives.WriteUInt32LittleEndian(array7, NativeAuthCodec.Crc32(array7.AsSpan(4)));
				Check(YggdrasilJoin.HasValidJoinReply(array7), "CRC-valid reply rejected because of reserved header bytes.");
				Check(YggdrasilJoin.ReadJoinResult(array7) == ((b2 == 0) ? "OK" : "join:status-0x10"), "Reply status must be parsed and nonzero authentication must still fail.");
				array7[8] ^= 1;
				Check(!YggdrasilJoin.HasValidJoinReply(array7), "Corrupted reply accepted.");
			}
		}
		Check(!YggdrasilJoin.HasValidJoinReply(new byte[7]), "Truncated reply accepted.");
		CultureInfo currentCulture = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo cultureInfo = (CultureInfo)CultureInfo.InvariantCulture.Clone();
			cultureInfo.NumberFormat.NegativeSign = "CUSTOM";
			YggdrasilProfile profile = new YggdrasilProfile(1uL, "test", "fixture", "fixture", "{}", 1u, "fixture");
			byte[] first = YggdrasilJoin.BuildJoinBody(ManagedGameAuthentication.Options, profile, "test", 1, new byte[16], -123L);
			CultureInfo.CurrentCulture = cultureInfo;
			Check(first.SequenceEqual(YggdrasilJoin.BuildJoinBody(ManagedGameAuthentication.Options, profile, "test", 1, new byte[16], -123L)), "Join signature is culture-sensitive.");
		}
		finally
		{
			CultureInfo.CurrentCulture = currentCulture;
		}
		string[] array8 = new string[7] { "eof", "truncated", "malformed", "crypto", "timeout", "cancelled", "disconnect" };
		for (int k = 0; k < array8.Length; k++)
		{
			await Upstream(array8[k]);
		}
		await ProxyFailure(status: true);
		await ProxyFailure(status: false);
		await RelayDisconnect();
	}

	private static async Task RelayDisconnect()
	{
		bool[] array = new bool[2] { false, true };
		foreach (bool valid in array)
		{
			using MemoryStream input = new MemoryStream();
			using MemoryStream output = new MemoryStream();
			byte[] packet = (valid ? MinecraftWire.LoginDisconnect("Not allowed") : new byte[3] { 0, 1, 10 });
			await MinecraftWire.WritePacket(input, packet, CancellationToken.None);
			input.Position = 0L;
			string rejection = null;
			try
			{
				await MinecraftLoginRelay.Download(input, output, delegate
				{
				}, CancellationToken.None, null, 775, delegate(string reason)
				{
					rejection = reason;
				});
				Check(valid, "Malformed relay reason accepted.");
			}
			catch (FormatException)
			{
				Check(!valid && output.Length == 0, "Malformed disconnect forwarded.");
			}
			if (valid)
			{
				Check(rejection == "Not allowed" && output.ToArray().SequenceEqual(input.ToArray()), "Relay rejection not observed.");
			}
		}
	}

	private static async Task Upstream(string mode)
	{
		CancellationTokenSource limit = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		try
		{
			CancellationTokenSource cancel = CancellationTokenSource.CreateLinkedTokenSource(limit.Token);
			try
			{
				TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
				try
				{
					listener.Start();
					ProxyTarget target = new ProxyTarget("127.0.0.1", (ushort)((IPEndPoint)listener.LocalEndpoint).Port);
					bool authenticated = false;
					Task server = Task.Run(async delegate
					{
						using TcpClient peer = await listener.AcceptTcpClientAsync(limit.Token);
						NetworkStream stream = peer.GetStream();
						await MinecraftWire.ReadPacket(stream, 1024, limit.Token);
						await MinecraftWire.ReadPacket(stream, 1024, limit.Token);
						if (!(mode == "eof"))
						{
							if (mode == "truncated")
							{
								await stream.WriteAsync(new byte[2] { 10, 1 }, limit.Token);
							}
							else
							{
								if (mode == "cancelled")
								{
									cancel.Cancel();
								}
								if (mode == "malformed")
								{
									await MinecraftWire.WritePacket(stream, new byte[2] { 1, 255 }, limit.Token);
								}
								if (mode == "crypto")
								{
									await MinecraftWire.WritePacket(stream, new byte[7] { 1, 0, 1, 0, 1, 1, 1 }, limit.Token);
								}
								if (mode == "disconnect")
								{
									await MinecraftWire.WritePacket(stream, MinecraftWire.LoginDisconnect("Unsupported version"), limit.Token);
								}
								Check(await stream.ReadAsync(new byte[1], limit.Token) == 0, "Failed login sent encryption response.");
							}
						}
					});
					try
					{
						await using (await MinecraftUpstreamLogin.Connect(target, "SelectedRole", Guid.NewGuid(), delegate
						{
							authenticated = true;
							return Task.FromResult(result: false);
						}, cancel.Token, null, 772, (mode == "timeout") ? TimeSpan.FromMilliseconds(200.0) : TimeSpan.FromSeconds(3.0)))
						{
							throw new Exception("Failed upstream accepted.");
						}
					}
					catch (ConnectionFailure connectionFailure)
					{
						string text = ((mode == "truncated") ? "eof" : ((mode == "disconnect") ? "rejected" : mode));
						Check(connectionFailure.Diagnostic.Category == text, "Wrong diagnostic for " + mode + ": " + connectionFailure.Diagnostic.Category);
						Check(mode == "disconnect" || connectionFailure.InnerException != null, "Inner failure lost.");
						Check(connectionFailure.Diagnostic.Intention == 2 && connectionFailure.Diagnostic.Protocol == 772 && connectionFailure.Diagnostic.Elapsed >= TimeSpan.Zero, "Missing diagnostic context.");
					}
					Check(!authenticated, "Invalid challenge reached authentication.");
					await server;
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
				if (cancel != null)
				{
					((IDisposable)cancel).Dispose();
				}
			}
		}
		finally
		{
			if (limit != null)
			{
				((IDisposable)limit).Dispose();
			}
		}
	}

	private static async Task ProxyFailure(bool status)
	{
		CancellationTokenSource limit = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
		try
		{
			TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
			try
			{
				listener.Start();
				TaskCompletionSource<ConnectionDiagnostic> result = new TaskCompletionSource<ConnectionDiagnostic>(TaskCreationOptions.RunContinuationsAsynchronously);
				int progress = 0;
				await using MinecraftProxy proxy = new MinecraftProxy(new ProxyTarget("127.0.0.1", (ushort)((IPEndPoint)listener.LocalEndpoint).Port), 0, () => new MinecraftProxyIdentity("SelectedRole", Guid.NewGuid(), (string _, CancellationToken _) => Task.FromResult(result: false)), delegate
				{
					progress++;
				}, delegate(ConnectionDiagnostic value)
				{
					result.TrySetResult(value);
				});
				proxy.Start();
				Task server = Task.Run(async delegate
				{
					using TcpClient peer = await listener.AcceptTcpClientAsync(limit.Token);
					NetworkStream stream = peer.GetStream();
					await MinecraftWire.ReadPacket(stream, 1024, limit.Token);
					await MinecraftWire.ReadPacket(stream, 1024, limit.Token);
					if (!status)
					{
						await MinecraftWire.WritePacket(stream, MinecraftWire.LoginDisconnect("Wrong version token=hidden-value"), limit.Token);
					}
				});
				using TcpClient client = new TcpClient();
				await client.ConnectAsync(IPAddress.Loopback, proxy.Port, limit.Token);
				NetworkStream transport = client.GetStream();
				await MinecraftWire.WritePacket(transport, MinecraftWire.Handshake(772, new ProxyTarget("localhost", 25565), status ? 1 : 2), limit.Token);
				await MinecraftWire.WritePacket(transport, status ? new byte[1] : MinecraftWire.LoginStart(772, "LocalUser", Guid.NewGuid()), limit.Token);
				if (!status)
				{
					string text = MinecraftWire.ReadLoginDisconnect(await MinecraftWire.ReadPacket(transport, 4096, limit.Token), 772);
					Check(text.Contains("Wrong version") && !text.Contains("hidden-value"), "Safe prechallenge reason not forwarded.");
				}
				ConnectionDiagnostic connectionDiagnostic = await result.Task.WaitAsync(limit.Token);
				Check(connectionDiagnostic.Intention == (status ? 1 : 2) && connectionDiagnostic.Protocol == 772, "Missing proxy context.");
				Check(!status || progress == 0, "Status failure overwrote login progress.");
				await server;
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
			if (limit != null)
			{
				((IDisposable)limit).Dispose();
			}
		}
	}
}
