using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class NativeModLibrary
{
	internal const string InstalledPrefix = "caketools-ext-";

	private const int MaxMods = 64;

	private const int ArchiveSpan = 4;

	private const long MaxBytes = 268435456L;

	private readonly string directory;

	internal NativeModLibrary(string? directory = null)
	{
		this.directory = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native", "mods");
	}

	internal IReadOnlyList<NativeModFile> List()
	{
		List<NativeModFile> list = new List<NativeModFile>();
		try
		{
			if (Directory.Exists(directory))
			{
				foreach (string item in Directory.EnumerateFiles(directory, "*.jar"))
				{
					string fileName = Path.GetFileName(item);
					long size;
					try
					{
						size = new FileInfo(item).Length;
					}
					catch
					{
						size = 0L;
					}
					list.Add(new NativeModFile(fileName, fileName, size, item));
				}
			}
		}
		catch
		{
		}
		list.Sort((NativeModFile a, NativeModFile b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
		return list;
	}

	internal IReadOnlyList<string> EnabledPaths()
	{
		return (from m in List()
			select m.Path).ToArray();
	}

	internal (int Added, string Message) AddFiles(IReadOnlyList<string> paths)
	{
		Directory.CreateDirectory(directory);
		int num = 0;
		int num2 = 0;
		string text = null;
		int count = List().Count;
		foreach (string path in paths)
		{
			string text2 = Validate(path);
			if (text2 == null && count + num >= 64)
			{
				text2 = $"最多只能添加 {64} 个 mod。";
			}
			if (text2 != null)
			{
				num2++;
				if (text == null)
				{
					text = text2;
				}
				continue;
			}
			try
			{
				string destFileName = Path.Combine(directory, Path.GetFileName(path));
				File.Copy(path, destFileName, overwrite: true);
				num++;
			}
			catch
			{
				num2++;
				if (text == null)
				{
					text = "复制 mod 文件失败。";
				}
			}
		}
		if (num > 0 && num2 == 0)
		{
			return (Added: num, Message: $"已添加 {num} 个 mod。");
		}
		if (num > 0)
		{
			return (Added: num, Message: $"已添加 {num} 个 mod，跳过 {num2} 个（{text}）。");
		}
		return (Added: 0, Message: (text == null) ? "未添加任何 mod。" : ("未添加 mod：" + text));
	}

	internal void Remove(string key)
	{
		if (string.IsNullOrEmpty(key) || key != Path.GetFileName(key) || !key.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
		{
			throw new WebGuiFailure("mod 标识无效。");
		}
		string path = Path.Combine(directory, key);
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
			throw new WebGuiFailure("移除 mod 失败，请稍后重试。", 409);
		}
	}

	private static string? Validate(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			return "文件不存在。";
		}
		if (!path.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
		{
			return "只支持 .jar 文件。";
		}
		long length;
		try
		{
			length = new FileInfo(path).Length;
		}
		catch
		{
			return "无法读取文件。";
		}
		if (length <= 0)
		{
			return "文件为空。";
		}
		if (length > 268435456)
		{
			return "单个 mod 超过 256MB。";
		}
		try
		{
			using FileStream fileStream = File.OpenRead(path);
			int num = fileStream.ReadByte();
			int num2 = fileStream.ReadByte();
			if (num != 80 || num2 != 75)
			{
				return "不是有效的 jar 文件。";
			}
		}
		catch
		{
			return "无法读取文件。";
		}
		return null;
	}

	internal static void SweepInstalled(string gameModsDir)
	{
		try
		{
			if (!Directory.Exists(gameModsDir))
			{
				return;
			}
			foreach (string item in Directory.EnumerateFiles(gameModsDir, "caketools-ext-*"))
			{
				try
				{
					File.Delete(item);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	internal static IReadOnlyList<string> InstallInto(string gameModsDir, IReadOnlyList<string> modPaths)
	{
		List<string> list = new List<string>();
		if (modPaths.Count == 0)
		{
			return list;
		}
		Directory.CreateDirectory(gameModsDir);
		foreach (string modPath in modPaths)
		{
			string text = Path.Combine(gameModsDir, "caketools-ext-" + Path.GetFileName(modPath));
			File.Copy(modPath, text, overwrite: true);
			list.Add(text);
		}
		return list;
	}

	internal static async Task UninstallAsync(IReadOnlyList<string> installed)
	{
		foreach (string path in installed)
		{
			for (int attempt = 0; attempt < 10; attempt++)
			{
				try
				{
					if (File.Exists(path))
					{
						File.Delete(path);
					}
				}
				catch
				{
					await Task.Delay(100);
					continue;
				}
				break;
			}
		}
	}
}
