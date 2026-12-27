using System;
using System.Collections.Generic;

namespace CakeTools.RakNet;

internal sealed class RakNetFragmentation
{
	private sealed class SplitEntry
	{
		internal readonly byte[][] Parts;

		internal int Received;

		internal readonly int Total;

		internal SplitEntry(int total)
		{
			Total = total;
			Parts = new byte[total][];
		}
	}

	private readonly Dictionary<int, SplitEntry> pending = new Dictionary<int, SplitEntry>();

	private int nextSplitId;

	internal int NextSplitId()
	{
		return nextSplitId++;
	}

	internal byte[]? HandleSplit(int splitId, int splitIndex, int splitCount, byte[] body)
	{
		if (splitCount < 2 || splitCount > 512)
		{
			return null;
		}
		if (splitIndex < 0 || splitIndex >= splitCount)
		{
			return null;
		}
		if (!pending.TryGetValue(splitId, out SplitEntry value))
		{
			if (pending.Count > 4096)
			{
				return null;
			}
			value = new SplitEntry(splitCount);
			pending[splitId] = value;
		}
		if (value.Total != splitCount)
		{
			return null;
		}
		if (value.Parts[splitIndex] != null)
		{
			return null;
		}
		value.Parts[splitIndex] = body;
		value.Received++;
		if (value.Received < value.Total)
		{
			return null;
		}
		pending.Remove(splitId);
		int num = 0;
		byte[][] parts = value.Parts;
		foreach (byte[] array in parts)
		{
			num += array.Length;
		}
		byte[] array2 = new byte[num];
		int num2 = 0;
		parts = value.Parts;
		foreach (byte[] array3 in parts)
		{
			Buffer.BlockCopy(array3, 0, array2, num2, array3.Length);
			num2 += array3.Length;
		}
		return array2;
	}

	internal static RakNetFrame[] Split(byte[] data, int mtu, byte reliability, int orderingChannel, int orderingIndex, int splitId)
	{
		int num = mtu - 28 - 60;
		if (num < 1)
		{
			num = 1;
		}
		int num2 = (data.Length + num - 1) / num;
		if (num2 < 2)
		{
			return new RakNetFrame[1]
			{
				new RakNetFrame(reliability, data, orderingChannel, orderingIndex, HasSplit: false, 0, 0, 0)
			};
		}
		RakNetFrame[] array = new RakNetFrame[num2];
		for (int i = 0; i < num2; i++)
		{
			int num3 = i * num;
			int num4 = Math.Min(num, data.Length - num3);
			byte[] array2 = new byte[num4];
			Buffer.BlockCopy(data, num3, array2, 0, num4);
			array[i] = new RakNetFrame(reliability, array2, orderingChannel, orderingIndex, HasSplit: true, splitId, i, num2);
		}
		return array;
	}

	internal void Clear()
	{
		pending.Clear();
	}
}
