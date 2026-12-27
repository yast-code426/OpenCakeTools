using System;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LauncherModChannel : IAsyncDisposable
{
	private readonly TcpClient socket;

	private static readonly Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	private LauncherModChannel(TcpClient socket)
	{
		this.socket = socket;
	}

	internal static byte[] Registration(short processGameId)
	{
		byte[] array = new byte[8];
		BinaryPrimitives.WriteUInt16LittleEndian(array, 6);
		BinaryPrimitives.WriteInt16LittleEndian(array.AsSpan(4), processGameId);
		return array;
	}

	internal static async Task<LauncherModChannel> Connect(int launcherPort, short processGameId, CancellationToken cancellationToken)
	{
		if ((launcherPort < 1 || launcherPort > 65535) ? true : false)
		{
			throw new ArgumentOutOfRangeException("launcherPort");
		}
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
		TcpClient socket = new TcpClient(AddressFamily.InterNetwork);
		try
		{
			await socket.ConnectAsync(IPAddress.Loopback, launcherPort, deadline.Token);
			await socket.GetStream().WriteAsync(Registration(processGameId), deadline.Token);
			return new LauncherModChannel(socket);
		}
		catch
		{
			socket.Dispose();
			throw;
		}
	}

	internal async Task<(ushort MessageId, byte[] Payload)> Receive(CancellationToken cancellationToken)
	{
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		_ = 2;
		try
		{
			byte[] prefix = new byte[2];
			await socket.GetStream().ReadExactlyAsync(prefix.AsMemory(0, 1), cancellationToken);
			deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
			await socket.GetStream().ReadExactlyAsync(prefix.AsMemory(1, 1), deadline.Token);
			int num = BinaryPrimitives.ReadUInt16LittleEndian(prefix);
			if (num < 2)
			{
				throw new FormatException("Invalid launcher message length.");
			}
			byte[] message = new byte[num];
			await socket.GetStream().ReadExactlyAsync(message, deadline.Token);
			return (MessageId: BinaryPrimitives.ReadUInt16BigEndian(message), Payload: message[2..]);
		}
		catch
		{
			socket.Dispose();
			throw;
		}
	}

	internal static string ReadString(ReadOnlySpan<byte> payload)
	{
		if (payload.Length < 2)
		{
			throw new FormatException("Truncated launcher string.");
		}
		if (BinaryPrimitives.ReadUInt16LittleEndian(payload) != payload.Length - 2)
		{
			throw new FormatException("Launcher string length mismatch.");
		}
		return Utf8.GetString(payload.Slice(2));
	}

	public ValueTask DisposeAsync()
	{
		socket.Dispose();
		return ValueTask.CompletedTask;
	}

	public override string ToString()
	{
		return "LauncherModChannel{loopback}";
	}
}
