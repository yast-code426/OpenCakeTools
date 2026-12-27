using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class MinecraftUpstreamLoginSelfTest
{
	internal static async Task Run()
	{
		int[] array = new int[18]
		{
			5, 47, 578, 735, 758, 759, 760, 761, 763, 764,
			765, 766, 767, 768, 772, 773, 774, 775
		};
		foreach (int protocol in array)
		{
			await RunOne(throughProxy: false, 0, protocol);
			await RunOne(throughProxy: true, 0, protocol);
		}
		await ProxyCompressionDisconnects();
		await CompressionRejections();
		CompressionFixtures();
		array = new int[4] { 0, 1, 256, 4096 };
		foreach (int protocol in array)
		{
			await RunOne(throughProxy: false, 0, 772, protocol);
			await RunOne(throughProxy: true, 0, 772, protocol);
		}
		await Rejections();
		await ConnectionDiagnosticSelfTest.Run();
		LoginFixtures();
		await RunOne(throughProxy: true, 13000);
	}

	private static void WriteArray(Stream stream, byte[] bytes, int protocol)
	{
		if (protocol == 5)
		{
			stream.WriteByte((byte)(bytes.Length >> 8));
			stream.WriteByte((byte)bytes.Length);
		}
		else
		{
			MinecraftWire.VarInt(stream, bytes.Length);
		}
		stream.Write(bytes);
	}

	private static int ReadLength(byte[] bytes, ref int position, int protocol)
	{
		if (protocol != 5)
		{
			return MinecraftWire.VarInt(bytes, ref position);
		}
		int result = (bytes[position] << 8) | bytes[position + 1];
		position += 2;
		return result;
	}

	private static byte[] LocalLogin(int protocol, bool signature, bool uuid)
	{
		using MemoryStream memoryStream = new MemoryStream();
		MinecraftWire.VarInt(memoryStream, 0);
		MinecraftWire.String(memoryStream, "VanillaUser");
		if ((uint)(protocol - 759) <= 1u)
		{
			memoryStream.WriteByte(signature ? ((byte)1) : ((byte)0));
			if (signature)
			{
				memoryStream.Write(new byte[8]);
				WriteArray(memoryStream, new byte[2] { 10, 11 }, protocol);
				WriteArray(memoryStream, new byte[3] { 12, 13, 14 }, protocol);
			}
		}
		if (protocol >= 760 && protocol <= 763)
		{
			memoryStream.WriteByte(uuid ? ((byte)1) : ((byte)0));
		}
		if (protocol >= 764 || (protocol >= 760 && uuid))
		{
			memoryStream.Write(Guid.Parse("ffeeddcc-bbaa-9988-7766-554433221100").ToByteArray(bigEndian: true));
		}
		return memoryStream.ToArray();
	}

	private static byte[] Success(int protocol, Guid uuid)
	{
		using MemoryStream memoryStream = new MemoryStream();
		MinecraftWire.VarInt(memoryStream, 2);
		if (protocol < 735)
		{
			MinecraftWire.String(memoryStream, uuid.ToString("D"));
		}
		else
		{
			memoryStream.Write(uuid.ToByteArray(bigEndian: true));
		}
		MinecraftWire.String(memoryStream, "SelectedRole");
		if (protocol >= 759)
		{
			MinecraftWire.VarInt(memoryStream, 1);
			MinecraftWire.String(memoryStream, "textures");
			MinecraftWire.String(memoryStream, "fixture");
			memoryStream.WriteByte(1);
			MinecraftWire.String(memoryStream, "fixture-signature");
		}
		if ((uint)(protocol - 766) <= 1u)
		{
			memoryStream.WriteByte(1);
		}
		return memoryStream.ToArray();
	}

	private static void LoginFixtures()
	{
		int[] array = new int[16]
		{
			5, 47, 578, 735, 759, 760, 761, 763, 764, 766,
			767, 768, 772, 773, 774, 775
		};
		foreach (int protocol in array)
		{
			bool[] array2 = new bool[2] { false, true };
			foreach (bool signature in array2)
			{
				bool[] array3 = new bool[2] { false, true };
				foreach (bool uuid in array3)
				{
					byte[] login = LocalLogin(protocol, signature, uuid);
					MinecraftWire.ReadLoginStart(login, protocol);
					RejectFormat(delegate
					{
						MinecraftWire.ReadLoginStart(login[..^1], protocol);
					});
					RejectFormat(delegate
					{
						byte[] array4 = login;
						int num = 0;
						byte[] array5 = new byte[1 + array4.Length];
						ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array4);
						readOnlySpan.CopyTo(new Span<byte>(array5).Slice(num, readOnlySpan.Length));
						num += readOnlySpan.Length;
						array5[num] = 0;
						MinecraftWire.ReadLoginStart(array5, protocol);
					});
				}
			}
			byte[] success = Success(protocol, Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"));
			MinecraftWire.ReadLoginSuccess(success, protocol);
			RejectFormat(delegate
			{
				MinecraftWire.ReadLoginSuccess(success[..^1], protocol);
			});
			RejectFormat(delegate
			{
				byte[] array4 = success;
				int num = 0;
				byte[] array5 = new byte[1 + array4.Length];
				ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array4);
				readOnlySpan.CopyTo(new Span<byte>(array5).Slice(num, readOnlySpan.Length));
				num += readOnlySpan.Length;
				array5[num] = 0;
				MinecraftWire.ReadLoginSuccess(array5, protocol);
			});
		}
		array = new int[9] { 4, 48, 108, 485, 734, 776, 777, -1, 1073741824 };
		foreach (int protocol2 in array)
		{
			try
			{
				MinecraftWire.RequireLoginProtocol(protocol2);
			}
			catch (AuthFailure)
			{
				continue;
			}
			throw new Exception("Unverified protocol accepted.");
		}
		byte[] invalidBool = LocalLogin(761, signature: false, uuid: false);
		invalidBool[^1] = 2;
		RejectFormat(delegate
		{
			MinecraftWire.ReadLoginStart(invalidBool, 761);
		});
	}

	private static void RejectFormat(Action action)
	{
		try
		{
			action();
		}
		catch (FormatException)
		{
			return;
		}
		throw new Exception("Malformed login fixture accepted.");
	}

	private static async Task ProxyCompressionDisconnects()
	{
		bool[] array = new bool[2] { false, true };
		foreach (bool early in array)
		{
			bool[] array2 = new bool[2] { false, true };
			foreach (bool repeated in array2)
			{
				using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
				CancellationToken ct = deadline.Token;
				TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
				try
				{
					listener.Start();
					ProxyTarget target = new ProxyTarget("127.0.0.1", (ushort)((IPEndPoint)listener.LocalEndpoint).Port);
					RSA rsa = RSA.Create(1024);
					try
					{
						Task server = Task.Run(async delegate
						{
							using TcpClient peer = await listener.AcceptTcpClientAsync(ct);
							NetworkStream stream = peer.GetStream();
							await MinecraftWire.ReadPacket(stream, 1024, ct);
							await MinecraftWire.ReadPacket(stream, 1024, ct);
							if (early)
							{
								await MinecraftWire.WritePacket(stream, new byte[2] { 3, 0 }, ct);
							}
							using MemoryStream challenge = new MemoryStream();
							MinecraftWire.VarInt(challenge, 1);
							MinecraftWire.String(challenge, "test");
							WriteArray(challenge, rsa.ExportSubjectPublicKeyInfo(), 772);
							WriteArray(challenge, new byte[4] { 1, 2, 3, 4 }, 772);
							challenge.WriteByte(1);
							await MinecraftWire.WritePacket(stream, MinecraftLoginRelay.Encode(challenge.ToArray(), (!early) ? (-1) : 0), ct);
							byte[] array3 = MinecraftLoginRelay.Decode(await MinecraftWire.ReadPacket(stream, 4096, ct), (!early) ? (-1) : 0);
							int position = 1;
							int length = MinecraftWire.VarInt(array3, ref position);
							byte[] array4 = rsa.Decrypt(array3.AsSpan(position, length).ToArray(), RSAEncryptionPadding.Pkcs1);
							using MinecraftEncryptedStream encrypted = new MinecraftEncryptedStream(stream, array4, leaveOpen: true);
							CryptographicOperations.ZeroMemory(array4);
							if (!early)
							{
								await MinecraftWire.WritePacket(encrypted, new byte[2] { 3, 0 }, ct);
							}
							await MinecraftWire.WritePacket(encrypted, MinecraftLoginRelay.Encode((!repeated) ? MinecraftWire.LoginDisconnect("fixture denied") : new byte[2] { 3, 0 }, 0), ct);
							if (await encrypted.ReadAsync(new byte[1], ct) != 0)
							{
								throw new Exception("Unexpected disconnect upload.");
							}
						}, ct);
						ConcurrentQueue<ConnectionDiagnostic> diagnostics = new ConcurrentQueue<ConnectionDiagnostic>();
						await using MinecraftProxy proxy = new MinecraftProxy(target, 0, () => new MinecraftProxyIdentity("SelectedRole", Guid.NewGuid(), (string _, CancellationToken _) => Task.FromResult(result: true)), null, diagnostics.Enqueue);
						proxy.Start();
						using TcpClient vanilla = new TcpClient();
						await vanilla.ConnectAsync("127.0.0.1", proxy.Port, ct);
						NetworkStream downstream = vanilla.GetStream();
						await MinecraftWire.WritePacket(downstream, MinecraftWire.Handshake(772, new ProxyTarget("127.0.0.1", (ushort)proxy.Port), 2), ct);
						await MinecraftWire.WritePacket(downstream, LocalLogin(772, signature: false, uuid: false), ct);
						if (!(await MinecraftWire.ReadPacket(downstream, 16, ct)).SequenceEqual(new byte[2] { 3, 0 }))
						{
							throw new Exception("Missing plain downstream synchronization.");
						}
						string text = MinecraftWire.ReadLoginDisconnect(MinecraftLoginRelay.Decode(await MinecraftWire.ReadPacket(downstream, 16384, ct), 0), 772);
						if (text.Length == 0 || (!repeated && text != "fixture denied"))
						{
							throw new Exception("Compressed disconnect lost.");
						}
						if (diagnostics.Any((ConnectionDiagnostic d) => d.Code == "login.accepted"))
						{
							throw new Exception("Rejected compression accepted login.");
						}
						vanilla.Close();
						await server;
					}
					finally
					{
						if (rsa != null)
						{
							((IDisposable)rsa).Dispose();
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
		}
	}

	private static void CompressionFixtures()
	{
		int[] array = new int[4] { 0, 1, 32, 256 };
		foreach (int num in array)
		{
			int[] array2 = new int[4]
			{
				1,
				Math.Max(1, num - 1),
				Math.Max(1, num),
				num + 1
			};
			foreach (int num2 in array2)
			{
				byte[] array3 = (from num3 in Enumerable.Range(0, num2)
					select (byte)num3).ToArray();
				byte[] array4 = MinecraftLoginRelay.Encode(array3, num);
				int position = 0;
				if (MinecraftWire.VarInt(array4, ref position) != ((num2 >= num) ? num2 : 0) || !MinecraftLoginRelay.Decode(array4, num).SequenceEqual(array3))
				{
					throw new Exception("Compression threshold boundary mismatch.");
				}
			}
		}
		RejectFormat(delegate
		{
			MinecraftLoginRelay.Encode(Array.Empty<byte>(), 0);
		});
		RejectFormat(delegate
		{
			MinecraftLoginRelay.Encode(new byte[2097152], 0);
		});
		RejectFormat(delegate
		{
			MinecraftLoginRelay.Decode(new byte[2] { 0, 1 }, 0);
		});
		RejectFormat(delegate
		{
			MinecraftLoginRelay.Decode(new byte[1], 10);
		});
		RejectFormat(delegate
		{
			MinecraftLoginRelay.ReadCompression(new byte[2] { 3, 0 }, 5, -1);
		});
		RejectFormat(delegate
		{
			MinecraftLoginRelay.ReadCompression(new byte[2] { 3, 0 }, 772, 0);
		});
		RejectFormat(delegate
		{
			MinecraftLoginRelay.ReadCompression(new byte[3] { 3, 0, 0 }, 772, -1);
		});
		byte[] array5 = Compress(new byte[4] { 1, 2, 3, 4 });
		byte[][] array6 = new byte[4][]
		{
			array5[..^1],
			array5.Concat(new byte[1]).ToArray(),
			new byte[7] { 4, 0, 0, 0, 0, 0, 0 },
			new byte[4] { 255, 255, 127, 0 }
		};
		foreach (byte[] frame in array6)
		{
			try
			{
				MinecraftLoginRelay.Decode(frame, 0);
			}
			catch (Exception ex) when (((ex is FormatException || ex is IOException) ? 1 : 0) != 0)
			{
				continue;
			}
			throw new Exception("Malformed compression accepted.");
		}
		array5[^1] ^= 1;
		try
		{
			MinecraftLoginRelay.Decode(array5, 0);
		}
		catch (Exception ex2) when (((ex2 is FormatException || ex2 is IOException) ? 1 : 0) != 0)
		{
			return;
		}
		throw new Exception("Bad zlib checksum accepted.");
	}

	private static async Task CompressionRejections()
	{
		foreach (int scenario in Enumerable.Range(0, 9))
		{
			using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
			CancellationToken ct = deadline.Token;
			TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
			try
			{
				listener.Start();
				ProxyTarget target = new ProxyTarget("127.0.0.1", (ushort)((IPEndPoint)listener.LocalEndpoint).Port);
				RSA rsa = RSA.Create(1024);
				try
				{
					bool authenticated = false;
					Task server = Task.Run(async delegate
					{
						using TcpClient peer = await listener.AcceptTcpClientAsync(ct);
						NetworkStream stream = peer.GetStream();
						await MinecraftWire.ReadPacket(stream, 1024, ct);
						await MinecraftWire.ReadPacket(stream, 1024, ct);
						await MinecraftWire.WritePacket(stream, new byte[2] { 3, 0 }, ct);
						if (scenario != 1 && scenario < 7)
						{
							byte[] packet;
							if (scenario == 0)
							{
								packet = new byte[2] { 3, 0 };
							}
							else if (scenario == 2)
							{
								packet = MinecraftWire.LoginDisconnect("fixture denied");
							}
							else if (scenario == 3)
							{
								packet = new byte[3] { 4, 0, 0 };
							}
							else
							{
								using MemoryStream memoryStream = new MemoryStream();
								MinecraftWire.VarInt(memoryStream, 1);
								MinecraftWire.String(memoryStream, "test");
								WriteArray(memoryStream, rsa.ExportSubjectPublicKeyInfo(), 772);
								WriteArray(memoryStream, new byte[4] { 1, 2, 3, 4 }, 772);
								memoryStream.WriteByte(1);
								packet = memoryStream.ToArray();
							}
							byte[] packet2 = ((scenario != 4) ? MinecraftLoginRelay.Encode(packet, 0) : new byte[7] { 10, 0, 0, 0, 0, 0, 0 });
							await MinecraftWire.WritePacket(stream, packet2, ct);
						}
						if (await stream.ReadAsync(new byte[1], ct) != 0)
						{
							throw new Exception("Rejected compressed login sent response.");
						}
					}, ct);
					using CancellationTokenSource cancelled = new CancellationTokenSource();
					if (scenario == 7)
					{
						cancelled.CancelAfter(100);
					}
					bool rejected = false;
					try
					{
						await using (await MinecraftUpstreamLogin.Connect(target, "SelectedRole", Guid.NewGuid(), delegate
						{
							authenticated = true;
							if (scenario == 6)
							{
								throw new AuthFailure("fixture denied");
							}
							return Task.FromResult(result: false);
						}, (scenario == 7) ? cancelled.Token : ct, null, (scenario == 1) ? 5 : 772, (scenario == 7) ? ((TimeSpan?)null) : new TimeSpan?(TimeSpan.FromMilliseconds(500.0))))
						{
						}
					}
					catch (AuthFailure)
					{
						rejected = true;
					}
					bool flag = !rejected;
					if (!flag)
					{
						bool flag2 = authenticated;
						int num = scenario;
						bool flag3 = (uint)(num - 5) <= 1u;
						flag = flag2 != flag3;
					}
					if (flag)
					{
						throw new Exception("Compressed rejection policy failed.");
					}
					await server;
				}
				finally
				{
					if (rsa != null)
					{
						((IDisposable)rsa).Dispose();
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
	}

	private static async Task Rejections()
	{
		int[] array = new int[6] { 0, 1, 2, 3, 4, 5 };
		foreach (int scenario in array)
		{
			using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
			CancellationToken ct = deadline.Token;
			TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
			try
			{
				listener.Start();
				ProxyTarget target = new ProxyTarget("127.0.0.1", (ushort)((IPEndPoint)listener.LocalEndpoint).Port);
				RSA rsa = RSA.Create(1024);
				try
				{
					bool authenticated = false;
					Task server = Task.Run(async delegate
					{
						using TcpClient peer = await listener.AcceptTcpClientAsync(ct);
						NetworkStream stream = peer.GetStream();
						await MinecraftWire.ReadPacket(stream, 1024, ct);
						await MinecraftWire.ReadPacket(stream, 1024, ct);
						byte[] packet;
						if (scenario == 0)
						{
							using MemoryStream memoryStream = new MemoryStream();
							MinecraftWire.VarInt(memoryStream, 3);
							MinecraftWire.VarInt(memoryStream, -1);
							packet = memoryStream.ToArray();
						}
						else if (scenario < 3)
						{
							packet = new byte[2]
							{
								(byte)((scenario == 1) ? 4u : 2u),
								0
							};
						}
						else
						{
							using MemoryStream memoryStream2 = new MemoryStream();
							MinecraftWire.VarInt(memoryStream2, 1);
							MinecraftWire.String(memoryStream2, "test");
							WriteArray(memoryStream2, rsa.ExportSubjectPublicKeyInfo(), 772);
							WriteArray(memoryStream2, new byte[4] { 1, 2, 3, 4 }, 772);
							memoryStream2.WriteByte((scenario != 3) ? ((byte)1) : ((byte)0));
							packet = memoryStream2.ToArray();
						}
						await MinecraftWire.WritePacket(stream, packet, ct);
						byte[] array2 = new byte[1];
						if (await stream.ReadAsync(array2, ct) != 0)
						{
							throw new Exception("Rejected login sent encryption response.");
						}
					}, ct);
					bool rejected = false;
					try
					{
						await using (await MinecraftUpstreamLogin.Connect(target, "SelectedRole", Guid.NewGuid(), delegate
						{
							authenticated = true;
							if (scenario == 5)
							{
								throw new AuthFailure("node#1:status-0x42");
							}
							return Task.FromResult(result: false);
						}, ct))
						{
						}
					}
					catch (AuthFailure authFailure)
					{
						rejected = true;
						if (scenario == 5 && (!(authFailure is ConnectionFailure connectionFailure) || !(connectionFailure.InnerException is AuthFailure) || !authFailure.Message.Contains("0x42")))
						{
							throw new Exception("Auth-node numeric outcome or inner cause lost.");
						}
						if (scenario == 1 && !authFailure.Message.Contains("插件"))
						{
							throw new Exception("Missing explicit pre-challenge rejection reason.");
						}
					}
					if (!rejected || authenticated != scenario >= 4)
					{
						throw new Exception("Authentication rejection policy failed.");
					}
					await server;
				}
				finally
				{
					if (rsa != null)
					{
						((IDisposable)rsa).Dispose();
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
		await RelayFixtures();
	}

	private static async Task RelayFixtures()
	{
		int[] array = new int[9] { 5, 47, 735, 759, 766, 767, 768, 772, 775 };
		foreach (int protocol in array)
		{
			bool[] array2 = new bool[2] { false, true };
			foreach (bool compressed in array2)
			{
				if (protocol == 5 && compressed)
				{
					continue;
				}
				using MemoryStream source = new MemoryStream();
				using MemoryStream output = new MemoryStream();
				if (compressed)
				{
					await MinecraftWire.WritePacket(source, new byte[2] { 3, 1 }, CancellationToken.None);
					await MinecraftWire.WritePacket(source, Compress(new byte[3] { 4, 0, 0 }), CancellationToken.None);
				}
				byte[] array3 = Success(protocol, Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"));
				await MinecraftWire.WritePacket(source, compressed ? Compress(array3) : array3, CancellationToken.None);
				source.Write(new byte[4] { 255, 0, 128, 17 });
				byte[] expected = source.ToArray();
				source.Position = 0L;
				int accepted = 0;
				await MinecraftLoginRelay.Download(source, output, delegate
				{
				}, CancellationToken.None, delegate
				{
					accepted++;
					return ValueTask.CompletedTask;
				}, protocol);
				if (accepted != 1 || !output.ToArray().SequenceEqual(expected))
				{
					throw new Exception("Login relay altered framing or game bytes.");
				}
			}
		}
		using MemoryStream malformed = new MemoryStream();
		using MemoryStream rejected = new MemoryStream();
		await MinecraftWire.WritePacket(malformed, new byte[2] { 2, 0 }, CancellationToken.None);
		malformed.Position = 0L;
		bool acceptedMalformed = false;
		try
		{
			await MinecraftLoginRelay.Download(malformed, rejected, delegate
			{
			}, CancellationToken.None, delegate
			{
				acceptedMalformed = true;
				return ValueTask.CompletedTask;
			});
		}
		catch (FormatException)
		{
		}
		if (acceptedMalformed || rejected.Length != 0L)
		{
			throw new Exception("Malformed success was forwarded or released authentication.");
		}
	}

	private static byte[] Compress(byte[] body)
	{
		using MemoryStream memoryStream = new MemoryStream();
		MinecraftWire.VarInt(memoryStream, body.Length);
		using (ZLibStream zLibStream = new ZLibStream(memoryStream, CompressionLevel.Fastest, leaveOpen: true))
		{
			zLibStream.Write(body);
		}
		return memoryStream.ToArray();
	}

	private static async Task RunOne(bool throughProxy, int authenticationDelay = 0, int protocol = 772, int compressionThreshold = -1)
	{
		bool authenticated;
		string expectedHash;
		using (CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(authenticationDelay + 10000)))
		{
			CancellationToken ct = deadline.Token;
			TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
			try
			{
				listener.Start();
				ushort port = (ushort)((IPEndPoint)listener.LocalEndpoint).Port;
				Guid uuid = Guid.Parse("00112233-4455-6677-8899-aabbccddeeff");
				authenticated = false;
				expectedHash = null;
				RSA rsa = RSA.Create(1024);
				try
				{
					byte[] key = rsa.ExportSubjectPublicKeyInfo();
					byte[] token = new byte[4] { 5, 6, 7, 8 };
					Task server = Task.Run(async delegate
					{
						using TcpClient peer = await listener.AcceptTcpClientAsync(ct);
						NetworkStream stream = peer.GetStream();
						(int, int) tuple = MinecraftWire.ReadHandshake(await MinecraftWire.ReadPacket(stream, 1024, ct));
						if (tuple.Item1 != protocol || tuple.Item2 != 2)
						{
							throw new Exception("Upstream handshake.");
						}
						byte[] array = await MinecraftWire.ReadPacket(stream, 1024, ct);
						int position = 0;
						if (MinecraftWire.VarInt(array, ref position) != 0 || MinecraftWire.String(array, ref position, 16) != "SelectedRole")
						{
							throw new Exception("Selected role login name.");
						}
						int num = protocol;
						bool flag = (uint)(num - 759) <= 1u;
						if (flag && array[position++] != 0)
						{
							throw new Exception("Borrowed signed key.");
						}
						if (protocol >= 760 && protocol <= 763 && array[position++] != 1)
						{
							throw new Exception("Missing selected role UUID.");
						}
						byte[] array2 = ((protocol >= 760) ? uuid.ToByteArray(bigEndian: true) : Array.Empty<byte>());
						if (!array.AsSpan(position).SequenceEqual(array2))
						{
							throw new Exception("Role UUID byte order/layout.");
						}
						using MemoryStream challenge = new MemoryStream();
						MinecraftWire.VarInt(challenge, 1);
						MinecraftWire.String(challenge, "test");
						WriteArray(challenge, key, protocol);
						WriteArray(challenge, token, protocol);
						if (protocol >= 766)
						{
							challenge.WriteByte(1);
						}
						if (compressionThreshold >= 0)
						{
							await MinecraftWire.WritePacket(stream, MinecraftLoginRelay.SetCompression(compressionThreshold), ct);
						}
						await MinecraftWire.WritePacket(stream, MinecraftLoginRelay.Encode(challenge.ToArray(), compressionThreshold), ct);
						byte[] array3 = MinecraftLoginRelay.Decode(await MinecraftWire.ReadPacket(stream, 4096, ct), compressionThreshold);
						if (!authenticated)
						{
							throw new Exception("Encryption response sent before authentication.");
						}
						position = 0;
						if (MinecraftWire.VarInt(array3, ref position) != 1)
						{
							throw new Exception("Encryption response id.");
						}
						int num2 = ReadLength(array3, ref position, protocol);
						byte[] array4 = rsa.Decrypt(array3.AsSpan(position, num2).ToArray(), RSAEncryptionPadding.Pkcs1);
						position += num2;
						num = protocol;
						flag = (uint)(num - 759) <= 1u;
						if (flag && array3[position++] != 1)
						{
							throw new Exception("Wrong token response branch.");
						}
						num2 = ReadLength(array3, ref position, protocol);
						if (!rsa.Decrypt(array3.AsSpan(position, num2).ToArray(), RSAEncryptionPadding.Pkcs1).SequenceEqual(token) || position + num2 != array3.Length)
						{
							throw new Exception("Verify token mismatch.");
						}
						if (new MinecraftLoginChallenge("test", key, token, ShouldAuthenticate: true).ServerHash(array4) != expectedHash)
						{
							throw new Exception("Authentication hash does not match negotiated shared secret.");
						}
						using MinecraftEncryptedStream encrypted = new MinecraftEncryptedStream(stream, array4, leaveOpen: true);
						CryptographicOperations.ZeroMemory(array4);
						await MinecraftWire.WritePacket(encrypted, MinecraftLoginRelay.Encode(Success(protocol, uuid), compressionThreshold), ct);
						if (!MinecraftLoginRelay.Decode(await MinecraftWire.ReadPacket(encrypted, 64, ct), compressionThreshold).SequenceEqual(new byte[3] { 7, 8, 9 }))
						{
							throw new Exception("Encrypted upstream reply.");
						}
					}, ct);
					if (throughProxy)
					{
						await using (MinecraftProxy proxy = new MinecraftProxy(new ProxyTarget("127.0.0.1", port), 0, () => new MinecraftProxyIdentity("SelectedRole", uuid, Authenticate)))
						{
							proxy.Start();
							using TcpClient vanilla = new TcpClient();
							await vanilla.ConnectAsync("127.0.0.1", proxy.Port, ct);
							Stream transport = vanilla.GetStream();
							await MinecraftWire.WritePacket(transport, MinecraftWire.Handshake(protocol, new ProxyTarget("127.0.0.1", (ushort)proxy.Port), 2), ct);
							await MinecraftWire.WritePacket(transport, LocalLogin(protocol, signature: true, uuid: true), ct);
							if (compressionThreshold >= 0)
							{
								if (!(await MinecraftWire.ReadPacket(transport, 32, ct)).SequenceEqual(MinecraftLoginRelay.SetCompression(compressionThreshold)))
								{
									throw new Exception("Proxy must send plain compression negotiation first.");
								}
								await MinecraftWire.WritePacket(transport, MinecraftLoginRelay.Encode(new byte[3] { 7, 8, 9 }, compressionThreshold), ct);
							}
							if (!MinecraftLoginRelay.Decode(await MinecraftWire.ReadPacket(transport, 256, ct), compressionThreshold).SequenceEqual(Success(protocol, uuid)))
							{
								throw new Exception("Proxy downstream decryption.");
							}
							if (compressionThreshold < 0)
							{
								await MinecraftWire.WritePacket(transport, new byte[3] { 7, 8, 9 }, ct);
							}
							await server;
							vanilla.Close();
						}
						return;
					}
					await using MinecraftUpstreamLogin connection = await MinecraftUpstreamLogin.Connect(new ProxyTarget("127.0.0.1", port), "SelectedRole", uuid, Authenticate, ct, null, protocol);
					if (connection.CompressionThreshold != compressionThreshold)
					{
						throw new Exception("Negotiated compression lost.");
					}
					if (!MinecraftLoginRelay.Decode(await MinecraftWire.ReadPacket(connection.Transport, 256, ct), compressionThreshold).SequenceEqual(Success(protocol, uuid)))
					{
						throw new Exception("Encrypted upstream packet.");
					}
					await MinecraftWire.WritePacket(connection.Transport, MinecraftLoginRelay.Encode(new byte[3] { 7, 8, 9 }, compressionThreshold), ct);
					await server;
				}
				finally
				{
					if (rsa != null)
					{
						((IDisposable)rsa).Dispose();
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
		async Task<bool> Authenticate(string hash, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (authenticationDelay != 0)
			{
				await Task.Delay(authenticationDelay, cancellationToken);
			}
			expectedHash = hash;
			authenticated = true;
			return true;
		}
	}
}
