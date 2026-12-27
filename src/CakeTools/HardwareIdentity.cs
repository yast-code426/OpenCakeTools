using System;
using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace CakeTools;

internal static class HardwareIdentity
{
	private sealed class Restore(Action action) : IDisposable
	{
		private int done;

		public void Dispose()
		{
			if (Interlocked.Exchange(ref done, 1) == 0)
			{
				action();
			}
		}
	}

	internal const string Unavailable = "unavailable";

	private const string Prefix = "CTHW|";

	private static readonly object Gate = new object();

	private static string? cached;

	private static HardwareParts? lastParts;

	private const uint ProviderFirm = 1179210317u;

	private const uint RawSmbios = 1381190978u;

	internal static HardwareParts Parts
	{
		get
		{
			GetHwid();
			lock (Gate)
			{
				return lastParts;
			}
		}
	}

	internal static string GetHwid()
	{
		string text = Volatile.Read(in cached);
		if (text != null)
		{
			return text;
		}
		lock (Gate)
		{
			if (cached == null)
			{
				(string Hwid, HardwareParts Parts) tuple = Compute();
				string item = tuple.Hwid;
				lastParts = tuple.Parts;
				cached = item;
			}
			return cached;
		}
	}

	internal static IDisposable Override(string? value)
	{
		lock (Gate)
		{
			string previous = cached;
			HardwareParts previousParts = lastParts;
			cached = value;
			return new Restore(delegate
			{
				lock (Gate)
				{
					cached = previous;
					lastParts = previousParts;
				}
			});
		}
	}

	internal static string Derive(string machineGuid, string volumeSerial, string cpuSignature, string biosUuid)
	{
		string s = "CTHW|" + Or(machineGuid) + "|" + Or(volumeSerial) + "|" + Or(cpuSignature) + "|" + Or(biosUuid);
		byte[] bytes = Encoding.UTF8.GetBytes(s);
		byte[] array = SHA256.HashData(bytes);
		try
		{
			return Convert.ToHexString(array).ToLowerInvariant();
		}
		finally
		{
			CryptographicOperations.ZeroMemory(bytes);
			CryptographicOperations.ZeroMemory(array);
		}
		static string Or(string value)
		{
			if (!string.IsNullOrWhiteSpace(value))
			{
				return value.ToLowerInvariant();
			}
			return "unavailable";
		}
	}

	private static (string Hwid, HardwareParts Parts) Compute()
	{
		(string, string) tuple = ReadMachineGuid();
		(string, string) tuple2 = ReadSystemVolumeSerial();
		(string, string) tuple3 = ReadCpuSignature();
		(string, string) tuple4 = ReadBiosUuid();
		return (Hwid: Derive(tuple.Item1, tuple2.Item1, tuple3.Item1, tuple4.Item1), Parts: new HardwareParts(tuple.Item1, tuple2.Item1, tuple3.Item1, tuple4.Item1, tuple.Item2, tuple2.Item2, tuple3.Item2, tuple4.Item2));
	}

	private static (string Value, string Source) ReadMachineGuid()
	{
		RegistryView[] array = new RegistryView[2]
		{
			RegistryView.Registry64,
			RegistryView.Registry32
		};
		foreach (RegistryView view in array)
		{
			try
			{
				using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view).OpenSubKey("SOFTWARE\\Microsoft\\Cryptography", writable: false);
				if (registryKey?.GetValue("MachineGuid") is string value && !string.IsNullOrWhiteSpace(value))
				{
					return (Value: Sanitize(value), Source: "registry");
				}
			}
			catch
			{
			}
		}
		return (Value: "unavailable", Source: "unavailable");
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool GetVolumeInformationW(string root, StringBuilder? volumeName, int nameSize, out uint serial, out uint maxComponent, out uint flags, StringBuilder? fileSystem, int fsSize);

	private static (string Value, string Source) ReadSystemVolumeSerial()
	{
		try
		{
			string text = Environment.GetEnvironmentVariable("SystemDrive") ?? "C:";
			int length = text.Length;
			if ((length <= 2 && length != 0) || 1 == 0)
			{
				string text2 = text;
				if (text2[text2.Length - 1] == ':')
				{
					goto IL_0043;
				}
			}
			text = "C:";
			goto IL_0043;
			IL_0043:
			if (!GetVolumeInformationW(text + "\\", null, 0, out var serial, out var _, out var _, null, 0))
			{
				return (Value: "unavailable", Source: "unavailable");
			}
			return (Value: serial.ToString("X8", CultureInfo.InvariantCulture), Source: "volume");
		}
		catch
		{
			return (Value: "unavailable", Source: "unavailable");
		}
	}

	private static (string Value, string Source) ReadCpuSignature()
	{
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", writable: false);
			if (registryKey == null)
			{
				return (Value: "unavailable", Source: "unavailable");
			}
			string text = (registryKey.GetValue("ProcessorNameString") as string) ?? "";
			string text2 = (registryKey.GetValue("Identifier") as string) ?? "";
			if (string.IsNullOrWhiteSpace(text) && string.IsNullOrWhiteSpace(text2))
			{
				return (Value: "unavailable", Source: "unavailable");
			}
			return (Value: Sanitize(text + "|" + text2), Source: "registry");
		}
		catch
		{
			return (Value: "unavailable", Source: "unavailable");
		}
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern uint GetSystemFirmwareTable(uint signature, uint table, byte[]? buffer, uint size);

	private static (string Value, string Source) ReadBiosUuid()
	{
		try
		{
			string text = ReadSmbiosUuid();
			if (text != null)
			{
				return (Value: text, Source: "smbios");
			}
		}
		catch
		{
		}
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey("SYSTEM\\HardwareConfig", writable: false);
			if (registryKey?.GetValue("LastConfig") is string value && !string.IsNullOrWhiteSpace(value))
			{
				return (Value: "hwcfg:" + Sanitize(value), Source: "registry");
			}
		}
		catch
		{
		}
		return (Value: "unavailable", Source: "unavailable");
	}

	private static string? ReadSmbiosUuid()
	{
		uint systemFirmwareTable = GetSystemFirmwareTable(1179210317u, 1381190978u, null, 0u);
		if ((systemFirmwareTable > 1048576 || systemFirmwareTable == 0) ? true : false)
		{
			return null;
		}
		byte[] array = new byte[systemFirmwareTable];
		try
		{
			if (GetSystemFirmwareTable(1179210317u, 1381190978u, array, systemFirmwareTable) != systemFirmwareTable)
			{
				return null;
			}
			ReadOnlySpan<byte> readOnlySpan = array.AsSpan();
			if (readOnlySpan.Length < 12)
			{
				return null;
			}
			int num = Math.Min(readOnlySpan.Length, (int)(8 + Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(readOnlySpan.Slice(4)), (uint)readOnlySpan.Length)));
			int num2 = 8;
			while (num2 + 4 <= num)
			{
				byte b = readOnlySpan[num2];
				int num3 = readOnlySpan[num2 + 1];
				if (num3 < 4 || num2 + num3 > num)
				{
					break;
				}
				if (b == 1 && num3 >= 24)
				{
					ReadOnlySpan<byte> readOnlySpan2 = readOnlySpan.Slice(num2 + 8, 16);
					if (!AllZero(readOnlySpan2) && !AllOnes(readOnlySpan2))
					{
						return FormatSmbiosUuid(readOnlySpan2);
					}
				}
				int i;
				for (i = num2 + num3; i + 1 < num && (readOnlySpan[i] != 0 || readOnlySpan[i + 1] != 0); i++)
				{
				}
				i += 2;
				if (i <= num2)
				{
					break;
				}
				num2 = i;
			}
			return null;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
	}

	private static bool AllZero(ReadOnlySpan<byte> value)
	{
		ReadOnlySpan<byte> readOnlySpan = value;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (readOnlySpan[i] != 0)
			{
				return false;
			}
		}
		return true;
	}

	private static bool AllOnes(ReadOnlySpan<byte> value)
	{
		ReadOnlySpan<byte> readOnlySpan = value;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (readOnlySpan[i] != byte.MaxValue)
			{
				return false;
			}
		}
		return true;
	}

	internal static string FormatSmbiosUuid(ReadOnlySpan<byte> raw)
	{
		if (raw.Length != 16)
		{
			throw new ArgumentException("UUID 长度无效。", "raw");
		}
		return BinaryPrimitives.ReadUInt32LittleEndian(raw).ToString("X8", CultureInfo.InvariantCulture) + "-" + BinaryPrimitives.ReadUInt16LittleEndian(raw.Slice(4)).ToString("X4", CultureInfo.InvariantCulture) + "-" + BinaryPrimitives.ReadUInt16LittleEndian(raw.Slice(6)).ToString("X4", CultureInfo.InvariantCulture) + "-" + Convert.ToHexString(raw.Slice(8, 2)) + "-" + Convert.ToHexString(raw.Slice(10));
	}

	private static string Sanitize(string value)
	{
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		string text = value.Trim();
		foreach (char c in text)
		{
			bool flag = ((c < ' ' || c > '~') ? true : false);
			stringBuilder.Append(flag ? ' ' : c);
		}
		string text2 = stringBuilder.ToString();
		if (text2.Length <= 256)
		{
			return text2;
		}
		return text2.Substring(0, 256);
	}

	internal static void SelfCheck()
	{
		string s = "CTHW|11111111-2222-3333-4444-555555555555|0a1b2c3d|intel(r) core(tm) i7|4c4c4544-0038-5a10-8051-b4c04f4b4332";
		string text = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
		Check(Derive("11111111-2222-3333-4444-555555555555", "0A1B2C3D", "Intel(R) Core(TM) i7", "4C4C4544-0038-5A10-8051-B4C04F4B4332") == text, "CTHW material digest");
		Check(IsLowerHex(text) && text.Length == 64, "hwid is 64 lowercase hex");
		Check(Derive("", " ", "", "") == Derive("unavailable", "unavailable", "unavailable", "unavailable"), "missing facts fall back to a stable marker");
		Check(Derive("ABC", "DEF", "G", "H") == Derive("abc", "def", "g", "h"), "derivation lowercases its inputs");
		Check(FormatSmbiosUuid(new byte[16]
		{
			68, 69, 76, 76, 0, 56, 90, 16, 128, 81,
			180, 192, 79, 75, 67, 50
		}) == "4C4C4544-3800-105A-8051-B4C04F4B4332", "SMBIOS type 1 UUID layout");
		string hwid = GetHwid();
		Check(IsLowerHex(hwid) && hwid.Length == 64, "live hwid format");
		Check((object)hwid == GetHwid(), "hwid is cached for the process");
		Check(Parts.CpuSource.Length > 0 && Parts.BiosSource.Length > 0, "hardware parts report their source");
		using (Override("f".PadLeft(64, 'f')))
		{
			Check(GetHwid() == "f".PadLeft(64, 'f'), "override hook applies");
			Check(IsLowerHex(hwid) && hwid.Length == 64, "override does not corrupt earlier values");
		}
		Check(GetHwid() == hwid, "override restores the previous value");
		static void Check(bool ok, string reason)
		{
			if (!ok)
			{
				throw new Exception("HardwareIdentity: " + reason);
			}
		}
	}

	private static bool IsLowerHex(string value)
	{
		for (int i = 0; i < value.Length; i++)
		{
			bool flag;
			switch (value[i])
			{
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case 'a':
			case 'b':
			case 'c':
			case 'd':
			case 'e':
			case 'f':
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}
}
