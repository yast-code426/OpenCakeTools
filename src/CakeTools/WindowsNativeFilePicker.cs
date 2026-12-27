using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class WindowsNativeFilePicker(string? filter = null, string? defaultExtension = null) : INativeFilePicker
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct OpenFileName
	{
		public int lStructSize;

		public nint hwndOwner;

		public nint hInstance;

		public nint lpstrFilter;

		public nint lpstrCustomFilter;

		public int nMaxCustFilter;

		public int nFilterIndex;

		public nint lpstrFile;

		public int nMaxFile;

		public nint lpstrFileTitle;

		public int nMaxFileTitle;

		public nint lpstrInitialDir;

		public nint lpstrTitle;

		public int Flags;

		public short nFileOffset;

		public short nFileExtension;

		public nint lpstrDefExt;

		public nint lCustData;

		public nint lpfnHook;

		public nint lpTemplateName;

		public nint pvReserved;

		public int dwReserved;

		public int FlagsEx;
	}

	private const string JarFilter = "Minecraft Mod (*.jar)\0*.jar\0所有文件 (*.*)\0*.*\0\0";

	private const int OFN_FILEMUSTEXIST = 4096;

	private const int OFN_PATHMUSTEXIST = 2048;

	private const int OFN_HIDEREADONLY = 4;

	private const int OFN_NOCHANGEDIR = 8;

	private const int OFN_ALLOWMULTISELECT = 512;

	private const int OFN_EXPLORER = 524288;

	public Task<IReadOnlyList<string>> PickFiles(string title, CancellationToken token)
	{
		TaskCompletionSource<IReadOnlyList<string>> completion = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				completion.SetResult(Show(title));
			}
			catch (Exception exception)
			{
				completion.SetException(exception);
			}
		});
		thread.IsBackground = true;
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		return completion.Task.WaitAsync(token);
	}

	[DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", SetLastError = true)]
	private static extern bool GetOpenFileName(ref OpenFileName ofn);

	[DllImport("comdlg32.dll")]
	private static extern int CommDlgExtendedError();

	private IReadOnlyList<string> Show(string title)
	{
		string? s = filter ?? "Minecraft Mod (*.jar)\0*.jar\0所有文件 (*.*)\0*.*\0\0";
		nint num = Marshal.AllocCoTaskMem(131072);
		nint num2 = Marshal.StringToCoTaskMemUni(s);
		nint num3 = Marshal.StringToCoTaskMemUni(title);
		nint num4 = ((defaultExtension == null) ? IntPtr.Zero : Marshal.StringToCoTaskMemUni(defaultExtension));
		try
		{
			for (int i = 0; i < 65536; i++)
			{
				Marshal.WriteInt16(num, i * 2, 0);
			}
			OpenFileName ofn = new OpenFileName
			{
				lStructSize = Marshal.SizeOf<OpenFileName>(),
				lpstrFilter = num2,
				nFilterIndex = 1,
				lpstrFile = num,
				nMaxFile = 65536,
				lpstrTitle = num3,
				lpstrDefExt = num4,
				Flags = (0x180C | ((defaultExtension == null) ? 512 : 0) | 0x80000)
			};
			if (!GetOpenFileName(ref ofn))
			{
				if (CommDlgExtendedError() == 0)
				{
					return Array.Empty<string>();
				}
				throw new WebGuiFailure("打开文件选择框失败。", 409);
			}
			return Parse(Marshal.PtrToStringUni(num, 65536) ?? "");
		}
		finally
		{
			Marshal.FreeCoTaskMem(num);
			Marshal.FreeCoTaskMem(num2);
			Marshal.FreeCoTaskMem(num3);
			if (num4 != IntPtr.Zero)
			{
				Marshal.FreeCoTaskMem(num4);
			}
		}
	}

	private static IReadOnlyList<string> Parse(string raw)
	{
		string[] array = raw.Split('\0', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return Array.Empty<string>();
		}
		if (array.Length == 1)
		{
			return new _003C_003Ez__ReadOnlySingleElementList<string>(array[0]);
		}
		string dir = array[0];
		return (from name in array.Skip(1)
			select Path.Combine(dir, name)).ToArray();
	}
}
