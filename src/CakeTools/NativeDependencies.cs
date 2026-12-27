using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class NativeDependencies
{
	internal const string PackageSha256 = "7B5133DEA3F5C77A436ABD8741CA27480F77C3F121917C7E41D7372FF2141295";

	internal const string PackageFileHint = "bjd_depends.zip";

	internal const string GroupHint = "宝马岛依赖文件";

	internal const long MaxArchiveBytes = 2147483648L;

	internal const long MaxExtractedBytes = 4294967296L;

	private const int MaxEntries = 20000;

	private static readonly string[] ManagedEntries = new string[4] { "bjd-runtime.json", "game", "jre", ".bjd-source.json" };

	internal static string StateRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native");

	internal static string SettingsFile => Path.Combine(StateRoot, "dependency-target.json");

	internal static string LegacyRoot => Path.Combine(StateRoot, "dependencies");

	internal static string InstallRoot
	{
		get
		{
			string text = ReadInstallRoot();
			if (text != null)
			{
				return text;
			}
			if (File.Exists(Path.Combine(LegacyRoot, "bjd-runtime.json")))
			{
				return LegacyRoot;
			}
			return DefaultRoot();
		}
	}

	internal static bool IsInstalled
	{
		get
		{
			if (ManagedRoot() == null)
			{
				return CloudRoot() != null;
			}
			return true;
		}
	}

	internal static string MissingMessage => "本机没有找到可用的布吉岛运行依赖。请在依赖卡片上点击“云下载依赖”，Cake 会按网易官方启动器的资源清单下载布吉岛客户端与 mods；若本机已有官方启动器安装，也可以直接用官方启动器补全客户端。";

	internal static Func<string?>? FolderPickerOverride { get; set; }

	internal static string DefaultRoot()
	{
		List<string> list = new List<string>();
		try
		{
			DriveInfo[] drives = DriveInfo.GetDrives();
			foreach (DriveInfo driveInfo in drives)
			{
				try
				{
					if (driveInfo.IsReady && driveInfo.DriveType == DriveType.Fixed)
					{
						list.Add(driveInfo.Name);
					}
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		object obj = list.FirstOrDefault((string name) => name.StartsWith("D:", StringComparison.OrdinalIgnoreCase));
		string text = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
		if (obj == null)
		{
			obj = list.FirstOrDefault() ?? text;
		}
		return Path.Combine((string)obj, "CakeTools", "bjd_depends");
	}

	internal static string? ReadInstallRoot()
	{
		try
		{
			if (!File.Exists(SettingsFile))
			{
				return null;
			}
			string text = JsonNode.Parse(File.ReadAllText(SettingsFile))?["root"]?.GetValue<string>();
			return (string.IsNullOrWhiteSpace(text) || !Path.IsPathFullyQualified(text)) ? null : Path.GetFullPath(text);
		}
		catch (Exception ex) when (((ex is IOException || ex is JsonException || ex is InvalidOperationException || ex is UnauthorizedAccessException || ex is FormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	internal static void WriteInstallRoot(string root)
	{
		if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
		{
			throw new WebGuiFailure("解压目录无效。");
		}
		Directory.CreateDirectory(StateRoot);
		string text = SettingsFile + ".tmp";
		File.WriteAllText(text, new JsonObject { ["root"] = Path.GetFullPath(root) }.ToJsonString());
		File.Move(text, SettingsFile, overwrite: true);
	}

	internal static string? ManagedRoot()
	{
		string installRoot = InstallRoot;
		if (!File.Exists(Path.Combine(installRoot, "bjd-runtime.json")))
		{
			return null;
		}
		return installRoot;
	}

	internal static string? CloudRoot()
	{
		try
		{
			return NativeGameLaunch.ModernInstallDir(Path.Combine(InstallRoot, "game"));
		}
		catch
		{
			return null;
		}
	}

	internal static NativeGameAssets? Discover()
	{
		string text = CloudRoot();
		if (text != null)
		{
			try
			{
				return NativeGameLaunch.BuildModernAssets(text, null);
			}
			catch (WebGuiFailure)
			{
			}
		}
		string text2 = NativeGameLaunch.ProbeOfficialRuntimeDir();
		if (text2 != null)
		{
			try
			{
				return NativeGameLaunch.BuildModernAssets(text2, null);
			}
			catch (WebGuiFailure)
			{
			}
		}
		string text3 = ManagedRoot();
		if (text3 != null)
		{
			try
			{
				return ReadAssets(text3);
			}
			catch
			{
				throw new WebGuiFailure("布吉岛依赖文件不完整或已损坏，请重新云下载依赖。", 409);
			}
		}
		return NativeGameLaunch.DiscoverOfficialAssetsForFallback();
	}

	internal static NativeGameAssets ReadAssets(string root)
	{
		JsonElement manifest;
		string game;
		using (JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "bjd-runtime.json"))))
		{
			manifest = jsonDocument.RootElement;
			if (manifest.GetProperty("format").GetInt32() != 1 || manifest.GetProperty("version").GetString() != "1.20")
			{
				throw new InvalidDataException("Unsupported runtime manifest");
			}
			game = Path.Combine(root, "game");
			string text = SafePath(root, manifest.GetProperty("java").GetString());
			if (!File.Exists(text))
			{
				throw new InvalidDataException("Missing Java");
			}
			string text2 = JoinPaths("classpath");
			string text3 = JoinPaths("modulePath");
			if (text2.Length == 0 || text3.Length == 0)
			{
				throw new InvalidDataException("Empty classpath");
			}
			string text4 = Path.Combine(game, "versions", "1.20", "natives");
			string text5 = Path.Combine(text4, "runtime");
			string[] array = new string[4]
			{
				Path.Combine(text5, "libenvsdk.dll"),
				Path.Combine(text5, "SecureEngineSDK64.dll"),
				Path.Combine(game, "versions", "1.20", "1.20.jar"),
				Path.Combine(game, "assets", "indexes", "5.json")
			};
			for (int i = 0; i < array.Length; i++)
			{
				if (!File.Exists(array[i]))
				{
					throw new InvalidDataException("Missing runtime file");
				}
			}
			if (!Directory.EnumerateFiles(Path.Combine(game, "mods"), "*@3@0.jar").Any())
			{
				throw new InvalidDataException("Missing official mod");
			}
			return new NativeGameAssets(game, "1.20", text, text4, text5, Path.Combine(game, "versions", "1.20", "1.20.jar"), text2, text3);
		}
		string JoinPaths(string key)
		{
			return string.Join(';', manifest.GetProperty(key).EnumerateArray().Select(delegate(JsonElement item)
			{
				string path = SafePath(game, item.GetString());
				if (!File.Exists(path))
				{
					throw new InvalidDataException("Missing Java library");
				}
				return Path.GetRelativePath(game, path);
			}));
		}
	}

	internal static string SafePath(string root, string relative)
	{
		if (string.IsNullOrEmpty(relative) || relative.Contains(':') || relative.Contains('\\') || relative.Split('/').Any(delegate(string part)
		{
			bool flag = (((part != null && part.Length == 0) || part == "." || part == "..") ? true : false);
			return flag || part.EndsWith('.') || part.EndsWith(' ');
		}))
		{
			throw new InvalidDataException("Invalid archive path");
		}
		string value = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
		string fullPath = Path.GetFullPath(Path.Combine(root, relative));
		if (!fullPath.StartsWith(value, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidDataException("Archive path escapes root");
		}
		return fullPath;
	}

	internal static async Task<string> InstallAsync(string sourcePath, string destinationRoot, Action<string> progress, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
		{
			throw new WebGuiFailure("找不到所选的 bjd_depends.zip，请重新选择。", 409);
		}
		if (!sourcePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
		{
			throw new WebGuiFailure("只支持 .zip 格式的 bjd_depends.zip。", 409);
		}
		if (!Path.IsPathFullyQualified(destinationRoot))
		{
			throw new WebGuiFailure("解压目录无效。", 409);
		}
		long length;
		try
		{
			length = new FileInfo(sourcePath).Length;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			throw new WebGuiFailure("无法读取所选文件，请重试。", 409);
		}
		if (length == 0L || length > 2147483648u)
		{
			throw new WebGuiFailure("所选 zip 大小异常，请确认下载完整。", 409);
		}
		string root = Path.GetFullPath(destinationRoot);
		Directory.CreateDirectory(StateRoot);
		string work = Path.Combine(StateRoot, "install-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(work);
		try
		{
			progress("正在校验 bjd_depends.zip…");
			await VerifyArchiveAsync(sourcePath, "7B5133DEA3F5C77A436ABD8741CA27480F77C3F121917C7E41D7372FF2141295", ct);
			ct.ThrowIfCancellationRequested();
			string stage = Path.Combine(work, "stage");
			progress("正在逐个校验解压文件…");
			await VerifyAndExtract(sourcePath, stage, null, ct);
			ReadAssets(stage);
			ct.ThrowIfCancellationRequested();
			progress("正在解压到 " + root + " …");
			Directory.CreateDirectory(root);
			ReplaceInstalledTree(stage, root);
			WriteSourceMarker(root, sourcePath);
			WriteInstallRoot(root);
			progress("布吉岛依赖已校验并解压完成。");
			return root;
		}
		catch (InvalidDataException)
		{
			throw new WebGuiFailure("bjd_depends.zip 校验失败（哈希或文件清单不一致），原有依赖未被替换。请重新从群文件下载后再试。", 409);
		}
		catch (UnauthorizedAccessException)
		{
			throw new WebGuiFailure("没有权限写入解压目录，请改用其他目录或以管理员身份运行。", 409);
		}
		catch (IOException)
		{
			throw new WebGuiFailure("解压失败，请检查磁盘空间、解压目录权限，或所选目录是否被占用。", 409);
		}
		finally
		{
			TryDelete(work);
		}
	}

	private static void ReplaceInstalledTree(string stage, string root)
	{
		string text = Path.Combine(root, ".bjd-old-" + Guid.NewGuid().ToString("N").Substring(0, 12));
		bool flag = false;
		if (File.Exists(Path.Combine(root, "bjd-runtime.json")))
		{
			Directory.CreateDirectory(text);
			string[] managedEntries = ManagedEntries;
			foreach (string path in managedEntries)
			{
				string text2 = Path.Combine(root, path);
				if (Directory.Exists(text2))
				{
					Directory.Move(text2, Path.Combine(text, path));
				}
				else if (File.Exists(text2))
				{
					File.Move(text2, Path.Combine(text, path), overwrite: true);
				}
			}
			flag = true;
		}
		try
		{
			foreach (string item in Directory.EnumerateFileSystemEntries(stage))
			{
				string text3 = Path.Combine(root, Path.GetFileName(item));
				if (Directory.Exists(text3))
				{
					Directory.Delete(text3, recursive: true);
				}
				else if (File.Exists(text3))
				{
					File.Delete(text3);
				}
				Directory.Move(item, text3);
			}
		}
		catch
		{
			if (flag)
			{
				foreach (string item2 in Directory.EnumerateFileSystemEntries(text))
				{
					string text4 = Path.Combine(root, Path.GetFileName(item2));
					try
					{
						if (Directory.Exists(text4))
						{
							Directory.Delete(text4, recursive: true);
						}
						else if (File.Exists(text4))
						{
							File.Delete(text4);
						}
						Directory.Move(item2, text4);
					}
					catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
					{
					}
				}
			}
			throw;
		}
		TryDelete(text);
	}

	private static void WriteSourceMarker(string root, string sourcePath)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(sourcePath);
			File.WriteAllText(Path.Combine(root, ".bjd-source.json"), new JsonObject
			{
				["packageSha256"] = "7B5133DEA3F5C77A436ABD8741CA27480F77C3F121917C7E41D7372FF2141295",
				["archiveName"] = fileInfo.Name,
				["archiveBytes"] = fileInfo.Length,
				["archiveLastWriteUtc"] = fileInfo.LastWriteTimeUtc.ToString("O"),
				["installedAtUtc"] = DateTime.UtcNow.ToString("O")
			}.ToJsonString());
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	private static async Task VerifyArchiveAsync(string archive, string? expectedSha, CancellationToken ct)
	{
		if (new FileInfo(archive).Length > 2147483648u)
		{
			throw new InvalidDataException("Archive too large");
		}
		if (expectedSha == null)
		{
			return;
		}
		await using FileStream file = File.OpenRead(archive);
		if (!Convert.ToHexString(await SHA256.HashDataAsync(file, ct)).Equals(expectedSha, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidDataException("Archive hash mismatch");
		}
	}

	internal static async Task WriteUploadAsync(Stream body, string destination, CancellationToken ct)
	{
		await using FileStream output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072);
		byte[] buffer = new byte[131072];
		long total = 0L;
		while (true)
		{
			int num = await body.ReadAsync(buffer, ct);
			if (num == 0)
			{
				break;
			}
			total += num;
			if (total > 2147483648u)
			{
				throw new InvalidDataException("Archive too large");
			}
			await output.WriteAsync(buffer.AsMemory(0, num), ct);
		}
		if (total == 0L)
		{
			throw new InvalidDataException("Empty archive");
		}
	}

	internal static async Task VerifyAndExtract(string archive, string destination, string? expectedSha, CancellationToken ct)
	{
		if (new FileInfo(archive).Length > 2147483648u)
		{
			throw new InvalidDataException("Archive too large");
		}
		if (expectedSha != null)
		{
			await using FileStream file = File.OpenRead(archive);
			if (!Convert.ToHexString(await SHA256.HashDataAsync(file, ct)).Equals(expectedSha, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidDataException("Archive hash mismatch");
			}
		}
		using ZipArchive zip = ZipFile.OpenRead(archive);
		if (zip.Entries.Count > 20000)
		{
			throw new InvalidDataException("Too many archive entries");
		}
		long size = 0L;
		HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ZipArchiveEntry entry in zip.Entries)
		{
			ct.ThrowIfCancellationRequested();
			string text = SafePath(destination, entry.FullName);
			if (!paths.Add(text) || ((entry.ExternalAttributes >> 16) & 0xF000) == 40960)
			{
				throw new InvalidDataException("Duplicate or linked archive entry");
			}
			size += entry.Length;
			if (size > 4294967296L)
			{
				throw new InvalidDataException("Expanded archive too large");
			}
			Directory.CreateDirectory(Path.GetDirectoryName(text));
			await using Stream input = entry.Open();
			await using FileStream file = new FileStream(text, FileMode.CreateNew);
			await input.CopyToAsync(file, ct);
			if (file.Length != entry.Length)
			{
				throw new InvalidDataException("Truncated archive entry");
			}
		}
		using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(destination, "bjd-runtime.json")));
		HashSet<string> listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bjd-runtime.json" };
		foreach (JsonElement row in document.RootElement.GetProperty("files").EnumerateArray())
		{
			ct.ThrowIfCancellationRequested();
			string text2 = row.GetProperty("path").GetString();
			if (!listed.Add(text2))
			{
				throw new InvalidDataException("Duplicate manifest entry");
			}
			await using FileStream file = File.OpenRead(SafePath(destination, text2));
			bool flag = file.Length != row.GetProperty("size").GetInt64();
			if (!flag)
			{
				flag = !Convert.ToHexString(await SHA256.HashDataAsync(file, ct)).Equals(row.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase);
			}
			if (flag)
			{
				throw new InvalidDataException("Runtime file hash mismatch");
			}
		}
		if (listed.Count != paths.Count)
		{
			throw new InvalidDataException("Unexpected archive contents");
		}
	}

	internal static void TryDelete(string path)
	{
		for (int i = 0; i < 3; i++)
		{
			try
			{
				if (Directory.Exists(path))
				{
					Directory.Delete(path, recursive: true);
				}
				else if (File.Exists(path))
				{
					File.Delete(path);
				}
				break;
			}
			catch (IOException)
			{
				Thread.Sleep(120);
			}
			catch (UnauthorizedAccessException)
			{
				Thread.Sleep(120);
			}
		}
	}

	internal static string? PickFolder(string title)
	{
		if (FolderPickerOverride == null)
		{
			return WindowsFolderPicker.Pick(title);
		}
		return FolderPickerOverride();
	}
}
