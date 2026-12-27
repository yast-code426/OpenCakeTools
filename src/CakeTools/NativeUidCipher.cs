using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal sealed class NativeUidCipher
{
	public const int KeySize = 10;

	private static readonly uint[] FTable = new uint[256]
	{
		163u, 215u, 9u, 131u, 248u, 72u, 246u, 244u, 179u, 33u,
		21u, 120u, 153u, 177u, 175u, 249u, 231u, 45u, 77u, 138u,
		206u, 76u, 202u, 46u, 82u, 149u, 217u, 30u, 78u, 56u,
		68u, 40u, 10u, 223u, 2u, 160u, 23u, 241u, 96u, 104u,
		18u, 183u, 122u, 195u, 233u, 250u, 61u, 83u, 150u, 132u,
		107u, 186u, 242u, 99u, 154u, 25u, 124u, 174u, 229u, 245u,
		247u, 22u, 106u, 162u, 57u, 182u, 123u, 15u, 193u, 147u,
		129u, 27u, 238u, 180u, 26u, 234u, 208u, 145u, 47u, 184u,
		85u, 185u, 218u, 133u, 63u, 65u, 191u, 224u, 90u, 88u,
		128u, 95u, 102u, 11u, 216u, 144u, 53u, 213u, 192u, 167u,
		51u, 6u, 101u, 105u, 69u, 0u, 148u, 86u, 109u, 152u,
		155u, 118u, 151u, 252u, 178u, 194u, 176u, 254u, 219u, 32u,
		225u, 235u, 214u, 228u, 221u, 71u, 74u, 29u, 66u, 237u,
		158u, 110u, 73u, 60u, 205u, 67u, 39u, 210u, 7u, 212u,
		222u, 199u, 103u, 24u, 137u, 203u, 48u, 31u, 141u, 198u,
		143u, 170u, 200u, 116u, 220u, 201u, 93u, 92u, 49u, 164u,
		112u, 136u, 97u, 44u, 159u, 13u, 43u, 135u, 80u, 130u,
		84u, 100u, 38u, 125u, 3u, 64u, 52u, 75u, 28u, 115u,
		209u, 196u, 253u, 59u, 204u, 251u, 127u, 171u, 230u, 62u,
		91u, 165u, 173u, 4u, 35u, 156u, 20u, 81u, 34u, 240u,
		41u, 121u, 113u, 126u, 255u, 140u, 14u, 226u, 12u, 239u,
		188u, 114u, 117u, 111u, 55u, 161u, 236u, 211u, 142u, 98u,
		139u, 134u, 16u, 232u, 8u, 119u, 17u, 190u, 146u, 79u,
		36u, 197u, 50u, 54u, 157u, 207u, 243u, 166u, 187u, 172u,
		94u, 108u, 169u, 19u, 87u, 37u, 181u, 227u, 189u, 168u,
		58u, 1u, 5u, 89u, 42u, 70u
	};

	private readonly byte[] _key;

	internal NativeUidCipher(byte[]? key = null)
	{
		_key = ((key == null) ? Encoding.UTF8.GetBytes("SaintSteve") : ((byte[])key.Clone()));
		if (_key.Length != 10)
		{
			throw new ArgumentException($"Key must be {10} bytes.");
		}
	}

	private uint RoundG(int k, uint w)
	{
		uint num = (w >> 8) & 0xFF;
		uint num2 = w & 0xFF;
		uint num3 = FTable[num2 ^ _key[4 * k % 10]] ^ num;
		uint num4 = FTable[num3 ^ _key[(4 * k + 1) % 10]] ^ num2;
		uint num5 = FTable[num4 ^ _key[(4 * k + 2) % 10]] ^ num3;
		uint num6 = FTable[num5 ^ _key[(4 * k + 3) % 10]] ^ num4;
		return ((num5 & 0xFF) << 8) | (num6 & 0xFF);
	}

	private uint Transform(uint value, bool encrypt)
	{
		int num = (encrypt ? 1 : (-1));
		int num2 = ((!encrypt) ? 23 : 0);
		uint num3 = value >> 16;
		uint num4 = value & 0xFFFF;
		for (int i = 0; i < 12; i++)
		{
			num4 ^= RoundG(num2, num3) ^ (uint)num2;
			num2 += num;
			num3 ^= RoundG(num2, num4) ^ (uint)num2;
			num2 += num;
		}
		return ((num4 & 0xFFFF) << 16) | (num3 & 0xFFFF);
	}

	public uint Encrypt(uint value)
	{
		return Transform(value, encrypt: true);
	}

	public uint Decrypt(uint value)
	{
		return Transform(value, encrypt: false);
	}

	internal Guid EncodeRoleProfileCandidate(string name, uint transportUid)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Role name is empty.");
		}
		byte[] array = MD5.HashData(Encoding.UTF8.GetBytes(name));
		array[6] = (byte)((array[6] & 0xF) | 0x40);
		array[8] = (byte)((array[8] & 0x3F) | 0x80);
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(12), Encrypt(transportUid));
		return new Guid(array, bigEndian: true);
	}

	internal uint DecodeRoleProfileCandidate(Guid profile)
	{
		byte[] array = profile.ToByteArray(bigEndian: true);
		return Decrypt(BinaryPrimitives.ReadUInt32LittleEndian(array.AsSpan(12)));
	}
}
