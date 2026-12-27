using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CakeTools.BedrockProtocol;

internal sealed class BedrockLoginSequence
{
	private LoginPhase phase;

	private readonly BedrockPacketCodec codec;

	private readonly BedrockEncryption clientEncryption;

	private ECDiffieHellman? clientKey;

	private BedrockAuthData? authData;

	private int protocolVersion = 729;

	private const string SkinGeometryJson = "{\"format_version\":\"1.12.0\",\"minecraft:geometry\":[{\"description\":{\"identifier\":\"geometry.humanoid.custom\",\"texture_width\":64,\"texture_height\":64,\"visible_bounds_width\":1,\"visible_bounds_height\":2,\"visible_bounds_offset\":[0,1,0]},\"bones\":[]}]}";

	private const string SkinAssetId = "4686746829626567628";

	internal LoginPhase Phase => phase;

	internal string ServerAddress { get; set; } = "";

	internal event Action<string>? OnLog;

	internal event Action<LoginPhase>? OnPhaseChanged;

	internal BedrockLoginSequence(BedrockPacketCodec codec, BedrockEncryption encryption, BedrockAuthData? authData = null)
	{
		this.codec = codec;
		clientEncryption = encryption;
		this.authData = authData;
		if (authData != null)
		{
			clientKey = authData.KeyPair;
		}
	}

	internal void SetAuthData(BedrockAuthData data)
	{
		authData = data;
		clientKey = data.KeyPair;
	}

	internal byte[] BuildRequestNetworkSettings(int protoVersion)
	{
		protocolVersion = protoVersion;
		phase = LoginPhase.WaitingNetworkSettings;
		this.OnPhaseChanged?.Invoke(phase);
		byte[] payload = new byte[4]
		{
			(byte)(protoVersion >> 24),
			(byte)(protoVersion >> 16),
			(byte)(protoVersion >> 8),
			(byte)protoVersion
		};
		Log($"发送 RequestNetworkSettings (protocol={protoVersion})");
		return codec.EncodeSingle(new BedrockPacket(193, payload));
	}

	internal byte[]? HandleNetworkSettings(BedrockPacket packet)
	{
		if (packet.Id != 143)
		{
			return null;
		}
		int num = 256;
		CompressionAlgorithm compressionAlgorithm = CompressionAlgorithm.Deflate;
		if (packet.Payload.Length >= 2)
		{
			num = packet.Payload[0] | (packet.Payload[1] << 8);
		}
		if (packet.Payload.Length >= 4)
		{
			compressionAlgorithm = (CompressionAlgorithm)(packet.Payload[2] | (packet.Payload[3] << 8));
		}
		Log($"NetworkSettings: compression={compressionAlgorithm} threshold={num} raw={Convert.ToHexString(packet.Payload)}");
		codec.EnableCompression(compressionAlgorithm, num);
		phase = LoginPhase.WaitingServerHandshake;
		this.OnPhaseChanged?.Invoke(phase);
		return BuildLogin();
	}

	private byte[] BuildLogin()
	{
		return BuildLoginLadder()[0].Encoded;
	}

	internal IReadOnlyList<(string Name, byte[] Encoded)> BuildLoginLadder()
	{
		if (authData == null)
		{
			(ECDiffieHellman, byte[]) tuple = BedrockEncryption.GenerateKeyPair();
			clientKey = tuple.Item1;
			byte[] item = tuple.Item2;
			authData = new BedrockAuthData(clientKey, item, null, null);
		}
		string text;
		if (!string.IsNullOrEmpty(authData.SignedChainJson))
		{
			text = BuildSignedChainData(authData.SignedChainJson, authData.PublicKeyDer, authData.KeyPair);
			Log($"使用网易签名链 (len={text.Length})");
		}
		else
		{
			text = BuildChainData(authData.PublicKeyDer);
			Log("警告: 使用未签名链，服务器很可能拒绝");
		}
		string text2 = BuildSkinData(authData, ServerAddress);
		VerifySkinSignature(text2);
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		byte[] bytes2 = Encoding.UTF8.GetBytes(text2);
		Log($"Login: proto={protocolVersion} chainLen={bytes.Length} skinLen={bytes2.Length}");
		byte[] array = codec.EncodeSingle(new BedrockPacket(1, BuildLoginPayload(bytes, bytes2)));
		Log($"Login 打包后 {array.Length} 字节");
		return new _003C_003Ez__ReadOnlySingleElementList<(string, byte[])>(("官方布局", array));
	}

	private byte[] BuildLoginPayload(byte[] chainBytes, byte[] skinBytes)
	{
		byte[] array = new byte[4];
		using MemoryStream memoryStream = new MemoryStream();
		BinaryPrimitives.WriteInt32LittleEndian(array, chainBytes.Length);
		memoryStream.Write(array);
		memoryStream.Write(chainBytes);
		BinaryPrimitives.WriteInt32LittleEndian(array, skinBytes.Length);
		memoryStream.Write(array);
		memoryStream.Write(skinBytes);
		byte[] array2 = memoryStream.ToArray();
		using MemoryStream memoryStream2 = new MemoryStream();
		BinaryPrimitives.WriteInt32BigEndian(array, protocolVersion);
		memoryStream2.Write(array);
		BedrockPacketCodec.WriteVarInt(memoryStream2, array2.Length);
		memoryStream2.Write(array2);
		return memoryStream2.ToArray();
	}

	private void VerifySkinSignature(string skinJwt)
	{
		try
		{
			string[] array = skinJwt.Split('.');
			if (array.Length != 3 || authData == null)
			{
				Log("skin JWT 结构异常");
				return;
			}
			byte[] signature = DecodeBase64Url(array[2]);
			byte[] bytes = Encoding.UTF8.GetBytes(array[0] + "." + array[1]);
			using ECDsa eCDsa = ECDsa.Create();
			eCDsa.ImportSubjectPublicKeyInfo(authData.PublicKeyDer, out var _);
			bool flag = eCDsa.VerifyData(bytes, signature, HashAlgorithmName.SHA384, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
			Log(flag ? "skin JWT 自验签通过" : "skin JWT 自验签失败");
		}
		catch (Exception ex)
		{
			Log("skin JWT 自验签异常: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static string BuildSignedChainData(string chainInfoJson, byte[] clientPublicKey, ECDiffieHellman keyPair)
	{
		try
		{
			if (!(JsonSerializer.Deserialize<JsonObject>(chainInfoJson)?["chain"] is JsonArray { Count: not 0 } jsonArray))
			{
				return BuildChainData(clientPublicKey);
			}
			long num = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			long num2 = DateTimeOffset.UtcNow.AddDays(6.0).ToUnixTimeSeconds();
			try
			{
				string[] array = (jsonArray[0]?.ToString() ?? "").Split('.');
				if (array.Length == 3)
				{
					JsonObject? jsonObject = JsonSerializer.Deserialize<JsonObject>(DecodeBase64Url(array[1]));
					if (long.TryParse(jsonObject?["nbf"]?.ToString(), out var result))
					{
						num = result;
					}
					if (long.TryParse(jsonObject?["exp"]?.ToString(), out var result2))
					{
						num2 = result2;
					}
				}
			}
			catch
			{
			}
			JsonArray jsonArray2 = new JsonArray { BuildSelfSignedJwt(new JsonObject
			{
				["certificateAuthority"] = true,
				["exp"] = num2,
				["identityPublicKey"] = Convert.ToBase64String(clientPublicKey),
				["nbf"] = num
			}, Convert.ToBase64String(clientPublicKey), keyPair) };
			foreach (JsonNode item in jsonArray)
			{
				jsonArray2.Add(item?.DeepClone());
			}
			string text = new JsonObject { ["chain"] = jsonArray2 }.ToJsonString() + "\n";
			return new JsonObject
			{
				["AuthenticationType"] = 0,
				["Certificate"] = text,
				["Token"] = ""
			}.ToJsonString();
		}
		catch
		{
			return BuildChainData(clientPublicKey);
		}
	}

	internal byte[]? HandleServerHandshake(BedrockPacket packet)
	{
		if (packet.Id != 3)
		{
			return null;
		}
		Log("收到 ServerToClientHandshake");
		try
		{
			string[] array = ExtractHandshakeJwt(packet.Payload).Split('.');
			if (array.Length >= 2)
			{
				JsonObject jsonObject = JsonSerializer.Deserialize<JsonObject>(DecodeBase64Url(array[0]));
				JsonObject jsonObject2 = JsonSerializer.Deserialize<JsonObject>(DecodeBase64Url(array[1]));
				if (jsonObject2 != null && jsonObject != null)
				{
					string text = jsonObject["x5u"]?.ToString() ?? "";
					string text2 = jsonObject2["salt"]?.ToString() ?? "";
					Log($"handshake: x5uLen={text.Length} salt=\"{text2}\"");
					byte[] array2 = DecodeBase64Loose(text);
					byte[] array3 = DecodeBase64Loose(text2);
					if (clientKey != null && array2.Length != 0 && array3.Length != 0)
					{
						byte[] array4 = BedrockEncryption.ComputeSharedSecret(clientKey, array2);
						clientEncryption.Initialize(array4, array3);
						CryptographicOperations.ZeroMemory(array4);
						Log("加密已启用 (CTR + 8字节校验尾)");
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log("密钥交换失败: " + ex.GetType().Name + ": " + ex.Message);
		}
		phase = LoginPhase.WaitingPlayStatus;
		this.OnPhaseChanged?.Invoke(phase);
		Log("发送 ClientToServerHandshake");
		return codec.EncodeSingle(new BedrockPacket(4, Array.Empty<byte>()));
	}

	internal byte[]? HandlePlayStatus(BedrockPacket packet)
	{
		if (packet.Id != 2)
		{
			return null;
		}
		int num = ((packet.Payload.Length >= 4) ? ((packet.Payload[0] << 24) | (packet.Payload[1] << 16) | (packet.Payload[2] << 8) | packet.Payload[3]) : (-1));
		Log($"PlayStatus: {num}");
		if (num == 0)
		{
			phase = LoginPhase.WaitingResourcePacks;
			this.OnPhaseChanged?.Invoke(phase);
		}
		return null;
	}

	internal byte[]? HandleResourcePacksInfo(BedrockPacket packet)
	{
		if (packet.Id != 6)
		{
			return null;
		}
		Log("收到 ResourcePacksInfo，发送 AllPacks 响应");
		DumpResourcePacksInfo(packet.Payload);
		phase = LoginPhase.WaitingResourcePackStack;
		this.OnPhaseChanged?.Invoke(phase);
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.WriteByte(3);
		memoryStream.WriteByte(0);
		memoryStream.WriteByte(0);
		return codec.EncodeSingle(new BedrockPacket(8, memoryStream.ToArray()));
	}

	private void DumpResourcePacksInfo(byte[] payload)
	{
		try
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "packs");
			Directory.CreateDirectory(text);
			string text2 = Path.Combine(text, $"resourcepacksinfo-{DateTime.Now:HHmmss}.bin");
			File.WriteAllBytes(text2, payload);
			Log($"已保存 ResourcePacksInfo: {text2} ({payload.Length} 字节)");
		}
		catch (Exception ex)
		{
			Log("保存 ResourcePacksInfo 失败: " + ex.Message);
		}
	}

	internal byte[]? HandleResourcePackStack(BedrockPacket packet)
	{
		if (packet.Id != 7)
		{
			return null;
		}
		Log("收到 ResourcePackStack，发送 Completed");
		phase = LoginPhase.WaitingStartGame;
		this.OnPhaseChanged?.Invoke(phase);
		string detail;
		List<string> list = ParseStackPackIds(packet.Payload, out detail);
		Log($"ResourcePackStack: {list.Count} 个包 [{detail}] {string.Join(",", list)}");
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.WriteByte(4);
		memoryStream.WriteByte((byte)(list.Count & 0xFF));
		memoryStream.WriteByte((byte)(list.Count >> 8));
		foreach (string item in list)
		{
			byte[] bytes = Encoding.UTF8.GetBytes(item);
			BedrockPacketCodec.WriteVarInt(memoryStream, bytes.Length);
			memoryStream.Write(bytes);
		}
		return codec.EncodeSingle(new BedrockPacket(8, memoryStream.ToArray()));
	}

	private static List<string> ParseStackPackIds(byte[] payload, out string detail)
	{
		bool[] array = new bool[2] { true, false };
		foreach (bool flag in array)
		{
			List<string> list = new List<string>();
			if (TryReadPackArrays(payload, 1, flag, list, out string counts))
			{
				detail = (flag ? "varint" : "u16") + " 数组计数 " + counts;
				return list;
			}
		}
		detail = "解析失败 head=" + Convert.ToHexString(payload.AsSpan(0, Math.Min(24, payload.Length)));
		return new List<string>();
	}

	private static bool TryReadPackArrays(byte[] payload, int start, bool varintCount, List<string> ids, out string counts)
	{
		counts = "";
		if (payload.Length < 2)
		{
			return false;
		}
		int offset = start;
		List<int> list = new List<int>();
		for (int i = 0; i < 2; i++)
		{
			int num;
			if (varintCount)
			{
				num = 0;
				int num2 = 0;
				while (offset < payload.Length)
				{
					byte b = payload[offset++];
					num |= (b & 0x7F) << num2;
					if ((b & 0x80) == 0)
					{
						break;
					}
					num2 += 7;
					if (num2 > 21)
					{
						return false;
					}
				}
			}
			else
			{
				if (offset + 2 > payload.Length)
				{
					return false;
				}
				num = payload[offset] | (payload[offset + 1] << 8);
				offset += 2;
			}
			if (num < 0 || num > 64)
			{
				return false;
			}
			list.Add(num);
			for (int j = 0; j < num; j++)
			{
				if (!ReadString(payload, ref offset, out string value))
				{
					return false;
				}
				if (!ReadString(payload, ref offset, out string value2))
				{
					return false;
				}
				if (!ReadString(payload, ref offset, out string _))
				{
					return false;
				}
				if (value.Length > 0)
				{
					ids.Add(value + "_" + value2);
				}
			}
		}
		counts = string.Join("/", list);
		return true;
	}

	private static bool ReadString(byte[] payload, ref int offset, out string value)
	{
		value = "";
		int num = 0;
		int num2 = 0;
		while (offset < payload.Length)
		{
			byte b = payload[offset++];
			num |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
			if (num2 > 21)
			{
				return false;
			}
		}
		if (num < 0 || num > 512 || offset + num > payload.Length)
		{
			return false;
		}
		value = Encoding.UTF8.GetString(payload, offset, num);
		offset += num;
		return true;
	}

	internal bool HandleStartGame(BedrockPacket packet)
	{
		if (packet.Id != 11)
		{
			return false;
		}
		Log("收到 StartGame，登录完成");
		phase = LoginPhase.Connected;
		this.OnPhaseChanged?.Invoke(phase);
		return true;
	}

	internal bool ProcessPacket(BedrockPacket packet, out byte[]? response)
	{
		Log($"收到包: {packet.Name} (0x{packet.Id:X2}) phase={phase} payload={packet.Payload.Length}b");
		if (packet.Id == 5)
		{
			HandleDisconnect(packet.Payload);
			response = null;
			return false;
		}
		response = phase switch
		{
			LoginPhase.WaitingNetworkSettings => HandleNetworkSettings(packet), 
			LoginPhase.WaitingServerHandshake => HandleServerHandshake(packet), 
			LoginPhase.WaitingPlayStatus => HandlePlayStatus(packet), 
			LoginPhase.WaitingResourcePacks => HandleResourcePacksInfo(packet), 
			LoginPhase.WaitingResourcePackStack => HandleResourcePackStack(packet), 
			_ => null, 
		};
		if (phase == LoginPhase.WaitingStartGame && packet.Id == 11)
		{
			HandleStartGame(packet);
			return true;
		}
		return phase == LoginPhase.Connected;
	}

	private void HandleDisconnect(byte[] payload)
	{
		try
		{
			if (payload.Length == 0)
			{
				Log("服务器断开连接（无原因）");
				return;
			}
			int num = 0;
			int num2 = 0;
			while (num < payload.Length)
			{
				byte b = payload[num++];
				num2 |= (b & 0x7F) << (num - 1) * 7;
				if ((b & 0x80) == 0)
				{
					break;
				}
			}
			bool num3 = num < payload.Length && payload[num++] != 0;
			string value = "";
			if (!num3 && num < payload.Length)
			{
				int num4 = 0;
				int num5 = 0;
				while (num < payload.Length)
				{
					byte b2 = payload[num++];
					num4 |= (b2 & 0x7F) << num5;
					if ((b2 & 0x80) == 0)
					{
						break;
					}
					num5 += 7;
				}
				if (num4 > 0 && num + num4 <= payload.Length)
				{
					value = Encoding.UTF8.GetString(payload, num, num4);
				}
			}
			Log($"服务器断开连接: reason={num2} msg=[{value}] rawHex={Convert.ToHexString(payload.AsSpan(0, Math.Min(128, payload.Length)))}");
		}
		catch (Exception ex)
		{
			Log("解析断开原因失败: " + ex.Message + " rawHex=" + Convert.ToHexString(payload.AsSpan(0, Math.Min(128, payload.Length))));
		}
	}

	private static string BuildChainData(byte[] publicKey)
	{
		string text = Convert.ToBase64String(publicKey);
		JsonObject jsonObject = new JsonObject();
		jsonObject["chain"] = new JsonArray(BuildUnsignedJwt(new JsonObject
		{
			["identityPublicKey"] = text,
			["nbf"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
			["exp"] = DateTimeOffset.UtcNow.AddDays(1.0).ToUnixTimeSeconds(),
			["iat"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
		}));
		return jsonObject.ToJsonString();
	}

	private static string BuildSkinData(BedrockAuthData auth, string serverAddress)
	{
		byte[] array = new byte[16384];
		for (int i = 0; i < array.Length; i += 4)
		{
			array[i] = 43;
			array[i + 1] = 138;
			array[i + 2] = 214;
			array[i + 3] = byte.MaxValue;
		}
		string text = Guid.NewGuid().ToString("N");
		JsonObject payload = new JsonObject
		{
			["AnimatedImageData"] = new JsonArray(),
			["ArmSize"] = "wide",
			["BloomData"] = "",
			["CapeData"] = "",
			["CapeId"] = "4686746829626567628",
			["CapeImageHeight"] = 0,
			["CapeImageWidth"] = 0,
			["CapeOnClassicSkin"] = false,
			["ClientRandomId"] = Random.Shared.NextInt64(1L, long.MaxValue),
			["CurrentInputMode"] = 2,
			["DefaultInputMode"] = 2,
			["DeviceId"] = text,
			["DeviceModel"] = "CakeTools",
			["DeviceOS"] = 1,
			["GameVersion"] = "1.21.130",
			["GraphicsMode"] = 1,
			["GuiScale"] = 0,
			["IsEditorMode"] = false,
			["IsReconnect"] = false,
			["LanguageCode"] = "zh_CN",
			["MaxViewDistance"] = 12,
			["MemoryTier"] = 2,
			["OverrideSkin"] = false,
			["PersonaPieces"] = new JsonArray(),
			["PersonaSkin"] = false,
			["PieceTintColors"] = new JsonArray(),
			["PlatformOfflineId"] = "",
			["PlatformOnlineId"] = "",
			["PlatformType"] = 1,
			["PremiumSkin"] = true,
			["SelfSignedId"] = Guid.NewGuid().ToString(),
			["ServerAddress"] = serverAddress,
			["SkinAnimationData"] = "",
			["SkinColor"] = "#0",
			["SkinData"] = Convert.ToBase64String(array),
			["SkinGeometryData"] = Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"format_version\":\"1.12.0\",\"minecraft:geometry\":[{\"description\":{\"identifier\":\"geometry.humanoid.custom\",\"texture_width\":64,\"texture_height\":64,\"visible_bounds_width\":1,\"visible_bounds_height\":2,\"visible_bounds_offset\":[0,1,0]},\"bones\":[]}]}")),
			["SkinGeometryDataEngineVersion"] = "MC4wLjA=",
			["SkinId"] = $"{Guid.NewGuid()}.Custom{text}",
			["SkinIID"] = "4686746829626567628",
			["SkinImageHeight"] = 64,
			["SkinImageWidth"] = 64,
			["SkinResourcePatch"] = Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"geometry\":{\"default\":\"geometry.humanoid.custom\"}}")),
			["ThirdPartyName"] = auth.DisplayName ?? "",
			["TrustedSkin"] = false,
			["UIProfile"] = 0
		};
		string x5u = Convert.ToBase64String(auth.PublicKeyDer);
		return BuildSelfSignedJwt(payload, x5u, auth.KeyPair);
	}

	private static string BuildSelfSignedJwt(JsonObject payload, string x5u, ECDiffieHellman key)
	{
		using ECDsa eCDsa = ECDsa.Create(key.ExportParameters(includePrivateParameters: true));
		string text = EncodeBase64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
		{
			alg = "ES384",
			x5u = x5u
		})));
		string text2 = EncodeBase64Url(Encoding.UTF8.GetBytes(payload.ToJsonString()));
		string text3 = text + "." + text2;
		byte[] data = eCDsa.SignData(Encoding.UTF8.GetBytes(text3), HashAlgorithmName.SHA384, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
		return text3 + "." + EncodeBase64Url(data);
	}

	private static string BuildUnsignedJwt(JsonObject payload)
	{
		string text = EncodeBase64Url(Encoding.UTF8.GetBytes("{\"alg\":\"ES384\",\"x5u\":\"\"}"));
		string text2 = EncodeBase64Url(Encoding.UTF8.GetBytes(payload.ToJsonString()));
		return text + "." + text2 + ".";
	}

	private static string EncodeBase64Url(byte[] data)
	{
		return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static byte[] DecodeBase64Loose(string input)
	{
		string text = input.Trim().Replace("\r", "").Replace("\n", "");
		if (text.Length == 0)
		{
			return Array.Empty<byte>();
		}
		string text2 = text.Replace('-', '+').Replace('_', '/');
		text2 += new string('=', (4 - text2.Length % 4) % 4);
		return Convert.FromBase64String(text2);
	}

	private static string ExtractHandshakeJwt(byte[] payload)
	{
		string text = Encoding.UTF8.GetString(payload).Trim('\0', '\r', '\n', ' ');
		if (text.StartsWith("eyJ", StringComparison.Ordinal))
		{
			return text;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		while (num < payload.Length && num2 <= 35)
		{
			byte b = payload[num++];
			num3 |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
		}
		if (num3 > 0 && num3 == payload.Length - num)
		{
			return Encoding.UTF8.GetString(payload, num, num3).Trim('\0', '\r', '\n', ' ');
		}
		int num4 = Array.IndexOf(payload, (byte)101);
		if (num4 < 0)
		{
			return text;
		}
		return Encoding.UTF8.GetString(payload, num4, payload.Length - num4).Trim('\0', '\r', '\n');
	}

	private static byte[] DecodeBase64Url(string input)
	{
		string text = input.Replace('-', '+').Replace('_', '/');
		switch (text.Length % 4)
		{
		case 2:
			text += "==";
			break;
		case 3:
			text += "=";
			break;
		}
		return Convert.FromBase64String(text);
	}

	private void Log(string msg)
	{
		this.OnLog?.Invoke("[BedrockLogin] " + msg);
	}
}
