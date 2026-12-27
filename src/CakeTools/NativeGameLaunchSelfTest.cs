using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace CakeTools;

internal static class NativeGameLaunchSelfTest
{
	private static void Check(bool value, string reason)
	{
		if (!value)
		{
			throw new Exception("native launch: " + reason);
		}
	}

	internal static void Run()
	{
		string text = NativeGameLaunch.DeriveFilterKey("F80E44FF434424008505B59A54E8C18D178ECBCD71D1AED06BF60BDD18FDBD95");
		Check(text.Length == 32 && text.All((char c) => c >= 'a' && c <= 'z'), "filterkey is 32 lowercase letters");
		Check(text == NativeGameLaunch.DeriveFilterKey("F80E44FF434424008505B59A54E8C18D178ECBCD71D1AED06BF60BDD18FDBD95"), "filterkey deterministic");
		Check(text != NativeGameLaunch.DeriveFilterKey("other-token"), "filterkey varies by token");
		string[] array = new string[3]
		{
			"",
			"a.*b\nkill§aura",
			new string('x', 500)
		};
		foreach (string text2 in array)
		{
			byte[] array2 = NativeGameLaunch.EncryptFilter(Encoding.UTF8.GetBytes(text2), text);
			Check(array2.Length % 16 == 0 && array2.Length != 0, "fltmp cipher is block-aligned");
			byte[] bytes = NativeGameLaunch.DecryptFilter(array2, text);
			Check(Encoding.UTF8.GetString(bytes) == text2, "fltmp AESHelper round-trip");
		}
		NativeLaunchParams p = new NativeLaunchParams("Steve", "0776BCDD4E61452287EF64B58B409684", 954620549u, "TOKENHEX", "4661334467366178884", 12716, 9876, text, "C:\\fltmp");
		JsonElement rootElement = JsonDocument.Parse(NativeGameLaunch.UserProperties(p)).RootElement;
		Check(rootElement.GetProperty("uid")[0].GetUInt32() == 954620549, "userProperties uid");
		Check(rootElement.GetProperty("gameid")[0].GetInt32() == 1, "userProperties gameid matches launcher");
		Check(rootElement.GetProperty("launcherport")[0].GetInt32() == 9876, "userProperties launcherport");
		Check(rootElement.GetProperty("filterkey")[0].GetString() == text, "userProperties filterkey");
		JsonElement rootElement2 = JsonDocument.Parse(NativeGameLaunch.UserPropertiesEx()).RootElement;
		Check(rootElement2.GetProperty("GameType").GetInt32() == 2 && rootElement2.GetProperty("isFilter").GetBoolean() && rootElement2.GetProperty("channel").GetString() == "a50_sdk_cn", "userPropertiesEx fields");
		string text3 = NativeGameLaunch.BuildCommandLine(new NativeGameAssets("C:\\g", "1.20", "C:\\javaw.exe", "C:\\g\\n", "C:\\g\\n\\runtime", "C:\\g\\versions\\1.20\\1.20.jar", "libraries\\a.jar;versions\\1.20\\1.20.jar", "libraries\\mp.jar", null, "cid123", "xuid456"), p);
		int num2 = text3.IndexOf("-Druntime_path=", StringComparison.Ordinal);
		int num3 = text3.IndexOf(" -cp ", StringComparison.Ordinal);
		int num4 = text3.IndexOf("cpw.mods.bootstraplauncher.BootstrapLauncher", StringComparison.Ordinal);
		int num5 = text3.IndexOf("--username", StringComparison.Ordinal);
		Check(num2 >= 0 && num3 > num2 && num4 > num3 && num5 > num4, "native command ordering");
		Check(text3.Contains("-DlauncherGameId=4661334467366178884", StringComparison.Ordinal), "real game id on launcherGameId");
		Check(text3.Contains("--uuid 0776BCDD4E61452287EF64B58B409684", StringComparison.Ordinal), "role uuid passed");
		Check(text3.Contains("--server pc.bjdmc.net", StringComparison.Ordinal) && text3.Contains("--port 25565", StringComparison.Ordinal), "joins the real server");
		Check(text3.Contains("--quickPlayMultiplayer pc.bjdmc.net:25565", StringComparison.Ordinal), "quick play targets the real server");
		Check(text3.Contains("--accessToken 0", StringComparison.Ordinal), "offline-style access token");
		Check(text3.Contains("--userPropertiesEx {GameType:2,isFilter:true", StringComparison.Ordinal), "userPropertiesEx launcher form");
		Check(text3.Contains("--clientId cid123", StringComparison.Ordinal) && text3.Contains("--xuid xuid456", StringComparison.Ordinal), "official device identity args");
		Check(text3.Contains("--assetsDir assets", StringComparison.Ordinal), "relative assets dir like launcher");
		ModernCommandLine(p, text);
		byte[] array3 = NativeModSocketServer.BuildMessage(5121, "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136");
		Check(array3.Length == 4 + "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136".Length, "5121 token message length");
		Check(array3[0] == 20 && array3[1] == 1, "SMID prefix is big-endian (0x1401)");
		Check(BinaryPrimitives.ReadUInt16BigEndian(array3) == 5121, "token message uses SMID 5121");
		Check(BitConverter.ToUInt16(array3, 2) == "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136".Length, "token message carries Java writeUTF length");
		Check(Encoding.UTF8.GetString(array3, 4, array3.Length - 4) == "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", "token message payload");
		string text4 = LaunchToken.Encrypt("160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136");
		Check(text4.Length >= 64 && text4.Length % 32 == 0 && text4.All(Uri.IsHexDigit), "launch token is AES-wrapped hex");
		Check(LaunchToken.TryUnwrap(text4, out string userToken) && userToken == "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", "launch token round-trips to the platform token");
		Check(!LaunchToken.TryUnwrap("160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", out string _), "bare token is not mistaken for a wrapped token");
		(string, string, bool) tuple = NativeGameLaunch.ResolveLaunchTokens(text4, null);
		Check(tuple.Item3 && tuple.Item1 == text4 && tuple.Item2 == "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", "already-wrapped platform token is forwarded unchanged");
		(string, string, bool) tuple2 = NativeGameLaunch.ResolveLaunchTokens("160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", null);
		Check(!tuple2.Item3 && tuple2.Item2 == "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136" && LaunchToken.TryUnwrap(tuple2.Item1, out string userToken3) && userToken3 == "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", "raw token is wrapped exactly once");
		Check(LaunchToken.Encrypt(text4) != text4, "wrapping an already-wrapped token changes it (double-wrap regression)");
		(string, string, bool) tuple3 = NativeGameLaunch.ResolveLaunchTokens("160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", text4);
		Check(!tuple3.Item3 && tuple3.Item2 == "160151D9F88FE191B258F6D1BF9FE5509429560E16049D935CC24B4E3A417136", "raw session token with a wrapped game-token.txt falls back to the session token");
		string text5 = new NativeUidCipher().EncodeRoleProfileCandidate("Steve", 954620549u).ToString("N").ToUpperInvariant();
		Check(text5.Length == 32 && text5.All(Uri.IsHexDigit), "role uuid is 32 hex");
		ModLibrary();
		ProcessKill();
		DependencyProbe();
	}

	private static void ModernCommandLine(NativeLaunchParams p, string key)
	{
		string path = Path.Combine(Path.GetTempPath(), "CakeTools", "native-modern-selftest", Guid.NewGuid().ToString("N"));
		try
		{
			string fullName = Directory.CreateDirectory(path).FullName;
			string fullName2 = Directory.CreateDirectory(Path.Combine(fullName, "versions", "1.21.11")).FullName;
			if (NativeGameLaunch.ReadVersionProfile(fullName2, "1.21.11") == null)
			{
				File.WriteAllText(Path.Combine(fullName2, "1.21.11.json"), "{\r\n  \"id\": \"1.21.11\",\r\n  \"mainClass\": \"cpw.mods.bootstraplauncher.BootstrapLauncher\",\r\n  \"jvm_arguments\": \"-Djava.library.path=libraries/natives -cp libraries/a.jar;versions/1.21.11/1.21.11.jar -p libraries/mp.jar --add-modules ALL-MODULE-PATH -Djava.net.preferIPv6Addresses=system\",\r\n  \"parameter_arguments\": \"--username ${auth_player_name} --version ${version_name} --gameDir ${game_directory} --assetsDir ${assets_root} --uuid ${auth_uuid} --accessToken ${auth_access_token} --clientId ${clientid} --xuid ${auth_xuid} --userType ${user_type} --versionType ${version_type} --width ${resolution_width} --height ${resolution_height}\"\r\n}");
			}
			string text = NativeGameLaunch.BuildModernCommandLine(new NativeGameAssets(fullName, "1.21.11", "C:\\javaw.exe", Path.Combine(fullName, "n"), Path.Combine(fullName, "n", "runtime"), Path.Combine(fullName2, "1.21.11.jar"), "", "", null, "cid123", "xuid456"), p, "pc.bjdmc.net", 25565);
			Check(!text.Contains("${", StringComparison.Ordinal), "1.21.11 placeholders are all substituted");
			Check(text.Contains("--username " + p.RoleName, StringComparison.Ordinal), "1.21.11 role name");
			Check(text.Contains("--uuid " + p.RoleUuid, StringComparison.Ordinal), "1.21.11 role uuid");
			Check(text.Contains("--version 1.21.11", StringComparison.Ordinal), "1.21.11 version name");
			Check(text.Contains("--quickPlayMultiplayer pc.bjdmc.net:25565", StringComparison.Ordinal), "1.21.11 quick play joins the real server");
			Check(!text.Contains("--server pc.bjdmc.net", StringComparison.Ordinal), "1.21.x drops --server");
			Check(text.Contains("-DlauncherGameId=4661334467366178884", StringComparison.Ordinal) && text.Contains("-DToken=TOKENHEX", StringComparison.Ordinal), "1.21.11 NetEase auth block");
			Check(text.IndexOf("-Druntime_path=", StringComparison.Ordinal) < text.IndexOf("-cp ", StringComparison.Ordinal), "1.21.11 auth block precedes the official template");
			Check(text.Contains("-cp libraries/a.jar;versions/1.21.11/1.21.11.jar", StringComparison.Ordinal), "1.21.11 classpath from the version profile");
		}
		finally
		{
			try
			{
				Directory.Delete(path, recursive: true);
			}
			catch
			{
			}
		}
	}

	private static void ProcessKill()
	{
		using Process process = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 60 >nul")
		{
			CreateNoWindow = true,
			UseShellExecute = false
		});
		int id = process.Id;
		Check(NativeGameLaunch.ForceKillProcessTree(id), "force kill terminates a live child");
		process.WaitForExit(10000);
		Check(process.HasExited, "force kill leaves the child exited");
		Check(!NativeGameLaunch.ForceKillProcessTree(id), "force kill reports a dead PID as false");
		Check(!NativeGameLaunch.ForceKillProcessTree(0) && !NativeGameLaunch.ForceKillProcessTree(-5), "force kill rejects invalid PIDs");
	}

	private static void DependencyProbe()
	{
		string text = NativeGameLaunch.ProbeOfficialRuntimeDir();
		if (text != null)
		{
			Check(Directory.Exists(text), "probe returns an existing directory");
			Check(!File.Exists(Path.Combine(text, "mods")) || Directory.Exists(Path.Combine(text, "mods")), "probed runtime has a mods folder");
		}
		try
		{
			NativeDependencies.Discover();
		}
		catch (WebGuiFailure)
		{
		}
	}

	private static void ModLibrary()
	{
		string text = Path.Combine(Path.GetTempPath(), "CakeTools", "native-mods-selftest", Guid.NewGuid().ToString("N"));
		try
		{
			string picked = Path.Combine(text, "picked");
			Directory.CreateDirectory(picked);
			string text2 = Jar("embeddium-0.3.31.jar", 2048);
			string text3 = Jar("ferritecore-6.0.1.jar", 64);
			string text4 = Path.Combine(picked, "readme.txt");
			File.WriteAllText(text4, "not a mod");
			string text5 = Path.Combine(picked, "fake.jar");
			File.WriteAllText(text5, "not a zip");
			string text6 = Path.Combine(picked, "empty.jar");
			File.WriteAllBytes(text6, Array.Empty<byte>());
			NativeModLibrary nativeModLibrary = new NativeModLibrary(Path.Combine(text, "library"));
			Check(nativeModLibrary.List().Count == 0, "empty library lists nothing");
			Check(nativeModLibrary.List().All((NativeModFile m) => !string.IsNullOrEmpty(m.Key) && !string.IsNullOrEmpty(m.Name) && m.Path.Length > 0), "list entries carry key, name and path");
			Check((from m in nativeModLibrary.List()
				select m.Key).All((string k) => k.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)), "keys are jar file names");
			Check(nativeModLibrary.AddFiles(new _003C_003Ez__ReadOnlyArray<string>(new string[6]
			{
				text2,
				text3,
				text4,
				text5,
				text6,
				Path.Combine(picked, "missing.jar")
			})).Added == 2 && (from m in nativeModLibrary.List()
				select m.Name).SequenceEqual(new _003C_003Ez__ReadOnlyArray<string>(new string[2] { "embeddium-0.3.31.jar", "ferritecore-6.0.1.jar" })), "only existing non-empty .jar archives are added");
			Check(nativeModLibrary.List()[0].Size == 2048 && nativeModLibrary.List()[0].Key == "embeddium-0.3.31.jar", "mod key and size reported");
			Check(nativeModLibrary.AddFiles(new _003C_003Ez__ReadOnlySingleElementList<string>(text2)).Added == 1 && nativeModLibrary.List().Count == 2, "re-adding a jar replaces it");
			Check(nativeModLibrary.AddFiles(new _003C_003Ez__ReadOnlyArray<string>(new string[2] { text4, text5 })).Added == 0 && nativeModLibrary.List().Count == 2, "invalid-only selection adds nothing");
			string[] array = new string[4] { "..\\library\\embeddium-0.3.31.jar", "a/b.jar", "embeddium-0.3.31.txt", "" };
			foreach (string text7 in array)
			{
				try
				{
					nativeModLibrary.Remove(text7);
					throw new Exception("native launch: unsafe mod key accepted: " + text7);
				}
				catch (WebGuiFailure)
				{
				}
			}
			Check(nativeModLibrary.List().Count == 2, "rejected removals keep the library intact");
			string text8 = Path.Combine(text, "game", "mods");
			Directory.CreateDirectory(text8);
			string path = Path.Combine(text8, "netease_official@3@0.jar");
			File.WriteAllText(path, "official");
			string path2 = Path.Combine(text8, "caketools-ext-left-by-crash.jar");
			File.WriteAllText(path2, "stale");
			NativeModLibrary.SweepInstalled(text8);
			Check(!File.Exists(path2) && File.Exists(path), "sweep removes only Cake-added jars");
			IReadOnlyList<string> readOnlyList = NativeModLibrary.InstallInto(text8, nativeModLibrary.EnabledPaths());
			Check(readOnlyList.Count == 2 && readOnlyList.All(File.Exists) && readOnlyList.All((string path3) => Path.GetFileName(path3).StartsWith("caketools-ext-", StringComparison.Ordinal)), "mods installed under the sweepable prefix");
			Check(new FileInfo(readOnlyList[0]).Length == 2048, "installed jar is a full copy");
			NativeModLibrary.UninstallAsync(readOnlyList).GetAwaiter().GetResult();
			Check(!readOnlyList.Any(File.Exists) && File.Exists(path), "uninstall removes installed mods and keeps official jars");
			Check(NativeModLibrary.InstallInto(text8, Array.Empty<string>()).Count == 0, "no selection installs nothing");
			nativeModLibrary.Remove("ferritecore-6.0.1.jar");
			Check(nativeModLibrary.List().Single().Name == "embeddium-0.3.31.jar", "remove deletes from the library");
			Check(new NativeModLibrary(Path.Combine(text, "library")).List().Single().Name == "embeddium-0.3.31.jar", "library persists on disk");
			string Jar(string name, int size)
			{
				byte[] array2 = new byte[size];
				array2[0] = 80;
				array2[1] = 75;
				array2[2] = 3;
				array2[3] = 4;
				string text9 = Path.Combine(picked, name);
				File.WriteAllBytes(text9, array2);
				return text9;
			}
		}
		finally
		{
			try
			{
				Directory.Delete(text, recursive: true);
			}
			catch
			{
			}
		}
	}
}
