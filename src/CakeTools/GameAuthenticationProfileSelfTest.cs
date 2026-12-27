using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal static class GameAuthenticationProfileSelfTest
{
	private static void Check(bool value, string message)
	{
		if (!value)
		{
			throw new Exception("Authentication profile: " + message);
		}
	}

	internal static void Run()
	{
		PlatformSession session = new PlatformSession("42", "fixture-token", "fixture-aid", "fixture-sdk", new Uri("https://example.invalid/"), new Uri("https://example.invalid/"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UtcNow);
		GameAuthenticationProfile gameAuthenticationProfile = GameAuthenticationProfile.Select("123", new _003C_003Ez__ReadOnlySingleElementList<string>("1.21.8"));
		(string, string) tuple = GameAuthenticationProfile.ReferenceHashes("1.21");
		(string, string) tuple2 = GameAuthenticationProfile.ReferenceHashes("1.21.8");
		Check(tuple.Item1 == "684528BF492A84489F825F5599B3E1C6" && tuple.Item2 == "574033E7E4841D8AC4C14D7FA5E05337", "1.21 reference fixture");
		Check(tuple2.Item1 == "5BF6153C69DD28951A699F7F834EFE1A" && tuple2.Item2 == "C9906B5809A92C73299279E562A78D81", "1.21.8 reference fixture");
		Check(gameAuthenticationProfile.IsLegacyCompatibility && gameAuthenticationProfile.GameVersion == "1.21.8" && gameAuthenticationProfile.BootstrapMd5 == tuple.Item1 && gameAuthenticationProfile.DatFileMd5 == tuple.Item2 && gameAuthenticationProfile.Options.LauncherVersion == "fixture-launcher" && gameAuthenticationProfile.Options.Channel == "fixture-channel" && gameAuthenticationProfile.Options.CrcSalt == "fixture-salt" && gameAuthenticationProfile.ModsJson == "{\"mods\":[]}", "working legacy tuple must remain explicit and unchanged");
		Check(gameAuthenticationProfile.GameType == 2 && GameTypeProfile.Default.ManagedAuthentication, "legacy profile must use the explicit managed GameType 2 capability");
		try
		{
			GameAuthenticationProfile.Select("123", new _003C_003Ez__ReadOnlySingleElementList<string>("1.21"), 8);
			throw new Exception("scheduled GameType accepted by managed profile");
		}
		catch (AuthFailure)
		{
		}
		string[] array = new string[7] { "1.7.10", "1.8.9", "1.12.2", "1.16", "1.18", "1.20", "1.21" };
		foreach (string text in array)
		{
			GameAuthenticationProfile gameAuthenticationProfile2 = GameAuthenticationProfile.Select("123", new _003C_003Ez__ReadOnlyArray<string>(new string[2] { text, "1.21.8" }));
			(string, string) tuple3 = GameAuthenticationProfile.ReferenceHashes(text);
			Check(!gameAuthenticationProfile2.IsLegacyCompatibility && gameAuthenticationProfile2.GameVersion == text && gameAuthenticationProfile2.BootstrapMd5 == tuple3.Item1 && gameAuthenticationProfile2.DatFileMd5 == tuple3.Item2, "exact first directory version selection");
			Check(Convert.FromHexString(tuple3.Item1).Length == 16 && Convert.FromHexString(tuple3.Item2).Length == 16, "MD5 mapping shape");
			YggdrasilProfile yggdrasilProfile = ManagedGameAuthentication.Profile(session, gameAuthenticationProfile2);
			Check(yggdrasilProfile.GameId == 123 && yggdrasilProfile.UserId == 42 && yggdrasilProfile.UserToken == "fixture-token" && yggdrasilProfile.GameVersion == text && yggdrasilProfile.BootstrapMd5 == tuple3.Item1 && yggdrasilProfile.DatFileMd5 == tuple3.Item2, "selected context reaches signed profile");
			byte[] array2 = YggdrasilJoin.BuildJoinBody(gameAuthenticationProfile2.Options, yggdrasilProfile, "fixture-hash", 7, new byte[16], 123L);
			string s = gameAuthenticationProfile2.Options.LauncherVersion + text + "123" + gameAuthenticationProfile2.Options.CrcSalt + gameAuthenticationProfile2.ModsJson + tuple3.Item1 + tuple3.Item2 + "[]";
			byte[] array3 = SHA256.HashData(Encoding.UTF8.GetBytes(s).Concat(BitConverter.GetBytes(7)).Concat(new byte[16])
				.ToArray());
			int start = 9 + Encoding.UTF8.GetByteCount("fixture-hash") + 1 + Encoding.UTF8.GetByteCount(gameAuthenticationProfile2.Options.LauncherVersion) + 1 + Encoding.UTF8.GetByteCount(text) + 4;
			Check(array2.AsSpan(start, 32).SequenceEqual(array3), "join hash uses selected version and resources");
			YggdrasilProfile yggdrasilProfile2 = ManagedGameAuthentication.Profile(new PlatformSession("43", "other-fixture", "fixture-aid", "fixture-sdk", new Uri("https://example.invalid/"), new Uri("https://example.invalid/"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UtcNow), gameAuthenticationProfile2 with
			{
				GameId = "456"
			});
			Check(yggdrasilProfile2.GameId == 456 && yggdrasilProfile2.UserId == 43 && yggdrasilProfile2.UserToken == "other-fixture" && yggdrasilProfile.GameId == 123 && yggdrasilProfile.UserId == 42, "profile account and game isolation");
		}
		string[][] array4 = new string[4][]
		{
			Array.Empty<string>(),
			new string[1] { "" },
			new string[1] { "1.16.5" },
			new string[2] { "26.1", "1.21.8" }
		};
		foreach (string[] versions in array4)
		{
			try
			{
				GameAuthenticationProfile.Select("123", versions);
				throw new Exception("Unknown/missing version accepted.");
			}
			catch (AuthFailure)
			{
			}
		}
		try
		{
			ManagedGameAuthentication.Profile(session, gameAuthenticationProfile with
			{
				GameId = "0"
			});
			throw new Exception("Invalid game accepted.");
		}
		catch (AuthFailure)
		{
		}
		Check(!gameAuthenticationProfile.ToString().Contains("123") && !gameAuthenticationProfile.ToString().Contains(gameAuthenticationProfile.BootstrapMd5), "backend-only display");
	}
}
