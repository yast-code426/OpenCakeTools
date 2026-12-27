using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class MinecraftLoginRelay
{
	private sealed class SingleByteInput : MemoryStream
	{
		private bool initialized;

		public SingleByteInput(byte[] bytes, int start)
		{
			_003Cstart_003EP = start;
			base._002Ector(bytes, writable: false);
		}

		private void Initialize()
		{
			if (!initialized)
			{
				Position = _003Cstart_003EP;
				initialized = true;
			}
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			Initialize();
			return base.Read(buffer, offset, Math.Min(count, 1));
		}

		public override int Read(Span<byte> buffer)
		{
			Initialize();
			return base.Read(buffer.Slice(0, Math.Min(buffer.Length, 1)));
		}
	}

	internal const int MaxPacketSize = 2097151;

	internal static byte[] SetCompression(int threshold)
	{
		if (threshold < 0)
		{
			throw new FormatException("Invalid compression threshold.");
		}
		using MemoryStream memoryStream = new MemoryStream();
		MinecraftWire.VarInt(memoryStream, 3);
		MinecraftWire.VarInt(memoryStream, threshold);
		return memoryStream.ToArray();
	}

	internal static int ReadCompression(byte[] packet, int protocol, int current)
	{
		if (protocol == 5 || current >= 0)
		{
			throw new FormatException("Unexpected compression negotiation.");
		}
		int position = 0;
		if (MinecraftWire.VarInt(packet, ref position) != 3)
		{
			throw new FormatException("Expected compression negotiation.");
		}
		int num = MinecraftWire.VarInt(packet, ref position);
		if (num < 0 || position != packet.Length)
		{
			throw new FormatException("Invalid compression negotiation.");
		}
		return num;
	}

	internal static byte[] Encode(byte[] packet, int compressionThreshold)
	{
		bool flag = compressionThreshold < -1;
		if (!flag)
		{
			int num = packet.Length;
			bool flag2 = ((num < 1 || num > 2097151) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			throw new FormatException("Invalid login packet size or threshold.");
		}
		if (compressionThreshold == -1)
		{
			return packet;
		}
		using MemoryStream memoryStream = new MemoryStream();
		bool flag3 = packet.Length >= compressionThreshold;
		MinecraftWire.VarInt(memoryStream, flag3 ? packet.Length : 0);
		if (flag3)
		{
			using ZLibStream zLibStream = new ZLibStream(memoryStream, CompressionLevel.Fastest, leaveOpen: true);
			zLibStream.Write(packet);
		}
		else
		{
			memoryStream.Write(packet);
		}
		if (memoryStream.Length > 2097151)
		{
			throw new FormatException("Compressed login frame exceeds bound.");
		}
		return memoryStream.ToArray();
	}

	internal static byte[] Decode(byte[] frame, int compressionThreshold)
	{
		bool flag = compressionThreshold < -1;
		if (!flag)
		{
			int num = frame.Length;
			bool flag2 = ((num < 1 || num > 2097151) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			throw new FormatException("Invalid login frame size or threshold.");
		}
		if (compressionThreshold == -1)
		{
			return frame;
		}
		int position = 0;
		int num2 = MinecraftWire.VarInt(frame, ref position);
		if (num2 == 0)
		{
			if (frame.Length == position || frame.Length - position >= compressionThreshold)
			{
				throw new FormatException("Uncompressed login packet exceeds threshold.");
			}
			return frame[position..];
		}
		if (num2 < 1 || num2 < compressionThreshold || num2 > 2097151)
		{
			throw new FormatException("Invalid compressed login size.");
		}
		if (frame.Length - position < 6)
		{
			throw new FormatException("Truncated zlib frame.");
		}
		int num3 = (frame[position] << 8) | frame[position + 1];
		if ((frame[position] & 0xF) != 8 || frame[position] >> 4 > 7 || num3 % 31 != 0 || (frame[position + 1] & 0x20) != 0)
		{
			throw new FormatException("Invalid zlib header.");
		}
		using SingleByteInput singleByteInput = new SingleByteInput(frame, position);
		using ZLibStream zLibStream = new ZLibStream(singleByteInput, CompressionMode.Decompress);
		byte[] array = new byte[num2];
		try
		{
			zLibStream.ReadExactly(array);
			if (zLibStream.ReadByte() != -1 || singleByteInput.Position != frame.Length)
			{
				throw new FormatException("Compressed login size mismatch.");
			}
		}
		catch (InvalidDataException innerException)
		{
			throw new FormatException("Invalid zlib data.", innerException);
		}
		uint num4 = 1u;
		uint num5 = 0u;
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			num4 = (num4 + b) % 65521;
			num5 = (num5 + num4) % 65521;
		}
		if (BinaryPrimitives.ReadUInt32BigEndian(frame.AsSpan(frame.Length - 4)) != ((num5 << 16) | num4))
		{
			throw new FormatException("Invalid zlib checksum.");
		}
		return array;
	}

	internal static async Task Download(Stream upstream, Stream downstream, Action<string> progress, CancellationToken token, Func<ValueTask>? loginAccepted = null, int protocol = 772, Action<string>? rejected = null, int initialCompressionThreshold = -1, Action<int>? compressionChanged = null, Func<int, Task>? postLoginRelay = null)
	{
		MinecraftWire.RequireLoginProtocol(protocol);
		if (initialCompressionThreshold < -1 || (protocol == 5 && initialCompressionThreshold >= 0))
		{
			throw new FormatException("Invalid initial compression state.");
		}
		int compression = initialCompressionThreshold;
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
		deadline.CancelAfter(TimeSpan.FromSeconds(60.0));
		while (true)
		{
			(byte[], byte[]) obj = await MinecraftResourcePackRelay.ReadFrame(upstream, deadline.Token);
			byte[] item = obj.Item1;
			byte[] array = Decode(obj.Item2, compression);
			int position = 0;
			switch (MinecraftWire.VarInt(array, ref position))
			{
			case 3:
			{
				int num = ReadCompression(array, protocol, compression);
				compression = num;
				compressionChanged?.Invoke(compression);
				await downstream.WriteAsync(item, deadline.Token);
				progress($"登录压缩已同步：protocol={protocol}, threshold={compression}。");
				break;
			}
			case 2:
				MinecraftWire.ReadLoginSuccess(array, protocol);
				await downstream.WriteAsync(item, deadline.Token);
				progress("服务器已接受登录，正在进入配置与游戏阶段。");
				if (loginAccepted != null)
				{
					await loginAccepted();
				}
				if (postLoginRelay != null)
				{
					await postLoginRelay(compression);
				}
				else
				{
					await upstream.CopyToAsync(downstream, token);
				}
				return;
			case 0:
			{
				string reason = MinecraftWire.ReadLoginDisconnect(array, protocol);
				await downstream.WriteAsync(item, deadline.Token);
				rejected?.Invoke(reason);
				progress("服务器拒绝了本次登录：" + reason);
				return;
			}
			default:
				await downstream.WriteAsync(item, deadline.Token);
				break;
			}
		}
	}
}
