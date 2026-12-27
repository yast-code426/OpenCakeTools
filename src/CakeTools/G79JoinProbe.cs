using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class G79JoinProbe
{
	internal static async Task<List<G79JoinAttempt>> RunAsync(HttpClient http, ProxyTarget target, string roleName, string gameId, PlatformSession session, string? authServerOverride, CancellationToken ct)
	{
		string authServer = ((authServerOverride == null) ? (await G79Auth.EnsureServersAsync(http, ct)).Item1 : authServerOverride);
		List<G79JoinAttempt> results = new List<G79JoinAttempt>();
		string text = null;
		string text2 = G79Auth.ApiGatewayUrl ?? "";
		if (!string.IsNullOrEmpty(text2))
		{
			try
			{
				text = G79Auth.SafeSnippet(await G79Auth.QueryGameServerAddressAsync(http, text2, gameId, session.UserId, session.Token, ct));
			}
			catch (Exception ex)
			{
				text = "ERR " + ((ex is AuthFailure) ? ex.Message : ex.GetType().Name);
			}
		}
		results.Add(new G79JoinAttempt("preEnter:get-server-address", (text != null && text.StartsWith("ERR")) ? "pre-enter-failed" : "pre-enter-ok", text == null || !text.StartsWith("ERR"), text ?? "no gateway"));
		(string, bool, string)[] array = new(string, bool, string)[4]
		{
			("hash:DomainGame", true, ":DomainGame"),
			("hash:NetworkGame", true, ":NetworkGame"),
			("gameid:DomainGame", false, ":DomainGame"),
			("gameid:NetworkGame", false, ":NetworkGame")
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (name, useHash, suffix) = array[i];
			using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
			deadline.CancelAfter(TimeSpan.FromSeconds(30.0));
			TcpClient socket = new TcpClient();
			byte[] secret = RandomNumberGenerator.GetBytes(16);
			string stage = "connect";
			try
			{
				await socket.ConnectAsync(target.Host, target.Port, deadline.Token);
				NetworkStream transport = socket.GetStream();
				await MinecraftWire.WritePacket(transport, MinecraftWire.Handshake(772, target, 2), deadline.Token);
				using MemoryStream hello = new MemoryStream();
				MinecraftWire.VarInt(hello, 0);
				MinecraftWire.String(hello, roleName);
				hello.Write(Guid.NewGuid().ToByteArray(bigEndian: true));
				await MinecraftWire.WritePacket(transport, hello.ToArray(), deadline.Token);
				byte[] packet = await MinecraftWire.ReadPacket(transport, 8192, deadline.Token);
				stage = "challenge";
				MinecraftLoginChallenge challenge = MinecraftLoginChallenge.Parse(packet);
				if (!challenge.ShouldAuthenticate)
				{
					results.Add(new G79JoinAttempt(name, "server-offline-mode", Authenticated: false, "目标服务器未要求认证。"));
					goto end_IL_045c;
				}
				string text3 = challenge.ServerHash(secret);
				string text4 = (useHash ? text3 : gameId);
				string clientKey = G79Auth.GenerateClientKey();
				stage = "authv2";
				string authv = ((suffix == ":DomainGame") ? G79Auth.BuildPcDomainAuthV2(text4, clientKey, roleName, session.UserId) : G79Auth.BuildNetworkGameAuthV2(text4, clientKey, roleName, session.UserId));
				string chain;
				try
				{
					chain = await G79Auth.SendAuthV2Async(http, authServer, authv, session.UserId, session.Token, deadline.Token);
				}
				catch (Exception ex2)
				{
					results.Add(new G79JoinAttempt(name, "authv2-rejected", Authenticated: false, (ex2 is AuthFailure) ? ex2.Message : ex2.GetType().Name));
					goto end_IL_045c;
				}
				stage = "key";
				await MinecraftWire.WritePacket(transport, challenge.EncryptionResponse(secret), deadline.Token);
				MinecraftEncryptedStream encrypted = new MinecraftEncryptedStream(transport, secret);
				int threshold = -1;
				string verdict = "no-final-packet";
				bool authenticated = false;
				for (int step = 0; step < 8; step++)
				{
					stage = $"read-{step}";
					(int, byte[]) tuple2 = await ReadFrame(encrypted, threshold, deadline.Token);
					if (tuple2.Item1 == 3)
					{
						int position = 0;
						threshold = MinecraftWire.VarInt(tuple2.Item2, ref position);
						continue;
					}
					if (tuple2.Item1 == 2)
					{
						authenticated = true;
						verdict = "login-success";
						break;
					}
					if (tuple2.Item1 == 0)
					{
						int position2 = 0;
						string value = MinecraftWire.String(tuple2.Item2, ref position2, 4096);
						verdict = "disconnect:" + Truncate(value, 160);
						break;
					}
				}
				results.Add(new G79JoinAttempt(name, authenticated ? "done" : "rejected", authenticated, $"chainLen={chain.Length} chainFields={G79Auth.DescribeJson(chain)} {verdict}"));
				goto end_IL_02bb;
				end_IL_045c:;
			}
			catch (Exception ex3) when (!(ex3 is AuthFailure))
			{
				results.Add(new G79JoinAttempt(name, "exception:" + stage, Authenticated: false, ex3.GetType().Name));
				goto end_IL_02bb;
			}
			finally
			{
				socket.Dispose();
				CryptographicOperations.ZeroMemory(secret);
			}
			end_IL_02bb:;
		}
		return results;
	}

	private static string Truncate(string value, int maximum)
	{
		if (value.Length > maximum)
		{
			return value.Substring(0, maximum);
		}
		return value;
	}

	private static async Task<(int Id, byte[] Payload)> ReadFrame(Stream stream, int threshold, CancellationToken ct)
	{
		byte[] array = await MinecraftWire.ReadPacket(stream, 1048576, ct);
		int position = 0;
		int num = MinecraftWire.VarInt(array, ref position);
		byte[] array2 = ((threshold < 0) ? array : ((num != 0) ? ZLibDecompress(array[position..], num) : array[position..]));
		position = 0;
		return (Id: MinecraftWire.VarInt(array2, ref position), Payload: array2[position..]);
	}

	private static byte[] ZLibDecompress(byte[] data, int expected)
	{
		using MemoryStream stream = new MemoryStream(data);
		using ZLibStream zLibStream = new ZLibStream(stream, CompressionMode.Decompress);
		byte[] array = new byte[expected];
		int i;
		int num;
		for (i = 0; i < expected; i += num)
		{
			num = zLibStream.Read(array, i, expected - i);
			if (num <= 0)
			{
				break;
			}
		}
		return (i == expected) ? array : array[..i];
	}
}
