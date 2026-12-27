using System;
using System.Runtime.InteropServices;

namespace CakeTools;

internal static class Win32
{
	internal struct MemoryBasicInformation
	{
		internal nint BaseAddress;

		internal nint AllocationBase;

		internal uint AllocationProtect;

		internal nuint RegionSize;

		internal uint State;

		internal uint Protect;

		internal uint Type;
	}

	internal const uint MEM_COMMIT = 4096u;

	internal const uint MEM_RESERVE = 8192u;

	internal const uint MEM_RELEASE = 32768u;

	internal const uint PAGE_READWRITE = 4u;

	internal const uint PAGE_EXECUTE_READWRITE = 64u;

	internal const uint PAGE_READONLY = 2u;

	internal const uint FILE_MAP_READ = 4u;

	internal const uint PROCESS_QUERY_LIMITED_INFORMATION = 4096u;

	internal const uint PAGE_GUARD = 256u;

	internal const uint PAGE_NOACCESS = 1u;

	internal const uint PROCESS_TERMINATE = 1u;

	internal const uint SYNCHRONIZE = 1048576u;

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern uint GetCurrentProcessId();

	[DllImport("kernel32.dll")]
	internal static extern nint GetCurrentProcess();

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern nint OpenProcess(uint access, bool inherit, int pid);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool GetProcessTimes(nint process, out long creation, out long exit, out long kernel, out long user);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool GetExitCodeProcess(nint process, out uint code);

	[DllImport("kernel32.dll")]
	internal static extern bool CloseHandle(nint handle);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern nint VirtualAlloc(nint address, nuint size, uint type, uint protect);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool VirtualFree(nint address, nuint size, uint type);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint previous);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern void RtlZeroMemory(nint destination, nuint length);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool ReadProcessMemory(nint process, nint address, byte[] buffer, nuint size, out nuint read);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern nuint VirtualQuery(nint address, out MemoryBasicInformation buffer, nuint length);

	internal static bool IsReadable(nint address, int size)
	{
		if (address == IntPtr.Zero || size <= 0)
		{
			return false;
		}
		nint address2 = address;
		nint num = address + size;
		while (((IntPtr)address2).ToInt64() < ((IntPtr)num).ToInt64())
		{
			if (VirtualQuery(address2, out var buffer, (nuint)Marshal.SizeOf<MemoryBasicInformation>()) == UIntPtr.Zero)
			{
				return false;
			}
			if (buffer.State != 4096)
			{
				return false;
			}
			if ((buffer.Protect & 0x100) != 0 || (buffer.Protect & 1) != 0)
			{
				return false;
			}
			long num2 = ((IntPtr)buffer.BaseAddress).ToInt64() + (long)((UIntPtr)buffer.RegionSize).ToUInt64();
			if (num2 <= ((IntPtr)address2).ToInt64())
			{
				return false;
			}
			address2 = (nint)num2;
		}
		return true;
	}

	internal static bool TryReadSlot(nint slot, out ulong value)
	{
		value = 0uL;
		if (!IsReadable(slot, IntPtr.Size))
		{
			return false;
		}
		byte[] array = new byte[8];
		if (!ReadProcessMemory(GetCurrentProcess(), slot, array, (nuint)IntPtr.Size, out var read) || ((UIntPtr)read).ToUInt64() != (ulong)IntPtr.Size)
		{
			return false;
		}
		value = ((IntPtr.Size == 8) ? BitConverter.ToUInt64(array, 0) : BitConverter.ToUInt32(array, 0));
		return true;
	}

	internal static bool TryReadInt32(nint slot, out int value)
	{
		value = 0;
		if (!IsReadable(slot, 4))
		{
			return false;
		}
		byte[] array = new byte[4];
		if (!ReadProcessMemory(GetCurrentProcess(), slot, array, 4u, out var read) || ((UIntPtr)read).ToUInt64() != 4)
		{
			return false;
		}
		value = BitConverter.ToInt32(array, 0);
		return true;
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	internal static extern nint GetModuleHandleW(string? name);

	[DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
	internal static extern nint GetProcAddress(nint module, string name);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	internal static extern nint LoadLibraryW(string path);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool IsDebuggerPresent();

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool CheckRemoteDebuggerPresent(nint process, out bool debuggerPresent);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern bool TerminateProcess(nint process, uint exitCode);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern nint CreateFileMappingW(nint file, nint attributes, uint protect, uint high, uint low, string? name);

	[DllImport("kernel32.dll", SetLastError = true)]
	internal static extern nint MapViewOfFile(nint mapping, uint access, uint high, uint low, nuint length);

	[DllImport("kernel32.dll")]
	internal static extern bool UnmapViewOfFile(nint address);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	internal static extern int MessageBoxW(nint owner, string text, string caption, uint type);

	internal static void ZeroBytes(nint address, int length)
	{
		if (address != IntPtr.Zero && length > 0)
		{
			RtlZeroMemory(address, (nuint)length);
		}
	}
}
