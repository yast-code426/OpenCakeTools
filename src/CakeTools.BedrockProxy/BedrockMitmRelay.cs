using System;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;
using CakeTools.RakNet;

namespace CakeTools.BedrockProxy;

internal sealed class BedrockMitmRelay : IAsyncDisposable
{
	private readonly BedrockProxyServer localServer;

	private readonly BedrockUpstreamClient upstream;

	private readonly BedrockEncryption clientEncryption = new BedrockEncryption();

	private readonly BedrockEncryption serverEncryption = new BedrockEncryption();

	private readonly BedrockPacketCodec clientCodec;

	private readonly BedrockPacketCodec serverCodec;

	private readonly RakNetSession clientSession;

	private readonly RakNetUdpSocket clientSocket;

	private readonly bool mitmEnabled;

	private ECDiffieHellman? proxyKey;

	private bool handshakeIntercepted;

	internal IPEndPoint LocalEndpoint => localServer.LocalEndpoint;

	internal IPEndPoint RemoteEndpoint => upstream.RemoteEndpoint;

	internal bool IsClientConnected => localServer.IsClientConnected;

	internal IPEndPoint? ClientAddress => localServer.ClientEndpoint;

	internal event Action<BedrockPacket, string>? OnPacketCaptured;

	internal event Action<string>? OnLog;

	internal BedrockMitmRelay(IPEndPoint remote, bool mitm = true)
	{
		mitmEnabled = mitm;
		clientSocket = new RakNetUdpSocket();
		clientSession = new RakNetSession(clientSocket);
		clientCodec = new BedrockPacketCodec(clientEncryption);
		serverCodec = new BedrockPacketCodec(serverEncryption);
		upstream = new BedrockUpstreamClient(remote);
		localServer = new BedrockProxyServer();
		localServer.OnClientDatagram += HandleClientDatagram;
		localServer.OnLog += delegate(string msg)
		{
			this.OnLog?.Invoke(msg);
		};
		upstream.OnGamePacket += HandleServerGamePacket;
		upstream.OnLog += delegate(string msg)
		{
			this.OnLog?.Invoke(msg);
		};
	}

	internal async Task StartAsync(int localPort, CancellationToken ct)
	{
		localServer.Start(localPort, upstream.RemoteEndpoint);
		await ConnectUpstreamSafe(ct);
	}

	private async Task ConnectUpstreamSafe(CancellationToken ct)
	{
		try
		{
			await upstream.ConnectAsync(8, ct);
			Log($"MITM代理已启动: {localServer.LocalEndpoint} -> {upstream.RemoteEndpoint}");
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Log($"本地代理已就绪: {localServer.LocalEndpoint}（上游 {upstream.RemoteEndpoint} 握手未完成: {ex2.Message}）");
		}
	}

	internal async Task StartAnyPortAsync(CancellationToken ct)
	{
		localServer.StartAnyPort(upstream.RemoteEndpoint);
		await ConnectUpstreamSafe(ct);
	}

	private async Task HandleClientDatagram(byte[] data, IPEndPoint sender, CancellationToken ct)
	{
		if (!mitmEnabled)
		{
			await upstream.SendGamePacket(data, ct);
			return;
		}
		try
		{
			if (data.Length == 0 || (data[0] & 0x80) == 0)
			{
				await upstream.SendGamePacket(data, ct);
				return;
			}
			await clientSession.HandleDatagram(data, sender, ct);
			await clientSession.FlushAcks(ct);
		}
		catch (Exception ex)
		{
			Log("客户端数据处理异常: " + ex.Message);
		}
	}

	private void HandleServerGamePacket(byte[] rawData)
	{
		try
		{
			BedrockPacket[] array = serverCodec.Decode(rawData);
			for (int i = 0; i < array.Length; i++)
			{
				BedrockPacket bedrockPacket = array[i];
				this.OnPacketCaptured?.Invoke(bedrockPacket, "ServerToClient");
				if (mitmEnabled && !handshakeIntercepted && bedrockPacket.Id == 3)
				{
					InterceptHandshake(bedrockPacket);
					handshakeIntercepted = true;
				}
				else
				{
					byte[] data = clientCodec.EncodeSingle(bedrockPacket);
					localServer.SendToClient(data, CancellationToken.None);
				}
			}
		}
		catch (Exception ex)
		{
			Log("服务器包处理异常: " + ex.Message);
		}
	}

	private void InterceptHandshake(BedrockPacket serverHandshake)
	{
		try
		{
			string[] array = Encoding.UTF8.GetString(serverHandshake.Payload).Split('.');
			if (array.Length >= 2)
			{
				JsonObject jsonObject = JsonSerializer.Deserialize<JsonObject>(Convert.FromBase64String(PadBase64(array[1].Replace('-', '+').Replace('_', '/'))));
				JsonObject jsonObject2 = JsonSerializer.Deserialize<JsonObject>(Convert.FromBase64String(PadBase64(array[0].Replace('-', '+').Replace('_', '/'))));
				if (jsonObject != null && jsonObject2 != null)
				{
					string s = jsonObject2["x5u"]?.ToString() ?? "";
					byte[] salt = Convert.FromBase64String(jsonObject["salt"]?.ToString() ?? "");
					byte[] remotePublicKeyDer = Convert.FromBase64String(s);
					byte[] array2 = BedrockEncryption.ComputeSharedSecret(GetProxyKey(), remotePublicKeyDer);
					serverEncryption.Initialize(array2, salt);
					CryptographicOperations.ZeroMemory(array2);
					(ECDiffieHellman, byte[]) tuple = BedrockEncryption.GenerateKeyPair();
					proxyKey = tuple.Item1;
					byte[] item = tuple.Item2;
					byte[] bytes = RandomNumberGenerator.GetBytes(16);
					JsonObject jsonObject3 = new JsonObject { ["salt"] = Convert.ToBase64String(bytes) };
					JsonObject jsonObject4 = new JsonObject
					{
						["alg"] = "ES384",
						["x5u"] = Convert.ToBase64String(item)
					};
					string s2 = EncodeBase64Url(Encoding.UTF8.GetBytes(jsonObject4.ToJsonString())) + "." + EncodeBase64Url(Encoding.UTF8.GetBytes(jsonObject3.ToJsonString())) + ".";
					BedrockPacket packet = new BedrockPacket(3, Encoding.UTF8.GetBytes(s2));
					byte[] data = clientCodec.EncodeSingle(packet);
					localServer.SendToClient(data, CancellationToken.None);
					Log("MITM 密钥交换已拦截");
				}
			}
		}
		catch (Exception ex)
		{
			Log("MITM 拦截失败: " + ex.Message);
		}
	}

	private ECDiffieHellman GetProxyKey()
	{
		if (proxyKey == null)
		{
			proxyKey = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP384);
		}
		return proxyKey;
	}

	private static string EncodeBase64Url(byte[] data)
	{
		return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static string PadBase64(string input)
	{
		return (input.Length % 4) switch
		{
			2 => input + "==", 
			3 => input + "=", 
			_ => input, 
		};
	}

	public async ValueTask DisposeAsync()
	{
		clientEncryption.Dispose();
		serverEncryption.Dispose();
		proxyKey?.Dispose();
		await upstream.DisposeAsync();
		await localServer.DisposeAsync();
		clientSocket.Dispose();
	}

	private void Log(string msg)
	{
		this.OnLog?.Invoke("[MitmRelay] " + msg);
	}
}
