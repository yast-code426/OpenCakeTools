using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class MinecraftResourcePackRelay
{
	internal enum Phase
	{
		Login,
		Configuration,
		Play
	}

	private readonly MinecraftResourcePackMapping mapping;

	private Phase download = Phase.Configuration;

	private Phase upload;

	internal Phase DownloadPhase => download;

	internal Phase UploadPhase => upload;

	internal MinecraftResourcePackRelay(int protocol)
	{
		mapping = MinecraftResourcePackMapping.For(protocol);
	}

	internal bool Inspect(bool clientbound, byte[] packet)
	{
		int position = 0;
		int num = MinecraftWire.VarInt(packet, ref position);
		Phase phase = (clientbound ? download : upload);
		bool result = clientbound && ((phase == Phase.Configuration && num == mapping.ConfigurationPush) || (phase == Phase.Play && num == mapping.PlayPush));
		Phase phase2 = phase;
		if (!clientbound && phase == Phase.Login && num == 3)
		{
			phase2 = Phase.Configuration;
		}
		else if (phase == Phase.Configuration && num == 3)
		{
			phase2 = Phase.Play;
		}
		else if (phase == Phase.Play && num == (clientbound ? mapping.StartConfiguration : mapping.ConfigurationAck))
		{
			phase2 = Phase.Configuration;
		}
		if (phase2 != phase && position != packet.Length)
		{
			throw new FormatException("Trailing phase transition data.");
		}
		if (clientbound)
		{
			download = phase2;
			return result;
		}
		upload = phase2;
		return result;
	}

	internal async Task Relay(Stream source, Stream destination, bool clientbound, Func<int> compression, CancellationToken token, Func<byte[], CancellationToken, Task>? writeWire = null, Func<byte[], int, CancellationToken, Task>? decline = null)
	{
		while (true)
		{
			(byte[], byte[]) obj = await ReadFrame(source, token);
			byte[] item = obj.Item1;
			byte[] item2 = obj.Item2;
			int num = compression();
			byte[] packet = MinecraftLoginRelay.Decode(item2, num);
			Phase phase = (clientbound ? download : upload);
			byte[] array = (clientbound ? TryBuildDeclined(packet, phase) : null);
			if (Inspect(clientbound, packet))
			{
				if (array != null && decline != null)
				{
					await decline(array, num, token);
				}
			}
			else if (writeWire != null)
			{
				await writeWire(item, token);
			}
			else
			{
				await destination.WriteAsync(item, token);
			}
		}
	}

	private byte[]? TryBuildDeclined(byte[] packet, Phase phase)
	{
		int position = 0;
		if (MinecraftWire.VarInt(packet, ref position) != phase switch
		{
			Phase.Play => mapping.PlayPush, 
			Phase.Configuration => mapping.ConfigurationPush, 
			_ => -1, 
		})
		{
			return null;
		}
		if (packet.Length - position < 16)
		{
			throw new FormatException("Resource pack push is missing its UUID.");
		}
		using MemoryStream memoryStream = new MemoryStream();
		MinecraftWire.VarInt(memoryStream, (phase == Phase.Configuration) ? mapping.ConfigurationResponse : mapping.PlayResponse);
		memoryStream.Write(packet, position, 16);
		MinecraftWire.VarInt(memoryStream, 1);
		return memoryStream.ToArray();
	}

	internal static async Task<(byte[] Wire, byte[] Body)> ReadFrame(Stream source, CancellationToken token)
	{
		byte[] prefix = new byte[3];
		byte[] one = new byte[1];
		int count = 0;
		do
		{
			if (count == 3)
			{
				throw new FormatException("Minecraft frame exceeds VarInt21.");
			}
			await source.ReadExactlyAsync(one, token);
			prefix[count++] = one[0];
		}
		while ((one[0] & 0x80) != 0);
		int position = 0;
		int num = MinecraftWire.VarInt(prefix.AsSpan(0, count), ref position);
		if ((num < 1 || num > 2097151) ? true : false)
		{
			throw new FormatException("Invalid packet size.");
		}
		byte[] wire = new byte[count + num];
		prefix.AsSpan(0, count).CopyTo(wire);
		await source.ReadExactlyAsync(wire.AsMemory(count), token);
		return (Wire: wire, Body: wire[count..]);
	}
}
