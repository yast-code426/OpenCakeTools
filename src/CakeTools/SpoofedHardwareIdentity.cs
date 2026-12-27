using System;
using System.Security.Cryptography;

namespace CakeTools;

internal sealed class SpoofedHardwareIdentity
{
	private static readonly Lazy<SpoofedHardwareIdentity> Instance = new Lazy<SpoofedHardwareIdentity>(() => new SpoofedHardwareIdentity());

	private static readonly string[] CpuTypes = new string[12]
	{
		"Intel(R) Core(TM) i5-12400F", "Intel(R) Core(TM) i7-12700K", "Intel(R) Core(TM) i5-13600KF", "Intel(R) Core(TM) i7-13700K", "Intel(R) Core(TM) i9-13900K", "Intel(R) Core(TM) i5-14600K", "Intel(R) Core(TM) i7-14700K", "AMD Ryzen 5 5600X 6-Core Processor", "AMD Ryzen 7 5800X3D 8-Core Processor", "AMD Ryzen 5 7600X 6-Core Processor",
		"AMD Ryzen 7 7800X3D 8-Core Processor", "AMD Ryzen 9 7950X 16-Core Processor"
	};

	private static readonly string[] VideoCards = new string[9] { "NVIDIA GeForce RTX 3060", "NVIDIA GeForce RTX 3070", "NVIDIA GeForce RTX 3080", "NVIDIA GeForce RTX 4060", "NVIDIA GeForce RTX 4070", "NVIDIA GeForce RTX 4080", "NVIDIA GeForce GTX 1660 SUPER", "AMD Radeon RX 6700 XT", "AMD Radeon RX 7800 XT" };

	private static readonly string[] RamSizes = new string[4] { "17179869184", "34359738368", "25769803776", "8589934592" };

	internal static SpoofedHardwareIdentity Current => Instance.Value;

	internal string MacAddress { get; }

	internal string Udid { get; }

	internal string DiskSerial { get; }

	internal string CpuType { get; }

	internal string VideoCard { get; }

	internal string RamSize { get; }

	internal string MachineGuid { get; }

	private SpoofedHardwareIdentity()
	{
		byte[] bytes = RandomNumberGenerator.GetBytes(32);
		MacAddress = GenerateMac(bytes);
		Udid = GenerateUdid(bytes);
		DiskSerial = GenerateDiskSerial(bytes);
		CpuType = PickRandom(CpuTypes, bytes[16]);
		VideoCard = PickRandom(VideoCards, bytes[17]);
		RamSize = PickRandom(RamSizes, bytes[18]);
		MachineGuid = Guid.NewGuid().ToString();
	}

	private static string GenerateMac(byte[] seed)
	{
		byte[] array = new byte[6];
		Array.Copy(seed, 0, array, 0, 6);
		array[0] = (byte)((array[0] & 0xFE) | 2);
		return Convert.ToHexString(array);
	}

	private static string GenerateUdid(byte[] seed)
	{
		byte[] array = new byte[8];
		Array.Copy(seed, 8, array, 0, 8);
		return Convert.ToHexString(array);
	}

	private static string GenerateDiskSerial(byte[] seed)
	{
		return BitConverter.ToUInt32(seed, 20).ToString("X8");
	}

	private static string PickRandom(string[] options, byte seed)
	{
		return options[seed % options.Length];
	}
}
