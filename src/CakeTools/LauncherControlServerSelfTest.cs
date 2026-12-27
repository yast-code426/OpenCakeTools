using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class LauncherControlServerSelfTest
{
	private static void Check(bool value, string reason)
	{
		if (!value)
		{
			throw new Exception("launcher control: " + reason);
		}
	}

	private static byte[] Field(byte[] payload)
	{
		byte[] array = new byte[4 + payload.Length];
		BinaryPrimitives.WriteInt32LittleEndian(array, payload.Length);
		payload.CopyTo(array, 4);
		return array;
	}

	internal static async Task Run()
	{
		await using (LauncherControlServer server = new LauncherControlServer())
		{
			int port = server.Port;
			Check(port > 0 && port <= 65535, "control port bound");
			using TcpClient client = new TcpClient();
			await client.ConnectAsync(IPAddress.Loopback, server.Port);
			NetworkStream stream = client.GetStream();
			byte[] request = Field(Encoding.UTF8.GetBytes("4661334467366178884")).Concat(Field(Encoding.UTF8.GetBytes("956960173"))).Concat(Field(Encoding.Unicode.GetBytes("server-hash"))).ToArray();
			await stream.WriteAsync(request);
			await stream.FlushAsync();
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
			byte[] head = new byte[4];
			await stream.ReadExactlyAsync(head, timeout.Token);
			Check(BinaryPrimitives.ReadUInt32LittleEndian(head) == 0, "SUCCESS result is zero");
			using TcpClient client2 = new TcpClient();
			await client2.ConnectAsync(IPAddress.Loopback, server.Port);
			await client2.GetStream().WriteAsync(request);
			byte[] head2 = new byte[4];
			await client2.GetStream().ReadExactlyAsync(head2, timeout.Token);
			Check(BinaryPrimitives.ReadUInt32LittleEndian(head2) == 0, "second connection succeeds");
		}
		using (MemoryStream oversized = new MemoryStream())
		{
			byte[] array = new byte[4];
			BinaryPrimitives.WriteInt32LittleEndian(array, 1048577);
			oversized.Write(array);
			oversized.Position = 0L;
			try
			{
				await LauncherControlServer.ReadFieldAsync(new MemoryStream(), CancellationToken.None);
				throw new Exception("empty stream accepted");
			}
			catch (EndOfStreamException)
			{
			}
			try
			{
				using MemoryStream bad = new MemoryStream(oversized.ToArray());
				await LauncherControlServer.ReadFieldAsync(bad, CancellationToken.None);
				throw new Exception("oversized field accepted");
			}
			catch (InvalidDataException)
			{
			}
		}
		using MemoryStream oversized = new MemoryStream(Field(Encoding.UTF8.GetBytes("abc")));
		byte[] bytes = await LauncherControlServer.ReadFieldAsync(oversized, CancellationToken.None);
		Check(Encoding.UTF8.GetString(bytes) == "abc", "field payload round-trip");
	}
}
