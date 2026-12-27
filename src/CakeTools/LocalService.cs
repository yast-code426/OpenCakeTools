using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LocalService : IAsyncDisposable
{
	private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private Task? loop;

	private readonly HashSet<Task> clients = new HashSet<Task>();

	private readonly ChannelSession session;

	private readonly PlatformSession? platform;

	internal string Secret { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

	internal int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

	internal LocalService(ChannelSession session, PlatformSession? platform = null)
	{
		this.session = session;
		this.platform = platform;
	}

	internal void Start()
	{
		listener.Start(16);
		loop = Accept();
	}

	private async Task Accept()
	{
		try
		{
			while (!stop.IsCancellationRequested)
			{
				TcpClient tcpClient = await listener.AcceptTcpClientAsync(stop.Token);
				lock (clients)
				{
					clients.RemoveWhere((Task t) => t.IsCompleted);
					if (clients.Count >= 16)
					{
						tcpClient.Dispose();
					}
					else
					{
						clients.Add(Handle(tcpClient));
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (SocketException) when (stop.IsCancellationRequested)
		{
		}
		catch (ObjectDisposedException) when (stop.IsCancellationRequested)
		{
		}
	}

	private async Task Handle(TcpClient client)
	{
		using (client)
		{
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
			timeout.CancelAfter(TimeSpan.FromSeconds(5.0));
			try
			{
				NetworkStream stream = client.GetStream();
				using MemoryStream header = new MemoryStream();
				byte[] one = new byte[1];
				while (header.Length < 8192)
				{
					if (await stream.ReadAsync(one, timeout.Token) == 0)
					{
						return;
					}
					header.WriteByte(one[0]);
					byte[] buffer = header.GetBuffer();
					int num = (int)header.Length;
					if (num >= 4 && buffer[num - 4] == 13 && buffer[num - 3] == 10 && buffer[num - 2] == 13 && buffer[num - 1] == 10)
					{
						break;
					}
				}
				if (header.Length >= 8192)
				{
					await Reply(stream, 431, new JsonObject { ["error"] = "headers_too_large" }, timeout.Token);
					return;
				}
				string[] array = Encoding.ASCII.GetString(header.ToArray()).Split("\r\n");
				string[] array2 = array[0].Split(' ');
				if (array2.Length != 3 || array2[2] != "HTTP/1.1")
				{
					await Reply(stream, 400, new JsonObject { ["error"] = "invalid_http" }, timeout.Token);
					return;
				}
				Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				foreach (string item in from l in array.Skip(1)
					where l.Length > 0
					select l)
				{
					int num2 = item.IndexOf(':');
					if (num2 < 1 || !dictionary.TryAdd(item.Substring(0, num2).Trim(), item.Substring(num2 + 1).Trim()))
					{
						await Reply(stream, 400, new JsonObject { ["error"] = "invalid_headers" }, timeout.Token);
						return;
					}
				}
				if (!dictionary.TryGetValue("Host", out var value) || value != $"127.0.0.1:{Port}" || dictionary.ContainsKey("Origin"))
				{
					await Reply(stream, 403, new JsonObject { ["error"] = "invalid_origin" }, timeout.Token);
					return;
				}
				if (array2[0] != "GET" || dictionary.ContainsKey("Transfer-Encoding") || (dictionary.TryGetValue("Content-Length", out var value2) && value2 != "0"))
				{
					await Reply(stream, 405, new JsonObject { ["error"] = "get_without_body_required" }, timeout.Token);
					return;
				}
				if (array2[1] == "/health")
				{
					await Reply(stream, 200, new JsonObject
					{
						["service"] = "CakeTools",
						["channelSessionReady"] = true,
						["nativeLauncherCompatible"] = false,
						["platformTokenReady"] = platform != null
					}, timeout.Token);
					return;
				}
				byte[] bytes = Encoding.UTF8.GetBytes(dictionary.GetValueOrDefault("Authorization", ""));
				if (!CryptographicOperations.FixedTimeEquals(right: Encoding.UTF8.GetBytes("Bearer " + Secret), left: bytes))
				{
					await Reply(stream, 401, new JsonObject { ["error"] = "unauthorized" }, timeout.Token);
					return;
				}
				if (array2[1] == "/v1/channel-session")
				{
					await Reply(stream, 200, new JsonObject
					{
						["kind"] = "channel_session",
						["sauth_json"] = session.Sauth,
						["created"] = session.Created,
						["platformTokenReady"] = platform != null
					}, timeout.Token);
					return;
				}
				if (array2[1] == "/v1/platform-session")
				{
					if (platform == null)
					{
						await Reply(stream, 503, new JsonObject { ["error"] = "platform_session_unavailable" }, timeout.Token);
					}
					else
					{
						await Reply(stream, 200, PlatformJson(platform), timeout.Token);
					}
					return;
				}
				await Reply(stream, 501, new JsonObject { ["error"] = "native_launcher_protocol_not_implemented" }, timeout.Token);
			}
			catch (Exception ex) when (((ex is IOException || ex is OperationCanceledException || ex is SocketException) ? 1 : 0) != 0)
			{
			}
		}
	}

	private static JsonObject PlatformJson(PlatformSession value)
	{
		JsonArray jsonArray = new JsonArray();
		foreach (NativeAuthServer authServer in value.AuthServers)
		{
			jsonArray.Add(new JsonObject
			{
				["address"] = authServer.Address.ToString(),
				["port"] = authServer.Port,
				["serverType"] = authServer.ServerType
			});
		}
		GameRole selectedRole = value.SelectedRole;
		JsonNode value2 = (((object)selectedRole != null) ? new JsonObject
		{
			["entity_id"] = selectedRole.EntityId,
			["name"] = selectedRole.Name,
			["game_id"] = selectedRole.GameId,
			["game_type"] = selectedRole.GameType
		} : null);
		return new JsonObject
		{
			["kind"] = "platform_session",
			["entity_id"] = value.UserId,
			["token"] = value.Token,
			["aid"] = value.Aid,
			["created"] = value.Created,
			["coreServer"] = value.CoreServer.AbsoluteUri,
			["authServers"] = jsonArray,
			["selectedRole"] = value2,
			["nativeLauncherCompatible"] = false
		};
	}

	private static async Task Reply(Stream stream, int code, JsonNode value, CancellationToken ct)
	{
		byte[] json = Encoding.UTF8.GetBytes(value.ToJsonString());
		byte[] bytes = Encoding.ASCII.GetBytes($"HTTP/1.1 {code} Response\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {json.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
		await stream.WriteAsync(bytes, ct);
		await stream.WriteAsync(json, ct);
	}

	public async ValueTask DisposeAsync()
	{
		stop.Cancel();
		listener.Stop();
		if (loop != null)
		{
			await loop;
		}
		Task[] tasks;
		lock (clients)
		{
			tasks = clients.ToArray();
		}
		await Task.WhenAll(tasks);
		stop.Dispose();
	}
}
