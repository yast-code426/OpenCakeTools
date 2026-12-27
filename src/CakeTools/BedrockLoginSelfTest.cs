using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using CakeTools.BedrockProtocol;

namespace CakeTools;

internal static class BedrockLoginSelfTest
{
	private static void Check(bool ok, string reason)
	{
		if (!ok)
		{
			throw new Exception("BedrockLogin: " + reason);
		}
	}

	private static int ReadVarInt(byte[] data, ref int offset)
	{
		int num = 0;
		int num2 = 0;
		while (offset < data.Length)
		{
			byte b = data[offset++];
			num |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				return num;
			}
			num2 += 7;
		}
		throw new Exception("truncated varint");
	}

	private static byte[] DecodeBase64Url(string value)
	{
		string text = value.Replace('-', '+').Replace('_', '/');
		text += new string('=', (4 - text.Length % 4) % 4);
		return Convert.FromBase64String(text);
	}

	internal static void Run()
	{
		BedrockEncryption encryption = new BedrockEncryption();
		BedrockPacketCodec bedrockPacketCodec = new BedrockPacketCodec(encryption);
		using ECDiffieHellman eCDiffieHellman = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP384);
		byte[] array = eCDiffieHellman.ExportSubjectPublicKeyInfo();
		new JsonObject
		{
			["certificateAuthority"] = true,
			["exp"] = DateTimeOffset.UtcNow.AddDays(6.0).ToUnixTimeSeconds(),
			["identityPublicKey"] = "CAKEY",
			["nbf"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
		};
		JsonObject jsonObject = new JsonObject();
		jsonObject["chain"] = new JsonArray("e30.e30.");
		string signedChainJson = jsonObject.ToJsonString();
		BedrockAuthData authData = new BedrockAuthData(eCDiffieHellman, array, signedChainJson, "Tester");
		BedrockLoginSequence bedrockLoginSequence = new BedrockLoginSequence(bedrockPacketCodec, encryption, authData);
		bedrockLoginSequence.BuildRequestNetworkSettings(898);
		byte[] array2 = bedrockLoginSequence.HandleNetworkSettings(new BedrockPacket(143, new byte[10] { 0, 2, 0, 0, 0, 0, 0, 0, 0, 0 }));
		Check(array2 != null, "network settings produce a login packet");
		BedrockPacket[] array3 = bedrockPacketCodec.Decode(array2);
		Check(array3.Length == 1 && array3[0].Id == 1, "one login packet");
		byte[] payload = array3[0].Payload;
		Check(BinaryPrimitives.ReadInt32BigEndian(payload) == 898, "protocol version is a BE int32");
		int offset = 4;
		Check(ReadVarInt(payload, ref offset) == payload.Length - offset, "varint total covers the rest of the payload");
		int num = BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset));
		offset += 4;
		Check(num > 0 && offset + num <= payload.Length, "chain length is an int32 LE");
		JsonObject jsonObject2 = JsonNode.Parse(payload.AsSpan(offset, num)).AsObject();
		offset += num;
		JsonNode? jsonNode = jsonObject2["AuthenticationType"];
		Check(jsonNode != null && jsonNode.GetValue<int>() == 0, "envelope AuthenticationType is 0");
		string value = jsonObject2["Certificate"].GetValue<string>();
		Check(value.EndsWith("\n"), "Certificate keeps the trailing newline");
		JsonArray jsonArray = JsonNode.Parse(value.TrimEnd('\n')).AsObject()["chain"].AsArray();
		Check(jsonArray.Count == 2, "chain prepends the self-signed CA to the authv2 entries");
		Check(JsonNode.Parse(DecodeBase64Url(jsonArray[0].GetValue<string>().Split('.')[0])).AsObject()["alg"].GetValue<string>() == "ES384", "self-signed CA is ES384");
		int num2 = BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(offset));
		offset += 4;
		Check(num2 == payload.Length - offset, "skin length covers the rest of the packet");
		string[] array4 = Encoding.UTF8.GetString(payload, offset, num2).Split('.');
		Check(array4.Length == 3, "skin is a signed JWT");
		JsonObject jsonObject3 = JsonNode.Parse(DecodeBase64Url(array4[1])).AsObject();
		Check(jsonObject3["SkinImageWidth"].GetValue<int>() == 64, "skin declares a 64x64 image");
		Check(Convert.FromBase64String(jsonObject3["SkinData"].GetValue<string>()).Length == 16384, "SkinData matches SkinImageWidth*Height*4");
		using ECDsa eCDsa = ECDsa.Create();
		eCDsa.ImportSubjectPublicKeyInfo(array, out var _);
		Check(eCDsa.VerifyData(Encoding.UTF8.GetBytes(array4[0] + "." + array4[1]), DecodeBase64Url(array4[2]), HashAlgorithmName.SHA384, DSASignatureFormat.IeeeP1363FixedFieldConcatenation), "skin signature verifies against the client key");
	}
}
