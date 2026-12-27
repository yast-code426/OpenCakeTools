using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

namespace CakeTools;

internal static class LauncherHostResource
{
	internal static string Extract()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CakeTools.LauncherNativeHost.jar") ?? throw new AuthFailure("此程序未打包 native 宿主，请使用 Cake Tools 完整构建。");
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		byte[] array = memoryStream.ToArray();
		string path = Convert.ToHexString(SHA256.HashData(array));
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native-host", path);
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "sakura-launcher-native-host.jar");
		if (!File.Exists(text2) || !SHA256.HashData(File.ReadAllBytes(text2)).SequenceEqual(SHA256.HashData(array)))
		{
			string text3 = text2 + "." + Guid.NewGuid().ToString("N") + ".tmp";
			File.WriteAllBytes(text3, array);
			File.Move(text3, text2, overwrite: true);
		}
		return text2;
	}
}
