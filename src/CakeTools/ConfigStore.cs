using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace CakeTools;

internal static class ConfigStore
{
	private struct Blob
	{
		public int Length;

		public nint Data;
	}

	private static readonly string PathName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "credentials.dpapi");

	[DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool CryptProtectData(ref Blob input, string? description, nint entropy, nint reserved, nint prompt, uint flags, out Blob output);

	[DllImport("crypt32.dll", SetLastError = true)]
	private static extern bool CryptUnprotectData(ref Blob input, nint description, nint entropy, nint reserved, nint prompt, uint flags, out Blob output);

	[DllImport("kernel32.dll")]
	private static extern nint LocalFree(nint p);

	internal static byte[] Transform(byte[] bytes, bool protect)
	{
		Blob input = new Blob
		{
			Length = bytes.Length,
			Data = Marshal.AllocHGlobal(bytes.Length)
		};
		Blob output = default(Blob);
		try
		{
			Marshal.Copy(bytes, 0, input.Data, bytes.Length);
			if (!(protect ? CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1u, out output) : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1u, out output)))
			{
				throw new CryptographicException(Marshal.GetLastWin32Error());
			}
			byte[] array = new byte[output.Length];
			Marshal.Copy(output.Data, array, 0, array.Length);
			return array;
		}
		finally
		{
			Marshal.Copy(new byte[input.Length], 0, input.Data, input.Length);
			Marshal.FreeHGlobal(input.Data);
			if (output.Data != IntPtr.Zero)
			{
				Marshal.Copy(new byte[output.Length], 0, output.Data, output.Length);
				LocalFree(output.Data);
			}
		}
	}

	internal static void Save(Settings settings)
	{
		byte[] array = JsonSerializer.SerializeToUtf8Bytes(settings, CakeAccountJsonContext.Default.Settings);
		try
		{
			byte[] bytes = Transform(array, protect: true);
			Directory.CreateDirectory(Path.GetDirectoryName(PathName));
			string text = PathName + ".tmp";
			File.WriteAllBytes(text, bytes);
			File.Move(text, PathName, overwrite: true);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
	}

	internal static Settings? Load()
	{
		if (!File.Exists(PathName))
		{
			return null;
		}
		byte[] array = Transform(File.ReadAllBytes(PathName), protect: false);
		try
		{
			return JsonSerializer.Deserialize(array, CakeAccountJsonContext.Default.Settings);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
	}

	internal static void Delete()
	{
		if (File.Exists(PathName))
		{
			File.Delete(PathName);
		}
	}
}
