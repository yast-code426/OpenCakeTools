using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class NativeGameLaunch
{
	internal sealed record VersionProfile(string JvmArguments, string GameArguments, string ClassPath, string MainClass);

	private struct MemoryStatusEx
	{
		public uint dwLength;

		public uint dwMemoryLoad;

		public ulong ullTotalPhys;

		public ulong ullAvailPhys;

		public ulong ullTotalPageFile;

		public ulong ullAvailPageFile;

		public ulong ullTotalVirtual;

		public ulong ullAvailVirtual;

		public ulong ullAvailExtendedVirtual;
	}

	private const string ModulePath = "libraries\\cpw\\mods\\bootstraplauncher\\1.1.2\\bootstraplauncher-1.1.2.jar;libraries\\cpw\\mods\\securejarhandler\\2.1.10\\securejarhandler-2.1.10.jar;libraries\\org\\ow2\\asm\\asm-commons\\9.7\\asm-commons-9.7.jar;libraries\\org\\ow2\\asm\\asm-util\\9.7\\asm-util-9.7.jar;libraries\\org\\ow2\\asm\\asm-analysis\\9.7\\asm-analysis-9.7.jar;libraries\\org\\ow2\\asm\\asm-tree\\9.7\\asm-tree-9.7.jar;libraries\\org\\ow2\\asm\\asm\\9.7\\asm-9.7.jar;libraries\\net\\minecraftforge\\JarJarFileSystems\\0.3.19\\JarJarFileSystems-0.3.19.jar";

	private const string IgnoreList = "bootstraplauncher,securejarhandler,asm-commons,asm-util,asm-analysis,asm-tree,asm,JarJarFileSystems,client-extra,fmlcore,javafmllanguage,lowcodelanguage,mclanguage,forge-,1.20.jar";

	private const string MainClass = "cpw.mods.bootstraplauncher.BootstrapLauncher";

	private static string CacheFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native", "launch-1.20.txt");

	internal static bool DebugWhiteClient => false;

	internal static NativeGameAssets DiscoverAssets(string? gameDirOverride = null, string? javaOverride = null)
	{
		if (gameDirOverride == null && javaOverride == null)
		{
			NativeGameAssets nativeGameAssets = NativeDependencies.Discover();
			if ((object)nativeGameAssets != null)
			{
				return nativeGameAssets;
			}
		}
		return DiscoverOfficialAssets();
	}

	internal static NativeGameAssets? DiscoverOfficialAssetsForFallback()
	{
		try
		{
			return DiscoverOfficialAssets();
		}
		catch (WebGuiFailure)
		{
			return null;
		}
	}

	private static NativeGameAssets DiscoverOfficialAssets()
	{
		(string, string, string, string) tuple = ReadOfficialLaunchRecord();
		string text = tuple.Item1 ?? ScanForGameDir();
		string text2 = tuple.Item2;
		if (text == null || !Directory.Exists(text))
		{
			throw new WebGuiFailure(NativeDependencies.MissingMessage, 409);
		}
		string text3 = ModernInstallDir(text);
		if (text3 != null)
		{
			return BuildModernAssets(text3, text2);
		}
		string text4 = (Directory.Exists(Path.Combine(text, "versions", "1.20")) ? "1.20" : "1.20.1");
		string path = Path.Combine(text, "versions", text4);
		string text5 = Path.Combine(path, "natives");
		string text6 = Path.Combine(text5, "runtime");
		string text7 = Path.Combine(path, text4 + ".jar");
		if (text2 == null)
		{
			text2 = FindJava(text);
		}
		if (text2 == null || !File.Exists(text2))
		{
			throw new WebGuiFailure("未找到官方 JRE（javaw.exe），请在「布吉岛运行依赖」中点「云下载依赖」自动补全运行时。", 409);
		}
		string classpathRaw = tuple.Item3 ?? ReadCachedLaunch().Classpath ?? DeriveClasspath(text, text4) ?? throw new WebGuiFailure("未能读到官方 1.20.1 启动的类路径，请先用官方启动器启动一次布吉岛后重试，或点「云下载依赖」重新安装。", 409);
		string modulePathRaw = tuple.Item4 ?? ReadCachedLaunch().ModulePath ?? "libraries\\cpw\\mods\\bootstraplauncher\\1.1.2\\bootstraplauncher-1.1.2.jar;libraries\\cpw\\mods\\securejarhandler\\2.1.10\\securejarhandler-2.1.10.jar;libraries\\org\\ow2\\asm\\asm-commons\\9.7\\asm-commons-9.7.jar;libraries\\org\\ow2\\asm\\asm-util\\9.7\\asm-util-9.7.jar;libraries\\org\\ow2\\asm\\asm-analysis\\9.7\\asm-analysis-9.7.jar;libraries\\org\\ow2\\asm\\asm-tree\\9.7\\asm-tree-9.7.jar;libraries\\org\\ow2\\asm\\asm\\9.7\\asm-9.7.jar;libraries\\net\\minecraftforge\\JarJarFileSystems\\0.3.19\\JarJarFileSystems-0.3.19.jar";
		RequireDir(text6, "native 认证运行时 (versions/<ver>/natives/runtime)");
		RequireFile(Path.Combine(text6, "libenvsdk.dll"), "libenvsdk.dll");
		RequireFile(Path.Combine(text6, "SecureEngineSDK64.dll"), "SecureEngineSDK64.dll");
		RequireFile(text7, text4 + ".jar");
		RequireDir(Path.Combine(text, "libraries"), "libraries");
		RequireDir(Path.Combine(text, "mods"), "mods");
		if (!Directory.EnumerateFiles(Path.Combine(text, "mods"), "*@3@0.jar").Any())
		{
			throw new WebGuiFailure("未找到官方 netease_official mod（mods/*@3@0.jar），请用官方启动器补全布吉岛组件，或点「云下载依赖」重新安装。", 409);
		}
		(string, string)? tuple2 = ReadLauncherParameters(text) ?? ReadLauncherParameters(tuple.Item1 ?? "");
		return new NativeGameAssets(text, text4, text2, text5, text6, text7, classpathRaw, modulePathRaw, null, tuple2?.Item1, tuple2?.Item2);
	}

	private static (string? ClientId, string? Xuid)? ReadLauncherParameters(string gameDir)
	{
		try
		{
			if (gameDir.Length == 0)
			{
				return null;
			}
			string[] array = new string[2] { "1.20", "1.20.1" };
			foreach (string text in array)
			{
				string path = Path.Combine(gameDir, "versions", text, text + ".json");
				if (!File.Exists(path))
				{
					continue;
				}
				JsonNode jsonNode;
				try
				{
					jsonNode = JsonNode.Parse(File.ReadAllText(path));
				}
				catch
				{
					continue;
				}
				string text2 = jsonNode?["parameter_arguments"]?.GetValue<string>();
				if (text2 != null)
				{
					string text3 = Between(text2, "--clientId ", " ");
					string text4 = Between(text2, "--xuid ", " ");
					if (!string.IsNullOrWhiteSpace(text3) && !string.IsNullOrWhiteSpace(text4))
					{
						return (text3.Trim(), text4.Trim());
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static (string? GameDir, string? JavaExe, string? Classpath, string? ModulePath) ReadOfficialLaunchRecord()
	{
		try
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Netease", "MCLauncher", "dump");
			if (!Directory.Exists(path))
			{
				return (GameDir: null, JavaExe: null, Classpath: null, ModulePath: null);
			}
			foreach (string item in Directory.EnumerateFiles(path, "metadata.log", SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc))
			{
				JsonNode jsonNode;
				try
				{
					jsonNode = JsonNode.Parse(File.ReadAllText(item));
				}
				catch
				{
					continue;
				}
				string text = jsonNode?["java_path"]?.GetValue<string>();
				string text2 = jsonNode?["java_args"]?.GetValue<string>();
				if (text2 == null || !text2.Contains("runtime_path", StringComparison.Ordinal))
				{
					continue;
				}
				string text3 = Between(text2, "-Druntime_path=\"", "\"");
				if (text3 == null)
				{
					continue;
				}
				string text4 = text3;
				for (int i = 0; i < 4; i++)
				{
					if (text4 == null)
					{
						break;
					}
					text4 = Path.GetDirectoryName(text4);
				}
				if (text4 != null && Directory.Exists(text4))
				{
					string text5 = Between(text2, " -cp ", " -Djava.net.preferIPv6Addresses");
					string text6 = Between(text2, " -p ", " --add-modules");
					if (text5 != null)
					{
						CacheLaunch(text5, text6);
					}
					return (GameDir: text4, JavaExe: File.Exists(text) ? text : null, Classpath: text5, ModulePath: text6);
				}
			}
		}
		catch
		{
		}
		return (GameDir: null, JavaExe: null, Classpath: null, ModulePath: null);
	}

	private static void CacheLaunch(string classpath, string? modulePath)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(CacheFile));
			File.WriteAllText(CacheFile, classpath + "\n" + (modulePath ?? "libraries\\cpw\\mods\\bootstraplauncher\\1.1.2\\bootstraplauncher-1.1.2.jar;libraries\\cpw\\mods\\securejarhandler\\2.1.10\\securejarhandler-2.1.10.jar;libraries\\org\\ow2\\asm\\asm-commons\\9.7\\asm-commons-9.7.jar;libraries\\org\\ow2\\asm\\asm-util\\9.7\\asm-util-9.7.jar;libraries\\org\\ow2\\asm\\asm-analysis\\9.7\\asm-analysis-9.7.jar;libraries\\org\\ow2\\asm\\asm-tree\\9.7\\asm-tree-9.7.jar;libraries\\org\\ow2\\asm\\asm\\9.7\\asm-9.7.jar;libraries\\net\\minecraftforge\\JarJarFileSystems\\0.3.19\\JarJarFileSystems-0.3.19.jar"));
		}
		catch
		{
		}
	}

	private static (string? Classpath, string? ModulePath) ReadCachedLaunch()
	{
		try
		{
			if (!File.Exists(CacheFile))
			{
				return (Classpath: null, ModulePath: null);
			}
			string[] array = File.ReadAllText(CacheFile).Split('\n');
			return (Classpath: (array.Length != 0 && array[0].Length > 0) ? array[0] : null, ModulePath: (array.Length > 1 && array[1].Length > 0) ? array[1] : null);
		}
		catch
		{
			return (Classpath: null, ModulePath: null);
		}
	}

	internal static string? ProbeOfficialRuntimeDir()
	{
		try
		{
			string text = ReadOfficialLaunchRecord().GameDir ?? ScanForGameDir();
			if (text == null || !Directory.Exists(text))
			{
				return null;
			}
			string text2 = ModernInstallDir(text);
			if (text2 != null)
			{
				return CompleteInstall(text2);
			}
			string text3 = (Directory.Exists(Path.Combine(text, "versions", "1.20")) ? "1.20" : "1.20.1");
			string path = Path.Combine(text, "versions", text3);
			string text4 = Path.Combine(path, "natives", "runtime");
			if (!Directory.Exists(text4))
			{
				return null;
			}
			if (!File.Exists(Path.Combine(text4, "libenvsdk.dll")))
			{
				return null;
			}
			if (!File.Exists(Path.Combine(text4, "SecureEngineSDK64.dll")))
			{
				return null;
			}
			if (!File.Exists(Path.Combine(path, text3 + ".jar")))
			{
				return null;
			}
			if (!Directory.Exists(Path.Combine(text, "libraries")))
			{
				return null;
			}
			string path2 = Path.Combine(text, "mods");
			if (!Directory.Exists(path2))
			{
				return null;
			}
			if (!Directory.EnumerateFiles(path2, "*@3@0.jar").Any())
			{
				return null;
			}
			return text;
		}
		catch
		{
			return null;
		}
	}

	private static string? CompleteInstall(string gameDir)
	{
		try
		{
			string path = Path.Combine(gameDir, "versions", "1.21.11");
			string path2 = Path.Combine(path, "natives-windows-x86_64", "runtime");
			if (!File.Exists(Path.Combine(path2, "libenvsdk.dll")))
			{
				return null;
			}
			if (!File.Exists(Path.Combine(path2, "SecureEngineSDK64.dll")))
			{
				return null;
			}
			if (!File.Exists(Path.Combine(path, "1.21.11.jar")))
			{
				return null;
			}
			if (!Directory.Exists(Path.Combine(gameDir, "libraries")))
			{
				return null;
			}
			string path3 = Path.Combine(gameDir, "mods");
			if (!Directory.Exists(path3))
			{
				return null;
			}
			if (!Directory.EnumerateFiles(path3, "*@3@0.jar").Any())
			{
				return null;
			}
			return gameDir;
		}
		catch
		{
			return null;
		}
	}

	internal static string? ModernInstallDir(string gameDir)
	{
		try
		{
			string path = Path.Combine(gameDir, "versions", "1.21.11");
			return (File.Exists(Path.Combine(path, "1.21.11.jar")) && Directory.Exists(Path.Combine(path, "natives-windows-x86_64", "runtime"))) ? gameDir : null;
		}
		catch
		{
			return null;
		}
	}

	internal static string ResolveClientVersion()
	{
		try
		{
			string text = ReadOfficialLaunchRecord().GameDir ?? ScanForGameDir();
			if (text != null && ModernInstallDir(text) != null)
			{
				return "1.21.11";
			}
			string text2 = NativeDependencies.ManagedRoot();
			if (text2 != null && ModernInstallDir(Path.Combine(text2, "game")) != null)
			{
				return "1.21.11";
			}
		}
		catch
		{
		}
		return "1.20.1";
	}

	internal static NativeGameAssets BuildModernAssets(string gameDir, string? recordedJava)
	{
		string text = Path.Combine(gameDir, "versions", "1.21.11");
		string text2 = Path.Combine(text, "natives-windows-x86_64");
		string text3 = Path.Combine(text2, "runtime");
		string text4 = Path.Combine(text, "1.21.11.jar");
		string text5 = ((recordedJava != null && recordedJava.Length > 0 && File.Exists(recordedJava) && JavaMajor(recordedJava) >= 21) ? recordedJava : (FindJava21(Path.Combine(Path.GetDirectoryName(gameDir) ?? gameDir, "jre")) ?? FindJava(gameDir, 21)));
		if (text5 == null || !File.Exists(text5))
		{
			throw new WebGuiFailure("未找到 Java 21+（1.21.11 需要）。请用官方启动器完整下载布吉岛客户端，或在页面中云下载依赖。", 409);
		}
		RequireDir(text3, "native 认证运行时 (versions/1.21.11/natives-windows-x86_64/runtime)");
		RequireFile(Path.Combine(text3, "libenvsdk.dll"), "libenvsdk.dll");
		RequireFile(Path.Combine(text3, "SecureEngineSDK64.dll"), "SecureEngineSDK64.dll");
		RequireFile(text4, "1.21.11.jar");
		RequireDir(Path.Combine(gameDir, "libraries"), "libraries");
		RequireDir(Path.Combine(gameDir, "mods"), "mods");
		if (!Directory.EnumerateFiles(Path.Combine(gameDir, "mods"), "*@3@0.jar").Any())
		{
			throw new WebGuiFailure("未找到官方 netease_official mod（mods/*@3@0.jar），请用官方启动器补全布吉岛组件，或在页面中云下载依赖。", 409);
		}
		string classpathRaw = ReadVersionProfile(text, "1.21.11")?.ClassPath ?? "";
		(string, string)? tuple = ReadLauncherParameters(gameDir) ?? ReadLauncherParameters(ReadOfficialLaunchRecord().GameDir ?? "");
		return new NativeGameAssets(gameDir, "1.21.11", text5, text2, text3, text4, classpathRaw, "", null, tuple?.Item1, tuple?.Item2);
	}

	internal static VersionProfile? ReadVersionProfile(string versionDir, string version)
	{
		try
		{
			string path = Path.Combine(versionDir, version + ".json");
			if (!File.Exists(path))
			{
				return null;
			}
			JsonNode jsonNode;
			try
			{
				jsonNode = JsonNode.Parse(File.ReadAllText(path));
			}
			catch
			{
				return null;
			}
			string text = jsonNode?["jvm_arguments"]?.GetValue<string>() ?? "";
			string gameArguments = jsonNode?["parameter_arguments"]?.GetValue<string>() ?? "";
			string mainClass = jsonNode?["mainClass"]?.GetValue<string>() ?? "";
			string text2 = Between(text, " -cp ", " -D") ?? Between(text, "-cp ", " -D") ?? "";
			if (text.Length == 0)
			{
				return null;
			}
			return new VersionProfile(text, gameArguments, text2.Trim(), mainClass);
		}
		catch
		{
			return null;
		}
	}

	private static string? DeriveClasspath(string gameDir, string version)
	{
		try
		{
			string text = Path.Combine(gameDir, "versions", version);
			string path = Path.Combine(text, version + ".json");
			List<string> list = new List<string> { Path.Combine(text, version + ".jar") };
			list.AddRange(from p in Directory.EnumerateFiles(text, "*.jar")
				where !p.EndsWith(version + ".jar", StringComparison.OrdinalIgnoreCase)
				select p);
			if (File.Exists(path))
			{
				JsonNode jsonNode;
				try
				{
					jsonNode = JsonNode.Parse(File.ReadAllText(path));
				}
				catch
				{
					jsonNode = null;
				}
				if (jsonNode?["libraries"] is JsonArray jsonArray)
				{
					foreach (JsonNode item in jsonArray)
					{
						string text2 = item?["name"]?.GetValue<string>();
						if (!string.IsNullOrWhiteSpace(text2))
						{
							string text3 = Path.Combine(gameDir, "libraries", text2.Replace('/', Path.DirectorySeparatorChar));
							if (File.Exists(text3) && !list.Contains(text3))
							{
								list.Add(text3);
							}
						}
					}
				}
			}
			if (list.Count <= 1)
			{
				foreach (string item2 in Directory.EnumerateFiles(Path.Combine(gameDir, "libraries"), "*.jar", SearchOption.AllDirectories))
				{
					if (!list.Contains(item2))
					{
						list.Add(item2);
					}
				}
			}
			return string.Join(';', list.Where(File.Exists));
		}
		catch
		{
			return null;
		}
	}

	private static string? ScanForGameDir()
	{
		DriveInfo[] drives = DriveInfo.GetDrives();
		foreach (DriveInfo driveInfo in drives)
		{
			if (!driveInfo.IsReady)
			{
				continue;
			}
			string[] array = new string[2]
			{
				Path.Combine(driveInfo.RootDirectory.FullName, "MCLDownload", "Game", ".minecraft"),
				Path.Combine(driveInfo.RootDirectory.FullName, "Netease", "MCLDownload", "Game", ".minecraft")
			};
			foreach (string text in array)
			{
				if (ModernInstallDir(text) != null)
				{
					return text;
				}
				if (Directory.Exists(Path.Combine(text, "versions", "1.20", "natives", "runtime")))
				{
					return text;
				}
			}
		}
		return null;
	}

	private static int JavaMajor(string path)
	{
		Match match = Regex.Match(path, "(?:jdk|jre|temurin|java)[-_]?(\\d{2})", RegexOptions.IgnoreCase);
		if (!match.Success || !int.TryParse(match.Groups[1].Value, out var result))
		{
			return 0;
		}
		return result;
	}

	internal static string? FindJava21(string root)
	{
		try
		{
			if (!Directory.Exists(root))
			{
				return null;
			}
			string result = null;
			int num = 20;
			foreach (string item in Directory.EnumerateFiles(root, "javaw.exe", SearchOption.AllDirectories))
			{
				int num2 = JavaMajor(item);
				if (num2 >= 21 && num2 > num)
				{
					result = item;
					num = num2;
				}
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	private static string? FindJava(string gameDir, int minimumMajor = 17)
	{
		string directoryName = Path.GetDirectoryName(Path.GetDirectoryName(gameDir));
		string text = null;
		int num = -1;
		List<string> list = new List<string>();
		if (directoryName != null)
		{
			list.Add(Path.Combine(directoryName, "jre"));
		}
		foreach (string item in new string[2]
		{
			directoryName,
			Path.GetDirectoryName(directoryName)
		}.Where((string d) => d != null).Cast<string>())
		{
			list.Add(Path.Combine(item, "ext"));
		}
		foreach (string item2 in list.Where(Directory.Exists))
		{
			foreach (string item3 in Directory.EnumerateFiles(item2, "javaw.exe", SearchOption.AllDirectories))
			{
				int num2 = JavaMajor(item3);
				if (num2 >= minimumMajor && num2 > num)
				{
					text = item3;
					num = num2;
				}
				else if (text == null && num2 == 0 && item3.Contains("jre", StringComparison.OrdinalIgnoreCase))
				{
					text = item3;
					num = 0;
				}
			}
		}
		return text;
	}

	private static string? Between(string value, string start, string end)
	{
		int num = value.IndexOf(start, StringComparison.Ordinal);
		if (num < 0)
		{
			return null;
		}
		num += start.Length;
		int num2 = value.IndexOf(end, num, StringComparison.Ordinal);
		if (num2 >= 0)
		{
			int num3 = num;
			return value.Substring(num3, num2 - num3);
		}
		return null;
	}

	private static void RequireDir(string path, string what)
	{
		if (!Directory.Exists(path))
		{
			throw new WebGuiFailure("官方游戏缺少 " + what + "，请用官方启动器补全后重试。", 409);
		}
	}

	private static void RequireFile(string path, string what)
	{
		if (!File.Exists(path))
		{
			throw new WebGuiFailure("官方游戏缺少 " + what + "，请用官方启动器补全后重试。", 409);
		}
	}

	internal static string? ReadGameTokenOverride()
	{
		try
		{
			string text = Environment.GetEnvironmentVariable("CAKE_NATIVE_GAME_TOKEN");
			if (string.IsNullOrWhiteSpace(text))
			{
				string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native", "game-token.txt");
				if (!File.Exists(path))
				{
					return null;
				}
				text = File.ReadAllText(path);
			}
			text = text.Trim();
			return (text.Length == 64 && text.All(Uri.IsHexDigit)) ? text : null;
		}
		catch
		{
			return null;
		}
	}

	internal static string DeriveFilterKey(string token)
	{
		byte[] array = SHA256.HashData(Encoding.UTF8.GetBytes("CakeTools.filterkey:" + token));
		char[] array2 = new char[32];
		for (int i = 0; i < 32; i++)
		{
			array2[i] = (char)(97 + array[i] % 26);
		}
		return new string(array2);
	}

	internal static byte[] EncryptFilter(byte[] plaintext, string filterKey)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(filterKey);
		if (bytes.Length != 32)
		{
			throw new ArgumentException("filterkey must be 32 bytes.");
		}
		using Aes aes = Aes.Create();
		aes.Key = bytes[..16];
		return aes.EncryptCbc(plaintext, bytes[16..]);
	}

	internal static byte[] DecryptFilter(byte[] data, string filterKey)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(filterKey);
		using Aes aes = Aes.Create();
		aes.Key = bytes[..16];
		return aes.DecryptCbc(data, bytes[16..]);
	}

	internal static string WriteFilterFiles(string filterKey, string? instanceDirectory = null)
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Netease", "MCLauncher", "config", "fltmp");
		Directory.CreateDirectory(text);
		byte[] array = EncryptFilter(Encoding.UTF8.GetBytes(string.Empty), filterKey);
		string s = Convert.ToHexString(MD5.HashData(array)).ToLowerInvariant();
		byte[] bytes = EncryptFilter(Encoding.UTF8.GetBytes(s), filterKey);
		File.WriteAllBytes(Path.Combine(text, "GAME_LIB.txt"), array);
		File.WriteAllBytes(Path.Combine(text, "gamelib.txt"), bytes);
		return text;
	}

	internal static string WriteJvmHostsFile(string hostname, int port)
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native");
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "jvm-hosts.txt");
		File.WriteAllText(text2, "127.0.0.1 " + hostname + "\n");
		return text2;
	}

	internal static int EstimateServerTimeDelta(PlatformSession session)
	{
		try
		{
			using HttpClient httpClient = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(5.0)
			};
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Head, session.ApiGateway);
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			using HttpResponseMessage httpResponseMessage = httpClient.Send(request);
			TimeSpan timeSpan = DateTimeOffset.UtcNow - utcNow;
			DateTimeOffset? date = httpResponseMessage.Headers.Date;
			if (date.HasValue)
			{
				DateTimeOffset valueOrDefault = date.GetValueOrDefault();
				DateTimeOffset dateTimeOffset = utcNow + timeSpan / 2.0;
				return (int)Math.Round((valueOrDefault - dateTimeOffset).TotalSeconds);
			}
		}
		catch
		{
		}
		return 0;
	}

	internal static string ResolveNativeExtractDir(string gameDir)
	{
		string path = Path.Combine(gameDir, "bin");
		if (Directory.Exists(path))
		{
			foreach (string item in Directory.EnumerateDirectories(path))
			{
				string fileName = Path.GetFileName(item);
				if (fileName.Length == 40 && fileName.All(Uri.IsHexDigit))
				{
					return "bin\\" + fileName;
				}
			}
		}
		byte[] inArray = SHA256.HashData(Encoding.UTF8.GetBytes("lwjgl-extract:" + gameDir));
		return "bin\\" + Convert.ToHexString(inArray).Substring(0, 40).ToLowerInvariant();
	}

	internal static string WriteQuickPlayFile(string gameDir, string server, int port)
	{
		string text = Path.Combine(gameDir, "quickPlay", "java");
		Directory.CreateDirectory(text);
		string text2 = "1717576855170.json";
		string path = Path.Combine(text, text2);
		string contents = "{\"type\":\"multiplayer\",\"id\":\"" + server + ":" + port + "\"}";
		File.WriteAllText(path, contents);
		return "quickPlay\\java\\" + text2;
	}

	internal static string BuildCommandLine(NativeGameAssets a, NativeLaunchParams p, bool shadow = false, int? localPort = null, string? quickPlayOverride = null, string serverHost = "pc.bjdmc.net", int serverPort = 25565)
	{
		int num = localPort ?? (shadow ? 25566 : 25565);
		string classpathRaw = a.ClasspathRaw;
		string text = ResolveNativeExtractDir(a.WorkingDir ?? a.GameDir);
		StringBuilder sb = new StringBuilder();
		Q("-Djava.library.path", a.NativesDir);
		Q("-Druntime_path", a.RuntimeDir);
		Raw("-DlauncherControlPort=" + p.LauncherControlPort.ToString(CultureInfo.InvariantCulture));
		Raw("-DlauncherGameId=" + p.RealGameId);
		Raw("-DuserId=" + p.UserId.ToString(CultureInfo.InvariantCulture));
		Raw("-DToken=" + p.Token);
		Raw("-DServer=RELEASE");
		if (!string.IsNullOrWhiteSpace(p.JavaAgentJar))
		{
			Raw("-javaagent:\"" + p.JavaAgentJar + (string.IsNullOrWhiteSpace(p.JavaAgentArgs) ? "" : ("=" + p.JavaAgentArgs)) + "\"");
		}
		if (!string.IsNullOrWhiteSpace(p.HostsFile))
		{
			Raw("-Djdk.net.hosts.file=\"" + p.HostsFile + "\"");
		}
		Raw("-Xmx" + (shadow ? 2048 : MaxHeapMegabytes()) + "M");
		Raw("-Xmn128M");
		Raw("-XX:HeapDumpPath=MojangTricksIntelDriversForPerformance_javaw.exe_minecraft.exe.heapdump");
		Raw("-Xss1M");
		Raw("-Djava.library.path=" + text);
		Raw("-Djna.tmpdir=" + text);
		Raw("-Dorg.lwjgl.system.SharedLibraryExtractPath=" + text);
		Raw("-Dio.netty.native.workdir=" + text);
		Raw("-Dminecraft.launcher.brand=minecraft-launcher");
		Raw("-Dminecraft.launcher.version=2.25.4");
		Raw("-cp");
		Raw(classpathRaw);
		Raw("-Djava.net.preferIPv6Addresses=system");
		Raw("-DignoreList=bootstraplauncher,securejarhandler,asm-commons,asm-util,asm-analysis,asm-tree,asm,JarJarFileSystems,client-extra,fmlcore,javafmllanguage,lowcodelanguage,mclanguage,forge-,1.20.jar");
		Raw("-DmergeModules=jna-5.10.0.jar,jna-platform-5.10.0.jar");
		Raw("-DlibraryDirectory=libraries");
		Raw("-p");
		Raw(a.ModulePathRaw.Replace('\\', '/'));
		Raw("--add-modules");
		Raw("ALL-MODULE-PATH");
		Raw("--add-opens");
		Raw("java.base/java.util.jar=cpw.mods.securejarhandler");
		Raw("--add-opens");
		Raw("java.base/java.lang.invoke=cpw.mods.securejarhandler");
		Raw("--add-exports");
		Raw("java.base/sun.security.util=cpw.mods.securejarhandler");
		Raw("--add-exports");
		Raw("jdk.naming.dns/com.sun.jndi.dns=java.naming");
		Raw("-XX:+UnlockExperimentalVMOptions");
		Raw("-XX:+UseG1GC");
		Raw("-XX:G1NewSizePercent=20");
		Raw("-XX:G1ReservePercent=20");
		Raw("-XX:MaxGCPauseMillis=50");
		Raw("-XX:G1HeapRegionSize=32M");
		Raw("cpw.mods.bootstraplauncher.BootstrapLauncher");
		Raw("--username");
		Raw(QuoteIfNeeded(p.RoleName));
		Raw("--version");
		Raw(a.Version);
		Raw("--gameDir");
		Raw(".");
		Raw("--assetsDir");
		Raw("assets");
		Raw("--assetIndex");
		Raw("5");
		Raw("--uuid");
		Raw(p.RoleUuid);
		Raw("--accessToken");
		Raw("0");
		if (!string.IsNullOrEmpty(a.ClientId))
		{
			Raw("--clientId");
			Raw(a.ClientId);
		}
		if (!string.IsNullOrEmpty(a.Xuid))
		{
			Raw("--xuid");
			Raw(a.Xuid);
		}
		Raw("--userType");
		Raw("msa");
		Raw("--versionType");
		Raw("release");
		if (quickPlayOverride != null)
		{
			Raw("--quickPlayPath");
			Raw(quickPlayOverride);
		}
		Raw("--launchTarget");
		Raw("forgeclient");
		Raw("--fml.forgeVersion");
		Raw("47.3.0");
		Raw("--fml.mcVersion");
		Raw("1.20.1");
		Raw("--fml.forgeGroup");
		Raw("net.minecraftforge");
		Raw("--fml.mcpVersion");
		Raw("20230612.114412");
		Raw("--userProperties");
		Raw(QuoteJson(UserProperties(p)));
		Raw("--userPropertiesEx");
		Raw(UserPropertiesExRaw(p.TimeDelta));
		string obj = (string.IsNullOrWhiteSpace(serverHost) ? "127.0.0.1" : serverHost);
		int num2 = ((serverPort > 0) ? serverPort : num);
		Raw("--quickPlayMultiplayer");
		Raw(obj + ":" + num2.ToString(CultureInfo.InvariantCulture));
		Raw("--server");
		Raw(obj);
		Raw("--port");
		Raw(num2.ToString(CultureInfo.InvariantCulture));
		return sb.ToString();
		void Q(string flag, string value)
		{
			Raw(flag + "=\"" + value + "\"");
		}
		void Raw(string s)
		{
			if (sb.Length > 0)
			{
				sb.Append(' ');
			}
			sb.Append(s);
		}
	}

	internal static string BuildModernCommandLine(NativeGameAssets a, NativeLaunchParams p, string serverHost, int serverPort)
	{
		VersionProfile? obj = ReadVersionProfile(Path.Combine(a.GameDir, "versions", a.Version), a.Version) ?? throw new WebGuiFailure($"未找到 {a.Version} 版本清单（versions/{a.Version}/{a.Version}.json），请用官方启动器补全客户端。", 409);
		StringBuilder sb = new StringBuilder();
		Raw("-Druntime_path=\"" + a.RuntimeDir + "\"");
		Raw("-DlauncherControlPort=" + p.LauncherControlPort.ToString(CultureInfo.InvariantCulture));
		Raw("-DlauncherGameId=" + p.RealGameId);
		Raw("-DuserId=" + p.UserId.ToString(CultureInfo.InvariantCulture));
		Raw("-DToken=" + p.Token);
		Raw("-DServer=RELEASE");
		if (!string.IsNullOrWhiteSpace(p.JavaAgentJar))
		{
			Raw("-javaagent:\"" + p.JavaAgentJar + (string.IsNullOrWhiteSpace(p.JavaAgentArgs) ? "" : ("=" + p.JavaAgentArgs)) + "\"");
		}
		if (!string.IsNullOrWhiteSpace(p.HostsFile))
		{
			Raw("-Djdk.net.hosts.file=\"" + p.HostsFile + "\"");
		}
		Raw("-Xmx" + MaxHeapMegabytes().ToString(CultureInfo.InvariantCulture) + "M");
		Raw(obj.JvmArguments);
		string text = (string.IsNullOrWhiteSpace(serverHost) ? "127.0.0.1" : serverHost);
		int num = ((serverPort > 0) ? serverPort : 25565);
		string text2 = SubstituteModern(obj.GameArguments, a, p);
		if (text2.Length > 0)
		{
			Raw(text2);
		}
		Raw("--userProperties");
		Raw(QuoteJson(UserProperties(p)));
		Raw("--userPropertiesEx");
		Raw(UserPropertiesExRaw(p.TimeDelta));
		Raw("--quickPlayMultiplayer");
		Raw(text + ":" + num.ToString(CultureInfo.InvariantCulture));
		return sb.ToString();
		void Raw(string s)
		{
			if (sb.Length > 0)
			{
				sb.Append(' ');
			}
			sb.Append(s);
		}
	}

	private static string SubstituteModern(string template, NativeGameAssets a, NativeLaunchParams p)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			["auth_player_name"] = p.RoleName,
			["auth_uuid"] = p.RoleUuid,
			["auth_access_token"] = "0",
			["auth_session"] = "0",
			["auth_xuid"] = a.Xuid ?? "",
			["clientid"] = a.ClientId ?? "",
			["version_name"] = a.Version,
			["game_directory"] = ".",
			["assets_root"] = "assets",
			["user_type"] = "msa",
			["version_type"] = "release",
			["resolution_width"] = "1280",
			["resolution_height"] = "720"
		};
		StringBuilder stringBuilder = new StringBuilder(template.Length + 128);
		int num = 0;
		while (num < template.Length)
		{
			int num2 = template.IndexOf("${", num, StringComparison.Ordinal);
			if (num2 < 0)
			{
				stringBuilder.Append(template, num, template.Length - num);
				break;
			}
			int num3 = template.IndexOf('}', num2 + 2);
			if (num3 < 0)
			{
				stringBuilder.Append(template, num, template.Length - num);
				break;
			}
			stringBuilder.Append(template, num, num2 - num);
			int num4 = num2 + 2;
			string key = template.Substring(num4, num3 - num4);
			if (dictionary.TryGetValue(key, out var value))
			{
				stringBuilder.Append(value);
			}
			num = num3 + 1;
		}
		return stringBuilder.ToString().Trim();
	}

	internal static string UserProperties(NativeLaunchParams p)
	{
		JsonObject jsonObject = new JsonObject();
		jsonObject["uid"] = new JsonArray(new JsonNode[2] { p.UserId, 0 });
		jsonObject["gameid"] = new JsonArray(new JsonNode[2] { 1, 0 });
		jsonObject["launcherport"] = new JsonArray(new JsonNode[2] { p.ModSocketPort, 0 });
		jsonObject["filterkey"] = new JsonArray(p.FilterKey, "0");
		jsonObject["filterpath"] = new JsonArray(p.FilterPath, "0");
		jsonObject["timedelta"] = new JsonArray(new JsonNode[2] { p.TimeDelta, 0 });
		jsonObject["launchversion"] = new JsonArray("1.15.34.21425", "0");
		return jsonObject.ToJsonString();
	}

	internal static string UserPropertiesExRaw(int timeDelta = 0)
	{
		return "{GameType:2,isFilter:true,channel:a50_sdk_cn,timedelta:" + timeDelta + ",launcherVersion:1.15.34.21425}";
	}

	internal static string UserPropertiesEx(int timeDelta = 0)
	{
		return new JsonObject
		{
			["GameType"] = 2,
			["isFilter"] = true,
			["channel"] = "a50_sdk_cn",
			["timedelta"] = timeDelta,
			["launcherVersion"] = "1.15.34.21425"
		}.ToJsonString();
	}

	private static string QuoteJson(string json)
	{
		return "\"" + json.Replace("\"", "\\\"") + "\"";
	}

	private static string QuoteIfNeeded(string value)
	{
		if (!value.Any(char.IsWhiteSpace))
		{
			return value;
		}
		return "\"" + value.Replace("\"", "\\\"") + "\"";
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

	private static int MaxHeapMegabytes()
	{
		try
		{
			MemoryStatusEx buffer = new MemoryStatusEx
			{
				dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>()
			};
			if (GlobalMemoryStatusEx(ref buffer))
			{
				return Math.Clamp((int)(buffer.ullTotalPhys / 1048576 / 2), 4096, 8192);
			}
		}
		catch
		{
		}
		return 4096;
	}

	internal static (string GameToken, string InnerToken, bool AlreadyWrapped) ResolveLaunchTokens(string sessionToken, string? overrideToken)
	{
		if (LaunchToken.TryUnwrap(sessionToken, out string userToken))
		{
			return (GameToken: sessionToken, InnerToken: userToken, AlreadyWrapped: true);
		}
		if (!string.IsNullOrWhiteSpace(sessionToken))
		{
			return (GameToken: LaunchToken.Encrypt(sessionToken), InnerToken: sessionToken, AlreadyWrapped: false);
		}
		if (LaunchToken.TryUnwrap(overrideToken, out string userToken2))
		{
			return (GameToken: overrideToken, InnerToken: userToken2, AlreadyWrapped: true);
		}
		return (GameToken: LaunchToken.Encrypt(overrideToken ?? ""), InnerToken: overrideToken ?? "", AlreadyWrapped: false);
	}

	internal static async Task<NativeLaunchHandle> LaunchAsync(PlatformSession session, GameRole role, Action<string> progress, CancellationToken token, bool shadow = false, IReadOnlyList<string>? extraMods = null, int localPort = 25565, string? javaAgentJar = null, string? javaAgentArgs = null, string? hostsFile = null)
	{
		if (role.GameId != "4661334467366178884")
		{
			throw new WebGuiFailure("native 启动模式当前仅适配布吉岛（pc.bjdmc.net）。", 409);
		}
		if (!uint.TryParse(session.UserId, out var result))
		{
			throw new WebGuiFailure("平台账号 ID 超出 native 身份范围。", 409);
		}
		if (string.IsNullOrEmpty(session.Token))
		{
			throw new WebGuiFailure("缺少平台会话令牌，请重新登录。", 409);
		}
		(string, string, bool) tuple = ResolveLaunchTokens(session.Token, ReadGameTokenOverride());
		var (text, text2, _) = tuple;
		progress("正在校验官方游戏运行时与 mod…");
		NativeGameAssets assets = DiscoverAssets();
		string filterKey = DeriveFilterKey(session.Token);
		string filterPath = WriteFilterFiles(filterKey);
		string roleUuid = new NativeUidCipher().EncodeRoleProfileCandidate(role.Name, result).ToString("N").ToUpperInvariant();
		assets = assets with
		{
			WorkingDir = assets.GameDir
		};
		string controlLog = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native", "logs", "control-auth.log");
		NativeModSocketServer socket = new NativeModSocketServer
		{
			Token = text,
			ServerHost = "pc.bjdmc.net",
			ServerPort = 25565,
			ServerName = "bjd",
			Trace = delegate(string message)
			{
				try
				{
					Directory.CreateDirectory(Path.GetDirectoryName(controlLog));
					using StreamWriter streamWriter2 = new StreamWriter(controlLog, append: true, Encoding.UTF8);
					streamWriter2.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
				}
				catch
				{
				}
			}
		};
		socket.Start();
		LauncherControlServer controlServer = new LauncherControlServer(progress, controlLog);
		int port = controlServer.Port;
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(controlLog));
			using StreamWriter streamWriter = new StreamWriter(controlLog, append: true, Encoding.UTF8);
			streamWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] [auth] tokenSource={(tuple.Item3 ? "already-wrapped" : "wrapped-locally")} sessionLen={session.Token.Length} gameTokenLen={text.Length} innerLen={text2.Length} controlPort={port} modPort={socket.Port}");
		}
		catch
		{
		}
		int timeDelta = EstimateServerTimeDelta(session);
		NativeLaunchParams p = new NativeLaunchParams(role.Name, roleUuid, result, text, role.GameId, port, socket.Port, filterKey, filterPath, timeDelta, javaAgentJar, javaAgentArgs, hostsFile);
		string path = Path.Combine(assets.GameDir, ResolveNativeExtractDir(assets.GameDir));
		if (assets.Version != "1.21.11")
		{
			Directory.CreateDirectory(path);
		}
		string text3 = "pc.bjdmc.net";
		int num = 25565;
		string quickPlayOverride = WriteQuickPlayFile(assets.GameDir, text3, num);
		string text4 = ((assets.Version == "1.21.11") ? BuildModernCommandLine(assets, p, text3, num) : BuildCommandLine(assets, p, shadow, localPort, quickPlayOverride, text3, num));
		progress("完整启动项：" + text4);
		try
		{
			string path2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native", "launch-cmdline-" + assets.Version + ".txt");
			Directory.CreateDirectory(Path.GetDirectoryName(path2));
			File.WriteAllText(path2, "clientId=" + (assets.ClientId ?? "<missing>") + Environment.NewLine + "xuid=" + (assets.Xuid ?? "<missing>") + Environment.NewLine + text4 + Environment.NewLine);
		}
		catch
		{
		}
		IReadOnlyList<string> installed = Array.Empty<string>();
		string gameModsDir = Path.Combine(assets.GameDir, "mods");
		if (!shadow && extraMods != null && extraMods.Count > 0)
		{
			progress($"正在附加 {extraMods.Count} 个自选 mod…");
			try
			{
				installed = NativeModLibrary.InstallInto(gameModsDir, extraMods);
			}
			catch
			{
				NativeModLibrary.SweepInstalled(gameModsDir);
				await socket.DisposeAsync();
				await controlServer.DisposeAsync();
				throw new WebGuiFailure("附加 mod 失败，请确认游戏 mods 目录可写，且 mod 文件未被占用。", 409);
			}
		}
		progress("正在启动白端（官方 native 运行时），连接原始服务器地址…");
		ProcessStartInfo startInfo = new ProcessStartInfo(assets.JavaExe)
		{
			Arguments = text4,
			WorkingDirectory = assets.GameDir,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		Process process;
		try
		{
			process = Process.Start(startInfo) ?? throw new WebGuiFailure("无法启动游戏进程。", 409);
		}
		catch (WebGuiFailure)
		{
			await NativeModLibrary.UninstallAsync(installed);
			await socket.DisposeAsync();
			await controlServer.DisposeAsync();
			throw;
		}
		catch (Exception ex)
		{
			await NativeModLibrary.UninstallAsync(installed);
			await socket.DisposeAsync();
			await controlServer.DisposeAsync();
			throw new WebGuiFailure("启动游戏失败：" + ex.Message, 409);
		}
		DateTime startedAt = DateTime.Now;
		string text5 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native", "logs");
		try
		{
			Directory.CreateDirectory(text5);
		}
		catch
		{
		}
		string whiteLogPath = Path.Combine(text5, "white-" + startedAt.ToString("yyyyMMdd-HHmmss") + ".log");
		Queue<string> recentOutput = new Queue<string>();
		object outputLock = new object();
		StreamWriter logWriter = null;
		try
		{
			logWriter = new StreamWriter(whiteLogPath, append: false, Encoding.UTF8)
			{
				AutoFlush = true
			};
		}
		catch
		{
		}
		process.OutputDataReceived += delegate(object _, DataReceivedEventArgs e)
		{
			CaptureOutput(e.Data);
		};
		process.ErrorDataReceived += delegate(object _, DataReceivedEventArgs e)
		{
			CaptureOutput(e.Data);
		};
		try
		{
			process.BeginOutputReadLine();
			process.BeginErrorReadLine();
		}
		catch
		{
		}
		int observedExit = int.MinValue;
		try
		{
			process.EnableRaisingEvents = true;
			process.Exited += delegate
			{
				try
				{
					observedExit = process.ExitCode;
				}
				catch
				{
				}
			};
		}
		catch
		{
		}
		Task.Run(async delegate
		{
			try
			{
				await process.WaitForExitAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
				return;
			}
			string[] source;
			lock (outputLock)
			{
				source = recentOutput.ToArray();
			}
			int num2 = observedExit;
			if (num2 == int.MinValue)
			{
				try
				{
					num2 = process.ExitCode;
				}
				catch
				{
					num2 = -1;
				}
			}
			StringBuilder stringBuilder = new StringBuilder();
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(17, 2, stringBuilder2);
			handler.AppendLiteral("白端已退出：退出码 ");
			handler.AppendFormatted(num2);
			handler.AppendLiteral("，运行 ");
			handler.AppendFormatted((DateTime.Now - startedAt).TotalSeconds, "0.0");
			handler.AppendLiteral(" 秒。");
			stringBuilder2.Append(ref handler);
			string text6 = DescribeClientCrash(assets.GameDir, startedAt);
			if (text6.Length > 0)
			{
				stringBuilder.Append(' ').Append(text6);
			}
			stringBuilder.Append(" 日志：").Append(whiteLogPath).Append('。');
			string[] array = source.Where((string line) => !string.IsNullOrWhiteSpace(line)).TakeLast(4).ToArray();
			if (array.Length != 0)
			{
				stringBuilder.Append(" 最后输出：").Append(string.Join(" | ", array).Replace('\n', ' '));
			}
			try
			{
				logWriter?.Dispose();
			}
			catch
			{
			}
			progress(stringBuilder.ToString());
		});
		CancellationTokenSource traceStop = new CancellationTokenSource();
		Task.Run(() => TraceTcpConnectionsAsync(process.Id, controlLog, traceStop.Token));
		try
		{
			token.ThrowIfCancellationRequested();
			string windowKeyword = "Minecraft";
			progress("游戏进程已创建，正在继续准备本地连接…");
			return new NativeLaunchHandle(process, socket, controlServer, windowKeyword, installed, null, traceStop);
		}
		catch
		{
			try
			{
				traceStop.Cancel();
			}
			catch
			{
			}
			try
			{
				process.Kill(entireProcessTree: true);
				using CancellationTokenSource cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
				await process.WaitForExitAsync(cleanup.Token);
			}
			catch
			{
			}
			process.Dispose();
			await socket.DisposeAsync();
			await controlServer.DisposeAsync();
			throw;
		}
		void CaptureOutput(string? line)
		{
			if (line == null)
			{
				return;
			}
			lock (outputLock)
			{
				recentOutput.Enqueue(line);
				while (recentOutput.Count > 120)
				{
					recentOutput.Dequeue();
				}
				try
				{
					logWriter?.WriteLine(line);
				}
				catch
				{
				}
			}
		}
	}

	private static async Task TraceTcpConnectionsAsync(int gamePid, string logPath, CancellationToken stop)
	{
		if (gamePid <= 0)
		{
			return;
		}
		string pidText = gamePid.ToString(CultureInfo.InvariantCulture);
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		while (!stop.IsCancellationRequested)
		{
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo("netstat")
				{
					UseShellExecute = false,
					CreateNoWindow = true,
					RedirectStandardOutput = true,
					RedirectStandardError = true
				};
				processStartInfo.ArgumentList.Add("-ano");
				using Process process = Process.Start(processStartInfo);
				if (process != null)
				{
					string obj = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(continueOnCapturedContext: false);
					process.WaitForExit(4000);
					string[] array = obj.Split('\n');
					for (int i = 0; i < array.Length; i++)
					{
						string text = array[i].Trim();
						if (!text.StartsWith("TCP", StringComparison.Ordinal))
						{
							continue;
						}
						string[] array2 = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
						if (array2.Length >= 5 && !(array2[^1] != pidText))
						{
							string item = array2[1] + ">" + array2[2] + " " + array2[3];
							if (seen.Add(item))
							{
								AppendDiagnostics(logPath, "[tcp] " + text);
							}
						}
					}
				}
			}
			catch
			{
			}
			try
			{
				await Task.Delay(250, stop).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
				break;
			}
		}
	}

	private static void AppendDiagnostics(string logPath, string text)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(logPath));
			using StreamWriter streamWriter = new StreamWriter(logPath, append: true, Encoding.UTF8);
			streamWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {text}");
		}
		catch
		{
		}
	}

	private static string DescribeClientCrash(string gameDir, DateTime since)
	{
		try
		{
			if (Directory.Exists(gameDir))
			{
				FileInfo fileInfo = (from path in Directory.GetFiles(gameDir, "hs_err_pid*.log")
					select new FileInfo(path) into file
					where file.LastWriteTime >= since.AddSeconds(-1.0)
					orderby file.LastWriteTime descending
					select file).FirstOrDefault();
				if (fileInfo != null)
				{
					return "JVM 崩溃日志：" + fileInfo.FullName + "。";
				}
			}
		}
		catch
		{
		}
		try
		{
			string text = since.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
			using Process process = Process.Start(new ProcessStartInfo("wevtutil")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				ArgumentList = 
				{
					"qe",
					"Application",
					"/q:*[System[(EventID=1000) and TimeCreated[@SystemTime>='" + text + "']]]",
					"/c:4",
					"/rd:true",
					"/f:text"
				}
			});
			if (process == null)
			{
				return string.Empty;
			}
			string input = process.StandardOutput.ReadToEnd();
			process.WaitForExit(3000);
			Match match = Regex.Match(input, "(?:错误应用程序名称|Faulting application name)[:：]\\s*([^,\\r\\n]+)");
			Match match2 = Regex.Match(input, "(?:错误模块名称|Faulting module name)[:：]\\s*([^,\\r\\n]+)");
			if (match2.Success && (!match.Success || match.Groups[1].Value.Contains("java", StringComparison.OrdinalIgnoreCase)))
			{
				return "崩溃模块：" + match2.Groups[1].Value.Trim() + "。";
			}
		}
		catch
		{
		}
		return string.Empty;
	}

	internal static bool ForceKillProcessTree(int pid)
	{
		if (pid <= 0)
		{
			return false;
		}
		try
		{
			using Process process = Process.GetProcessById(pid);
			process.Kill(entireProcessTree: true);
			return true;
		}
		catch (ArgumentException)
		{
			return false;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
		catch
		{
			return false;
		}
	}

	internal static int FreeTcpPort()
	{
		TcpListener tcpListener = new TcpListener(IPAddress.Loopback, 0);
		tcpListener.Start();
		try
		{
			return ((IPEndPoint)tcpListener.LocalEndpoint).Port;
		}
		finally
		{
			tcpListener.Stop();
		}
	}
}
