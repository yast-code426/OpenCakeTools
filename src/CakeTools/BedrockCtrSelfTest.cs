using System;
using System.Linq;
using System.Security.Cryptography;
using CakeTools.BedrockProtocol;

namespace CakeTools;

internal static class BedrockCtrSelfTest
{
	private static void Check(bool ok, string reason)
	{
		if (!ok)
		{
			throw new Exception("BedrockCtr: " + reason);
		}
	}

	internal static void Run()
	{
		using ECDiffieHellman eCDiffieHellman = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP384);
		using ECDiffieHellman eCDiffieHellman2 = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP384);
		byte[] remotePublicKeyDer = eCDiffieHellman.PublicKey.ExportSubjectPublicKeyInfo();
		byte[] remotePublicKeyDer2 = eCDiffieHellman2.PublicKey.ExportSubjectPublicKeyInfo();
		byte[] array = BedrockEncryption.ComputeSharedSecret(eCDiffieHellman, remotePublicKeyDer2);
		byte[] array2 = BedrockEncryption.ComputeSharedSecret(eCDiffieHellman2, remotePublicKeyDer);
		Check(array.SequenceEqual(array2), "both sides derive the same ECDH secret");
		byte[] array3 = new byte[16];
		for (int i = 0; i < array3.Length; i++)
		{
			array3[i] = (byte)(64 + i);
		}
		using BedrockEncryption bedrockEncryption = new BedrockEncryption();
		using BedrockEncryption bedrockEncryption2 = new BedrockEncryption();
		bedrockEncryption.Initialize(array, array3);
		bedrockEncryption2.Initialize(array2, array3);
		byte[] array4 = new byte[3] { 0, 1, 4 };
		byte[] array5 = bedrockEncryption.Encrypt(array4);
		Check(array5.Length == array4.Length + 8, $"wire length is plaintext + 8 (got {array5.Length})");
		Check(bedrockEncryption2.Decrypt(array5).SequenceEqual(array4), "handshake round-trips");
		byte[] array6 = new byte[700];
		for (int j = 0; j < array6.Length; j++)
		{
			array6[j] = (byte)(j * 17 + 3);
		}
		byte[] array7 = bedrockEncryption.Encrypt(array6);
		Check(array7.Length == array6.Length + 8, "second packet keeps the trailer size");
		Check(bedrockEncryption2.Decrypt(array7).SequenceEqual(array6), "second packet round-trips");
		byte[] array8 = (byte[])array7.Clone();
		array8[^1] ^= byte.MaxValue;
		bool ok = false;
		try
		{
			bedrockEncryption.Decrypt(array8);
		}
		catch (CryptographicException)
		{
			ok = true;
		}
		Check(ok, "tampered trailer is rejected");
	}
}
