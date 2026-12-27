using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CakeTools.BedrockProtocol;

internal sealed class BedrockEncryption : IDisposable
{
	private sealed class CtrState
	{
		internal readonly byte[] Counter = new byte[16];

		internal readonly byte[] Keystream = new byte[16];

		internal int Position = 16;
	}

	private const int TrailerLength = 8;

	private byte[]? key;

	private Aes? aes;

	private CtrState? sendState;

	private CtrState? receiveState;

	private long sendCounter;

	private long receiveCounter;

	private bool enabled;

	internal bool Enabled => enabled;

	internal long SendCounter => sendCounter;

	internal long ReceiveCounter => receiveCounter;

	internal static (ECDiffieHellman KeyPair, byte[] PublicKey) GenerateKeyPair()
	{
		ECDiffieHellman eCDiffieHellman = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP384);
		byte[] item = eCDiffieHellman.PublicKey.ExportSubjectPublicKeyInfo();
		return (KeyPair: eCDiffieHellman, PublicKey: item);
	}

	internal static byte[] ComputeSharedSecret(ECDiffieHellman localKey, byte[] remotePublicKeyDer)
	{
		using ECDiffieHellman eCDiffieHellman = ECDiffieHellman.Create();
		eCDiffieHellman.ImportSubjectPublicKeyInfo(remotePublicKeyDer, out var _);
		return localKey.DeriveRawSecretAgreement(eCDiffieHellman.PublicKey);
	}

	internal static byte[] DeriveKey(byte[] sharedSecret, byte[] salt)
	{
		int num = 0;
		byte[] array = new byte[salt.Length + sharedSecret.Length];
		ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(salt);
		readOnlySpan.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(sharedSecret);
		readOnlySpan2.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan2.Length));
		num += readOnlySpan2.Length;
		return SHA256.HashData(new ReadOnlySpan<byte>(array));
	}

	internal void Initialize(byte[] sharedSecret, byte[] salt)
	{
		key = DeriveKey(sharedSecret, salt)[..32];
		aes = Aes.Create();
		aes.Key = key;
		aes.Mode = CipherMode.ECB;
		aes.Padding = PaddingMode.None;
		aes.IV = new byte[16];
		sendState = NewCtrState(key);
		receiveState = NewCtrState(key);
		sendCounter = 0L;
		receiveCounter = 0L;
		enabled = true;
	}

	private static CtrState NewCtrState(byte[] aesKey)
	{
		CtrState ctrState = new CtrState();
		Buffer.BlockCopy(aesKey, 0, ctrState.Counter, 0, 12);
		ctrState.Counter[15] = 2;
		return ctrState;
	}

	internal byte[] Encrypt(ReadOnlySpan<byte> plaintext)
	{
		if (!enabled || key == null || aes == null)
		{
			return plaintext.ToArray();
		}
		byte[] array = plaintext.ToArray();
		byte[] src = ComputeTrailer(sendCounter++, array);
		byte[] array2 = new byte[array.Length + 8];
		Buffer.BlockCopy(array, 0, array2, 0, array.Length);
		Buffer.BlockCopy(src, 0, array2, array.Length, 8);
		return CtrProcess(array2, sendState);
	}

	internal byte[] Decrypt(ReadOnlySpan<byte> data, bool verifyTrailer = true)
	{
		if (!enabled || key == null || aes == null)
		{
			return data.ToArray();
		}
		if (data.Length < 8)
		{
			throw new CryptographicException("Bedrock 密文过短。");
		}
		byte[] array = CtrProcess(data.ToArray(), receiveState);
		int num = array.Length - 8;
		byte[] subArray = array[..num];
		byte[] array2 = ComputeTrailer(receiveCounter++, subArray);
		int num2 = 0;
		for (int i = 0; i < 8; i++)
		{
			num2 |= array2[i] ^ array[num + i];
		}
		if (verifyTrailer && num2 != 0)
		{
			throw new CryptographicException("Bedrock 加密校验尾不匹配。");
		}
		return subArray;
	}

	private byte[] ComputeTrailer(long counter, byte[] payload)
	{
		using IncrementalHash incrementalHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		byte[] array = new byte[8];
		BinaryPrimitives.WriteInt64LittleEndian(array, counter);
		incrementalHash.AppendData(array);
		incrementalHash.AppendData(payload);
		incrementalHash.AppendData(key);
		return incrementalHash.GetHashAndReset()[..8];
	}

	private byte[] CtrProcess(byte[] data, CtrState state)
	{
		byte[] array = new byte[data.Length];
		for (int i = 0; i < data.Length; i++)
		{
			if (state.Position >= 16)
			{
				byte[] array2 = new byte[16];
				aes.EncryptEcb(state.Counter, array2, PaddingMode.None);
				Buffer.BlockCopy(array2, 0, state.Keystream, 0, 16);
				IncrementCounter128(state.Counter);
				state.Position = 0;
			}
			array[i] = (byte)(data[i] ^ state.Keystream[state.Position++]);
		}
		return array;
	}

	private static void IncrementCounter128(byte[] counter)
	{
		int num = 15;
		while (num >= 0 && ++counter[num] == 0)
		{
			num--;
		}
	}

	internal void Reset()
	{
		if (key != null)
		{
			CryptographicOperations.ZeroMemory(key);
		}
		key = null;
		aes?.Dispose();
		aes = null;
		sendState = null;
		receiveState = null;
		sendCounter = 0L;
		receiveCounter = 0L;
		enabled = false;
	}

	public void Dispose()
	{
		Reset();
	}
}
