using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;

namespace CakeTools.BedrockProxy;

internal sealed class BedrockPacketCapture : IAsyncDisposable
{
	private readonly string filePath;

	private StreamWriter? writer;

	private readonly object gate = new object();

	private long packetCount;

	internal string FilePath => filePath;

	internal long PacketCount => Interlocked.Read(in packetCount);

	internal BedrockPacketCapture(string directory, string proxyId)
	{
		Directory.CreateDirectory(directory);
		string value = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
		filePath = Path.Combine(directory, $"capture_{proxyId}_{value}.jsonl");
	}

	internal void Start()
	{
		lock (gate)
		{
			writer = new StreamWriter(filePath, append: false, Encoding.UTF8)
			{
				AutoFlush = true
			};
		}
	}

	internal void Record(BedrockPacket packet, string direction)
	{
		lock (gate)
		{
			if (writer != null)
			{
				string value = JsonSerializer.Serialize(new CaptureEntry
				{
					Timestamp = DateTimeOffset.UtcNow.ToString("o"),
					PacketName = packet.Name,
					PacketId = packet.Id,
					Direction = direction,
					BodyLength = packet.Payload.Length,
					BodyBase64 = Convert.ToBase64String(packet.Payload)
				}, CaptureJsonContext.Default.CaptureEntry);
				writer.WriteLine(value);
				Interlocked.Increment(ref packetCount);
			}
		}
	}

	public ValueTask DisposeAsync()
	{
		lock (gate)
		{
			writer?.Dispose();
			writer = null;
		}
		return ValueTask.CompletedTask;
	}
}
