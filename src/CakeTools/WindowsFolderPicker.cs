using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace CakeTools;

internal static class WindowsFolderPicker
{
	[ComImport]
	[Guid("d57c7288-d4ad-4768-be02-9d969532d960")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IFileOpenDialogNative
	{
		[PreserveSig]
		int Show(nint owner);

		void SetFileTypes(uint count, nint filter);

		void SetFileTypeIndex(uint index);

		void GetFileTypeIndex(out uint index);

		void Advise(nint events, out uint cookie);

		void Unadvise(uint cookie);

		void SetOptions(uint options);

		void GetOptions(out uint options);

		void SetDefaultFolder(nint folder);

		void SetFolder(nint folder);

		void GetFolder(out nint folder);

		void GetCurrentSelection(out nint item);

		void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);

		void GetFileName(out nint name);

		void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);

		void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);

		void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);

		void GetResult(out nint item);

		void AddPlace(nint place, uint position);

		void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);

		void Close(int result);

		void SetClientGuid(ref Guid guid);

		void ClearClientData();

		void SetFilter(nint filter);
	}

	[ComImport]
	[Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellItemNative
	{
		void BindToHandler(nint context, ref Guid handler, ref Guid id, out nint result);

		void GetParent(out nint parent);

		void GetDisplayName(uint type, out nint name);

		void GetAttributes(uint mask, out uint attributes);

		void Compare(nint other, uint hint, out int order);
	}

	[DllImport("ole32.dll")]
	private static extern int CoCreateInstance(ref Guid clsid, nint outer, uint context, ref Guid iid, out nint instance);

	internal static string? Pick(string title)
	{
		string result = null;
		Exception failure = null;
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				result = PickCore(title);
			}
			catch (Exception ex)
			{
				failure = ex;
			}
		});
		thread.IsBackground = true;
		thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		if (!thread.Join(TimeSpan.FromMinutes(3.0)))
		{
			throw new WebGuiFailure("打开文件夹选择框超时，请重试。", 409);
		}
		if (failure != null)
		{
			throw (failure is WebGuiFailure) ? failure : new WebGuiFailure("无法打开文件夹选择框。", 409);
		}
		return result;
	}

	private static string? PickCore(string title)
	{
		Guid clsid = new Guid("dc1c5a9c-e88a-4dde-a5a1-60f82a20aef7");
		Guid iid = new Guid("d57c7288-d4ad-4768-be02-9d969532d960");
		nint instance = IntPtr.Zero;
		try
		{
			if (CoCreateInstance(ref clsid, IntPtr.Zero, 1u, ref iid, out instance) != 0 || instance == IntPtr.Zero)
			{
				throw new WebGuiFailure("无法打开文件夹选择框。", 409);
			}
			object obj = null;
			try
			{
				obj = Marshal.GetObjectForIUnknown(instance);
				if (!(obj is IFileOpenDialogNative fileOpenDialogNative))
				{
					throw new WebGuiFailure("当前系统不支持文件夹选择框。", 409);
				}
				fileOpenDialogNative.SetOptions(2144u);
				fileOpenDialogNative.SetTitle(title);
				if (fileOpenDialogNative.Show(IntPtr.Zero) != 0)
				{
					return null;
				}
				fileOpenDialogNative.GetResult(out var item);
				if (item == IntPtr.Zero)
				{
					return null;
				}
				try
				{
					if (!(Marshal.GetObjectForIUnknown(item) is IShellItemNative shellItemNative))
					{
						return null;
					}
					shellItemNative.GetDisplayName(2147844096u, out var name);
					if (name == IntPtr.Zero)
					{
						return null;
					}
					try
					{
						return Marshal.PtrToStringUni(name);
					}
					finally
					{
						Marshal.FreeCoTaskMem(name);
					}
				}
				finally
				{
					Marshal.Release(item);
				}
			}
			finally
			{
				if (obj != null)
				{
					Marshal.ReleaseComObject(obj);
				}
			}
		}
		finally
		{
			if (instance != IntPtr.Zero)
			{
				Marshal.Release(instance);
			}
		}
	}
}
