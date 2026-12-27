using System;
using System.Threading;

namespace CakeTools;

internal sealed class ShieldDllSet : IDisposable
{
	private readonly string[] names;

	private readonly ShieldDll[] items;

	private int disposed;

	internal ShieldDll this[string name]
	{
		get
		{
			int num = Array.IndexOf(names, name);
			if (num >= 0)
			{
				return items[num];
			}
			throw new ShieldFailure("未请求 " + name + " 组件。");
		}
	}

	internal ShieldDllSet(string[] names, ShieldDll[] items)
	{
		this.names = names;
		this.items = items;
	}

	internal byte[] Bytes(string name)
	{
		return this[name].Bytes;
	}

	internal bool TryGet(string name, out ShieldDll dll)
	{
		int num = Array.IndexOf(names, name);
		dll = ((num < 0) ? null : items[num]);
		return num >= 0;
	}

	public void Dispose()
	{
		if (Interlocked.Exchange(ref disposed, 1) == 0)
		{
			ShieldDll[] array = items;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
	}
}
