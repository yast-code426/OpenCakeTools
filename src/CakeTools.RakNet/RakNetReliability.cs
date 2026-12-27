using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CakeTools.RakNet;

internal sealed class RakNetReliability
{
	private sealed record SentFrame(int SequenceNumber, byte[] Data, long SentAt, int Attempts);

	private readonly ConcurrentDictionary<int, SentFrame> sentFrames = new ConcurrentDictionary<int, SentFrame>();

	private readonly HashSet<int> receivedReliable = new HashSet<int>();

	private readonly int[][] orderingIndices = new int[32][];

	private readonly int[] highestSequenced = new int[32];

	private readonly SortedDictionary<int, byte[]>[] orderingQueues;

	private int sendSequenceNumber;

	private int sendReliableIndex;

	private readonly int[] sendOrderingIndex = new int[32];

	private int sendSequencingIndex;

	private int expectedReliableIndex;

	private readonly List<(int Start, int End)> ackQueue = new List<(int, int)>();

	private readonly List<(int Start, int End)> nakQueue = new List<(int, int)>();

	private int lastReceivedSequence = -1;

	private readonly object ackSync = new object();

	internal bool HasPendingAcks
	{
		get
		{
			lock (ackSync)
			{
				return ackQueue.Count > 0;
			}
		}
	}

	internal bool HasPendingNaks
	{
		get
		{
			lock (ackSync)
			{
				return nakQueue.Count > 0;
			}
		}
	}

	internal int PendingSendCount => sentFrames.Count;

	internal int LastSendSequenceNumber => sendSequenceNumber;

	internal RakNetReliability()
	{
		orderingQueues = new SortedDictionary<int, byte[]>[32];
		for (int i = 0; i < 32; i++)
		{
			orderingIndices[i] = new int[1];
			orderingQueues[i] = new SortedDictionary<int, byte[]>();
		}
	}

	internal int NextSendSequenceNumber()
	{
		return sendSequenceNumber++;
	}

	internal int NextReliableIndex()
	{
		return sendReliableIndex++;
	}

	internal int NextOrderingIndex(int channel)
	{
		return sendOrderingIndex[channel]++;
	}

	internal int NextSequencingIndex()
	{
		return sendSequencingIndex++;
	}

	internal void RecordSent(int sequenceNumber, byte[] data)
	{
		sentFrames[sequenceNumber] = new SentFrame(sequenceNumber, data, Environment.TickCount64, 0);
	}

	internal void HandleAck(ReadOnlySpan<byte> data)
	{
		if (data.Length < 1)
		{
			return;
		}
		foreach (var item3 in ParseRanges(data))
		{
			int item = item3.Start;
			int item2 = item3.End;
			for (int i = item; i <= item2; i++)
			{
				sentFrames.TryRemove(i, out SentFrame _);
			}
		}
	}

	internal List<byte[]> HandleNak(ReadOnlySpan<byte> data)
	{
		List<byte[]> list = new List<byte[]>();
		if (data.Length < 1)
		{
			return list;
		}
		foreach (var item3 in ParseRanges(data))
		{
			int item = item3.Start;
			int item2 = item3.End;
			for (int i = item; i <= item2; i++)
			{
				if (sentFrames.TryGetValue(i, out SentFrame value))
				{
					list.Add(value.Data);
				}
			}
		}
		return list;
	}

	internal void RecordReceived(int sequenceNumber)
	{
		lock (ackSync)
		{
			RecordReceivedLocked(sequenceNumber);
		}
	}

	private void RecordReceivedLocked(int sequenceNumber)
	{
		if (lastReceivedSequence == -1)
		{
			lastReceivedSequence = sequenceNumber;
			ackQueue.Add((sequenceNumber, sequenceNumber));
			return;
		}
		if (sequenceNumber == lastReceivedSequence + 1)
		{
			ackQueue.Add((sequenceNumber, sequenceNumber));
		}
		else if (sequenceNumber > lastReceivedSequence + 1)
		{
			for (int i = lastReceivedSequence + 1; i < sequenceNumber; i++)
			{
				nakQueue.Add((i, i));
			}
			ackQueue.Add((sequenceNumber, sequenceNumber));
		}
		else
		{
			ackQueue.Add((sequenceNumber, sequenceNumber));
		}
		lastReceivedSequence = Math.Max(lastReceivedSequence, sequenceNumber);
	}

	internal bool ShouldProcessReliable(int reliableIndex)
	{
		if (receivedReliable.Contains(reliableIndex))
		{
			return false;
		}
		receivedReliable.Add(reliableIndex);
		return true;
	}

	internal int ExpectedOrderingIndex(int channel)
	{
		if (channel < 0 || channel >= 32)
		{
			return -1;
		}
		return orderingIndices[channel][0];
	}

	internal List<byte[]> HandleOrdered(int channel, int orderingIndex, byte[] body)
	{
		List<byte[]> list = new List<byte[]>();
		if (channel < 0 || channel >= 32)
		{
			return list;
		}
		int num = orderingIndices[channel][0];
		if (orderingIndex == num)
		{
			list.Add(body);
			int i = num + 1;
			byte[] value;
			for (SortedDictionary<int, byte[]> dictionary = orderingQueues[channel]; dictionary.Remove(i, out value); i++)
			{
				list.Add(value);
			}
			orderingIndices[channel][0] = i;
			return list;
		}
		if (orderingIndex > num)
		{
			orderingQueues[channel][orderingIndex] = body;
		}
		return list;
	}

	internal bool HandleSequenced(int channel, int sequencingIndex)
	{
		if (channel < 0 || channel >= 32)
		{
			return false;
		}
		if (sequencingIndex >= highestSequenced[channel])
		{
			highestSequenced[channel] = sequencingIndex + 1;
			return true;
		}
		return false;
	}

	internal byte[] BuildAck()
	{
		lock (ackSync)
		{
			byte[] result = BuildRangePacket(192, ackQueue);
			ackQueue.Clear();
			return result;
		}
	}

	internal byte[]? BuildNak()
	{
		lock (ackSync)
		{
			if (nakQueue.Count == 0)
			{
				return null;
			}
			byte[] result = BuildRangePacket(160, nakQueue);
			nakQueue.Clear();
			return result;
		}
	}

	internal IEnumerable<byte[]> GetTimedOutFrames(long timeoutMs)
	{
		long now = Environment.TickCount64;
		foreach (KeyValuePair<int, SentFrame> sentFrame in sentFrames)
		{
			if (now - sentFrame.Value.SentAt > timeoutMs)
			{
				yield return sentFrame.Value.Data;
			}
		}
	}

	internal List<byte[]> TakeTimedOutFrames(long baseTimeoutMs)
	{
		long tickCount = Environment.TickCount64;
		List<byte[]> list = new List<byte[]>();
		foreach (KeyValuePair<int, SentFrame> sentFrame2 in sentFrames)
		{
			sentFrame2.Deconstruct(out var key, out var value);
			int key2 = key;
			SentFrame sentFrame = value;
			long num = Math.Min(baseTimeoutMs << Math.Min(sentFrame.Attempts, 4), 5000L);
			if (tickCount - sentFrame.SentAt > num)
			{
				sentFrames[key2] = sentFrame with
				{
					SentAt = tickCount,
					Attempts = sentFrame.Attempts + 1
				};
				list.Add(sentFrame.Data);
				if (list.Count >= 64)
				{
					break;
				}
			}
		}
		return list;
	}

	internal string Describe()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("sent=").Append(sentFrames.Count).Append(" ackQ=")
			.Append(ackQueue.Count)
			.Append(" nakQ=")
			.Append(nakQueue.Count)
			.Append(" lastRecvSeq=")
			.Append(lastReceivedSequence)
			.Append(" sendSeq=")
			.Append(sendSequenceNumber);
		for (int i = 0; i < orderingQueues.Length; i++)
		{
			if (orderingQueues[i].Count == 0)
			{
				continue;
			}
			stringBuilder.Append(" ch").Append(i).Append(":expect=")
				.Append(orderingIndices[i][0])
				.Append(" queued=");
			bool flag = true;
			foreach (int key in orderingQueues[i].Keys)
			{
				if (!flag)
				{
					stringBuilder.Append(',');
				}
				stringBuilder.Append(key);
				flag = false;
			}
		}
		return stringBuilder.ToString();
	}

	internal void Clear()
	{
		sentFrames.Clear();
		receivedReliable.Clear();
		lock (ackSync)
		{
			ackQueue.Clear();
			nakQueue.Clear();
			lastReceivedSequence = -1;
		}
	}

	private static List<(int Start, int End)> ParseRanges(ReadOnlySpan<byte> data)
	{
		List<(int, int)> list = new List<(int, int)>();
		if (data.Length < 2)
		{
			return list;
		}
		int num = RakNetConstants.ReadUShort(data);
		int num2 = 2;
		for (int i = 0; i < num; i++)
		{
			if (num2 >= data.Length)
			{
				break;
			}
			if (data[num2++] != 0)
			{
				if (num2 + 3 > data.Length)
				{
					break;
				}
				int num3 = RakNetConstants.ReadUInt24LE(data.Slice(num2));
				num2 += 3;
				list.Add((num3, num3));
				continue;
			}
			if (num2 + 6 > data.Length)
			{
				break;
			}
			int item = RakNetConstants.ReadUInt24LE(data.Slice(num2));
			num2 += 3;
			int item2 = RakNetConstants.ReadUInt24LE(data.Slice(num2));
			num2 += 3;
			list.Add((item, item2));
		}
		return list;
	}

	private static byte[] BuildRangePacket(byte flag, List<(int Start, int End)> ranges)
	{
		List<(int, int)> list = CompressRanges(ranges);
		byte[] array = new byte[3 + list.Count * 7];
		array[0] = flag;
		RakNetConstants.WriteUShort(array.AsSpan(1), (ushort)list.Count);
		int num = 3;
		foreach (var (num2, num3) in list)
		{
			if (num2 == num3)
			{
				array[num++] = 1;
				RakNetConstants.WriteUInt24LE(array.AsSpan(num), num2);
				num += 3;
			}
			else
			{
				array[num++] = 0;
				RakNetConstants.WriteUInt24LE(array.AsSpan(num), num2);
				num += 3;
				RakNetConstants.WriteUInt24LE(array.AsSpan(num), num3);
				num += 3;
			}
		}
		return array[..num];
	}

	private static List<(int Start, int End)> CompressRanges(List<(int Start, int End)> input)
	{
		if (input.Count == 0)
		{
			return new List<(int, int)>();
		}
		List<(int, int)> list = input.OrderBy(((int Start, int End) r) => r.Start).ToList();
		List<(int, int)> list2 = new List<(int, int)> { list[0] };
		for (int num = 1; num < list.Count; num++)
		{
			(int, int) tuple = list2[list2.Count - 1];
			if (list[num].Item1 <= tuple.Item2 + 1)
			{
				list2[list2.Count - 1] = (tuple.Item1, Math.Max(tuple.Item2, list[num].Item2));
			}
			else
			{
				list2.Add(list[num]);
			}
		}
		return list2;
	}
}
