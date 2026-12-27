using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class NativeLaunchHandle(Process process, NativeModSocketServer socket, LauncherControlServer controlServer, string windowKeyword = "Minecraft", IReadOnlyList<string>? installedMods = null, string? instanceDir = null, CancellationTokenSource? traceStop = null) : IAsyncDisposable
{
	private delegate bool EnumWindowsProc(nint hwnd, nint param);

	internal bool IsGameRunning
	{
		get
		{
			try
			{
				return !process.HasExited;
			}
			catch
			{
				return false;
			}
		}
	}

	internal int ProcessId
	{
		get
		{
			try
			{
				return process.Id;
			}
			catch
			{
				return 0;
			}
		}
	}

	internal string WindowKeyword => windowKeyword;

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumWindowsProc callback, nint param);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(nint hwnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(nint hwnd, StringBuilder text, int max);

	internal string? TryGetProcessToken()
	{
		try
		{
			long num = process.StartTime.ToFileTimeUtc();
			int processId = ProcessId;
			return (processId > 0 && num > 0) ? $"@pid:{processId}:{num}" : null;
		}
		catch
		{
			return null;
		}
	}

	internal string? TryGetWindowToken()
	{
		try
		{
			process.Refresh();
			nint num = FindGameWindow(ProcessId);
			if (num == IntPtr.Zero)
			{
				num = process.MainWindowHandle;
			}
			if (num == IntPtr.Zero)
			{
				return null;
			}
			long value = process.StartTime.ToFileTimeUtc();
			return $"@window:{num}:{ProcessId}:{value}";
		}
		catch
		{
			return null;
		}
	}

	private static nint FindGameWindow(int pid)
	{
		nint found = IntPtr.Zero;
		try
		{
			EnumWindows(delegate(nint hwnd, nint _)
			{
				if (!IsWindowVisible(hwnd))
				{
					return true;
				}
				if (GetWindowThreadProcessId(hwnd, out var pid2) == 0 || pid2 != (uint)pid)
				{
					return true;
				}
				StringBuilder stringBuilder = new StringBuilder(64);
				GetClassName(hwnd, stringBuilder, stringBuilder.Capacity);
				if (stringBuilder.ToString() != "GLFW30")
				{
					return true;
				}
				found = hwnd;
				return false;
			}, IntPtr.Zero);
		}
		catch
		{
		}
		return found;
	}

	internal void ForceKill()
	{
		int processId = ProcessId;
		if (processId > 0 && NativeGameLaunch.ForceKillProcessTree(processId))
		{
			return;
		}
		try
		{
			process.Kill(entireProcessTree: true);
		}
		catch
		{
		}
	}

	public async ValueTask DisposeAsync()
	{
		try
		{
			traceStop?.Cancel();
		}
		catch
		{
		}
		await socket.DisposeAsync();
		await controlServer.DisposeAsync();
		if (instanceDir == null)
		{
			IReadOnlyList<string> readOnlyList = installedMods;
			if (readOnlyList == null || readOnlyList.Count <= 0)
			{
				goto IL_0256;
			}
		}
		bool flag;
		try
		{
			using CancellationTokenSource wait = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
			await process.WaitForExitAsync(wait.Token);
			flag = true;
		}
		catch
		{
			flag = !IsGameRunning;
		}
		if (flag && installedMods != null)
		{
			await NativeModLibrary.UninstallAsync(installedMods);
		}
		goto IL_0256;
		IL_0256:
		if (!IsGameRunning && instanceDir != null)
		{
			try
			{
				Directory.Delete(instanceDir, recursive: true);
			}
			catch
			{
			}
		}
		process.Dispose();
	}
}
