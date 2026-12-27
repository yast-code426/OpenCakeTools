using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class BjdCloudInstall
{
	internal const string DownloadHost = "https://x19mclobt.nie.netease.com";

	internal const string Java21ManifestUrl = "https://api.adoptium.net/v3/assets/latest/21/hotspot?architecture=x64&image_type=jre&os=windows&vendor=eclipse";

	internal const string Java21DirName = "temurin-21";

	internal const long MaxArchiveBytes = 2147483648L;

	internal const long MaxExtractedBytes = 8589934592L;

	private const int MaxEntries = 40000;

	private static readonly string[] RuntimeProbes = new string[2] { "libenvsdk.dll", "SecureEngineSDK64.dll" };

	internal const string ModernNativesDir = "natives-windows-x86_64";

	internal static int McVersionId(string version)
	{
		string[] array = version.Split('.');
		if (array.Length < 2 || !int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2))
		{
			throw new WebGuiFailure("无法识别的客户端版本：" + version + "。", 409);
		}
		int result3;
		int num = ((array.Length > 2 && int.TryParse(array[2], out result3)) ? result3 : 0);
		return result * 1000000 + result2 * 1000 + num;
	}

	internal static bool RequiresJava21(string version)
	{
		return McVersionId(version) >= 1020005;
	}

	private static async Task<JsonObject> PostAsync(HttpClient http, PlatformSession session, string path, JsonObject body, CancellationToken ct)
	{
		string text = body.ToJsonString();
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri("https://x19mclobt.nie.netease.com"), path));
		request.Headers.UserAgent.ParseAdd("WPFLauncher/1.15.34.21425");
		request.Headers.TryAddWithoutValidation("user-id", session.UserId);
		request.Headers.TryAddWithoutValidation("user-token", X19HttpCodec.DynamicToken(path, text, session.Token));
		request.Content = new StringContent(text, Encoding.UTF8, "application/json");
		using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
		if (!response.IsSuccessStatusCode)
		{
			throw new WebGuiFailure($"网易资源接口返回 HTTP {response.StatusCode}，请稍后重试。", 409);
		}
		try
		{
			return (JsonNode.Parse(await response.Content.ReadAsStringAsync(ct)) as JsonObject) ?? throw new WebGuiFailure("网易资源接口返回了非 JSON 响应。", 409);
		}
		catch (JsonException)
		{
			throw new WebGuiFailure("网易资源接口返回了无法解析的响应。", 409);
		}
	}

	internal static async Task<BjdCloudResource?> QueryPatchAsync(HttpClient http, PlatformSession session, int mcVersion, string kind, CancellationToken ct)
	{
		if (!((await PostAsync(http, session, "/game-patch-info", new JsonObject { ["mc_version"] = mcVersion }, ct))["entity"] is JsonObject row))
		{
			return null;
		}
		return ReadResource(row, kind);
	}

	internal static async Task<IReadOnlyList<BjdCloudResource>> QueryItemResourcesAsync(HttpClient http, PlatformSession session, string gameId, CancellationToken ct)
	{
		JsonObject obj = await PostAsync(http, session, "/user-item-download-v2", new JsonObject
		{
			["item_id"] = gameId,
			["length"] = 0,
			["offset"] = 0
		}, ct);
		List<BjdCloudResource> list = new List<BjdCloudResource>();
		if (!(obj["entities"] is JsonArray source))
		{
			return list;
		}
		foreach (JsonObject item in source.OfType<JsonObject>())
		{
			if (!(item["resource"] is JsonArray source2))
			{
				continue;
			}
			foreach (JsonObject item2 in source2.OfType<JsonObject>())
			{
				BjdCloudResource bjdCloudResource = ReadResource(item2, "item");
				if ((object)bjdCloudResource != null)
				{
					list.Add(bjdCloudResource);
				}
			}
		}
		return list;
	}

	internal static async Task<IReadOnlyList<BjdCloudResource>> QueryClientModsAsync(HttpClient http, PlatformSession session, int mcVersion, int gameType, CancellationToken ct)
	{
		JsonObject obj = await PostAsync(http, session, "/item-list", new JsonObject
		{
			["mc_version_id"] = mcVersion,
			["game_type"] = gameType
		}, ct);
		List<long> list = new List<long>();
		if (obj["entities"] is JsonArray source)
		{
			foreach (JsonObject item in source.OfType<JsonObject>())
			{
				foreach (JsonNode item2 in (item["item_id_list"] as JsonArray) ?? new JsonArray())
				{
					if (long.TryParse(item2?.ToString(), out var result))
					{
						list.Add(result);
					}
				}
			}
		}
		if (list.Count == 0)
		{
			return Array.Empty<BjdCloudResource>();
		}
		JsonObject body = new JsonObject { ["item_id_list"] = new JsonArray(((IEnumerable<long>)list).Select((Func<long, JsonNode>)((long id) => id)).ToArray()) };
		JsonObject obj2 = await PostAsync(http, session, "/item-detail", body, ct);
		List<BjdCloudResource> list2 = new List<BjdCloudResource>();
		if (!(obj2["entities"] is JsonArray source2))
		{
			return list2;
		}
		foreach (JsonObject item3 in source2.OfType<JsonObject>())
		{
			if (item3["resource"] is JsonArray { Count: not 0 } jsonArray && jsonArray[0] is JsonObject row)
			{
				BjdCloudResource bjdCloudResource = ReadResource(row, "mod");
				if ((object)bjdCloudResource != null)
				{
					list2.Add(bjdCloudResource);
				}
			}
		}
		return list2;
	}

	private static BjdCloudResource? ReadResource(JsonObject row, string kind)
	{
		string uriString = row["url"]?.ToString() ?? "";
		string text = (row["md5"]?.ToString() ?? "").Trim().ToUpperInvariant();
		string text2 = row["res_name"]?.ToString() ?? "";
		if (!Uri.TryCreate(uriString, UriKind.Absolute, out Uri result) || result.Scheme != Uri.UriSchemeHttps)
		{
			return null;
		}
		if (text.Length != 32 || !text.All(Uri.IsHexDigit))
		{
			return null;
		}
		return new BjdCloudResource((text2.Length > 0) ? text2 : Path.GetFileName(result.AbsolutePath), result, text, kind);
	}

	internal static async Task<string> DownloadAsync(HttpClient http, BjdCloudResource resource, string directory, Action<string> progress, CancellationToken ct)
	{
		Directory.CreateDirectory(directory);
		string target = Path.Combine(directory, SanitizeName(resource.Name));
		string temp = target + ".part";
		progress("正在下载 " + resource.Name + "…");
		using (HttpResponseMessage response = await http.GetAsync(resource.Url, HttpCompletionOption.ResponseHeadersRead, ct))
		{
			if (!response.IsSuccessStatusCode)
			{
				throw new WebGuiFailure($"{resource.Name} 下载失败（HTTP {response.StatusCode}）。", 409);
			}
			long? contentLength = response.Content.Headers.ContentLength;
			if (contentLength.HasValue && contentLength.GetValueOrDefault() > 2147483648u)
			{
				throw new WebGuiFailure(resource.Name + " 体积异常，已取消。", 409);
			}
			await using Stream source = await response.Content.ReadAsStreamAsync(ct);
			await using FileStream output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 131072);
			byte[] buffer = new byte[131072];
			long total = 0L;
			while (true)
			{
				int num = await source.ReadAsync(buffer, ct);
				if (num != 0)
				{
					total += num;
					if (total > 2147483648u)
					{
						throw new WebGuiFailure(resource.Name + " 体积异常，已取消。", 409);
					}
					await output.WriteAsync(buffer.AsMemory(0, num), ct);
					continue;
				}
				break;
			}
		}
		if (!Convert.ToHexString(await Md5Async(temp, ct)).Equals(resource.Md5, StringComparison.OrdinalIgnoreCase))
		{
			TryDelete(temp);
			throw new WebGuiFailure(resource.Name + " 校验失败（MD5 不一致），请重试。", 409);
		}
		if (File.Exists(target))
		{
			File.Delete(target);
		}
		File.Move(temp, target);
		return target;
	}

	internal static async Task<byte[]> Md5Async(string path, CancellationToken ct)
	{
		byte[] result;
		await using (FileStream file = File.OpenRead(path))
		{
			result = await MD5.HashDataAsync(file, ct);
		}
		return result;
	}

	private static string SanitizeName(string name)
	{
		string text = Path.GetFileName(name);
		if (string.IsNullOrWhiteSpace(text))
		{
			text = "package";
		}
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char oldChar in invalidFileNameChars)
		{
			text = text.Replace(oldChar, '_');
		}
		return text;
	}

	internal static async Task ExtractAsync(string archive, string destination, CancellationToken ct)
	{
		Directory.CreateDirectory(destination);
		if (archive.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
		{
			await Task.Run(delegate
			{
				ExtractZip(archive, destination, ct);
			}, ct);
			return;
		}
		string text = Path.Combine(Environment.SystemDirectory, "tar.exe");
		if (File.Exists(text) && await RunExtractor(text, new string[4] { "-xf", archive, "-C", destination }, ct))
		{
			return;
		}
		string[] array = new string[2] { "D:\\7-Zip\\7z.exe", "C:\\Program Files\\7-Zip\\7z.exe" };
		foreach (string text2 in array)
		{
			if (File.Exists(text2) && await RunExtractor(text2, new string[4]
			{
				"x",
				"-y",
				"-o" + destination,
				archive
			}, ct))
			{
				return;
			}
		}
		throw new WebGuiFailure("无法解压 " + Path.GetFileName(archive) + "：系统缺少 7z 解压组件。", 409);
	}

	private static async Task<bool> RunExtractor(string exe, string[] arguments, CancellationToken ct)
	{
		ProcessStartInfo processStartInfo = new ProcessStartInfo(exe)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardError = true,
			RedirectStandardOutput = true
		};
		foreach (string item in arguments)
		{
			processStartInfo.ArgumentList.Add(item);
		}
		try
		{
			using Process process = Process.Start(processStartInfo);
			if (process == null)
			{
				return false;
			}
			process.StandardOutput.ReadToEndAsync(ct);
			process.StandardError.ReadToEndAsync(ct);
			await process.WaitForExitAsync(ct);
			return process.ExitCode == 0;
		}
		catch (Exception ex) when (((ex is IOException || ex is Win32Exception || ex is OperationCanceledException) ? 1 : 0) != 0)
		{
			if (ct.IsCancellationRequested)
			{
				throw;
			}
			return false;
		}
	}

	private static void ExtractZip(string archive, string destination, CancellationToken ct)
	{
		using ZipArchive zipArchive = ZipFile.OpenRead(archive);
		if (zipArchive.Entries.Count > 40000)
		{
			throw new WebGuiFailure("压缩包条目过多，已取消。", 409);
		}
		string value = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
		long num = 0L;
		foreach (ZipArchiveEntry entry in zipArchive.Entries)
		{
			ct.ThrowIfCancellationRequested();
			if (!entry.FullName.EndsWith('/') && !entry.FullName.EndsWith('\\'))
			{
				string fullPath = Path.GetFullPath(Path.Combine(destination, entry.FullName));
				if (!fullPath.StartsWith(value, StringComparison.OrdinalIgnoreCase))
				{
					throw new WebGuiFailure("压缩包条目越界，已取消。", 409);
				}
				num += entry.Length;
				if (num > 8589934592L)
				{
					throw new WebGuiFailure("压缩包展开体积过大，已取消。", 409);
				}
				Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
				entry.ExtractToFile(fullPath, overwrite: true);
			}
		}
	}

	internal static async Task<string> InstallAsync(HttpClient http, PlatformSession session, string gameId, string root, string clientVersion, Action<string> progress, CancellationToken ct)
	{
		string game = Path.Combine(root, "game");
		Directory.CreateDirectory(game);
		string cache = Path.Combine(root, "cache");
		Directory.CreateDirectory(cache);
		progress("正在向网易查询布吉岛客户端资源…");
		BjdCloudResource basePack = await QueryPatchAsync(http, session, 0, "base", ct);
		BjdCloudResource versionPack = await QueryPatchAsync(http, session, McVersionId(clientVersion), "client", ct);
		await QueryClientModsAsync(http, session, McVersionId(clientVersion), 2, ct);
		IReadOnlyList<BjdCloudResource> itemResources = await QueryItemResourcesAsync(http, session, gameId, ct);
		if (versionPack == null && itemResources.Count == 0)
		{
			throw new WebGuiFailure("网易没有返回可下载的布吉岛客户端资源，请稍后重试。", 409);
		}
		if (basePack != null)
		{
			string archive = await DownloadAsync(http, basePack, cache, progress, ct);
			progress("正在解压客户端基础包…");
			await ExtractAsync(archive, game, ct);
			TryDelete(archive);
			PromoteNestedRuntime(game, clientVersion);
		}
		if (versionPack != null)
		{
			string archive = await DownloadAsync(http, versionPack, cache, progress, ct);
			progress("正在解压客户端 " + clientVersion + " 版本包…");
			await ExtractAsync(archive, game, ct);
			TryDelete(archive);
			PromoteNestedRuntime(game, clientVersion);
		}
		int synced = await EnsureClientModsAsync(http, session, game, cache, clientVersion, progress, ct);
		foreach (BjdCloudResource item in itemResources)
		{
			string archive = await DownloadAsync(http, item, cache, progress, ct);
			string staging = Path.Combine(cache, "item-" + Guid.NewGuid().ToString("N").Substring(0, 8));
			progress("正在解压布吉岛服务器资源包…");
			await ExtractAsync(archive, staging, ct);
			synced += SyncMods(staging, game, ct);
			TryDelete(archive);
			TryDelete(staging);
		}
		if (RequiresJava21(clientVersion))
		{
			await EnsureJava21Async(http, root, progress, ct);
		}
		int num = await FillLibrariesAsync(http, game, clientVersion, progress, ct);
		if (num > 0)
		{
			progress($"已从 Maven 补全 {num} 个运行库。");
		}
		VerifyInstall(game, root, clientVersion, synced);
		progress($"布吉岛 {clientVersion} 客户端已就绪（同步 {synced} 个 mod）。");
		return game;
	}

	private static void PromoteNestedRuntime(string game, string version)
	{
		string text = Path.Combine(game, "versions", version);
		if (!Directory.Exists(text))
		{
			return;
		}
		string text2 = Path.Combine(text, "natives-windows-x86_64", "runtime");
		Directory.CreateDirectory(text2);
		string[] runtimeProbes = RuntimeProbes;
		foreach (string text3 in runtimeProbes)
		{
			if (File.Exists(Path.Combine(text2, text3)))
			{
				continue;
			}
			string text4 = FindUnder(text, text3) ?? FindUnder(game, text3);
			if (text4 == null)
			{
				continue;
			}
			if (!string.Equals(Path.GetDirectoryName(text4), text2, StringComparison.OrdinalIgnoreCase))
			{
				try
				{
					File.Copy(text4, Path.Combine(text2, text3), overwrite: true);
				}
				catch (IOException)
				{
				}
			}
			string text5 = Path.ChangeExtension(text4, ".dat");
			string text6 = (File.Exists(text5) ? text5 : FindUnder(Path.GetDirectoryName(text4), text3.Replace(".dll", ".dat")));
			if (text6 != null && !File.Exists(Path.Combine(text2, Path.GetFileName(text6))))
			{
				try
				{
					File.Copy(text6, Path.Combine(text2, Path.GetFileName(text6)), overwrite: true);
				}
				catch (IOException)
				{
				}
			}
		}
		string text7 = Path.Combine(text, version + ".dat");
		if (File.Exists(text7))
		{
			return;
		}
		string text8 = FindUnder(game, version + ".dat");
		if (text8 == null)
		{
			return;
		}
		try
		{
			File.Copy(text8, text7, overwrite: true);
		}
		catch (IOException)
		{
		}
	}

	private static string? FindUnder(string root, string name)
	{
		try
		{
			return Directory.EnumerateFiles(root, name, SearchOption.AllDirectories).FirstOrDefault();
		}
		catch
		{
			return null;
		}
	}

	private static async Task<int> EnsureClientModsAsync(HttpClient http, PlatformSession session, string game, string cache, string version, Action<string> progress, CancellationToken ct)
	{
		string mods = Path.Combine(game, "mods");
		if (Directory.Exists(mods) && Directory.EnumerateFiles(mods, "*@3@0.jar").Any())
		{
			return 0;
		}
		IReadOnlyList<BjdCloudResource> readOnlyList = await QueryClientModsAsync(http, session, McVersionId(version), 2, ct);
		if (readOnlyList.Count == 0)
		{
			return 0;
		}
		Directory.CreateDirectory(mods);
		int copied = 0;
		foreach (BjdCloudResource item in readOnlyList)
		{
			string archive = await DownloadAsync(http, item, cache, progress, ct);
			if (archive.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
			{
				File.Copy(archive, Path.Combine(mods, Path.GetFileName(archive)), overwrite: true);
				copied++;
			}
			else
			{
				string staging = Path.Combine(cache, "mod-" + Guid.NewGuid().ToString("N").Substring(0, 8));
				await ExtractAsync(archive, staging, ct);
				copied += SyncMods(staging, game, ct);
				TryDelete(staging);
			}
			TryDelete(archive);
		}
		return copied;
	}

	private static int SyncMods(string staging, string game, CancellationToken ct)
	{
		if (!Directory.Exists(staging))
		{
			return 0;
		}
		string? path = Directory.EnumerateDirectories(staging, "mods", SearchOption.AllDirectories).FirstOrDefault() ?? staging;
		Directory.CreateDirectory(Path.Combine(game, "mods"));
		int num = 0;
		foreach (string item in Directory.EnumerateFiles(path, "*.jar", SearchOption.AllDirectories))
		{
			ct.ThrowIfCancellationRequested();
			string destFileName = Path.Combine(game, "mods", Path.GetFileName(item));
			File.Copy(item, destFileName, overwrite: true);
			num++;
		}
		return num;
	}

	private static bool HasLaunchingMod(string game)
	{
		string path = Path.Combine(game, "mods");
		if (Directory.Exists(path))
		{
			return Directory.EnumerateFiles(path, "*@3@0.jar").Any();
		}
		return false;
	}

	internal static async Task<int> FillLibrariesAsync(HttpClient http, string game, string version, Action<string> progress, CancellationToken ct)
	{
		string path = Path.Combine(game, "versions", version, version + ".json");
		if (!File.Exists(path))
		{
			return 0;
		}
		JsonNode jsonNode;
		try
		{
			jsonNode = JsonNode.Parse(File.ReadAllText(path));
		}
		catch
		{
			return 0;
		}
		if (!(jsonNode?["libraries"] is JsonArray jsonArray))
		{
			return 0;
		}
		List<(string, string, string, string)> list = new List<(string, string, string, string)>();
		foreach (JsonNode item4 in jsonArray)
		{
			if (item4?["downloads"]?["artifact"] is JsonObject jsonObject)
			{
				string text = jsonObject["path"]?.GetValue<string>() ?? "";
				string item = jsonObject["url"]?.GetValue<string>() ?? "";
				string text2 = jsonObject["sha1"]?.GetValue<string>() ?? "";
				string item2 = item4["name"]?.GetValue<string>() ?? "";
				if (text.Length != 0 && text2.Length == 40 && text2.All(Uri.IsHexDigit) && IsWindowsArtifact(Path.GetFileName(text)))
				{
					list.Add((text.Replace('/', Path.DirectorySeparatorChar), item, text2.ToUpperInvariant(), item2));
				}
			}
		}
		List<(string Path, string Url, string Sha1, string Name)> missing = new List<(string, string, string, string)>();
		foreach (var item3 in list)
		{
			string path2 = Path.Combine(game, "libraries", item3.Item1);
			bool flag = File.Exists(path2);
			if (flag)
			{
				flag = await Sha1MatchesAsync(path2, item3.Item3, ct);
			}
			if (!flag)
			{
				missing.Add(item3);
			}
		}
		if (missing.Count == 0)
		{
			return 0;
		}
		int completed = 0;
		foreach (var item3 in missing)
		{
			ct.ThrowIfCancellationRequested();
			string target = Path.Combine(game, "libraries", item3.Path);
			progress("正在补全运行库 " + Path.GetFileName(target) + "…");
			bool flag2 = await TryFetchLibraryAsync(http, item3.Url, item3.Sha1, target, ct);
			if (!flag2)
			{
				string text3 = MavenCentralUrl(item3.Path);
				if (text3 != null)
				{
					flag2 = await TryFetchLibraryAsync(http, text3, item3.Sha1, target, ct);
				}
			}
			if (flag2)
			{
				completed++;
			}
		}
		return completed;
	}

	private static bool IsWindowsArtifact(string fileName)
	{
		string text = fileName.ToLowerInvariant();
		if (!text.Contains("-natives-linux") && !text.Contains("-natives-macos") && !text.Contains("-natives-freebsd"))
		{
			return !text.Contains("-natives-openbsd");
		}
		return false;
	}

	private static async Task<bool> TryFetchLibraryAsync(HttpClient http, string url, string sha1, string target, CancellationToken ct)
	{
		if (url.Length == 0 || !Uri.TryCreate(url, UriKind.Absolute, out Uri result) || result.Scheme != Uri.UriSchemeHttps)
		{
			return false;
		}
		string temp = target + ".part";
		try
		{
			using (HttpResponseMessage response = await http.GetAsync(result, HttpCompletionOption.ResponseHeadersRead, ct))
			{
				if (!response.IsSuccessStatusCode)
				{
					return false;
				}
				long? contentLength = response.Content.Headers.ContentLength;
				if (contentLength.HasValue && contentLength.GetValueOrDefault() > 2147483648u)
				{
					return false;
				}
				Directory.CreateDirectory(Path.GetDirectoryName(target));
				await using Stream source = await response.Content.ReadAsStreamAsync(ct);
				await using FileStream output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 131072);
				await source.CopyToAsync(output, 131072, ct);
			}
			if (!(await Sha1MatchesAsync(temp, sha1, ct)))
			{
				TryDelete(temp);
				return false;
			}
			File.Move(temp, target, overwrite: true);
			return true;
		}
		catch (Exception ex) when (((ex is IOException || ex is HttpRequestException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			if (ct.IsCancellationRequested)
			{
				throw;
			}
			TryDelete(temp);
			return false;
		}
	}

	private static string? MavenCentralUrl(string relativePath)
	{
		string text = relativePath.Replace('\\', '/');
		if (!text.StartsWith("libraries/", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return "https://repo1.maven.org/maven2/" + text.Substring("libraries/".Length);
	}

	private static async Task<bool> Sha1MatchesAsync(string path, string expected, CancellationToken ct)
	{
		if (!File.Exists(path))
		{
			return false;
		}
		bool result;
		await using (FileStream stream = File.OpenRead(path))
		{
			result = Convert.ToHexString(await SHA1.HashDataAsync(stream, ct)).Equals(expected, StringComparison.OrdinalIgnoreCase);
		}
		return result;
	}

	private static void VerifyInstall(string game, string root, string version, int mods)
	{
		string text = Path.Combine(game, "versions", version);
		if (!File.Exists(Path.Combine(text, version + ".jar")))
		{
			throw new WebGuiFailure("云下载未得到 " + version + ".jar（网易版本包可能已更新），请重试或改用官方启动器修复。", 409);
		}
		if (NativeGameLaunch.ReadVersionProfile(text, version) == null)
		{
			throw new WebGuiFailure("云下载未得到 " + version + ".json 启动配置，请重试。", 409);
		}
		string path = Path.Combine(text, "natives-windows-x86_64", "runtime");
		string[] runtimeProbes = RuntimeProbes;
		foreach (string text2 in runtimeProbes)
		{
			if (!File.Exists(Path.Combine(path, text2)))
			{
				throw new WebGuiFailure("云下载未得到网易认证运行时（" + text2 + "），请重试或改用官方启动器修复。", 409);
			}
		}
		if (!Directory.Exists(Path.Combine(game, "libraries")))
		{
			throw new WebGuiFailure("云下载未得到 libraries 目录，请重试。", 409);
		}
		if (mods == 0 && !HasLaunchingMod(game))
		{
			throw new WebGuiFailure("布吉岛资源包里没有 core mod（*@3@0.jar），请重试。", 409);
		}
		if (RequiresJava21(version) && NativeGameLaunch.FindJava21(Path.Combine(root, "jre")) == null)
		{
			throw new WebGuiFailure("Java 21 运行库缺失（下载可能被中断），请重试。", 409);
		}
	}

	internal static async Task EnsureJava21Async(HttpClient http, string root, Action<string> progress, CancellationToken ct)
	{
		string jreRoot = Path.Combine(root, "jre");
		if (NativeGameLaunch.FindJava21(jreRoot) != null)
		{
			return;
		}
		string directoryName = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)));
		if (directoryName != null)
		{
			string text = NativeGameLaunch.FindJava21(Path.Combine(directoryName, "ext"));
			if (text != null)
			{
				progress("复用已安装的 Java 21：" + text);
				return;
			}
		}
		progress("正在向 Adoptium 查询 Java 21 运行库…");
		using HttpResponseMessage manifest = await http.GetAsync("https://api.adoptium.net/v3/assets/latest/21/hotspot?architecture=x64&image_type=jre&os=windows&vendor=eclipse", HttpCompletionOption.ResponseHeadersRead, ct);
		if (!manifest.IsSuccessStatusCode)
		{
			throw new WebGuiFailure($"Java 21 清单下载失败（HTTP {manifest.StatusCode}），请稍后重试。", 409);
		}
		Uri url = null;
		string checksum = "";
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(await manifest.Content.ReadAsStringAsync(ct));
			foreach (JsonElement item in jsonDocument.RootElement.EnumerateArray())
			{
				if (item.TryGetProperty("binary", out var value) && value.TryGetProperty("package", out var value2))
				{
					Uri.TryCreate(value2.TryGetProperty("link", out var value3) ? value3.GetString() : null, UriKind.Absolute, out url);
					checksum = (value2.TryGetProperty("checksum", out var value4) ? (value4.GetString() ?? "") : "");
					break;
				}
			}
		}
		catch (JsonException)
		{
			throw new WebGuiFailure("Java 21 清单格式异常，请稍后重试。", 409);
		}
		if ((object)url == null || url.Scheme != Uri.UriSchemeHttps || checksum.Length != 64 || !checksum.All(Uri.IsHexDigit))
		{
			throw new WebGuiFailure("Java 21 清单中没有可用的 Windows x64 运行库，请稍后重试。", 409);
		}
		Directory.CreateDirectory(jreRoot);
		string staging = Path.Combine(jreRoot, ".download-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		Directory.CreateDirectory(staging);
		try
		{
			string archive = Path.Combine(staging, "temurin-21.zip");
			progress("正在下载 Java 21 运行库…");
			await DownloadFileAsync(http, url, archive, ct);
			await using (FileStream stream = File.OpenRead(archive))
			{
				if (!Convert.ToHexString(await SHA256.HashDataAsync(stream, ct)).Equals(checksum, StringComparison.OrdinalIgnoreCase))
				{
					throw new WebGuiFailure("Java 21 运行库校验失败（SHA-256 不一致），请重试。", 409);
				}
			}
			progress("正在解压 Java 21 运行库…");
			string extracted = Path.Combine(staging, "x");
			Directory.CreateDirectory(extracted);
			await Task.Run(delegate
			{
				ExtractZip(archive, extracted, ct);
			}, ct);
			string text2 = Directory.EnumerateDirectories(extracted).FirstOrDefault();
			if (text2 == null || !File.Exists(Path.Combine(text2, "bin", "javaw.exe")))
			{
				throw new WebGuiFailure("Java 21 运行库结构异常（缺少 bin\\javaw.exe），请重试。", 409);
			}
			string text3 = Path.Combine(jreRoot, "temurin-21");
			if (Directory.Exists(text3))
			{
				TryDelete(text3);
			}
			Directory.Move(text2, text3);
			progress("Java 21 运行库已就绪。");
		}
		finally
		{
			TryDelete(staging);
		}
	}

	private static async Task DownloadFileAsync(HttpClient http, Uri url, string target, CancellationToken ct)
	{
		string temp = target + ".part";
		using (HttpResponseMessage response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
		{
			if (!response.IsSuccessStatusCode)
			{
				throw new WebGuiFailure($"Java 21 运行库下载失败（HTTP {response.StatusCode}）。", 409);
			}
			await using Stream source = await response.Content.ReadAsStreamAsync(ct);
			await using FileStream output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 131072);
			byte[] buffer = new byte[131072];
			while (true)
			{
				int num = await source.ReadAsync(buffer, ct);
				if (num == 0)
				{
					break;
				}
				await output.WriteAsync(buffer.AsMemory(0, num), ct);
			}
		}
		File.Move(temp, target, overwrite: true);
	}

	internal static void TryDelete(string path)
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
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}
}
