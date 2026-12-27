using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;
using CakeTools.RakNet;

namespace CakeTools.BedrockProxy;

internal sealed class MockBedrockUpstream : IAsyncDisposable
{
	private readonly BedrockProxyServer listener = new BedrockProxyServer("CakeTools Mock Bedrock");

	private readonly BedrockEncryption encryption = new BedrockEncryption();

	private readonly BedrockPacketCodec codec;

	private RakNetSession? session;

	private ECDiffieHellman? serverKey;

	internal IPEndPoint Endpoint => listener.LocalEndpoint;

	internal event Action<string>? OnLog;

	internal MockBedrockUpstream()
	{
		codec = new BedrockPacketCodec(encryption);
		listener.OnLog += delegate(string msg)
		{
			Log(msg);
		};
		listener.OnClientDatagram += HandleClientDatagram;
	}

	internal void Start()
	{
		listener.Start(0, new IPEndPoint(IPAddress.Loopback, 1));
		session = new RakNetSession(listener.Socket);
		session.OnLog += delegate(string msg)
		{
			Log("[raknet] " + msg);
		};
		session.OnGamePacket += HandleGamePacket;
	}

	private async Task HandleClientDatagram(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		if (session != null)
		{
			if (session.RemoteEndpoint == null)
			{
				session.AcceptAsServer(sender, listener.NegotiatedMtu);
			}
			await session.HandleDatagram(data, sender, ct);
			await session.FlushAcks(ct);
		}
	}

	private async Task HandleGamePacket(byte[] raw)
	{
		BedrockPacket[] array;
		try
		{
			array = codec.Decode(raw);
		}
		catch (Exception ex)
		{
			Log("解码失败: " + ex.Message);
			return;
		}
		BedrockPacket[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			BedrockPacket packet = array2[i];
			Log($"收到 {packet.Name} (0x{packet.Id:X2}) {packet.Payload.Length} 字节");
			switch (packet.Id)
			{
			case 193:
				await Send(new BedrockPacket(143, new byte[4] { 0, 2, 0, 0 }));
				codec.EnableCompression(CompressionAlgorithm.Deflate, 1);
				break;
			case 1:
				await AnswerLogin(packet);
				break;
			case 4:
				await Send(new BedrockPacket(2, new byte[4]));
				await Send(new BedrockPacket(6, new byte[6]));
				break;
			case 8:
				switch ((packet.Payload.Length != 0) ? packet.Payload[0] : (-1))
				{
				case 3:
					await Send(new BedrockPacket(7, new byte[3]));
					break;
				case 4:
				{
					byte[] array3 = new byte[600];
					for (int j = 0; j < array3.Length; j++)
					{
						array3[j] = (byte)(j * 31 + 7);
					}
					await Send(new BedrockPacket(11, array3));
					byte[] array4 = new byte[1200];
					for (int k = 0; k < array4.Length; k++)
					{
						array4[k] = (byte)(k * 17 + 3);
					}
					await Send(new BedrockPacket(58, array4));
					break;
				}
				}
				break;
			}
		}
	}

	private async Task AnswerLogin(BedrockPacket packet)
	{
		byte[] remotePublicKeyDer = ExtractIdentityKey(packet.Payload);
		(ECDiffieHellman, byte[]) tuple = BedrockEncryption.GenerateKeyPair();
		serverKey = tuple.Item1;
		byte[] item = tuple.Item2;
		byte[] shared = BedrockEncryption.ComputeSharedSecret(serverKey, remotePublicKeyDer);
		byte[] salt = RandomNumberGenerator.GetBytes(16);
		byte[] jwt = Encoding.UTF8.GetBytes(BuildHandshakeJwt(serverKey, item, salt));
		byte[] array = BedrockPacketCodec.WriteVarIntBytes(jwt.Length);
		byte[] array2 = new byte[array.Length + jwt.Length];
		Buffer.BlockCopy(array, 0, array2, 0, array.Length);
		Buffer.BlockCopy(jwt, 0, array2, array.Length, jwt.Length);
		await Send(new BedrockPacket(3, array2));
		encryption.Initialize(shared, salt);
		CryptographicOperations.ZeroMemory(shared);
		Log($"已发送 ServerToClientHandshake (JWT {jwt.Length} 字节)");
	}

	private async Task Send(BedrockPacket packet)
	{
		if (session != null)
		{
			await session.SendGamePacket(codec.EncodeSingle(packet), CancellationToken.None);
		}
	}

	private static byte[] ExtractIdentityKey(byte[] payload)
	{
		string text = Encoding.UTF8.GetString(payload);
		int num = text.IndexOf("{\"chain\"", StringComparison.Ordinal);
		if (num < 0)
		{
			throw new InvalidDataException("mock: chain missing");
		}
		int num2 = 0;
		bool flag = false;
		bool flag2 = false;
		int num3 = -1;
		for (int i = num; i < text.Length; i++)
		{
			char c = text[i];
			if (flag)
			{
				if (flag2)
				{
					flag2 = false;
					continue;
				}
				switch (c)
				{
				case '\\':
					flag2 = true;
					break;
				case '"':
					flag = false;
					break;
				}
				continue;
			}
			switch (c)
			{
			case '"':
				flag = true;
				continue;
			case '{':
				num2++;
				continue;
			case '}':
				break;
			default:
				continue;
			}
			if (--num2 != 0)
			{
				continue;
			}
			num3 = i;
			break;
		}
		if (num3 < 0)
		{
			throw new InvalidDataException("mock: chain truncated");
		}
		int num4 = num;
		JsonNode? jsonNode = JsonNode.Parse(text.Substring(num4, num3 + 1 - num4));
		string text2 = "";
		foreach (JsonNode item in jsonNode["chain"].AsArray())
		{
			string[] array = (item?.GetValue<string>() ?? "").Split('.');
			if (array.Length >= 2)
			{
				string text3 = JsonNode.Parse(Base64UrlDecode(array[1]))["identityPublicKey"]?.ToString();
				if (!string.IsNullOrEmpty(text3))
				{
					text2 = text3;
				}
			}
		}
		if (text2.Length == 0)
		{
			throw new InvalidDataException("mock: identityPublicKey missing");
		}
		return Convert.FromBase64String(text2);
	}

	private static string BuildHandshakeJwt(ECDiffieHellman key, byte[] publicKey, byte[] salt)
	{
		string text = Base64Url(Encoding.UTF8.GetBytes(new JsonObject
		{
			["alg"] = "ES384",
			["x5u"] = Convert.ToBase64String(publicKey)
		}.ToJsonString()));
		string text2 = Base64Url(Encoding.UTF8.GetBytes(new JsonObject { ["salt"] = Convert.ToBase64String(salt) }.ToJsonString()));
		string text3 = text + "." + text2;
		byte[] data;
		using (ECDsa eCDsa = ECDsa.Create(key.ExportParameters(includePrivateParameters: true)))
		{
			data = eCDsa.SignData(Encoding.UTF8.GetBytes(text3), HashAlgorithmName.SHA384, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
		}
		return text3 + "." + Base64Url(data);
	}

	private static string Base64Url(byte[] data)
	{
		return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static byte[] Base64UrlDecode(string input)
	{
		string text = input.Replace('-', '+').Replace('_', '/');
		text += new string('=', (4 - text.Length % 4) % 4);
		return Convert.FromBase64String(text);
	}

	public async ValueTask DisposeAsync()
	{
		encryption.Dispose();
		serverKey?.Dispose();
		await listener.DisposeAsync();
	}

	private void Log(string msg)
	{
		this.OnLog?.Invoke("[mock-upstream] " + msg);
	}
}
