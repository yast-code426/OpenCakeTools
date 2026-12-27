using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CakeTools;

internal sealed class LauncherStartupContext
{
	internal required string Java { get; init; }

	internal required string WorkingDirectory { get; init; }

	internal required string RawGameArguments { get; init; }

	internal required string RuntimeDirectory { get; init; }

	internal required string LibraryDirectory { get; init; }

	internal required string ClientJar { get; init; }

	internal required string[] NativeOptions { get; init; }

	internal required string[] GameArguments { get; init; }

	internal required LauncherRoleIdentity Identity { get; init; }

	internal required int LauncherPort { get; init; }

	internal required short ProcessGameId { get; init; }

	internal required int GameType { get; init; }

	internal required LauncherCompatibilityProfile Compatibility { get; init; }

	internal required ProxyTarget Target { get; init; }

	[DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern nint CommandLineToArgvW(string command, out int count);

	[DllImport("kernel32.dll")]
	private static extern nint LocalFree(nint pointer);

	internal static string[] Split(string command)
	{
		int count;
		nint argv = CommandLineToArgvW("java.exe " + command, out count);
		if (argv == IntPtr.Zero)
		{
			throw new AuthFailure("无法解析启动器参数。");
		}
		try
		{
			return (from i in Enumerable.Range(1, count - 1)
				select Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * IntPtr.Size))).ToArray();
		}
		finally
		{
			LocalFree(argv);
		}
	}

	internal static LauncherStartupContext Parse(JsonElement response)
	{
		string raw = response.GetProperty("arguments").GetString();
		string[] args = Split(raw);
		string text = response.GetProperty("accountId").GetString();
		if (!uint.TryParse(text, out var result) || result == 0 || Property("userId") != text)
		{
			throw new AuthFailure("本次启动参数与当前启动器账号不一致。");
		}
		string text2 = Value("--version");
		string b = Value("--fml.mcVersion");
		string forgeVersion = Value("--fml.forgeVersion");
		if (!string.Equals(text2, b, StringComparison.Ordinal))
		{
			throw new AuthFailure("启动器 Minecraft 版本声明不一致。");
		}
		if (!Guid.TryParse(Value("--uuid"), out var result2) && !Guid.TryParseExact(Value("--uuid"), "N", out result2))
		{
			throw new AuthFailure("启动器未提供真实角色 UUID。");
		}
		string text3 = Property("launcherGameId");
		ulong result3;
		int result4 = default(int);
		bool flag = !ulong.TryParse(text3, out result3) || result3 == 0L || !int.TryParse(Property("launcherControlPort"), out result4);
		if (!flag)
		{
			bool flag2 = ((result4 < 1 || result4 > 65535) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			throw new AuthFailure("启动器认证端口或目标游戏无效。");
		}
		string text4 = PropertyJson("--userProperties");
		string text5 = PropertyJson("--userPropertiesEx");
		using (JsonDocument jsonDocument = JsonDocument.Parse(text4))
		{
			using JsonDocument jsonDocument2 = JsonDocument.Parse(text5);
			int @int = jsonDocument.RootElement.GetProperty("launcherport")[0].GetInt32();
			short int2 = jsonDocument.RootElement.GetProperty("gameid")[0].GetInt16();
			int int3 = jsonDocument2.RootElement.GetProperty("GameType").GetInt32();
			LauncherCompatibilityProfile compatibility = LauncherCompatibilityProfile.Select(text2, forgeVersion, int3);
			if ((@int < 1 || @int > 65535) ? true : false)
			{
				throw new AuthFailure("启动器 launcherport 无效。");
			}
			Match match = Regex.Match(raw, "(?:^|\\s)(--username\\s)");
			if (!match.Success)
			{
				throw new AuthFailure("缺少官方游戏参数边界。");
			}
			string fullPath = Path.GetFullPath(Property("runtime_path"));
			string text6 = response.GetProperty("workingDirectory").GetString();
			string text7 = ((!string.IsNullOrWhiteSpace(text6)) ? Path.GetFullPath(text6) : (Directory.GetParent(fullPath)?.Parent?.Parent?.Parent?.FullName ?? throw new AuthFailure("启动器未提供可识别的游戏工作目录。")));
			string fullPath2 = Path.GetFullPath(Property("libraryDirectory"), text7);
			string fullPath3 = Path.GetFullPath(Property("minecraft.client.jar"), text7);
			if (!Directory.Exists(fullPath2) || !File.Exists(fullPath3) || !File.Exists(Path.Combine(fullPath, "api-ms-win-crt-utility-l1-1-1.dll")))
			{
				throw new AuthFailure("本机官方认证运行库或游戏依赖不完整。");
			}
			LauncherStartupContext launcherStartupContext = new LauncherStartupContext();
			launcherStartupContext.Java = response.GetProperty("java").GetString();
			launcherStartupContext.WorkingDirectory = text7;
			launcherStartupContext.RawGameArguments = raw.Substring(match.Groups[1].Index);
			launcherStartupContext.RuntimeDirectory = fullPath;
			launcherStartupContext.LibraryDirectory = fullPath2;
			launcherStartupContext.ClientJar = fullPath3;
			launcherStartupContext.NativeOptions = new string[5] { "launcherControlPort", "launcherGameId", "userId", "Token", "Server" }.Select((string key) => "-D" + key + "=" + Property(key)).ToArray();
			launcherStartupContext.GameArguments = new string[4] { "--userProperties", text4, "--userPropertiesEx", text5 };
			launcherStartupContext.Identity = new LauncherRoleIdentity(text, text3, Value("--username"), result2, response.GetProperty("sessionId").GetString());
			launcherStartupContext.LauncherPort = @int;
			launcherStartupContext.ProcessGameId = int2;
			launcherStartupContext.GameType = int3;
			launcherStartupContext.Compatibility = compatibility;
			launcherStartupContext.Target = new ProxyTarget(Value("--server"), ushort.Parse(Value("--port")));
			return launcherStartupContext;
		}
		string Property(string key)
		{
			string prefix = "-D" + key + "=";
			string[] array = (from value in args
				where value.StartsWith(prefix, StringComparison.Ordinal)
				select value.Substring(prefix.Length)).Distinct().ToArray();
			if (array.Length != 1 || array[0].Length == 0)
			{
				throw new AuthFailure("启动器缺少唯一的 " + key + " 属性。");
			}
			return array[0];
		}
		string PropertyJson(string key)
		{
			string text8 = Value(key);
			try
			{
				using (JsonDocument.Parse(text8))
				{
					return text8;
				}
			}
			catch (JsonException)
			{
				Match match2 = Regex.Match(raw, "(?:^|\\s)" + Regex.Escape(key) + "\\s+(?=\\{)");
				if (!match2.Success)
				{
					throw new AuthFailure("启动器 JSON 参数格式不支持。");
				}
				int num = match2.Index + match2.Length;
				int num2 = 0;
				bool flag3 = false;
				bool flag4 = false;
				for (int i = num; i < raw.Length; i++)
				{
					char c = raw[i];
					if (flag3)
					{
						if (flag4)
						{
							flag4 = false;
						}
						else
						{
							switch (c)
							{
							case '\\':
								flag4 = true;
								break;
							case '"':
								flag3 = false;
								break;
							}
						}
					}
					else
					{
						switch (c)
						{
						case '"':
							flag3 = true;
							break;
						case '{':
							num2++;
							break;
						case '}':
							if (--num2 == 0)
							{
								string text9 = raw;
								int num3 = num;
								string text10 = text9.Substring(num3, i + 1 - num3);
								using (JsonDocument.Parse(text10))
								{
									return text10;
								}
							}
							break;
						}
					}
				}
				throw new AuthFailure("启动器 JSON 参数不完整。");
			}
		}
		string Value(string key)
		{
			(string, int)[] array = (from pair in args.Select((string value, int i) => (value: value, i: i))
				where pair.value == key
				select pair).ToArray();
			if (array.Length != 1 || array[0].Item2 + 1 >= args.Length)
			{
				throw new AuthFailure("启动器缺少唯一的 " + key + " 参数。");
			}
			return args[array[0].Item2 + 1];
		}
	}

	internal static string Quote(string value)
	{
		if (value.Length > 0 && !value.Any((char c2) => char.IsWhiteSpace(c2) || c2 == '"'))
		{
			return value;
		}
		StringBuilder stringBuilder = new StringBuilder("\"");
		int num = 0;
		foreach (char c in value)
		{
			if (c == '\\')
			{
				num++;
				continue;
			}
			stringBuilder.Append('\\', (c == '"') ? (num * 2 + 1) : num);
			stringBuilder.Append(c);
			num = 0;
		}
		return stringBuilder.Append('\\', num * 2).Append('"').ToString();
	}

	internal ProcessStartInfo BuildHost(string hostJar, string argFile)
	{
		string text = Java;
		if (string.Equals(Path.GetFileName(text), "javaw.exe", StringComparison.OrdinalIgnoreCase))
		{
			text = Path.Combine(Path.GetDirectoryName(text), "java.exe");
			if (!File.Exists(text))
			{
				throw new AuthFailure("认证宿主需要同目录下的 java.exe。");
			}
		}
		string path = ((Compatibility.GameVersion == "1.21") ? Path.Combine(LibraryDirectory, "net", "minecraftforge", "fmlloader") : Path.Combine(LibraryDirectory, "net", "neoforged", "fancymodloader", "loader"));
		string text2 = (Directory.Exists(path) ? ((IEnumerable<string>)Directory.GetFiles(path, "*.jar", SearchOption.AllDirectories)) : ((IEnumerable<string>)Array.Empty<string>())).OrderByDescending<string, string>(Path.GetFileName, StringComparer.Ordinal).FirstOrDefault() ?? throw new AuthFailure("官方 loader 缺失。");
		string value = string.Join(';', new string[3] { hostJar, text2, ClientJar }.Concat(Directory.EnumerateFiles(LibraryDirectory, "*.jar", SearchOption.AllDirectories)).Distinct<string>(StringComparer.OrdinalIgnoreCase));
		File.WriteAllLines(argFile, new string[7]
		{
			"-XX:-CreateCoredumpOnCrash",
			"-XX:ErrorFile=NUL",
			ArgQuote("-Druntime_path=" + RuntimeDirectory),
			ArgQuote("-Djava.library.path=" + RuntimeDirectory),
			"-cp",
			ArgQuote(value),
			"LauncherNativeHost"
		}, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		ProcessStartInfo processStartInfo = new ProcessStartInfo(text);
		processStartInfo.WorkingDirectory = WorkingDirectory;
		processStartInfo.Arguments = string.Join(' ', NativeOptions.Select(Quote)) + " " + Quote("@" + argFile) + " " + RawGameArguments;
		return processStartInfo;
		static string ArgQuote(string text3)
		{
			return "\"" + text3.Replace("\\", "/").Replace("\"", "\\\"") + "\"";
		}
	}
}
