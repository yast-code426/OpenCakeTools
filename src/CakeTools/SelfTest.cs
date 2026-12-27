using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class SelfTest
{
	private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handle) : HttpMessageHandler()
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			return handle(request);
		}
	}

	private static HttpResponseMessage Json(string value, HttpStatusCode code = HttpStatusCode.OK)
	{
		return new HttpResponseMessage(code)
		{
			Content = new StringContent(value)
		};
	}

	private static void Check(bool value, string reason)
	{
		if (!value)
		{
			throw new Exception(reason);
		}
	}

	internal static async Task Run()
	{
		G79AuthSelfTest.Run();
		BedrockCompressionSelfTest.Run();
		BedrockLoginSelfTest.Run();
		BedrockChunkSelfTest.Run();
		BedrockCtrSelfTest.Run();
		BedrockRegistrySelfTest.Run();
		await PackageForwardingBridge.VerifyEmbeddedPayloads();
		await NativeDependenciesSelfTest.Run();
		await BjdCloudInstallSelfTest.Run();
		ShieldProtocol.SelfCheck();
		HardwareIdentity.SelfCheck();
		Elevation.SelfCheck();
		ProcessProtection.SelfCheck();
		await ShieldRuntime.SelfCheck();
		await MinecraftResourcePackRelaySelfTest.Run();
		MinecraftLoginChallengeSelfTest.Run();
		GameAuthenticationProfileSelfTest.Run();
		GameTypeProfileSelfTest.Run();
		NativeGameLaunchSelfTest.Run();
		await LauncherControlServerSelfTest.Run();
		NativeUidCipher nativeUidCipher = new NativeUidCipher();
		uint[] array = new uint[4] { 0u, 1u, 123456u, 4294967295u };
		int i;
		for (i = 0; i < array.Length; i++)
		{
			uint num = array[i];
			Guid profile = nativeUidCipher.EncodeRoleProfileCandidate("TestRole", num);
			Check(nativeUidCipher.DecodeRoleProfileCandidate(profile) == num, "role profile identity field roundtrip");
			byte[] array2 = profile.ToByteArray(bigEndian: true);
			Check(array2[6] >> 4 == 4 && (array2[8] & 0xC0) == 128, "role profile UUID bits");
		}
		await MinecraftUpstreamLoginSelfTest.Run();
		await MinecraftProxyIdentitySelfTest.Run();
		byte[] cfbKey = new byte[16];
		byte[] cfbPlain = (from num4 in Enumerable.Range(0, 259)
			select (byte)num4).ToArray();
		using Aes cfbReference = Aes.Create();
		cfbReference.Key = cfbKey;
		byte[] cfbExpected = cfbReference.EncryptCfb(cfbPlain, cfbKey);
		using MemoryStream cfbWire = new MemoryStream();
		using (MinecraftEncryptedStream encrypted = new MinecraftEncryptedStream(cfbWire, cfbKey, leaveOpen: true))
		{
			await encrypted.WriteAsync(cfbPlain.AsMemory(0, 7));
			await encrypted.WriteAsync(cfbPlain.AsMemory(7));
		}
		Check(cfbWire.ToArray().SequenceEqual(cfbExpected), "continuous Minecraft CFB8");
		cfbWire.Position = 0L;
		using MinecraftEncryptedStream cfbRead = new MinecraftEncryptedStream(cfbWire, cfbKey, leaveOpen: true);
		byte[] cfbActual = new byte[cfbPlain.Length];
		await cfbRead.ReadExactlyAsync(cfbActual.AsMemory(0, 3));
		await cfbRead.ReadExactlyAsync(cfbActual.AsMemory(3));
		Check(cfbActual.SequenceEqual(cfbPlain), "fragmented Minecraft CFB8");
		await PlatformAuthSelfTest.Run();
		Check(LauncherModChannel.Registration(4660).SequenceEqual(Convert.FromHexString("0600000034120000")), "launcher registration mixed-endian fixture");
		Check(LauncherModChannel.ReadString(Convert.FromHexString("0300E4B8AD")) == "中", "launcher UTF8 byte length fixture");
		try
		{
			LauncherModChannel.ReadString(Convert.FromHexString("04006162"));
			throw new Exception("truncated launcher string accepted");
		}
		catch (FormatException)
		{
		}
		await NativeHandshakeSelfTest.Run();
		await LegacyLocalAuthServerSelfTest.Run();
		byte[] localRequest = Convert.FromHexString("17000178563412020000006162010000007F0300000000FF10");
		int consumed;
		LegacyLocalAuthRequest legacyLocalAuthRequest = LegacyLocalAuthRequest.Decode(localRequest, out consumed);
		NativeAuthRequest nativeAuthRequest = legacyLocalAuthRequest.ToRemote(42uL, 305419896u);
		Check(consumed == localRequest.Length && legacyLocalAuthRequest.HeaderValue == 23 && legacyLocalAuthRequest.LocalState.SequenceEqual(new byte[1] { 127 }) && nativeAuthRequest.GameId == 42 && nativeAuthRequest.SessionMark.SequenceEqual(new byte[2] { 97, 98 }) && nativeAuthRequest.Verification.SequenceEqual(new byte[3] { 0, 255, 16 }), "local request fields preserved into remote request");
		for (int num2 = 0; num2 < localRequest.Length; num2++)
		{
			try
			{
				LegacyLocalAuthRequest.Decode(localRequest.AsSpan(0, num2), out i);
				throw new Exception("truncated local request accepted");
			}
			catch (FormatException)
			{
			}
		}
		try
		{
			legacyLocalAuthRequest.ToRemote(42uL, 0u);
			throw new Exception("wrong local client accepted");
		}
		catch (AuthFailure)
		{
		}
		int exchanges = 0;
		LegacyLocalAuthExchange localExchange = new LegacyLocalAuthExchange(42uL, 305419896u, delegate(NativeAuthRequest request, CancellationToken cancellation)
		{
			cancellation.ThrowIfCancellationRequested();
			Check(request.GameId == 42 && request.Verification.SequenceEqual(new byte[3] { 0, 255, 16 }), "local exchange backend request");
			exchanges++;
			return Task.FromResult((byte)((exchanges != 1) ? 7u : 0u));
		});
		byte[] encryptedRequest = LegacyLocalAuthCipher.Encrypt(localRequest);
		byte[] localAccepted = LegacyLocalAuthCipher.Decrypt(await localExchange.Process(encryptedRequest, CancellationToken.None));
		byte[] array3 = LegacyLocalAuthCipher.Decrypt(await localExchange.Process(encryptedRequest, CancellationToken.None));
		Check(localAccepted[2] == 0 && array3[2] == 4 && exchanges == 2, "local result follows actual backend status");
		byte[] array4 = new byte[32];
		localRequest.CopyTo(array4, 0);
		try
		{
			await localExchange.Process(LegacyLocalAuthCipher.Encrypt(array4), CancellationToken.None);
			throw new Exception("invalid local padding accepted");
		}
		catch (FormatException)
		{
		}
		Check(exchanges == 2, "invalid request must not reach backend");
		LegacyLocalAuthExchange unavailableExchange = new LegacyLocalAuthExchange(42uL, 305419896u, (NativeAuthRequest _, CancellationToken _) => Task.FromException<byte>(new IOException("test backend unavailable")));
		Check(LegacyLocalAuthCipher.Decrypt(await unavailableExchange.Process(encryptedRequest, CancellationToken.None))[2] == 4, "backend transport failure must return local failure");
		Check(unavailableExchange.State == LegacyLocalAuthState.Faulted, "backend failure must remain distinct from explicit rejection");
		using CancellationTokenSource cancelledExchange = new CancellationTokenSource();
		cancelledExchange.Cancel();
		try
		{
			await unavailableExchange.Process(encryptedRequest, cancelledExchange.Token);
			throw new Exception("cancelled exchange accepted");
		}
		catch (OperationCanceledException)
		{
		}
		await ProxySelfTest.Run();
		Check(NativeAuthCodec.Crc32(Encoding.ASCII.GetBytes("123456789")) == 3421780262u, "IEEE CRC32 vector");
		byte[] array5 = Convert.FromHexString("1800289590a8098888880807060504030201042d61626300ff10");
		byte[] array6 = Convert.FromHexString("1300109f4dfa018888882a00000000000000026162");
		NativeAuthRequest nativeAuthRequest2 = NativeAuthCodec.DecodePlainRequest(array6);
		Check(nativeAuthRequest2.Kind == NativeAuthPacketKind.SessionOnly && nativeAuthRequest2.GameId == 42 && nativeAuthRequest2.Verification.Length == 0 && nativeAuthRequest2.SessionMark.SequenceEqual(new byte[2] { 97, 98 }), "current session-only fields");
		Check(NativeAuthCodec.EncodePlainRequest(nativeAuthRequest2).SequenceEqual(array6), "current session-only independent fixture");
		try
		{
			NativeAuthCodec.EncodePlainRequest(nativeAuthRequest2 with
			{
				Verification = new byte[1] { 1 }
			});
			throw new Exception("session-only verification accepted");
		}
		catch (ArgumentException)
		{
		}
		byte[] array7 = NativeAuthCodec.EncodePlainRequest(new NativeAuthRequest(42uL, new byte[2] { 97, 98 }, new byte[1] { 1 }));
		array7[6] = 1;
		BinaryPrimitives.WriteUInt32LittleEndian(array7.AsSpan(2), NativeAuthCodec.Crc32(array7.AsSpan(6)));
		try
		{
			NativeAuthCodec.DecodePlainRequest(array7);
			throw new Exception("session-only trailing body accepted");
		}
		catch (FormatException)
		{
		}
		NativeAuthRequest nativeAuthRequest3 = NativeAuthCodec.DecodePlainRequest(array5);
		Check(nativeAuthRequest3.GameId == 72623859790382856L && Encoding.ASCII.GetString(nativeAuthRequest3.SessionMark) == "-abc" && Convert.ToHexString(nativeAuthRequest3.Verification) == "00FF10", "native field layout");
		Check(NativeAuthCodec.EncodePlainRequest(nativeAuthRequest3).SequenceEqual(array5), "native independent fixture");
		Check(NativeAuthCodec.EncodePlainEndSession().SequenceEqual(Convert.FromHexString("08009B23EECC03888888")), "native end-session independent fixture");
		int[] array8 = new int[7] { 0, 2, 6, 7, 10, 18, 23 };
		foreach (int num3 in array8)
		{
			byte[] array9 = array5.ToArray();
			array9[num3] ^= 128;
			try
			{
				NativeAuthCodec.DecodePlainRequest(array9);
				throw new Exception("invalid native frame accepted");
			}
			catch (FormatException)
			{
			}
		}
		try
		{
			NativeAuthCodec.EncodePlainRequest(new NativeAuthRequest(0uL, new byte[256], Array.Empty<byte>()));
			throw new Exception("session overflow");
		}
		catch (ArgumentException)
		{
		}
		byte[] array10 = Convert.FromHexString("02000400");
		byte[] array11 = Convert.FromHexString("BE4B51BD7506059342F1823E6E158363");
		Check(LegacyLocalAuthCipher.Encrypt(array10).SequenceEqual(array11), "local AES independent fixture");
		byte[] array12 = LegacyLocalAuthCipher.Decrypt(array11);
		Check(array12.AsSpan(0, 4).SequenceEqual(array10) && array12.AsSpan(4).ToArray().All((byte v) => v == 12), "native padding retained");
		Check(LegacyLocalAuthCipher.Encrypt((from n in Enumerable.Range(0, 16)
			select (byte)n).ToArray()).SequenceEqual(Convert.FromHexString("D17706D54D02B53F87B872BF620338FC")), "aligned input must not receive extra padding block");
		int requests = 0;
		using HttpClient client = new HttpClient(new Handler(async delegate(HttpRequestMessage request)
		{
			int num4 = requests + 1;
			requests = num4;
			Check(request.RequestUri.Scheme == "https" && request.RequestUri.Host == "service.mkey.163.com", "credential destination");
			Dictionary<string, string> dictionary = (from v in (await request.Content.ReadAsStringAsync()).Split('&')
				select v.Split('=', 2)).ToDictionary((string[] v) => WebUtility.UrlDecode(v[0]), (string[] v) => WebUtility.UrlDecode(v[1]));
			if (requests == 1)
			{
				return Json("{\"device\":{\"id\":\"test-device\",\"key\":\"00112233445566778899aabbccddeeff\"}}", HttpStatusCode.Created);
			}
			Check(request.RequestUri.AbsolutePath.EndsWith("/test-device/users"), "login endpoint");
			using Aes aes = Aes.Create();
			aes.Key = Convert.FromHexString("00112233445566778899aabbccddeeff");
			JsonNode? jsonNode3 = JsonNode.Parse(aes.DecryptEcb(Convert.FromHexString(dictionary["params"]), PaddingMode.PKCS7));
			Check(jsonNode3?["username"]?.ToString() == "test@example.invalid", "email field");
			Check(jsonNode3?["password"]?.ToString() == Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes("test-password"))).ToLowerInvariant(), "password digest");
			Check(jsonNode3?["unique_id"]?.ToString() == dictionary["unique_id"], "device correlation");
			return Json("{\"user\":{\"id\":\"test-user\",\"token\":\"test-channel-token\"}}");
		}));
		ChannelSession session = await new ChannelAuth(client).Email("test@example.invalid", "test-password", CancellationToken.None);
		Check(requests == 2 && JsonNode.Parse(session.Sauth)?["sessionid"]?.ToString() == "test-channel-token", "channel flow");
		using HttpClient rejected = new HttpClient(new Handler((HttpRequestMessage _) => Task.FromResult(Json("{}", HttpStatusCode.Unauthorized))));
		try
		{
			await new ChannelAuth(rejected).Email("test@example.invalid", "wrong", CancellationToken.None);
			throw new Exception("false success");
		}
		catch (AuthFailure)
		{
		}
		using HttpClient uncertain = new HttpClient(new Handler((HttpRequestMessage _) => Task.FromResult(Json("{\"message\":\"unknown\"}"))));
		try
		{
			await new ChannelAuth(uncertain).ExistingSauth(session.Sauth, CancellationToken.None);
			throw new Exception("ambiguous preflight accepted");
		}
		catch (AuthFailure)
		{
		}
		using HttpClient failed = new HttpClient(new Handler((HttpRequestMessage _) => Task.FromResult(Json("{\"code\":403}"))));
		try
		{
			await new ChannelAuth(failed).ExistingSauth(session.Sauth, CancellationToken.None);
			throw new Exception("denied sauth accepted");
		}
		catch (AuthFailure)
		{
		}
		using HttpClient validated = new HttpClient(new Handler((HttpRequestMessage _) => Task.FromResult(Json("{\"code\":200}"))));
		Check((await new ChannelAuth(validated).ExistingSauth(session.Sauth, CancellationToken.None)).UserId == "test-user", "uni_sauth uses code=200, not platform code=0");
		await using LocalService server = new LocalService(session);
		server.Start();
		using HttpClient local = new HttpClient(new HttpClientHandler
		{
			UseProxy = false
		});
		string address = $"http://127.0.0.1:{server.Port}";
		JsonNode? jsonNode = JsonNode.Parse(await local.GetStringAsync(address + "/health"));
		Check(jsonNode != null && jsonNode["nativeLauncherCompatible"]?.GetValue<bool>() == false, "native compatibility must be truthful");
		using HttpResponseMessage unauthorized = await local.GetAsync(address + "/v1/channel-session");
		Check(unauthorized.StatusCode == HttpStatusCode.Unauthorized, "unauthorized token disclosure");
		Check(!(await unauthorized.Content.ReadAsStringAsync()).Contains("test-channel-token"), "error secret leakage");
		using HttpRequestMessage sessionRequest = new HttpRequestMessage(HttpMethod.Get, address + "/v1/channel-session");
		sessionRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", server.Secret);
		using HttpResponseMessage response = await local.SendAsync(sessionRequest);
		JsonNode jsonNode2 = JsonNode.Parse(await response.Content.ReadAsStringAsync());
		Check(response.IsSuccessStatusCode && jsonNode2?["kind"]?.ToString() == "channel_session" && jsonNode2 != null && jsonNode2["platformTokenReady"]?.GetValue<bool>() == false, "channel contract");
		using HttpRequestMessage origin = new HttpRequestMessage(HttpMethod.Get, address + "/v1/channel-session");
		origin.Headers.Add("Origin", "https://example.invalid");
		origin.Headers.Authorization = new AuthenticationHeaderValue("Bearer", server.Secret);
		using HttpResponseMessage originReply = await local.SendAsync(origin);
		Check(originReply.StatusCode == HttpStatusCode.Forbidden, "browser origin");
		using HttpRequestMessage badHost = new HttpRequestMessage(HttpMethod.Get, address + "/health");
		badHost.Headers.Host = "example.invalid";
		using HttpResponseMessage hostReply = await local.SendAsync(badHost);
		Check(hostReply.StatusCode == HttpStatusCode.Forbidden, "host rebinding");
		using HttpRequestMessage unknown = new HttpRequestMessage(HttpMethod.Get, address + "/authentication");
		unknown.Headers.Authorization = new AuthenticationHeaderValue("Bearer", server.Secret);
		using HttpResponseMessage httpResponseMessage = await local.SendAsync(unknown);
		Check(httpResponseMessage.StatusCode == HttpStatusCode.NotImplemented, "unknown protocol must fail");
	}
}
