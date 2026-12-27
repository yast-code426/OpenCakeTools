using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class YggdrasilJoin
{
	private static readonly byte[] TcpSalt = new byte[16]
	{
		47, 132, 174, 163, 153, 33, 41, 38, 218, 191,
		149, 163, 171, 175, 55, 224
	};

	private static readonly byte[] McVersionSalt = new byte[9] { 1, 251, 138, 133, 11, 246, 214, 216, 64 };

	private static readonly byte[] TokenKey = new byte[16]
	{
		172, 36, 156, 105, 199, 44, 179, 180, 78, 192,
		204, 108, 84, 58, 129, 149
	};

	private const string ServerPublicKey = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA4HJFrYdVTeoSvH6qsnJElfXuf7FnxxFQdz3gRCs66LDrZfaoGoWt2e/aGIOv8uGHliBWnZP42Ike9Qf5aiYVtQ4mlj2bXZjifHG35LlS1Bq6yCA6k1WevWcrGWOuLzny3jo8Wbdi0lIFMTT2hN98sF2k4YcvyE9zhqxfRNFGVI5kLyxm9CeTKAXGBU5mw3yQWJ8cPRR4866jpGGOhBWlJdilWt2NES9bid8SbhTT55wqumnVO5J5/DaMyTgKIQngH7NyZQljAhdK5I23dzpGop322n2eQ+mTNLuquwU453o1cbyQobgC6vh5/F1QT2INBR2qYCnRzzJ6hrhE5kIMZwIDAQAB";

	private const string ClientPrivateKey = "MIIEvAIBADANBgkqhkiG9w0BAQEFAASCBKYwggSiAgEAAoIBAQDobJGIddxcs08xzTIVFanc4/84J1DbxiW7wLokIrap3txzyyMXj+AcDa8jLopLJkMg9rZLzL50Dwp+hmTTgiIcjkM1DVREsRBltzqjVNyiYPL2VGHLn+/eEivjhLNWUMcWrlAoJ5JJBi22oGPLlKDVJpg33JPI5nPZpwufdB0ecn2V0CAeeGyswQyAaqIjoiYOoP3HipjEYGQHp1RsADf4ozGRgv+2HGiSOyhlv00ixnF0nRUTzVh18ka0N3LdLMpAN/YAPkO8tmoWp0asyU3X+nyZFd29povvrRy4rL1lYmo8jdpfpSL+Yk+9+RybjBAhXRx6uDoBxaa2kwE4fyrrAgMBAAECggEAWT42szruHfoLkofDjyz+R/6TZLBT788pdeoOjwl1McyMwTlihA2Oc7cdZFjeaPSMGgAhBwHarx2HXgWkeUIibuyBCcHQdX+3WBb+wPA4t3CaWdMUqecDZzV6/KVbZu0lRKQxyvlGxhtFOjZjmyu6hZ2IHQrpA97Y5N2rLNKcy69W+QYJZappmBfbVgWM0NRmgmpg6siQ0Cm6Ryil3SBAPBVv+EUPiD9jdXbtVq7VwN4YmwUGScp2Fib1oUnqEAja1hfihVnRFQ246nKXhIc/YVrNmwBrxAVwaaPFRka6XjKkSF0WVbpqQLXhbY1fS8FoXGpVhiF6o4rTQJbpQxhQgQKBgQD7XysfPNt9G63gTrkZvjvEk5LKsRG42MAYEkuzxEal9E/AQv0jJrk0f1WO09hCcYQeaOQXhM9mezNQv5jXEnmepXqM3NTw1Di5yh3uvjSXQjdUt+7haNw+QjggBqZxyQZjtadYairSzfmWe7OwJIkCmdgaJKxm4qMExk9kUgApGwKBgQDstBdJHU/KEBqVpsIlu185vFFuaAvxiHjXHqGwytJMQ/5aVqaphIiQCAxaEogPSzPSm28UHVQiZeFO059EKOpSJscW4pV95Dr5BAbHuYecacqnZKbQqb69//Cfpne9tGYXlmP6QnYfPoc4wYfTfPyU2x3KtDhVxtEDutpSNU1ycQKBgBabWn92s66uvJZ9vfvotetZ8ku0XQmoxK3lh1Vlg40NSdbar3Vn2CQ2h3VO7BYdq2oouMq8sQJgdh7+/DnreXChJUJh4ey+yVM8MDD2fjhURjGiUSOIkLYwsmd+8Z0uHRr+jUxQUAWhbJ7yBRkEUCYhu+OuBKtEGrElPKKjFUydAoGAQLj9pQBe0OGWY1U1wRt67k6P9aB9o42tfSTjEXRkDHaLFiibab7TmI6a0gY/Le9iPDREKzvZxY4WDXfQFNMbP1tbFObf+Yxuk6iGMhaI/jvvLdZXxrajcVCKex0JoNWzFMAKlmOV6PUwBFTmzu1eI1XGz6Z3wPycKmjtSY1JoAECgYBBOfaUDMaG1xLzv+q1jPPs2U4lXPK2BXFE5RaliUGC+LIQREXPishII2LYFW3gtXj5QWfIGq6x0d6ca6Bja2vYRDDe5tlT/2VbZahiHpb2PYL/2WgeoHl7sT9Bb/nsKyo85Sv+doop6huy4+aeTiQHgrGR9JYMVBSIx6P8Tt5phA==";

	internal static async Task<string> JoinAsync(YggdrasilOptions options, YggdrasilProfile profile, string serverHash, string host, int port, CancellationToken ct)
	{
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
		deadline.CancelAfter(TimeSpan.FromSeconds(20.0));
		using TcpClient socket = new TcpClient();
		await socket.ConnectAsync(host, port, deadline.Token);
		NetworkStream stream = socket.GetStream();
		(byte[], byte[]) tuple = await ReadSeedAsync(stream, deadline.Token);
		byte[] seed = tuple.Item1;
		byte[] item = tuple.Item2;
		byte[] authToken = AuthToken(profile.UserToken);
		int authId = (int)new NativeUidCipher().Encrypt(profile.UserId);
		byte[] array = AesEcb(seed, authToken, encrypt: true);
		byte[] second = Sha256(BuildSign(options, profile, authId, array));
		byte[] array2 = Unpad(RawDecrypt(item, ImportPublicKey()));
		if (array2.Length < 51)
		{
			return "init:sign-length";
		}
		if (!array2.AsSpan(19, 32).SequenceEqual(Sha256(seed)))
		{
			return "init:seed-checksum";
		}
		byte[] signature = RawPrivateEncrypt(Combine(array2[..19], second), ImportPrivateKey());
		byte[] array3 = BuildInitialize(options, profile, authId, array, signature);
		await stream.WriteAsync(array3, deadline.Token);
		int num = await ReadInitStatusAsync(stream, deadline.Token);
		if (num != 0)
		{
			return $"init:status-0x{num:X2}";
		}
		byte[] array4 = Combine(authToken, seed);
		byte[] array5 = Combine(seed, authToken);
		byte[] data = BuildJoinBody(options, profile, serverHash, (int)profile.UserId, seed, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
		using NativeChaCha8 sender = new NativeChaCha8(array4);
		using NativeChaCha8 receiver = new NativeChaCha8(array5);
		byte[] array6 = Pack(sender, 9, data);
		await stream.WriteAsync(array6, deadline.Token);
		for (int count = 0; count < 64; count++)
		{
			byte[] array7 = await ReadLengthPrefixedAsync(stream, deadline.Token);
			if (array7.Length != 0)
			{
				if (array7.Length < 8)
				{
					return $"join:short-reply-{array7.Length}-0x{array7[0]:X2}";
				}
				receiver.Apply(array7);
				if (!HasValidJoinReply(array7))
				{
					return "join:crc";
				}
				byte b = array7[4];
				switch (b)
				{
				case 4:
					await stream.WriteAsync(Pack(sender, 4, Array.Empty<byte>()), deadline.Token);
					break;
				default:
					return $"join:opcode-{b}";
				case 9:
					return ReadJoinResult(array7);
				case 5:
					break;
				}
			}
		}
		return "join:response-limit";
	}

	internal static async Task<int> ProbeInitAsync(YggdrasilOptions options, YggdrasilProfile profile, string host, int port, CancellationToken ct, int paddingType = 1, bool signEncryptedSeed = true, bool xorToken = true, bool useSkip32 = true)
	{
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
		deadline.CancelAfter(TimeSpan.FromSeconds(10.0));
		using TcpClient socket = new TcpClient();
		_ = 3;
		try
		{
			await socket.ConnectAsync(host, port, deadline.Token);
			NetworkStream stream = socket.GetStream();
			(byte[], byte[]) obj = await ReadSeedAsync(stream, deadline.Token);
			byte[] item = obj.Item1;
			byte[] item2 = obj.Item2;
			byte[] key = (xorToken ? AuthToken(profile.UserToken) : Encoding.ASCII.GetBytes(profile.UserToken));
			int authId = (int)(useSkip32 ? new NativeUidCipher().Encrypt(profile.UserId) : profile.UserId);
			byte[] array = AesEcb(item, key, encrypt: true);
			byte[] second = Sha256(BuildSign(options, profile, authId, signEncryptedSeed ? array : item));
			byte[] array2 = Unpad(RawDecrypt(item2, ImportPublicKey()));
			if (array2.Length < 51 || !array2.AsSpan(19, 32).SequenceEqual(Sha256(item)))
			{
				return -2;
			}
			byte[] signature = RawPrivateEncrypt(Combine(array2[..19], second), ImportPrivateKey(), paddingType);
			byte[] array3 = BuildInitialize(options, profile, authId, array, signature);
			await stream.WriteAsync(array3, deadline.Token);
			return await ReadInitStatusAsync(stream, deadline.Token);
		}
		catch (Exception)
		{
			return -1;
		}
	}

	internal static string ClientPrivateKeyBase64()
	{
		return "MIIEvAIBADANBgkqhkiG9w0BAQEFAASCBKYwggSiAgEAAoIBAQDobJGIddxcs08xzTIVFanc4/84J1DbxiW7wLokIrap3txzyyMXj+AcDa8jLopLJkMg9rZLzL50Dwp+hmTTgiIcjkM1DVREsRBltzqjVNyiYPL2VGHLn+/eEivjhLNWUMcWrlAoJ5JJBi22oGPLlKDVJpg33JPI5nPZpwufdB0ecn2V0CAeeGyswQyAaqIjoiYOoP3HipjEYGQHp1RsADf4ozGRgv+2HGiSOyhlv00ixnF0nRUTzVh18ka0N3LdLMpAN/YAPkO8tmoWp0asyU3X+nyZFd29povvrRy4rL1lYmo8jdpfpSL+Yk+9+RybjBAhXRx6uDoBxaa2kwE4fyrrAgMBAAECggEAWT42szruHfoLkofDjyz+R/6TZLBT788pdeoOjwl1McyMwTlihA2Oc7cdZFjeaPSMGgAhBwHarx2HXgWkeUIibuyBCcHQdX+3WBb+wPA4t3CaWdMUqecDZzV6/KVbZu0lRKQxyvlGxhtFOjZjmyu6hZ2IHQrpA97Y5N2rLNKcy69W+QYJZappmBfbVgWM0NRmgmpg6siQ0Cm6Ryil3SBAPBVv+EUPiD9jdXbtVq7VwN4YmwUGScp2Fib1oUnqEAja1hfihVnRFQ246nKXhIc/YVrNmwBrxAVwaaPFRka6XjKkSF0WVbpqQLXhbY1fS8FoXGpVhiF6o4rTQJbpQxhQgQKBgQD7XysfPNt9G63gTrkZvjvEk5LKsRG42MAYEkuzxEal9E/AQv0jJrk0f1WO09hCcYQeaOQXhM9mezNQv5jXEnmepXqM3NTw1Di5yh3uvjSXQjdUt+7haNw+QjggBqZxyQZjtadYairSzfmWe7OwJIkCmdgaJKxm4qMExk9kUgApGwKBgQDstBdJHU/KEBqVpsIlu185vFFuaAvxiHjXHqGwytJMQ/5aVqaphIiQCAxaEogPSzPSm28UHVQiZeFO059EKOpSJscW4pV95Dr5BAbHuYecacqnZKbQqb69//Cfpne9tGYXlmP6QnYfPoc4wYfTfPyU2x3KtDhVxtEDutpSNU1ycQKBgBabWn92s66uvJZ9vfvotetZ8ku0XQmoxK3lh1Vlg40NSdbar3Vn2CQ2h3VO7BYdq2oouMq8sQJgdh7+/DnreXChJUJh4ey+yVM8MDD2fjhURjGiUSOIkLYwsmd+8Z0uHRr+jUxQUAWhbJ7yBRkEUCYhu+OuBKtEGrElPKKjFUydAoGAQLj9pQBe0OGWY1U1wRt67k6P9aB9o42tfSTjEXRkDHaLFiibab7TmI6a0gY/Le9iPDREKzvZxY4WDXfQFNMbP1tbFObf+Yxuk6iGMhaI/jvvLdZXxrajcVCKex0JoNWzFMAKlmOV6PUwBFTmzu1eI1XGz6Z3wPycKmjtSY1JoAECgYBBOfaUDMaG1xLzv+q1jPPs2U4lXPK2BXFE5RaliUGC+LIQREXPishII2LYFW3gtXj5QWfIGq6x0d6ca6Bja2vYRDDe5tlT/2VbZahiHpb2PYL/2WgeoHl7sT9Bb/nsKyo85Sv+doop6huy4+aeTiQHgrGR9JYMVBSIx6P8Tt5phA==";
	}

	internal static string ClientPublicKeyBase64()
	{
		using RSA rSA = RSA.Create();
		rSA.ImportPkcs8PrivateKey(Convert.FromBase64String("MIIEvAIBADANBgkqhkiG9w0BAQEFAASCBKYwggSiAgEAAoIBAQDobJGIddxcs08xzTIVFanc4/84J1DbxiW7wLokIrap3txzyyMXj+AcDa8jLopLJkMg9rZLzL50Dwp+hmTTgiIcjkM1DVREsRBltzqjVNyiYPL2VGHLn+/eEivjhLNWUMcWrlAoJ5JJBi22oGPLlKDVJpg33JPI5nPZpwufdB0ecn2V0CAeeGyswQyAaqIjoiYOoP3HipjEYGQHp1RsADf4ozGRgv+2HGiSOyhlv00ixnF0nRUTzVh18ka0N3LdLMpAN/YAPkO8tmoWp0asyU3X+nyZFd29povvrRy4rL1lYmo8jdpfpSL+Yk+9+RybjBAhXRx6uDoBxaa2kwE4fyrrAgMBAAECggEAWT42szruHfoLkofDjyz+R/6TZLBT788pdeoOjwl1McyMwTlihA2Oc7cdZFjeaPSMGgAhBwHarx2HXgWkeUIibuyBCcHQdX+3WBb+wPA4t3CaWdMUqecDZzV6/KVbZu0lRKQxyvlGxhtFOjZjmyu6hZ2IHQrpA97Y5N2rLNKcy69W+QYJZappmBfbVgWM0NRmgmpg6siQ0Cm6Ryil3SBAPBVv+EUPiD9jdXbtVq7VwN4YmwUGScp2Fib1oUnqEAja1hfihVnRFQ246nKXhIc/YVrNmwBrxAVwaaPFRka6XjKkSF0WVbpqQLXhbY1fS8FoXGpVhiF6o4rTQJbpQxhQgQKBgQD7XysfPNt9G63gTrkZvjvEk5LKsRG42MAYEkuzxEal9E/AQv0jJrk0f1WO09hCcYQeaOQXhM9mezNQv5jXEnmepXqM3NTw1Di5yh3uvjSXQjdUt+7haNw+QjggBqZxyQZjtadYairSzfmWe7OwJIkCmdgaJKxm4qMExk9kUgApGwKBgQDstBdJHU/KEBqVpsIlu185vFFuaAvxiHjXHqGwytJMQ/5aVqaphIiQCAxaEogPSzPSm28UHVQiZeFO059EKOpSJscW4pV95Dr5BAbHuYecacqnZKbQqb69//Cfpne9tGYXlmP6QnYfPoc4wYfTfPyU2x3KtDhVxtEDutpSNU1ycQKBgBabWn92s66uvJZ9vfvotetZ8ku0XQmoxK3lh1Vlg40NSdbar3Vn2CQ2h3VO7BYdq2oouMq8sQJgdh7+/DnreXChJUJh4ey+yVM8MDD2fjhURjGiUSOIkLYwsmd+8Z0uHRr+jUxQUAWhbJ7yBRkEUCYhu+OuBKtEGrElPKKjFUydAoGAQLj9pQBe0OGWY1U1wRt67k6P9aB9o42tfSTjEXRkDHaLFiibab7TmI6a0gY/Le9iPDREKzvZxY4WDXfQFNMbP1tbFObf+Yxuk6iGMhaI/jvvLdZXxrajcVCKex0JoNWzFMAKlmOV6PUwBFTmzu1eI1XGz6Z3wPycKmjtSY1JoAECgYBBOfaUDMaG1xLzv+q1jPPs2U4lXPK2BXFE5RaliUGC+LIQREXPishII2LYFW3gtXj5QWfIGq6x0d6ca6Bja2vYRDDe5tlT/2VbZahiHpb2PYL/2WgeoHl7sT9Bb/nsKyo85Sv+doop6huy4+aeTiQHgrGR9JYMVBSIx6P8Tt5phA=="), out var _);
		return Convert.ToBase64String(rSA.ExportSubjectPublicKeyInfo());
	}

	internal static byte[] AuthToken(string userToken)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(userToken);
		byte[] array = new byte[16];
		int length = Math.Min(16, bytes.Length);
		bytes.AsSpan(0, length).CopyTo(array);
		for (int i = 0; i < 16; i++)
		{
			array[i] ^= TokenKey[i];
		}
		return array;
	}

	private static byte[] BuildSign(YggdrasilOptions options, YggdrasilProfile profile, int authId, byte[] seed)
	{
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.Write(BitConverter.GetBytes(authId));
		memoryStream.Write(seed);
		memoryStream.Write(Encoding.UTF8.GetBytes(options.LauncherVersion));
		memoryStream.Write(Encoding.UTF8.GetBytes(options.Channel));
		memoryStream.Write(Encoding.UTF8.GetBytes(options.CrcSalt));
		memoryStream.Write(Encoding.UTF8.GetBytes(profile.GameVersion));
		memoryStream.Write(McVersionSalt);
		return memoryStream.ToArray();
	}

	private static byte[] BuildInitialize(YggdrasilOptions options, YggdrasilProfile profile, int authId, byte[] encryptedSeed, byte[] signature)
	{
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.Write(BitConverter.GetBytes(authId));
		memoryStream.Write(encryptedSeed);
		WriteShortString(memoryStream, options.LauncherVersion, bigEndian: true);
		WriteByteString(memoryStream, options.Channel);
		memoryStream.Write(TcpSalt);
		WriteShortBytes(memoryStream, signature);
		WriteByteString(memoryStream, profile.GameVersion);
		memoryStream.Write(McVersionSalt);
		byte[] array = memoryStream.ToArray();
		byte[] array2 = new byte[array.Length + 2];
		BinaryPrimitives.WriteInt16LittleEndian(array2, (short)array.Length);
		array.CopyTo(array2, 2);
		return array2;
	}

	internal static string ReadJoinResult(ReadOnlySpan<byte> plain)
	{
		if (!HasValidJoinReply(plain))
		{
			return "join:crc";
		}
		if (plain[4] != 9)
		{
			return $"join:opcode-{plain[4]}";
		}
		if (plain.Length < 9)
		{
			return "join:empty-body";
		}
		if (plain[8] != 0)
		{
			return $"join:status-0x{plain[8]:X2}";
		}
		return "OK";
	}

	internal static bool HasValidJoinReply(ReadOnlySpan<byte> plain)
	{
		if (plain.Length >= 8)
		{
			return BinaryPrimitives.ReadUInt32LittleEndian(plain) == NativeAuthCodec.Crc32(plain.Slice(4));
		}
		return false;
	}

	internal static byte[] BuildJoinBody(YggdrasilOptions options, YggdrasilProfile profile, string serverHash, int authId, byte[] seed, long time)
	{
		string s = options.LauncherVersion + profile.GameVersion + time.ToString(CultureInfo.InvariantCulture) + options.CrcSalt + profile.ModsJson + profile.BootstrapMd5 + profile.DatFileMd5 + "[]";
		byte[] array = Sha256(Combine(Encoding.UTF8.GetBytes(s), Combine(BitConverter.GetBytes(authId), seed)));
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.Write(BitConverter.GetBytes((long)profile.GameId));
		WriteByteString(memoryStream, serverHash);
		WriteByteString(memoryStream, options.LauncherVersion);
		WriteByteString(memoryStream, profile.GameVersion);
		memoryStream.Write(BitConverter.GetBytes((int)time));
		memoryStream.Write(array);
		WriteShortString(memoryStream, profile.ModsJson);
		WriteShortString(memoryStream, "[]");
		memoryStream.Write(BitConverter.GetBytes((short)0));
		WriteByteString(memoryStream, options.Channel);
		return memoryStream.ToArray();
	}

	private static byte[] Pack(NativeChaCha8 cipher, byte opcode, byte[] data)
	{
		byte[] array = new byte[data.Length + 10];
		BinaryPrimitives.WriteInt16LittleEndian(array, (short)(array.Length - 2));
		array[6] = opcode;
		byte b;
		array[9] = (b = 136);
		array[7] = (array[8] = b);
		data.CopyTo(array, 10);
		BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(2), NativeAuthCodec.Crc32(array.AsSpan(6)));
		cipher.Apply(array.AsSpan(2));
		return array;
	}

	private static async Task<(byte[] Seed, byte[] Sign)> ReadSeedAsync(Stream stream, CancellationToken ct)
	{
		byte[] array = await ReadLengthPrefixedAsync(stream, ct);
		if (array.Length < 272)
		{
			throw new AuthFailure($"认证服挑战长度异常（{array.Length}）。");
		}
		return (Seed: array[..16], Sign: array[16..272]);
	}

	private static async Task<byte[]> ReadLengthPrefixedAsync(Stream stream, CancellationToken ct)
	{
		byte[] length = new byte[2];
		await stream.ReadExactlyAsync(length, ct);
		int num = BinaryPrimitives.ReadInt16LittleEndian(length);
		if (num < 0 || num > 8192)
		{
			throw new AuthFailure($"认证服帧长度异常（{num}）。");
		}
		byte[] payload = new byte[num];
		await stream.ReadExactlyAsync(payload, ct);
		return payload;
	}

	private static async Task<int> ReadInitStatusAsync(Stream stream, CancellationToken ct)
	{
		byte[] obj = await ReadLengthPrefixedAsync(stream, ct);
		if (obj.Length != 1)
		{
			throw new AuthFailure("认证初始化应答长度无效。");
		}
		return obj[0];
	}

	private static byte[] AesEcb(byte[] data, byte[] key, bool encrypt)
	{
		using Aes aes = Aes.Create();
		aes.Key = key;
		aes.Mode = CipherMode.ECB;
		aes.Padding = PaddingMode.None;
		return encrypt ? aes.EncryptEcb(data, PaddingMode.None) : aes.DecryptEcb(data, PaddingMode.None);
	}

	private static RSAParameters ImportPublicKey()
	{
		using RSA rSA = RSA.Create();
		rSA.ImportSubjectPublicKeyInfo(Convert.FromBase64String("MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA4HJFrYdVTeoSvH6qsnJElfXuf7FnxxFQdz3gRCs66LDrZfaoGoWt2e/aGIOv8uGHliBWnZP42Ike9Qf5aiYVtQ4mlj2bXZjifHG35LlS1Bq6yCA6k1WevWcrGWOuLzny3jo8Wbdi0lIFMTT2hN98sF2k4YcvyE9zhqxfRNFGVI5kLyxm9CeTKAXGBU5mw3yQWJ8cPRR4866jpGGOhBWlJdilWt2NES9bid8SbhTT55wqumnVO5J5/DaMyTgKIQngH7NyZQljAhdK5I23dzpGop322n2eQ+mTNLuquwU453o1cbyQobgC6vh5/F1QT2INBR2qYCnRzzJ6hrhE5kIMZwIDAQAB"), out var _);
		return rSA.ExportParameters(includePrivateParameters: false);
	}

	private static RSAParameters ImportPrivateKey()
	{
		using RSA rSA = RSA.Create();
		rSA.ImportPkcs8PrivateKey(Convert.FromBase64String("MIIEvAIBADANBgkqhkiG9w0BAQEFAASCBKYwggSiAgEAAoIBAQDobJGIddxcs08xzTIVFanc4/84J1DbxiW7wLokIrap3txzyyMXj+AcDa8jLopLJkMg9rZLzL50Dwp+hmTTgiIcjkM1DVREsRBltzqjVNyiYPL2VGHLn+/eEivjhLNWUMcWrlAoJ5JJBi22oGPLlKDVJpg33JPI5nPZpwufdB0ecn2V0CAeeGyswQyAaqIjoiYOoP3HipjEYGQHp1RsADf4ozGRgv+2HGiSOyhlv00ixnF0nRUTzVh18ka0N3LdLMpAN/YAPkO8tmoWp0asyU3X+nyZFd29povvrRy4rL1lYmo8jdpfpSL+Yk+9+RybjBAhXRx6uDoBxaa2kwE4fyrrAgMBAAECggEAWT42szruHfoLkofDjyz+R/6TZLBT788pdeoOjwl1McyMwTlihA2Oc7cdZFjeaPSMGgAhBwHarx2HXgWkeUIibuyBCcHQdX+3WBb+wPA4t3CaWdMUqecDZzV6/KVbZu0lRKQxyvlGxhtFOjZjmyu6hZ2IHQrpA97Y5N2rLNKcy69W+QYJZappmBfbVgWM0NRmgmpg6siQ0Cm6Ryil3SBAPBVv+EUPiD9jdXbtVq7VwN4YmwUGScp2Fib1oUnqEAja1hfihVnRFQ246nKXhIc/YVrNmwBrxAVwaaPFRka6XjKkSF0WVbpqQLXhbY1fS8FoXGpVhiF6o4rTQJbpQxhQgQKBgQD7XysfPNt9G63gTrkZvjvEk5LKsRG42MAYEkuzxEal9E/AQv0jJrk0f1WO09hCcYQeaOQXhM9mezNQv5jXEnmepXqM3NTw1Di5yh3uvjSXQjdUt+7haNw+QjggBqZxyQZjtadYairSzfmWe7OwJIkCmdgaJKxm4qMExk9kUgApGwKBgQDstBdJHU/KEBqVpsIlu185vFFuaAvxiHjXHqGwytJMQ/5aVqaphIiQCAxaEogPSzPSm28UHVQiZeFO059EKOpSJscW4pV95Dr5BAbHuYecacqnZKbQqb69//Cfpne9tGYXlmP6QnYfPoc4wYfTfPyU2x3KtDhVxtEDutpSNU1ycQKBgBabWn92s66uvJZ9vfvotetZ8ku0XQmoxK3lh1Vlg40NSdbar3Vn2CQ2h3VO7BYdq2oouMq8sQJgdh7+/DnreXChJUJh4ey+yVM8MDD2fjhURjGiUSOIkLYwsmd+8Z0uHRr+jUxQUAWhbJ7yBRkEUCYhu+OuBKtEGrElPKKjFUydAoGAQLj9pQBe0OGWY1U1wRt67k6P9aB9o42tfSTjEXRkDHaLFiibab7TmI6a0gY/Le9iPDREKzvZxY4WDXfQFNMbP1tbFObf+Yxuk6iGMhaI/jvvLdZXxrajcVCKex0JoNWzFMAKlmOV6PUwBFTmzu1eI1XGz6Z3wPycKmjtSY1JoAECgYBBOfaUDMaG1xLzv+q1jPPs2U4lXPK2BXFE5RaliUGC+LIQREXPishII2LYFW3gtXj5QWfIGq6x0d6ca6Bja2vYRDDe5tlT/2VbZahiHpb2PYL/2WgeoHl7sT9Bb/nsKyo85Sv+doop6huy4+aeTiQHgrGR9JYMVBSIx6P8Tt5phA=="), out var _);
		return rSA.ExportParameters(includePrivateParameters: true);
	}

	private static byte[] RawDecrypt(byte[] cipher, RSAParameters key)
	{
		byte[] array = BigInteger.ModPow(modulus: new BigInteger(key.Modulus, isUnsigned: true, isBigEndian: true), exponent: new BigInteger(key.Exponent, isUnsigned: true, isBigEndian: true), value: new BigInteger(cipher, isUnsigned: true, isBigEndian: true)).ToByteArray(isUnsigned: true, isBigEndian: true);
		if (array.Length < key.Modulus.Length)
		{
			byte[] array2 = new byte[key.Modulus.Length];
			array.CopyTo(array2, key.Modulus.Length - array.Length);
			array = array2;
		}
		return array;
	}

	private static byte[] RawPrivateEncrypt(byte[] data, RSAParameters key, int paddingType = 1)
	{
		int num = key.Modulus.Length;
		if (data.Length > num - 11)
		{
			throw new AuthFailure("RSA 载荷过长。");
		}
		byte[] array = new byte[num];
		array[0] = 0;
		array[1] = (byte)paddingType;
		for (int i = 2; i < num - data.Length - 1; i++)
		{
			array[i] = byte.MaxValue;
		}
		array[num - data.Length - 1] = 0;
		data.CopyTo(array, num - data.Length);
		byte[] array2 = BigInteger.ModPow(modulus: new BigInteger(key.Modulus, isUnsigned: true, isBigEndian: true), exponent: new BigInteger(key.D, isUnsigned: true, isBigEndian: true), value: new BigInteger(array, isUnsigned: true, isBigEndian: true)).ToByteArray(isUnsigned: true, isBigEndian: true);
		if (array2.Length < num)
		{
			byte[] array3 = new byte[num];
			array2.CopyTo(array3, num - array2.Length);
			array2 = array3;
		}
		return array2;
	}

	private static byte[] Unpad(byte[] block)
	{
		int i;
		for (i = 2; i < block.Length && block[i] != 0; i++)
		{
		}
		if (i >= block.Length)
		{
			return Array.Empty<byte>();
		}
		return block[(i + 1)..];
	}

	private static void WriteByteString(Stream stream, string value)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(value);
		stream.WriteByte((byte)bytes.Length);
		stream.Write(bytes);
	}

	private static void WriteShortString(Stream stream, string value, bool bigEndian = false)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(value);
		byte[] array = new byte[2];
		if (bigEndian)
		{
			BinaryPrimitives.WriteInt16BigEndian(array, (short)bytes.Length);
		}
		else
		{
			BinaryPrimitives.WriteInt16LittleEndian(array, (short)bytes.Length);
		}
		stream.Write(array);
		stream.Write(bytes);
	}

	private static void WriteShortBytes(Stream stream, byte[] data)
	{
		byte[] array = new byte[2];
		BinaryPrimitives.WriteInt16LittleEndian(array, (short)data.Length);
		stream.Write(array);
		stream.Write(data);
	}

	private static byte[] Sha256(byte[] data)
	{
		return SHA256.HashData(data);
	}

	private static byte[] Combine(byte[] first, byte[] second)
	{
		byte[] array = new byte[first.Length + second.Length];
		first.CopyTo(array, 0);
		second.CopyTo(array, first.Length);
		return array;
	}
}
