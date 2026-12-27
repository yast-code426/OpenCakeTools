using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace CakeTools;

internal static class ProcessProtection
{
	private sealed class IatWalkException : Exception
	{
		public IatWalkException(string message)
			: base(message)
		{
		}
	}

	internal const int DeathCode = 57005;

	internal const int MonitorIntervalMilliseconds = 10000;

	internal const string NoDebuggerVariable = "CAKE_ALLOW_DEBUGGER";

	private static int monitorStarted;

	private static int armed = 1;

	private static int dumpGuardState;

	private static string dumpGuardDetail = "";

	private static int rejectionCount;

	private static volatile string? lastRejection;

	private static readonly byte[] StubCode = new byte[8] { 51, 192, 186, 13, 0, 0, 192, 195 };

	private static readonly bool dumpGuardAllowed;

	private static readonly object StubGate;

	private static nint stubAddress;

	internal static bool Armed => Volatile.Read(in armed) != 0;

	internal static int RejectionCount => Volatile.Read(in rejectionCount);

	internal static string? LastRejection => lastRejection;

	internal static string DumpGuardDetail => dumpGuardDetail;

	internal static bool DumpGuardInstalled => Volatile.Read(in dumpGuardState) == 1;

	internal static string DumpGuardStatus => Volatile.Read(in dumpGuardState) switch
	{
		1 => "active:" + dumpGuardDetail, 
		2 => "skipped:" + dumpGuardDetail, 
		_ => "unattempted", 
	};

	private static void Terminate(string reason)
	{
		if (Interlocked.Exchange(ref armed, 0) != 0)
		{
			Interlocked.Exchange(ref rejectionCount, 1);
			lastRejection = reason;
			try
			{
				Console.Error.WriteLine($"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] 检测到调试器（{reason}），进程已终止。");
				Console.Out.Flush();
				Console.Error.Flush();
			}
			catch
			{
			}
			Environment.Exit(57005);
		}
	}

	internal static void HideThread()
	{
		try
		{
			if (NtSetInformationThread(GetCurrentThread(), 17, IntPtr.Zero, 0) >= 0)
			{
				return;
			}
		}
		catch
		{
		}
		try
		{
			HideCurrentThreadFromDebugger();
		}
		catch
		{
		}
	}

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentThread();

	[DllImport("ntdll.dll")]
	private static extern int NtSetInformationThread(nint thread, int informationClass, nint information, int length);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool HideCurrentThreadFromDebugger();

	[DllImport("ntdll.dll")]
	private static extern int NtQueryInformationProcess(nint process, int informationClass, ref nint buffer, int length, out int returned);

	[DllImport("ntdll.dll")]
	private static extern int NtQueryInformationProcess(nint process, int informationClass, byte[] buffer, int length, out int returned);

	internal static string? CheckDebugger(bool deep)
	{
		try
		{
			if (Win32.IsDebuggerPresent())
			{
				return "IsDebuggerPresent";
			}
			if (Win32.CheckRemoteDebuggerPresent(Win32.GetCurrentProcess(), out var debuggerPresent) && debuggerPresent)
			{
				return "CheckRemoteDebuggerPresent";
			}
		}
		catch (Exception ex)
		{
			try
			{
				Console.Error.WriteLine("调试器探测失败（已跳过）：" + ex.GetType().Name);
			}
			catch
			{
			}
		}
		if (!deep)
		{
			return null;
		}
		nint currentProcess = Win32.GetCurrentProcess();
		int returned;
		try
		{
			nint buffer = IntPtr.Zero;
			if (NtQueryInformationProcess(currentProcess, 7, ref buffer, IntPtr.Size, out returned) >= 0 && buffer != IntPtr.Zero)
			{
				return "ProcessDebugPort";
			}
		}
		catch
		{
		}
		try
		{
			byte[] array = new byte[4];
			if (NtQueryInformationProcess(currentProcess, 31, array, array.Length, out returned) >= 0 && BitConverter.ToInt32(array, 0) == 0)
			{
				return "ProcessDebugFlags";
			}
		}
		catch
		{
		}
		try
		{
			nint buffer2 = IntPtr.Zero;
			if (NtQueryInformationProcess(currentProcess, 30, ref buffer2, IntPtr.Size, out returned) == 0 && buffer2 != IntPtr.Zero)
			{
				return "ProcessDebugObjectHandle";
			}
		}
		catch
		{
		}
		return null;
	}

	internal static void Start(Action<string>? log = null, bool monitor = true)
	{
		string text = CheckDebugger(deep: true);
		if (text != null)
		{
			if (!DebuggerAllowed())
			{
				Terminate(text);
				return;
			}
			log?.Invoke("已允许调试器运行（CAKE_ALLOW_DEBUGGER=1）。");
		}
		HideThread();
		InstallDumpGuard(log);
		if (monitor && Interlocked.Exchange(ref monitorStarted, 1) == 0)
		{
			Thread thread = new Thread((ThreadStart)delegate
			{
				MonitorLoop(log);
			});
			thread.IsBackground = true;
			thread.Name = "CakeTools.Shield";
			thread.Start();
		}
	}

	private static bool DebuggerAllowed()
	{
		try
		{
			return Environment.GetEnvironmentVariable("CAKE_ALLOW_DEBUGGER") == "1";
		}
		catch
		{
			return false;
		}
	}

	private static void MonitorLoop(Action<string>? log)
	{
		HideThread();
		while (Armed)
		{
			Thread.Sleep(10000);
			if (Armed && !DebuggerAllowed())
			{
				string text = CheckDebugger(deep: false);
				if (text != null)
				{
					Terminate(text);
					break;
				}
			}
		}
	}

	internal static bool TryBlockMiniDumpWriteDump(out string detail)
	{
		detail = "";
		try
		{
			nint moduleHandleW = Win32.GetModuleHandleW(null);
			if (moduleHandleW == IntPtr.Zero)
			{
				detail = "无法定位当前模块";
				return false;
			}
			nint num = ResolveMiniDumpWriteDump();
			if (num == IntPtr.Zero)
			{
				detail = "未解析到 dbghelp!MiniDumpWriteDump";
				return false;
			}
			nint num2 = CreateStub();
			if (num2 == IntPtr.Zero)
			{
				detail = "无法创建防御存根";
				return false;
			}
			int num3 = PatchImportTable(moduleHandleW, num, num2);
			if (num3 == 0)
			{
				Win32.VirtualFree(num2, UIntPtr.Zero, 32768u);
				detail = "当前模块没有 MiniDumpWriteDump 导入槽";
				return false;
			}
			detail = $"已重定向 {num3} 个 MiniDumpWriteDump 导入槽";
			return true;
		}
		catch (Exception ex)
		{
			detail = "DumpGuard 异常：" + ex.GetType().Name;
			return false;
		}
	}

	internal static void InstallDumpGuard(Action<string>? log = null)
	{
		if (!dumpGuardAllowed)
		{
			Volatile.Write(ref dumpGuardState, 2);
			dumpGuardDetail = "已禁用";
		}
		else if (Interlocked.CompareExchange(ref dumpGuardState, -1, 0) == 0)
		{
			bool flag = false;
			try
			{
				flag = TryBlockMiniDumpWriteDump(out string detail);
				dumpGuardDetail = detail;
			}
			catch (Exception ex)
			{
				dumpGuardDetail = "DumpGuard 异常：" + ex.GetType().Name;
			}
			Volatile.Write(ref dumpGuardState, flag ? 1 : 2);
		}
	}

	private static nint CreateStub()
	{
		lock (StubGate)
		{
			if (stubAddress != IntPtr.Zero)
			{
				return stubAddress;
			}
			nint num = Win32.VirtualAlloc(IntPtr.Zero, (nuint)StubCode.Length, 12288u, 64u);
			if (num == IntPtr.Zero)
			{
				return IntPtr.Zero;
			}
			try
			{
				Marshal.Copy(StubCode, 0, num, StubCode.Length);
				if (!Win32.VirtualProtect(num, (nuint)StubCode.Length, 2u, out var _))
				{
					throw new InvalidOperationException("VirtualProtect failed");
				}
			}
			catch
			{
				Win32.VirtualFree(num, UIntPtr.Zero, 32768u);
				return IntPtr.Zero;
			}
			stubAddress = num;
			return num;
		}
	}

	private static nint ResolveMiniDumpWriteDump()
	{
		try
		{
			nint num = Win32.GetModuleHandleW("dbghelp.dll");
			if (num == IntPtr.Zero)
			{
				num = Win32.GetModuleHandleW("dbgcore.dll");
			}
			if (num == IntPtr.Zero)
			{
				num = Win32.LoadLibraryW(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "dbghelp.dll"));
				if (num == IntPtr.Zero)
				{
					num = Win32.GetModuleHandleW("dbghelp.dll");
				}
			}
			if (num == IntPtr.Zero)
			{
				return IntPtr.Zero;
			}
			return Win32.GetProcAddress(num, "MiniDumpWriteDump");
		}
		catch
		{
			return IntPtr.Zero;
		}
	}

	internal static int PatchImportTable(nint module, nint target, nint replacement)
	{
		if (!Win32.TryReadInt32(module, out var value))
		{
			throw new IatWalkException("缺少 MZ 头");
		}
		if ((ushort)value != 23117)
		{
			throw new IatWalkException("缺少 MZ 头");
		}
		if (!Win32.TryReadInt32(module + 60, out var value2) || value2 <= 0 || value2 > 4096)
		{
			throw new IatWalkException("PE 头偏移无效");
		}
		nint num = module + value2;
		if (!Win32.TryReadInt32(num, out var value3) || value3 != 17744)
		{
			throw new IatWalkException("缺少 PE 头");
		}
		if (!Win32.TryReadInt32(num + 4 + 20, out var value4))
		{
			throw new IatWalkException("可选头不可读");
		}
		int num2 = value2 + 4 + 20;
		int num3 = (ushort)value4 switch
		{
			523 => num2 + 112, 
			267 => num2 + 96, 
			_ => throw new IatWalkException("未知的可选头"), 
		} + 8;
		if (!Win32.TryReadInt32(module + num3, out var value5) || !Win32.TryReadInt32(module + num3 + 4, out var value6))
		{
			throw new IatWalkException("导入目录不可读");
		}
		if (value5 <= 0 || value6 <= 0)
		{
			throw new IatWalkException("没有导入目录");
		}
		int num4 = 0;
		nint num5 = module + value5;
		int num6 = 0;
		while (num6 < 1024)
		{
			if (!Win32.TryReadInt32(num5, out var value7) || !Win32.TryReadInt32(num5 + 16, out var value8))
			{
				throw new IatWalkException("导入描述符不可读");
			}
			if (value8 == 0)
			{
				break;
			}
			nint num7 = module + value8;
			int num8 = 0;
			ulong value9;
			while (num8 < 32768 && Win32.TryReadSlot(num7, out value9) && value9 != 0L)
			{
				if (value9 == (ulong)((IntPtr)target).ToInt64())
				{
					num4 += Replace(num7, replacement);
				}
				num8++;
				num7 += IntPtr.Size;
			}
			if (value7 != 0)
			{
				nint num9 = module + value7;
				int num10 = 0;
				ulong value10;
				while (num10 < 32768 && Win32.TryReadSlot(num9, out value10) && value10 != 0L)
				{
					if (value10 == (ulong)((IntPtr)target).ToInt64())
					{
						num4 += Replace(num9, replacement);
					}
					num10++;
					num9 += IntPtr.Size;
				}
			}
			num6++;
			num5 += 20;
		}
		return num4;
	}

	private static int Replace(nint slot, nint value)
	{
		if (!Win32.IsReadable(slot, IntPtr.Size))
		{
			return 0;
		}
		if (!Win32.VirtualProtect(slot, (nuint)IntPtr.Size, 4u, out var previous))
		{
			return 0;
		}
		try
		{
			if (IntPtr.Size == 8)
			{
				Marshal.WriteInt64(slot, value);
			}
			else
			{
				Marshal.WriteInt32(slot, (int)value);
			}
			return 1;
		}
		finally
		{
			Win32.VirtualProtect(slot, (nuint)IntPtr.Size, previous, out var _);
		}
	}

	internal static bool RefreshDumpGuard(Action<string>? log = null)
	{
		if (DumpGuardInstalled)
		{
			return true;
		}
		if (Volatile.Read(in dumpGuardState) == 0)
		{
			InstallDumpGuard(log);
			return DumpGuardInstalled;
		}
		return false;
	}

	internal static void ReArm()
	{
		Volatile.Write(ref armed, 1);
	}

	internal static void SelfCheck()
	{
		Check(StubCode.Length == 8 && StubCode[0] == 51 && StubCode[^1] == 195, "defensive stub is xor eax/ret");
		Check(Armed, "protection is armed until a detection");
		Check(CheckDebugger(deep: true) == null || DebuggerAllowed(), "startup probe reports a reason only under allow-debugger");
		HideThread();
		InstallDumpGuard();
		string dumpGuardStatus = DumpGuardStatus;
		Check(dumpGuardStatus.StartsWith("active:", StringComparison.Ordinal) || dumpGuardStatus.StartsWith("skipped:", StringComparison.Ordinal) || dumpGuardStatus == "unattempted", "dump guard reports active or skipped, never throws");
		string dumpGuardStatus2 = DumpGuardStatus;
		InstallDumpGuard();
		Check(DumpGuardStatus == dumpGuardStatus2, "dump guard install is idempotent");
		Check(TryBlockMiniDumpWriteDump(out string detail) || detail.Length > 0, "dump guard reports its outcome");
		string environmentVariable = Environment.GetEnvironmentVariable("CAKE_ALLOW_DEBUGGER");
		bool flag = ((environmentVariable == null || !(environmentVariable == "1")) ? true : false);
		Check(flag || DebuggerAllowed(), "allow-debugger switch honoured");
		static void Check(bool ok, string reason)
		{
			if (!ok)
			{
				throw new Exception("ProcessProtection: " + reason);
			}
		}
	}

	static ProcessProtection()
	{
		bool flag;
		switch (Environment.GetEnvironmentVariable("CAKE_DUMP_GUARD"))
		{
		case "1":
		case "true":
		case "yes":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		dumpGuardAllowed = flag;
		StubGate = new object();
	}
}
