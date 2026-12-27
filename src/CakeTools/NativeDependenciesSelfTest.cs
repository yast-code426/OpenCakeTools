using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class NativeDependenciesSelfTest
{
	private static void Check(bool value, string reason)
	{
		if (!value)
		{
			throw new Exception("dependencies: " + reason);
		}
	}

	internal static async Task Run()
	{
		string root = Path.Combine(Path.GetTempPath(), "CakeTools", "dependency-test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		try
		{
			string[] array = new string[6] { "../escape", "game/../../escape", "C:/escape", "/escape", "game\\escape", "game/x:stream" };
			foreach (string relative in array)
			{
				try
				{
					NativeDependencies.SafePath(root, relative);
					throw new Exception("dependencies: unsafe path accepted");
				}
				catch (InvalidDataException)
				{
				}
			}
			byte[] bytes = new byte[4] { 1, 2, 3, 4 };
			string archive = Path.Combine(root, "valid.zip");
			JsonObject jsonObject = new JsonObject();
			jsonObject["files"] = new JsonArray(new JsonObject
			{
				["path"] = "game/file.jar",
				["size"] = bytes.Length,
				["sha256"] = Convert.ToHexString(SHA256.HashData(bytes))
			});
			JsonObject jsonObject2 = jsonObject;
			using (ZipArchive zipArchive = ZipFile.Open(archive, ZipArchiveMode.Create))
			{
				using (Stream stream = zipArchive.CreateEntry("game/file.jar").Open())
				{
					stream.Write(bytes);
				}
				using StreamWriter streamWriter = new StreamWriter(zipArchive.CreateEntry("bjd-runtime.json").Open());
				streamWriter.Write(jsonObject2.ToJsonString());
			}
			string expectedSha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(archive)));
			string extracted = Path.Combine(root, "valid");
			await NativeDependencies.VerifyAndExtract(archive, extracted, expectedSha, CancellationToken.None);
			Check(File.ReadAllBytes(Path.Combine(extracted, "game", "file.jar")).SequenceEqual(bytes), "extraction preserves content");
			try
			{
				await NativeDependencies.VerifyAndExtract(archive, Path.Combine(root, "bad-hash"), new string('0', 64), CancellationToken.None);
				throw new Exception("dependencies: wrong archive hash accepted");
			}
			catch (InvalidDataException)
			{
			}
			Check(!Directory.Exists(Path.Combine(root, "bad-hash")), "invalid archive extracted before verification");
			string text = Path.Combine(root, "unsafe.zip");
			using (ZipArchive zipArchive2 = ZipFile.Open(text, ZipArchiveMode.Create))
			{
				zipArchive2.CreateEntry("../escape");
			}
			expectedSha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(text)));
			try
			{
				await NativeDependencies.VerifyAndExtract(text, Path.Combine(root, "unsafe"), expectedSha, CancellationToken.None);
				throw new Exception("dependencies: zip traversal accepted");
			}
			catch (InvalidDataException)
			{
			}
			Check(!Directory.Exists(Path.Combine(root, "unsafe")), "traversal archive extracted nothing");
			string text2 = Path.Combine(root, "tampered.zip");
			jsonObject = new JsonObject();
			jsonObject["files"] = new JsonArray(new JsonObject
			{
				["path"] = "game/file.jar",
				["size"] = bytes.Length + 1,
				["sha256"] = Convert.ToHexString(SHA256.HashData(bytes))
			});
			JsonObject jsonObject3 = jsonObject;
			using (ZipArchive zipArchive3 = ZipFile.Open(text2, ZipArchiveMode.Create))
			{
				using (Stream stream2 = zipArchive3.CreateEntry("game/file.jar").Open())
				{
					stream2.Write(bytes);
				}
				using StreamWriter streamWriter2 = new StreamWriter(zipArchive3.CreateEntry("bjd-runtime.json").Open());
				streamWriter2.Write(jsonObject3.ToJsonString());
			}
			try
			{
				expectedSha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(text2)));
				await NativeDependencies.VerifyAndExtract(text2, Path.Combine(root, "tampered"), expectedSha, CancellationToken.None);
				throw new Exception("dependencies: manifest size mismatch accepted");
			}
			catch (InvalidDataException)
			{
			}
			string text3 = NativeDependencies.DefaultRoot();
			Check(Path.IsPathFullyQualified(text3) && text3.EndsWith(Path.Combine("CakeTools", "bjd_depends"), StringComparison.OrdinalIgnoreCase), "default extraction folder shape");
			string upload = Path.Combine(root, "upload.zip");
			using (MemoryStream body = new MemoryStream(bytes))
			{
				await NativeDependencies.WriteUploadAsync(body, upload, CancellationToken.None);
			}
			Check(File.ReadAllBytes(upload).SequenceEqual(bytes), "upload staging preserves bytes");
			try
			{
				await NativeDependencies.WriteUploadAsync(new MemoryStream(), Path.Combine(root, "empty.zip"), CancellationToken.None);
				throw new Exception("dependencies: empty upload accepted");
			}
			catch (InvalidDataException)
			{
			}
			string[] array2 = new string[2]
			{
				Path.Combine(root, "missing.zip"),
				Path.Combine(root, "valid.txt")
			};
			foreach (string bad in array2)
			{
				File.WriteAllText(Path.Combine(root, "valid.txt"), "not a zip");
				try
				{
					await NativeDependencies.InstallAsync(bad, Path.Combine(root, "target"), delegate
					{
					}, CancellationToken.None);
					throw new Exception("dependencies: invalid selection installed: " + bad);
				}
				catch (WebGuiFailure)
				{
				}
			}
			Check(!Directory.Exists(Path.Combine(root, "target")), "invalid selection created no folder");
			try
			{
				await NativeDependencies.InstallAsync(archive, Path.Combine(root, "target"), delegate
				{
				}, CancellationToken.None);
				throw new Exception("dependencies: unreleased archive accepted");
			}
			catch (WebGuiFailure webGuiFailure2)
			{
				Check(webGuiFailure2.Message.Contains("校验失败", StringComparison.Ordinal), "unreleased archive reports verification failure");
			}
			Check(!File.Exists(Path.Combine(root, "target", "bjd-runtime.json")), "unreleased archive replaced nothing");
		}
		finally
		{
			NativeDependencies.FolderPickerOverride = null;
			try
			{
				Directory.Delete(root, recursive: true);
			}
			catch
			{
			}
		}
	}
}
