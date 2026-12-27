using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class MinecraftResourcePackRelaySelfTest
{
	private static void Check(bool value, string reason)
	{
		if (!value)
		{
			throw new Exception("Resource pack relay: " + reason);
		}
	}

	private static void RejectTransition(MinecraftResourcePackRelay relay, bool clientbound, byte id)
	{
		(MinecraftResourcePackRelay.Phase, MinecraftResourcePackRelay.Phase) tuple = (relay.DownloadPhase, relay.UploadPhase);
		try
		{
			relay.Inspect(clientbound, new byte[2] { id, 0 });
			throw new Exception("Invalid transition accepted");
		}
		catch (FormatException)
		{
		}
		(MinecraftResourcePackRelay.Phase, MinecraftResourcePackRelay.Phase) tuple2 = tuple;
		MinecraftResourcePackRelay.Phase downloadPhase = relay.DownloadPhase;
		MinecraftResourcePackRelay.Phase uploadPhase = relay.UploadPhase;
		Check(tuple2.Item1 == downloadPhase && tuple2.Item2 == uploadPhase, "invalid transition preserves phases");
	}

	private static async Task VerifyDecline(int protocol, MinecraftResourcePackMapping mapping, bool play, int compression)
	{
		MinecraftResourcePackRelay relay = new MinecraftResourcePackRelay(protocol);
		if (play)
		{
			relay.Inspect(clientbound: false, new byte[1] { 3 });
			relay.Inspect(clientbound: false, new byte[1] { 3 });
			relay.Inspect(clientbound: true, new byte[1] { 3 });
		}
		byte[] uuid = (from value in Enumerable.Range(1, 16)
			select (byte)value).ToArray();
		byte[] array = new byte[1 + uuid.Length];
		array[0] = (byte)(play ? mapping.PlayPush : mapping.ConfigurationPush);
		uuid.CopyTo(array, 1);
		using MemoryStream input = new MemoryStream();
		await MinecraftWire.WritePacket(input, MinecraftLoginRelay.Encode(array, compression), CancellationToken.None);
		input.Position = 0L;
		using MemoryStream output = new MemoryStream();
		byte[] response = null;
		try
		{
			await relay.Relay(input, output, clientbound: true, () => compression, CancellationToken.None, null, delegate(byte[] packet, int threshold, CancellationToken _)
			{
				response = MinecraftLoginRelay.Decode(MinecraftLoginRelay.Encode(packet, threshold), threshold);
				return Task.CompletedTask;
			});
		}
		catch (EndOfStreamException)
		{
		}
		Check(output.Length == 0L && response != null, "resource push is replaced with refusal");
		byte[] array2 = response;
		int position = 0;
		Check(MinecraftWire.VarInt(array2, ref position) == (play ? mapping.PlayResponse : mapping.ConfigurationResponse), "decline packet id");
		Check(array2.AsSpan(position, 16).SequenceEqual(uuid), "decline UUID");
		position += 16;
		Check(MinecraftWire.VarInt(array2, ref position) == 1 && position == array2.Length, "decline status");
	}

	private static async Task LoginHandoff(int protocol)
	{
		using MemoryStream success = new MemoryStream();
		MinecraftWire.VarInt(success, 2);
		success.Write(new byte[16]);
		MinecraftWire.String(success, "TestRole");
		MinecraftWire.VarInt(success, 0);
		MemoryStream input = new MemoryStream();
		try
		{
			using MemoryStream expected = new MemoryStream();
			byte[] negotiation = MinecraftLoginRelay.SetCompression(0);
			await MinecraftWire.WritePacket(input, negotiation, CancellationToken.None);
			await MinecraftWire.WritePacket(expected, negotiation, CancellationToken.None);
			byte[] login = MinecraftLoginRelay.Encode(success.ToArray(), 0);
			await MinecraftWire.WritePacket(input, login, CancellationToken.None);
			await MinecraftWire.WritePacket(expected, login, CancellationToken.None);
			byte[] array = new byte[17]
			{
				9, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0
			};
			for (int i = 1; i < array.Length; i++)
			{
				array[i] = (byte)i;
			}
			await MinecraftWire.WritePacket(input, MinecraftLoginRelay.Encode(array, 0), CancellationToken.None);
			byte[] ping = MinecraftLoginRelay.Encode(new byte[5] { 5, 0, 0, 0, 42 }, 0);
			await MinecraftWire.WritePacket(input, ping, CancellationToken.None);
			await MinecraftWire.WritePacket(expected, ping, CancellationToken.None);
			input.Position = 0L;
			MemoryStream output = new MemoryStream();
			try
			{
				int accepted = 0;
				int threshold = -1;
				MinecraftResourcePackRelay relay = new MinecraftResourcePackRelay(protocol);
				try
				{
					await MinecraftLoginRelay.Download(input, output, delegate
					{
					}, CancellationToken.None, delegate
					{
						accepted++;
						return ValueTask.CompletedTask;
					}, protocol, null, -1, delegate(int value)
					{
						threshold = value;
					}, (int value) => relay.Relay(input, output, clientbound: true, () => value, CancellationToken.None));
				}
				catch (EndOfStreamException)
				{
				}
				Check(accepted == 1 && threshold == 0, "login callback and compression handoff");
				Check(output.ToArray().SequenceEqual(expected.ToArray()), "login/configuration handoff bytes");
			}
			finally
			{
				if (output != null)
				{
					((IDisposable)output).Dispose();
				}
			}
		}
		finally
		{
			if (input != null)
			{
				((IDisposable)input).Dispose();
			}
		}
	}

	internal static async Task Run()
	{
		int[] array = new int[3] { 771, 773, 775 };
		foreach (int protocol in array)
		{
			try
			{
				MinecraftResourcePackMapping.For(protocol);
				throw new Exception("Unverified mapping accepted");
			}
			catch (AuthFailure authFailure)
			{
				Check(authFailure.Message.Contains("请启用服务器资源包后重试"), "friendly unsupported advice");
			}
		}
		await RunProtocol(772, 74, 73, 111);
		await RunProtocol(774, 79, 78, 116);
	}

	private static async Task RunProtocol(int protocol, byte push, byte pop, byte start)
	{
		MinecraftResourcePackMapping mapping = MinecraftResourcePackMapping.For(protocol);
		Check(mapping.PlayPush == push && mapping.PlayPop == pop && mapping.StartConfiguration == start, "version-specific mapping " + protocol);
		MinecraftResourcePackRelay minecraftResourcePackRelay = new MinecraftResourcePackRelay(protocol);
		Check(minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { 9 }), "configuration push dropped before login ack");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: false, new byte[2] { 9, 42 }), "upload never dropped");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: false, new byte[1] { 3 }), "login ack preserved");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { 3 }), "finish preserved");
		Check(minecraftResourcePackRelay.DownloadPhase == MinecraftResourcePackRelay.Phase.Play && minecraftResourcePackRelay.UploadPhase == MinecraftResourcePackRelay.Phase.Configuration, "directional finish transition");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: true, new byte[2] { 9, 42 }), "play non-target collision preserved");
		byte[] array = ((protocol != 774) ? new byte[3] { 79, 78, 116 } : new byte[3] { 74, 73, 111 });
		foreach (byte b in array)
		{
			Check(!minecraftResourcePackRelay.Inspect(clientbound: true, new byte[2] { b, 42 }), "other protocol packet preserved");
			Check(minecraftResourcePackRelay.DownloadPhase == MinecraftResourcePackRelay.Phase.Play, "other protocol transition ignored");
		}
		Check(minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { push }), "play push dropped");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { pop }), "play pop preserved");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: false, new byte[1] { 3 }), "finish ack preserved");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { start }), "start configuration preserved");
		Check(minecraftResourcePackRelay.UploadPhase == MinecraftResourcePackRelay.Phase.Play && minecraftResourcePackRelay.DownloadPhase == MinecraftResourcePackRelay.Phase.Configuration, "directional reconfiguration");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: false, new byte[1] { 15 }), "configuration ack preserved");
		Check(minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { 9 }), "reconfiguration push dropped");
		Check(!minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { 8 }), "configuration pop preserved");
		for (int j = 0; j < 3; j++)
		{
			minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { 3 });
			minecraftResourcePackRelay.Inspect(clientbound: false, new byte[1] { 3 });
			Check(minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { push }), "sustained play filtering");
			minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { start });
			minecraftResourcePackRelay.Inspect(clientbound: false, new byte[1] { 15 });
			Check(minecraftResourcePackRelay.Inspect(clientbound: true, new byte[1] { 9 }), "sustained reconfiguration filtering");
		}
		try
		{
			minecraftResourcePackRelay.Inspect(clientbound: true, new byte[2] { 3, 0 });
			throw new Exception("Invalid transition accepted");
		}
		catch (FormatException)
		{
		}
		bool[] array2 = new bool[2] { false, true };
		foreach (bool flag in array2)
		{
			MinecraftResourcePackRelay minecraftResourcePackRelay2 = new MinecraftResourcePackRelay(protocol);
			if (!flag)
			{
				RejectTransition(minecraftResourcePackRelay2, clientbound: false, 3);
			}
			minecraftResourcePackRelay2.Inspect(clientbound: false, new byte[1] { 3 });
			RejectTransition(minecraftResourcePackRelay2, flag, 3);
			minecraftResourcePackRelay2.Inspect(flag, new byte[1] { 3 });
			RejectTransition(minecraftResourcePackRelay2, flag, (byte)(flag ? start : 15));
		}
		int[] array3 = new int[3] { -1, 0, 128 };
		foreach (int compression in array3)
		{
			await VerifyDecline(protocol, mapping, play: false, compression);
		}
		array3 = new int[3] { -1, 0, 128 };
		foreach (int compression2 in array3)
		{
			await VerifyDecline(protocol, mapping, play: true, compression2);
		}
		await LoginHandoff(protocol);
		array3 = new int[3] { -1, 0, 128 };
		for (int k = 0; k < array3.Length; k++)
		{
			int compression3 = array3[k];
			byte[] array4 = new byte[17]
			{
				9, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0
			};
			byte[] array5 = new byte[17]
			{
				push, 0, 0, 0, 0, 0, 0, 0, 0, 0,
				0, 0, 0, 0, 0, 0, 0
			};
			for (int l = 1; l < 17; l++)
			{
				array4[l] = (byte)l;
				array5[l] = (byte)(17 - l);
			}
			byte[][] array6 = new byte[13][]
			{
				new byte[5] { 5, 1, 2, 3, 4 },
				array4,
				new byte[2] { 8, 42 },
				new byte[5] { 5, 4, 3, 2, 1 },
				array5,
				new byte[1] { 3 },
				array5,
				new byte[2] { pop, 42 },
				new byte[2] { 9, 77 },
				new byte[1] { start },
				array4,
				new byte[2] { 8, 33 },
				new byte[5] { 5, 9, 8, 7, 6 }
			};
			int num = 0;
			using MemoryStream input = new MemoryStream();
			using MemoryStream expected = new MemoryStream();
			byte[][] array7 = array6;
			for (int i = 0; i < array7.Length; i++)
			{
				byte[] array8 = MinecraftLoginRelay.Encode(array7[i], compression3);
				using MemoryStream memoryStream = new MemoryStream();
				Check(array8.Length < 128, "fixture length");
				memoryStream.WriteByte((byte)(array8.Length | 0x80));
				memoryStream.WriteByte(0);
				memoryStream.Write(array8);
				input.Write(memoryStream.ToArray());
				if ((num != 1 && num != 6 && num != 10) || 1 == 0)
				{
					expected.Write(memoryStream.ToArray());
				}
				num++;
			}
			input.Position = 0L;
			using MemoryStream output = new MemoryStream();
			try
			{
				await new MinecraftResourcePackRelay(protocol).Relay(input, output, clientbound: true, () => compression3, CancellationToken.None);
			}
			catch (EndOfStreamException)
			{
			}
			Check(output.ToArray().SequenceEqual(expected.ToArray()), "compression/raw bytes/ping order " + compression3);
			using MemoryStream uploadInput = new MemoryStream(input.ToArray());
			using MemoryStream uploadOutput = new MemoryStream();
			_ = 4;
			try
			{
				await new MinecraftResourcePackRelay(protocol).Relay(uploadInput, uploadOutput, clientbound: false, () => compression3, CancellationToken.None);
			}
			catch (EndOfStreamException)
			{
			}
			Check(uploadOutput.ToArray().SequenceEqual(input.ToArray()), "upload unchanged/no synthetic pong " + compression3);
		}
	}
}
