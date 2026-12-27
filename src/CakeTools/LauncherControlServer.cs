using System;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LauncherControlServer : IAsyncDisposable
{
	internal const int MaxFieldBytes = 1048576;

	private readonly TcpListener listener;

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private readonly Task loop;

	private readonly Action<string>? progress;

	private readonly string? logPath;

	private int handled;

	private int failed;

	internal int Port { get; }

	internal int Handled => Volatile.Read(in handled);

	internal int Failed => Volatile.Read(in failed);

	internal LauncherControlServer(Action<string>? progress = null)
		: this(progress, null)
	{
	}

	internal LauncherControlServer(Action<string>? progress, string? logPath)
	{
		this.progress = progress;
		this.logPath = logPath;
		listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		Port = ((IPEndPoint)listener.LocalEndpoint).Port;
		Diagnose($"listener bound 127.0.0.1:{Port} at {DateTime.Now:O}");
		loop = AcceptLoopAsync();
	}

	private static string Truncate(string value)
	{
		if (value.Length > 48)
		{
			return value.Substring(0, 48) + "…(len=" + value.Length + ")";
		}
		return value;
	}

	private void Diagnose(string line)
	{
		try
		{
			progress?.Invoke("[auth] " + line);
			if (logPath == null)
			{
				return;
			}
			Directory.CreateDirectory(Path.GetDirectoryName(logPath));
			using StreamWriter streamWriter = new StreamWriter(logPath, append: true, Encoding.UTF8);
			streamWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {line}");
		}
		catch
		{
		}
	}

	private async Task AcceptLoopAsync()
	{
		while (!stop.IsCancellationRequested)
		{
			TcpClient client;
			try
			{
				client = await listener.AcceptTcpClientAsync(stop.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (ObjectDisposedException)
			{
				break;
			}
			catch (Exception ex3)
			{
				progress?.Invoke("认证端口监听异常：" + ex3.Message);
				break;
			}
			Task.Run(() => HandleAsync(client));
		}
	}

	private async Task HandleAsync(TcpClient client)
	{
		using (client)
		{
			try
			{
				using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
				using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(stop.Token, timeout.Token);
				NetworkStream stream = client.GetStream();
				Diagnose($"accepted from {client.Client.RemoteEndPoint}");
				byte[] gameIdBytes = await ReadFieldAsync(stream, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
				byte[] userIdBytes = await ReadFieldAsync(stream, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
				byte[] array = await ReadFieldAsync(stream, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
				string value = Encoding.UTF8.GetString(gameIdBytes);
				string value2 = Encoding.UTF8.GetString(userIdBytes);
				string value3 = Encoding.Unicode.GetString(array);
				Diagnose($"request gameIdLen={gameIdBytes.Length} userIdLen={userIdBytes.Length} serverIdLen={array.Length} gameId={Truncate(value)} userId={Truncate(value2)} serverHash={Truncate(value3)}");
				await WriteResultAsync(stream, 0u, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
				Diagnose("reply=0(SUCCESS) written");
				Interlocked.Increment(ref handled);
			}
			catch (Exception ex)
			{
				Interlocked.Increment(ref failed);
				Diagnose("FAILED: " + ex.GetType().Name + ": " + ex.Message);
				try
				{
					using CancellationTokenSource linked = new CancellationTokenSource(TimeSpan.FromSeconds(3.0));
					await WriteResultAsync(client.GetStream(), 1u, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
				}
			}
		}
	}

	internal static async Task<byte[]> ReadFieldAsync(Stream stream, CancellationToken ct)
	{
		byte[] head = new byte[4];
		await stream.ReadExactlyAsync(head, ct).ConfigureAwait(continueOnCapturedContext: false);
		int num = BinaryPrimitives.ReadInt32LittleEndian(head);
		if (num < 0 || num > 1048576)
		{
			throw new InvalidDataException($"认证字段长度非法：{num}");
		}
		byte[] payload = new byte[num];
		await stream.ReadExactlyAsync(payload, ct).ConfigureAwait(continueOnCapturedContext: false);
		return payload;
	}

	internal static async Task WriteResultAsync(Stream stream, uint result, CancellationToken ct)
	{
		byte[] array = new byte[4];
		BinaryPrimitives.WriteUInt32LittleEndian(array, result);
		await stream.WriteAsync(array, ct).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async ValueTask DisposeAsync()
	{
		stop.Cancel();
		listener.Stop();
		try
		{
			await loop.ConfigureAwait(continueOnCapturedContext: false);
		}
		catch
		{
		}
		stop.Dispose();
	}
}
