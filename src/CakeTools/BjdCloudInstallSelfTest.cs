using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class BjdCloudInstallSelfTest
{
	internal sealed class Fixture : HttpMessageHandler
	{
		public required string Prefix { get; init; }

		public Dictionary<string, byte[]> Files { get; } = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

		public List<string> Requests { get; } = new List<string>();

		public List<string> Progress { get; } = new List<string>();

		public bool FailJavaDownload { get; set; }

		public Dictionary<string, string> Md5ByUrl { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		public string Add(string name, byte[] bytes)
		{
			string text = Prefix + "/pkg/" + name;
			Files[text] = bytes;
			Md5ByUrl[text] = Md5(bytes);
			return text;
		}

		private static JsonObject Resource(string url, Dictionary<string, string> md5, string name)
		{
			return new JsonObject
			{
				["url"] = url,
				["md5"] = md5.GetValueOrDefault(url, ""),
				["res_name"] = name
			};
		}

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			string text = request.RequestUri.ToString();
			if (!request.RequestUri.Host.Contains("adoptium", StringComparison.OrdinalIgnoreCase))
			{
				Requests.Add(request.RequestUri.AbsolutePath);
			}
			if (Files.TryGetValue(text, out byte[] value))
			{
				if (FailJavaDownload && text.Contains("temurin", StringComparison.OrdinalIgnoreCase))
				{
					return new HttpResponseMessage(HttpStatusCode.InternalServerError);
				}
				return new HttpResponseMessage(HttpStatusCode.OK)
				{
					Content = new ByteArrayContent(value)
				};
			}
			if (request.RequestUri.Host.Contains("adoptium", StringComparison.OrdinalIgnoreCase))
			{
				string text2 = Prefix + "/pkg/temurin-21.zip";
				byte[] value2;
				JsonArray jsonArray = new JsonArray
				{
					new JsonObject { ["binary"] = new JsonObject { ["package"] = new JsonObject
					{
						["link"] = text2,
						["checksum"] = (Files.TryGetValue(text2, out value2) ? Sha256(value2) : new string('0', 64))
					} } }
				};
				return new HttpResponseMessage(HttpStatusCode.OK)
				{
					Content = new StringContent(jsonArray.ToJsonString())
				};
			}
			string text3 = ((request.Content != null) ? (await request.Content.ReadAsStringAsync(ct)) : "{}");
			string json = text3;
			JsonObject body;
			try
			{
				body = (JsonNode.Parse(json) as JsonObject) ?? new JsonObject();
			}
			catch
			{
				body = new JsonObject();
			}
			JsonObject jsonObject;
			switch (request.RequestUri.AbsolutePath)
			{
			case "/game-patch-info":
				jsonObject = PatchInfo(body);
				break;
			case "/item-download":
				jsonObject = new JsonObject { ["entities"] = new JsonArray() };
				break;
			case "/user-item-download-v2":
				jsonObject = ItemResources();
				break;
			case "/item-list":
			{
				JsonObject jsonObject2 = new JsonObject();
				jsonObject2["entities"] = new JsonArray(new JsonObject { ["item_id_list"] = new JsonArray(new JsonNode[2] { 9001L, 9002L }) });
				jsonObject = jsonObject2;
				break;
			}
			case "/item-detail":
				jsonObject = ItemDetail();
				break;
			default:
				jsonObject = new JsonObject();
				break;
			}
			JsonObject jsonObject3 = jsonObject;
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(jsonObject3.ToJsonString())
			};
		}

		private JsonObject PatchInfo(JsonObject body)
		{
			int num = body["mc_version"]?.GetValue<int>() ?? (-1);
			string text = ((num == 0 && Files.ContainsKey(Prefix + "/pkg/base.zip")) ? (Prefix + "/pkg/base.zip") : ((num == BjdCloudInstall.McVersionId("1.21.11") && Files.ContainsKey(Prefix + "/pkg/version.zip")) ? (Prefix + "/pkg/version.zip") : null));
			if (text != null)
			{
				return new JsonObject
				{
					["code"] = 0,
					["entity"] = Resource(text, Md5ByUrl, Path.GetFileName(text))
				};
			}
			return new JsonObject();
		}

		private JsonObject ItemResources()
		{
			JsonArray jsonArray = new JsonArray();
			if (Files.ContainsKey(Prefix + "/pkg/server.zip"))
			{
				jsonArray.Add(Resource(Prefix + "/pkg/server.zip", Md5ByUrl, "server.zip"));
			}
			JsonObject jsonObject = new JsonObject();
			jsonObject["entities"] = new JsonArray(new JsonObject { ["resource"] = jsonArray });
			return jsonObject;
		}

		private JsonObject ItemDetail()
		{
			JsonArray jsonArray = new JsonArray();
			if (Files.ContainsKey(Prefix + "/pkg/mod-1000.jar"))
			{
				jsonArray.Add(new JsonObject { ["resource"] = new JsonArray(Resource(Prefix + "/pkg/mod-1000.jar", Md5ByUrl, "1000@3@0.jar")) });
			}
			return new JsonObject { ["entities"] = jsonArray };
		}
	}

	private const string Version = "1.21.11";

	private static void Check(bool value, string reason)
	{
		if (!value)
		{
			throw new Exception("cloud-install: " + reason);
		}
	}

	private static byte[] Zip(params (string Path, string Content)[] entries)
	{
		using MemoryStream memoryStream = new MemoryStream();
		using (ZipArchive zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
		{
			for (int i = 0; i < entries.Length; i++)
			{
				var (entryName, s) = entries[i];
				using Stream stream = zipArchive.CreateEntry(entryName).Open();
				byte[] bytes = Encoding.UTF8.GetBytes(s);
				stream.Write(bytes, 0, bytes.Length);
			}
		}
		return memoryStream.ToArray();
	}

	private static string Md5(byte[] bytes)
	{
		return Convert.ToHexString(MD5.HashData(bytes));
	}

	private static string Sha1(byte[] bytes)
	{
		return Convert.ToHexString(SHA1.HashData(bytes));
	}

	private static string Sha256(byte[] bytes)
	{
		return Convert.ToHexString(SHA256.HashData(bytes));
	}

	internal static async Task Run()
	{
		string prefix = "https://x19mclobt.nie.netease.com";
		Check(BjdCloudInstall.McVersionId("1.21.11") == 1021011, "1.21.11 -> 1021011");
		Check(BjdCloudInstall.McVersionId("1.20") == 1020000, "1.20 -> 1020000");
		Check(BjdCloudInstall.RequiresJava21("1.21.11"), "1.21.11 requires Java 21");
		Check(BjdCloudInstall.RequiresJava21("1.21.8"), "1.21.8 (1021008) is already Java 21");
		Check(!BjdCloudInstall.RequiresJava21("1.20.1"), "1.20.1 still runs on Java 17");
		try
		{
			BjdCloudInstall.McVersionId("nope");
			throw new Exception("cloud-install: bad version accepted");
		}
		catch (WebGuiFailure)
		{
		}
		string root = Path.Combine(Path.GetTempPath(), "CakeTools", "cloud-install-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		try
		{
			Fixture fixture = new Fixture
			{
				Prefix = prefix
			};
			fixture.Add("base.zip", Zip(("libraries/com/mojang/log4j/1.0/log4j-1.0.jar", "lib"), ("versions/1.21.11/natives-windows-x86_64/runtime/libenvsdk.dll", "envsdk"), ("versions/1.21.11/natives-windows-x86_64/runtime/SecureEngineSDK64.dll", "secure"), ("assets/indexes/29.json", "{}")));
			byte[] bytes = Encoding.UTF8.GetBytes("library");
			string text = Sha1(bytes);
			string text2 = fixture.Add("core-10.0.36.jar", bytes);
			JsonObject jsonObject = new JsonObject();
			jsonObject["id"] = "1.21.11";
			jsonObject["mainClass"] = "net.neoforged.fml.startup.Client";
			jsonObject["jvm_arguments"] = "-cp libraries/a.jar net.neoforged.fml.startup.Client";
			jsonObject["parameter_arguments"] = "--username ${auth_player_name} --version 1.21.11";
			jsonObject["libraries"] = new JsonArray(new JsonObject
			{
				["name"] = "net.neoforged.fancymodloader:core:10.0.36",
				["downloads"] = new JsonObject { ["artifact"] = new JsonObject
				{
					["path"] = "libraries/net/neoforged/fancymodloader/core/10.0.36/core-10.0.36.jar",
					["url"] = text2,
					["sha1"] = text
				} }
			}, new JsonObject
			{
				["name"] = "org.lwjgl:lwjgl:3.3.3:natives-linux",
				["downloads"] = new JsonObject { ["artifact"] = new JsonObject
				{
					["path"] = "libraries/org/lwjgl/lwjgl/3.3.3/lwjgl-3.3.3-natives-linux.jar",
					["url"] = prefix + "/pkg/absent-linux.jar",
					["sha1"] = new string('b', 40)
				} }
			});
			string item = jsonObject.ToJsonString();
			fixture.Add("version.zip", Zip(("versions/1.21.11/1.21.11.jar", "jar"), ("versions/1.21.11/1.21.11.json", item), ("versions/1.21.11/1.21.11.dat", "dat"), ("mods/1234@3@0.jar", "mod")));
			fixture.Add("server.zip", Zip(("mods/5678@2@8.jar", "server-mod")));
			fixture.Add("mod-1000.jar", Encoding.UTF8.GetBytes("client-mod"));
			fixture.Add("temurin-21.zip", Zip(("jdk-21.0.5+11-jre/bin/javaw.exe", "exe"), ("jdk-21.0.5+11-jre/bin/java.dll", "dll")));
			using HttpClient http = new HttpClient(fixture);
			PlatformSession session = new PlatformSession("42", "fixture-token", "fixture-aid", "fixture-sdk", new Uri("https://fixture.invalid"), new Uri("https://fixture.invalid"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
			List<string> log = new List<string>();
			string game = await BjdCloudInstall.InstallAsync(http, session, "4661334467366178884", root, "1.21.11", delegate(string item2)
			{
				log.Add(item2);
				fixture.Progress.Add(item2);
			}, CancellationToken.None);
			Check(game == Path.Combine(root, "game"), "install returns the game directory");
			string text3 = Path.Combine(game, "versions", "1.21.11");
			Check(File.Exists(Path.Combine(text3, "1.21.11.jar")), "version jar installed");
			Check(File.Exists(Path.Combine(text3, "1.21.11.dat")), "version dat installed");
			Check(NativeGameLaunch.ReadVersionProfile(text3, "1.21.11") != null, "version profile readable");
			string text4 = Path.Combine(text3, "natives-windows-x86_64", "runtime");
			Check(File.Exists(Path.Combine(text4, "libenvsdk.dll")), "libenvsdk promoted");
			Check(File.Exists(Path.Combine(text4, "SecureEngineSDK64.dll")), "SecureEngineSDK promoted");
			Check(File.Exists(Path.Combine(game, "mods", "1234@3@0.jar")), "launching mod installed");
			Check(File.Exists(Path.Combine(game, "mods", "5678@2@8.jar")), "server mod installed");
			Check(!File.Exists(Path.Combine(game, "mods", "1000@3@0.jar")), "client mod list skipped when the pack has one");
			Check(Directory.Exists(Path.Combine(game, "libraries")), "libraries installed");
			Check(File.Exists(Path.Combine(game, "libraries", "libraries/net/neoforged/fancymodloader/core/10.0.36/core-10.0.36.jar".Replace('/', Path.DirectorySeparatorChar))), "missing library completed from the version profile (completed=" + fixture.Progress.LastOrDefault() + ")");
			Check(!File.Exists(Path.Combine(game, "libraries", "org", "lwjgl", "lwjgl", "3.3.3", "lwjgl-3.3.3-natives-linux.jar")), "non-Windows native artifacts skipped");
			string text5 = Path.Combine(root, "jre", "temurin-21", "bin", "javaw.exe");
			Check(File.Exists(text5), "Temurin 21 extracted");
			Check(NativeGameLaunch.FindJava21(Path.Combine(root, "jre")) == text5, "Java 21 discoverable");
			Check(!Directory.Exists(Path.Combine(root, "jre", "temurin-21", "jdk-21.0.5+11-jre")), "single top-level folder flattened");
			Check(Directory.EnumerateFileSystemEntries(Path.Combine(root, "jre")).Count() == 1, "Java staging removed");
			NativeGameAssets nativeGameAssets = NativeGameLaunch.BuildModernAssets(game, text5);
			Check(nativeGameAssets.Version == "1.21.11" && nativeGameAssets.RuntimeDir == text4, "BuildModernAssets accepts the cloud layout");
			Check(nativeGameAssets.JavaExe == text5, "cloud Java 21 is chosen over anything else");
			int modsBefore = Directory.EnumerateFiles(Path.Combine(game, "mods")).Count();
			await BjdCloudInstall.InstallAsync(http, session, "4661334467366178884", root, "1.21.11", log.Add, CancellationToken.None);
			Check(Directory.EnumerateFiles(Path.Combine(game, "mods")).Count() == modsBefore, "reinstall keeps the mod set stable");
			Check(fixture.Requests.Contains("/game-patch-info"), "base/version patched via game-patch-info");
			Check(fixture.Requests.Contains("/user-item-download-v2"), "server resources via user-item-download-v2");
			Check(fixture.Requests.Contains("/item-detail"), "client mods via item-detail");
		}
		finally
		{
			BjdCloudInstall.TryDelete(root);
		}
		string partial = Path.Combine(Path.GetTempPath(), "CakeTools", "cloud-install-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(partial);
		try
		{
			Fixture fixture2 = new Fixture
			{
				Prefix = prefix
			};
			fixture2.Add("base.zip", Zip(("versions/1.21.11/natives-windows-x86_64/runtime/libenvsdk.dll", "envsdk"), ("versions/1.21.11/natives-windows-x86_64/runtime/SecureEngineSDK64.dll", "secure"), ("libraries/com/mojang/log4j/1.0/log4j-1.0.jar", "lib")));
			fixture2.Add("version.zip", Zip(("versions/1.21.11/1.21.11.jar", "jar"), ("versions/1.21.11/1.21.11.json", "{\"jvm_arguments\":\"-cp x\",\"mainClass\":\"m\"}")));
			fixture2.Add("mod-1000.jar", Encoding.UTF8.GetBytes("client-mod"));
			fixture2.Add("temurin-21.zip", Zip(("jdk-21/bin/javaw.exe", "exe")));
			using HttpClient http = new HttpClient(fixture2);
			PlatformSession session2 = new PlatformSession("42", "fixture-token", "fixture-aid", "fixture-sdk", new Uri("https://fixture.invalid"), new Uri("https://fixture.invalid"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
			Check(File.Exists(Path.Combine(await BjdCloudInstall.InstallAsync(http, session2, "4661334467366178884", partial, "1.21.11", delegate
			{
			}, CancellationToken.None), "mods", "1000@3@0.jar")), "client mod pulled from /item-detail");
		}
		finally
		{
			BjdCloudInstall.TryDelete(partial);
		}
		string empty = Path.Combine(Path.GetTempPath(), "CakeTools", "cloud-install-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(empty);
		try
		{
			Fixture fixture3 = new Fixture
			{
				Prefix = prefix
			};
			fixture3.Add("base.zip", Zip(("versions/1.21.11/natives-windows-x86_64/runtime/libenvsdk.dll", "envsdk")));
			using HttpClient http = new HttpClient(fixture3);
			PlatformSession session3 = new PlatformSession("42", "fixture-token", "fixture-aid", "fixture-sdk", new Uri("https://fixture.invalid"), new Uri("https://fixture.invalid"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
			try
			{
				await BjdCloudInstall.InstallAsync(http, session3, "4661334467366178884", empty, "1.21.11", delegate
				{
				}, CancellationToken.None);
				throw new Exception("cloud-install: empty catalogue accepted");
			}
			catch (WebGuiFailure)
			{
			}
		}
		finally
		{
			BjdCloudInstall.TryDelete(empty);
		}
		string broken = Path.Combine(Path.GetTempPath(), "CakeTools", "cloud-install-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(broken);
		try
		{
			Fixture fixture4 = new Fixture
			{
				Prefix = prefix
			};
			string key = fixture4.Add("base.zip", Zip(("a.txt", "a")));
			fixture4.Md5ByUrl[key] = new string('a', 32);
			using HttpClient http = new HttpClient(fixture4);
			PlatformSession session4 = new PlatformSession("42", "fixture-token", "fixture-aid", "fixture-sdk", new Uri("https://fixture.invalid"), new Uri("https://fixture.invalid"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
			try
			{
				await BjdCloudInstall.InstallAsync(http, session4, "4661334467366178884", broken, "1.21.11", delegate
				{
				}, CancellationToken.None);
				throw new Exception("cloud-install: MD5 mismatch accepted");
			}
			catch (WebGuiFailure)
			{
			}
		}
		finally
		{
			BjdCloudInstall.TryDelete(broken);
		}
		string javaFail = Path.Combine(Path.GetTempPath(), "CakeTools", "cloud-install-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(javaFail);
		try
		{
			Fixture fixture5 = new Fixture
			{
				Prefix = prefix,
				FailJavaDownload = true
			};
			fixture5.Add("base.zip", Zip(("versions/1.21.11/natives-windows-x86_64/runtime/libenvsdk.dll", "envsdk"), ("versions/1.21.11/natives-windows-x86_64/runtime/SecureEngineSDK64.dll", "secure"), ("libraries/com/mojang/log4j/1.0/log4j-1.0.jar", "lib")));
			fixture5.Add("version.zip", Zip(("versions/1.21.11/1.21.11.jar", "jar"), ("versions/1.21.11/1.21.11.json", "{\"jvm_arguments\":\"-cp x\",\"mainClass\":\"m\"}"), ("mods/1234@3@0.jar", "mod")));
			fixture5.Add("temurin-21.zip", Zip(("jdk-21/bin/javaw.exe", "exe")));
			using HttpClient http = new HttpClient(fixture5);
			PlatformSession session5 = new PlatformSession("42", "fixture-token", "fixture-aid", "fixture-sdk", new Uri("https://fixture.invalid"), new Uri("https://fixture.invalid"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
			try
			{
				await BjdCloudInstall.InstallAsync(http, session5, "4661334467366178884", javaFail, "1.21.11", delegate
				{
				}, CancellationToken.None);
				throw new Exception("cloud-install: failed Java download accepted");
			}
			catch (WebGuiFailure)
			{
			}
			string path = Path.Combine(javaFail, "jre");
			Check(!Directory.Exists(path) || Directory.EnumerateDirectories(path).All((string d) => !Path.GetFileName(d).StartsWith('.')), "failed Java download leaves no staging directory");
		}
		finally
		{
			BjdCloudInstall.TryDelete(javaFail);
		}
	}
}
