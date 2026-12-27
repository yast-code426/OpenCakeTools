using System;
using System.IO;
using System.Security.Cryptography;

namespace CakeTools;

internal static class TelemetryIdentity
{
	private static readonly object Gate = new object();

	private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "telemetry-id.dpapi");

	private static string? cached;

	internal static string? TryGet()
	{
		lock (Gate)
		{
			if (cached != null)
			{
				return cached;
			}
			try
			{
				if (File.Exists(FilePath))
				{
					byte[] array = ConfigStore.Transform(File.ReadAllBytes(FilePath), protect: false);
					try
					{
						string text = Convert.ToHexString(array).ToLowerInvariant();
						if (array.Length == 32)
						{
							return cached = text;
						}
					}
					finally
					{
						CryptographicOperations.ZeroMemory(array);
					}
				}
				byte[] bytes = RandomNumberGenerator.GetBytes(32);
				try
				{
					byte[] array2 = ConfigStore.Transform(bytes, protect: true);
					try
					{
						Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
						string text2 = FilePath + ".tmp";
						File.WriteAllBytes(text2, array2);
						File.Move(text2, FilePath, overwrite: true);
					}
					finally
					{
						CryptographicOperations.ZeroMemory(array2);
					}
					return cached = Convert.ToHexString(bytes).ToLowerInvariant();
				}
				finally
				{
					CryptographicOperations.ZeroMemory(bytes);
				}
			}
			catch
			{
				return null;
			}
		}
	}
}
