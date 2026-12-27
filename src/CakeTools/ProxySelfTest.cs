using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class ProxySelfTest
{
	private static void Check(bool condition, string text)
	{
		if (!condition)
		{
			throw new Exception(text);
		}
	}

	internal static async Task Run()
	{
		using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15.0));
		CancellationToken ct = deadline.Token;
		TcpListener backend = new TcpListener(IPAddress.Loopback, 0);
		backend.Start();
		try
		{
			ushort value = (ushort)((IPEndPoint)backend.LocalEndpoint).Port;
			ProxyTarget target = ProxyTarget.Parse($"127.0.0.1:{value}");
			Check(ProxyTarget.Parse("example.invalid").Port == 25565, "default server port");
			Check(ProxyTarget.Parse("[::1]:25566").Host == "::1", "IPv6 target");
			await using MinecraftProxy proxy = new MinecraftProxy(target, 0);
			proxy.Start();
			byte[] motd;
			using (MemoryStream memoryStream = new MemoryStream())
			{
				MinecraftWire.VarInt(memoryStream, 0);
				MinecraftWire.String(memoryStream, new JsonObject
				{
					["version"] = new JsonObject
					{
						["name"] = "1.21.8",
						["protocol"] = 772
					},
					["players"] = new JsonObject
					{
						["max"] = 100,
						["online"] = 7
					},
					["description"] = new JsonObject { ["text"] = "真实 MOTD §e测试" }
				}.ToJsonString());
				motd = memoryStream.ToArray();
			}
			byte[] ping = new byte[9] { 1, 1, 2, 3, 4, 5, 6, 7, 8 };
			Task upstreamTask = Task.Run(async delegate
			{
				using TcpClient peer = await backend.AcceptTcpClientAsync(ct);
				NetworkStream stream2 = peer.GetStream();
				Check((await MinecraftWire.ReadPacket(stream2, 1024, ct)).SequenceEqual(MinecraftWire.Handshake(772, target, 1)), "upstream handshake must use configured target");
				Check((await MinecraftWire.ReadPacket(stream2, 1, ct)).SequenceEqual(new byte[1]), "status request");
				await MinecraftWire.WritePacket(stream2, motd, ct);
				Check((await MinecraftWire.ReadPacket(stream2, 9, ct)).SequenceEqual(ping), "ping forwarding");
				await MinecraftWire.WritePacket(stream2, ping, ct);
			}, ct);
			using (TcpClient b = new TcpClient())
			{
				await b.ConnectAsync(IPAddress.Loopback, proxy.Port, ct);
				NetworkStream stream = b.GetStream();
				await MinecraftWire.WritePacket(stream, MinecraftWire.Handshake(772, new ProxyTarget("b-local-host.invalid", 25565), 1), ct);
				await MinecraftWire.WritePacket(stream, new byte[1], ct);
				Check((await MinecraftWire.ReadPacket(stream, 1048576, ct)).SequenceEqual(motd), "backend MOTD bytes must remain exact");
				await MinecraftWire.WritePacket(stream, ping, ct);
				Check((await MinecraftWire.ReadPacket(stream, 9, ct)).SequenceEqual(ping), "pong bytes must remain exact");
			}
			await upstreamTask;
			using (TcpClient b = new TcpClient())
			{
				await b.ConnectAsync(IPAddress.Loopback, proxy.Port, ct);
				NetworkStream stream = b.GetStream();
				await MinecraftWire.WritePacket(stream, MinecraftWire.Handshake(772, new ProxyTarget("b-local-host.invalid", 25565), 2), ct);
				using MemoryStream login = new MemoryStream();
				MinecraftWire.VarInt(login, 0);
				MinecraftWire.String(login, "B_DO_NOT_SEND");
				login.Write(new byte[16]);
				await MinecraftWire.WritePacket(stream, login.ToArray(), ct);
				byte[] obj = await MinecraftWire.ReadPacket(stream, 2048, ct);
				int position = 0;
				Check(MinecraftWire.VarInt(obj, ref position) == 0, "login disconnect packet");
				using JsonDocument jsonDocument = JsonDocument.Parse(MinecraftWire.String(obj, ref position, 32767));
				Check(jsonDocument.RootElement.GetProperty("text").GetString().Contains("认证"), "authentication gate explanation");
				Check(!backend.Pending(), "B login identity must not open an upstream login connection");
			}
			try
			{
				int position2 = 0;
				MinecraftWire.VarInt(new byte[5] { 255, 255, 255, 255, 255 }, ref position2);
				throw new Exception("VarInt overflow accepted");
			}
			catch (FormatException)
			{
			}
		}
		finally
		{
			backend.Stop();
		}
	}
}
