using System;
using System.Net;
using System.Net.Sockets;

namespace CakeTools.RakNet;

internal static class RakNetConstants
{
	internal static readonly byte[] Magic = new byte[16]
	{
		0, 255, 255, 0, 254, 254, 254, 254, 253, 253,
		253, 253, 18, 52, 86, 120
	};

	internal const byte ProtocolVersion8 = 8;

	internal const byte ProtocolVersion11 = 11;

	internal const int DefaultMtu = 1492;

	internal const int MinMtu = 400;

	internal const int MaxMtu = 1500;

	internal const int UdpHeaderSize = 28;

	internal const int RakNetOverhead = 60;

	internal const byte IdUnconnectedPing = 1;

	internal const byte IdUnconnectedPingOpenConnections = 2;

	internal const byte IdUnconnectedPong = 28;

	internal const byte IdOpenConnectionRequest1 = 5;

	internal const byte IdOpenConnectionReply1 = 6;

	internal const byte IdOpenConnectionRequest2 = 7;

	internal const byte IdOpenConnectionReply2 = 8;

	internal const byte IdConnectionRequest = 9;

	internal const byte IdConnectionRequestAccepted = 16;

	internal const byte IdNewIncomingConnection = 19;

	internal const byte IdDisconnectionNotification = 21;

	internal const byte IdConnectedPing = 0;

	internal const byte IdConnectedPong = 3;

	internal const byte IdIncompatibleProtocol = 25;

	internal const byte FlagFrameSet = 132;

	internal const byte FlagNak = 160;

	internal const byte FlagAck = 192;

	internal const byte ReliabilityUnreliable = 0;

	internal const byte ReliabilityUnreliableSequenced = 1;

	internal const byte ReliabilityReliable = 2;

	internal const byte ReliabilityReliableOrdered = 3;

	internal const byte ReliabilityReliableSequenced = 4;

	internal const int MaxOrderingChannels = 32;

	internal const int MaxSplitCount = 512;

	internal const int MaxSplitSize = 4096;

	internal static bool IsMagic(ReadOnlySpan<byte> data)
	{
		if (data.Length < Magic.Length)
		{
			return false;
		}
		return data.Slice(0, Magic.Length).SequenceEqual(Magic);
	}

	internal static void WriteMagic(Span<byte> target)
	{
		Magic.CopyTo(target);
	}

	internal static void WriteLong(Span<byte> target, long value)
	{
		for (int num = 7; num >= 0; num--)
		{
			target[7 - num] = (byte)(value >> num * 8);
		}
	}

	internal static long ReadLong(ReadOnlySpan<byte> data)
	{
		long num = 0L;
		for (int i = 0; i < 8; i++)
		{
			num = (num << 8) | data[i];
		}
		return num;
	}

	internal static void WriteUShort(Span<byte> target, ushort value)
	{
		target[0] = (byte)(value >> 8);
		target[1] = (byte)value;
	}

	internal static ushort ReadUShort(ReadOnlySpan<byte> data)
	{
		return (ushort)((data[0] << 8) | data[1]);
	}

	internal static void WriteUInt24LE(Span<byte> target, int value)
	{
		target[0] = (byte)value;
		target[1] = (byte)(value >> 8);
		target[2] = (byte)(value >> 16);
	}

	internal static int ReadUInt24LE(ReadOnlySpan<byte> data)
	{
		return data[0] | (data[1] << 8) | (data[2] << 16);
	}

	internal static void WriteAddress(Span<byte> target, IPEndPoint endpoint, out int written)
	{
		if (endpoint.AddressFamily == AddressFamily.InterNetwork)
		{
			target[0] = 4;
			byte[] addressBytes = endpoint.Address.GetAddressBytes();
			target[1] = (byte)(~addressBytes[0]);
			target[2] = (byte)(~addressBytes[1]);
			target[3] = (byte)(~addressBytes[2]);
			target[4] = (byte)(~addressBytes[3]);
			WriteUShort(target.Slice(5), (ushort)endpoint.Port);
			written = 7;
		}
		else
		{
			target[0] = 6;
			WriteUShort(target.Slice(1), 23);
			WriteUShort(target.Slice(3), (ushort)endpoint.Port);
			target[5] = 0;
			target[6] = 0;
			target[7] = 0;
			target[8] = 0;
			endpoint.Address.GetAddressBytes().CopyTo(target.Slice(9));
			target[25] = 0;
			target[26] = 0;
			target[27] = 0;
			target[28] = 0;
			written = 29;
		}
	}

	internal static IPEndPoint ReadAddress(ReadOnlySpan<byte> data, out int read)
	{
		if (data[0] == 4)
		{
			byte b = (byte)(~data[1]);
			byte b2 = (byte)(~data[2]);
			byte b3 = (byte)(~data[3]);
			byte b4 = (byte)(~data[4]);
			int port = ReadUShort(data.Slice(5));
			read = 7;
			return new IPEndPoint(new IPAddress(new byte[4] { b, b2, b3, b4 }), port);
		}
		int port2 = ReadUShort(data.Slice(3));
		byte[] address = data.Slice(9, 16).ToArray();
		read = 29;
		return new IPEndPoint(new IPAddress(address), port2);
	}
}
