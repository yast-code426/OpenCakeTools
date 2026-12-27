using System;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LegacyLocalAuthServer : IAsyncDisposable
{
	private readonly TcpListener listener;

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private readonly Task worker;

	private readonly LegacyLocalAuthExchange exchange;

	internal int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

	internal LegacyLocalAuthState State => exchange.State;

	internal Task Completion => worker;

	internal LegacyLocalAuthServer(ulong gameId, uint clientId, Func<NativeAuthRequest, CancellationToken, Task<byte>> authenticate, int port = 0, Func<CancellationToken, Task>? endSession = null)
	{
		exchange = new LegacyLocalAuthExchange(gameId, clientId, authenticate, endSession);
		listener = new TcpListener(IPAddress.Loopback, port);
		listener.Start(1);
		worker = Run();
	}

	private async Task Run()
	{
		_ = 3;
		try
		{
			while (!stop.IsCancellationRequested)
			{
				try
				{
					using TcpClient client = await listener.AcceptTcpClientAsync(stop.Token);
					using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
					deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
					byte[] ciphertext = await ReadRequest(client.GetStream(), deadline.Token);
					try
					{
						byte[] array = await exchange.Process(ciphertext, deadline.Token);
						await client.GetStream().WriteAsync(array, deadline.Token);
						if (exchange.State == LegacyLocalAuthState.Ended)
						{
							break;
						}
					}
					finally
					{
						CryptographicOperations.ZeroMemory(ciphertext);
					}
				}
				catch (ObjectDisposedException) when (stop.IsCancellationRequested)
				{
					break;
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is SocketException || ex2 is OperationCanceledException || ex2 is FormatException || ex2 is AuthFailure || ex2 is CryptographicException) ? 1 : 0) != 0)
				{
					if (exchange.State == LegacyLocalAuthState.Ended)
					{
						break;
					}
				}
			}
		}
		finally
		{
			listener.Stop();
		}
	}

	internal static async Task<byte[]> ReadRequest(Stream stream, CancellationToken ct)
	{
		byte[] buffer = new byte[65552];
		int num = 0;
		int needed = 16;
		try
		{
			while (true)
			{
				await stream.ReadExactlyAsync(buffer.AsMemory(num, needed - num), ct);
				num = needed;
				byte[] array = LegacyLocalAuthCipher.Decrypt(buffer.AsSpan(0, num));
				try
				{
					if (array[2] == 2)
					{
						return buffer.AsSpan(0, num).ToArray();
					}
					if (array[2] != 1)
					{
						throw new FormatException("Unsupported local control opcode.");
					}
					int num2 = 7;
					bool flag = true;
					for (int i = 0; i < 3; i++)
					{
						if (num2 + 4 > num)
						{
							needed = num2 + 4;
							flag = false;
							break;
						}
						int num3 = BinaryPrimitives.ReadInt32LittleEndian(array.AsSpan(num2));
						if (num3 < 0 || num3 > 65552 - num2 - 4)
						{
							throw new FormatException("Invalid local control field length.");
						}
						num2 += 4 + num3;
						if (num2 > num)
						{
							needed = num2;
							flag = false;
							break;
						}
					}
					if (flag)
					{
						return buffer.AsSpan(0, num).ToArray();
					}
					checked
					{
						needed = unchecked(checked(needed + 15) / 16) * 16;
						if (needed > 65552)
						{
							throw new FormatException("Local request exceeds size limit.");
						}
					}
				}
				finally
				{
					CryptographicOperations.ZeroMemory(array);
				}
			}
		}
		finally
		{
			CryptographicOperations.ZeroMemory(buffer);
		}
	}

	public async ValueTask DisposeAsync()
	{
		stop.Cancel();
		listener.Stop();
		try
		{
			await worker;
		}
		finally
		{
			stop.Dispose();
		}
	}
}
