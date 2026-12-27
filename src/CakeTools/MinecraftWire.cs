using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class MinecraftWire
{
	internal const int Protocol1218 = 772;

	private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	internal static void RequireLoginProtocol(int protocol)
	{
		bool flag;
		switch (protocol)
		{
		case 5:
		case 47:
		case 107:
		case 109:
		case 110:
		case 210:
		case 315:
		case 316:
		case 335:
		case 338:
		case 340:
		case 393:
		case 401:
		case 404:
		case 477:
		case 480:
		case 490:
		case 498:
		case 573:
		case 575:
		case 578:
		case 735:
		case 736:
		case 751:
		case 753:
		case 754:
		case 755:
		case 756:
		case 757:
		case 758:
		case 759:
		case 760:
		case 761:
		case 762:
		case 763:
		case 764:
		case 765:
		case 766:
		case 767:
		case 768:
		case 769:
		case 770:
		case 771:
		case 772:
		case 773:
		case 774:
		case 775:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			throw new AuthFailure($"Cake Tools：尚未验证登录协议 {protocol}，拒绝猜测其布局；代理不进行游戏版本转换。");
		}
	}

	internal static bool Boolean(ReadOnlySpan<byte> data, ref int position)
	{
		if (position >= data.Length || data[position] > 1)
		{
			throw new FormatException("Invalid Boolean.");
		}
		return data[position++] != 0;
	}

	internal static void Skip(ReadOnlySpan<byte> data, ref int position, int count)
	{
		if (count < 0 || count > data.Length - position)
		{
			throw new FormatException("Truncated login field.");
		}
		position += count;
	}

	internal static void ReadLoginStart(byte[] packet, int protocol)
	{
		RequireLoginProtocol(protocol);
		int position = 0;
		if (VarInt(packet, ref position) != 0)
		{
			throw new FormatException("Expected login start.");
		}
		String(packet, ref position, 16);
		bool flag = (uint)(protocol - 759) <= 1u;
		if (flag && Boolean(packet, ref position))
		{
			Skip(packet, ref position, 8);
			for (int i = 0; i < 2; i++)
			{
				int num = VarInt(packet, ref position);
				if (num < 0 || num > 8192)
				{
					throw new FormatException("Invalid profile key length.");
				}
				Skip(packet, ref position, num);
			}
		}
		if (protocol >= 764 || (protocol >= 760 && protocol <= 763 && Boolean(packet, ref position)))
		{
			Skip(packet, ref position, 16);
		}
		if (position != packet.Length)
		{
			throw new FormatException("Trailing login start data.");
		}
	}

	internal static byte[] LoginStart(int protocol, string roleName, Guid roleUuid)
	{
		RequireLoginProtocol(protocol);
		using MemoryStream memoryStream = new MemoryStream();
		VarInt(memoryStream, 0);
		String(memoryStream, roleName);
		if ((uint)(protocol - 759) <= 1u)
		{
			memoryStream.WriteByte(0);
		}
		if (protocol >= 760 && protocol <= 763)
		{
			memoryStream.WriteByte(1);
		}
		if (protocol >= 760)
		{
			memoryStream.Write(roleUuid.ToByteArray(bigEndian: true));
		}
		return memoryStream.ToArray();
	}

	internal static void ReadLoginSuccess(byte[] packet, int protocol)
	{
		RequireLoginProtocol(protocol);
		int position = 0;
		if (VarInt(packet, ref position) != 2)
		{
			throw new FormatException("Expected login success.");
		}
		if (protocol < 735)
		{
			string input = String(packet, ref position, 36);
			if (!Guid.TryParseExact(input, "D", out var result) && !Guid.TryParseExact(input, "N", out result))
			{
				throw new FormatException("Invalid textual login UUID.");
			}
		}
		else
		{
			Skip(packet, ref position, 16);
		}
		String(packet, ref position, 16);
		if (protocol >= 759)
		{
			int num = VarInt(packet, ref position);
			if (num < 0 || num > packet.Length - position)
			{
				throw new FormatException("Invalid profile properties.");
			}
			for (int i = 0; i < num; i++)
			{
				String(packet, ref position, 32767);
				String(packet, ref position, 32767);
				if (Boolean(packet, ref position))
				{
					String(packet, ref position, 32767);
				}
			}
		}
		if ((uint)(protocol - 766) <= 1u)
		{
			Boolean(packet, ref position);
		}
		if (position != packet.Length)
		{
			throw new FormatException("Trailing login success data.");
		}
	}

	internal static string ReadLoginDisconnect(byte[] packet, int protocol)
	{
		RequireLoginProtocol(protocol);
		if (packet.Length > 16384)
		{
			throw new FormatException("Login reason exceeds diagnostic bound.");
		}
		int position = 0;
		if (VarInt(packet, ref position) != 0)
		{
			throw new FormatException("Expected login disconnect.");
		}
		string json = String(packet, ref position, 4096);
		if (position != packet.Length)
		{
			throw new FormatException("Trailing disconnect data.");
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json, new JsonDocumentOptions
			{
				MaxDepth = 16
			});
			StringBuilder text = new StringBuilder();
			int nodes = 0;
			Visit(jsonDocument.RootElement);
			return SafeReason.Sanitize(text.ToString());
			void Visit(JsonElement element)
			{
				if (++nodes > 128)
				{
					throw new FormatException("Too many chat components.");
				}
				if (element.ValueKind == JsonValueKind.String)
				{
					text.Append(element.GetString());
				}
				else if (element.ValueKind == JsonValueKind.Array)
				{
					foreach (JsonElement item in element.EnumerateArray())
					{
						Visit(item);
					}
				}
				else
				{
					if (element.ValueKind != JsonValueKind.Object)
					{
						throw new FormatException("Invalid chat component.");
					}
					JsonElement value2;
					if (element.TryGetProperty("text", out var value))
					{
						if (value.ValueKind != JsonValueKind.String)
						{
							throw new FormatException("Invalid chat text.");
						}
						text.Append(value.GetString());
					}
					else if (element.TryGetProperty("translate", out value2))
					{
						if (value2.ValueKind != JsonValueKind.String)
						{
							throw new FormatException("Invalid translation.");
						}
						text.Append(value2.GetString());
					}
					if (element.TryGetProperty("with", out var value3))
					{
						Visit(value3);
					}
					if (element.TryGetProperty("extra", out var value4))
					{
						Visit(value4);
					}
				}
				if (text.Length > 4096)
				{
					throw new FormatException("Chat text exceeds bound.");
				}
			}
		}
		catch (JsonException innerException)
		{
			throw new FormatException("Invalid login reason JSON.", innerException);
		}
	}

	internal static byte[] LoginDisconnect(string safeReason)
	{
		using MemoryStream memoryStream = new MemoryStream();
		VarInt(memoryStream, 0);
		String(memoryStream, new JsonObject { ["text"] = SafeReason.Sanitize(safeReason) }.ToJsonString());
		return memoryStream.ToArray();
	}

	internal static void VarInt(Stream stream, int value)
	{
		uint num = (uint)value;
		do
		{
			byte b = (byte)(num & 0x7F);
			num >>= 7;
			stream.WriteByte((byte)(b | ((num != 0) ? 128 : 0)));
		}
		while (num != 0);
	}

	internal static int VarInt(ReadOnlySpan<byte> data, ref int position)
	{
		uint num = 0u;
		for (int i = 0; i < 5; i++)
		{
			if (position >= data.Length)
			{
				throw new FormatException("Truncated VarInt.");
			}
			byte b = data[position++];
			if (i == 4 && (b & 0xF0) != 0)
			{
				throw new FormatException("VarInt overflow.");
			}
			num |= (uint)((b & 0x7F) << 7 * i);
			if ((b & 0x80) == 0)
			{
				return (int)num;
			}
		}
		throw new FormatException("VarInt too long.");
	}

	internal static string String(ReadOnlySpan<byte> data, ref int position, int maxCharacters)
	{
		int num = VarInt(data, ref position);
		if (num < 0 || num > maxCharacters * 3 || num > data.Length - position)
		{
			throw new FormatException("Invalid string length.");
		}
		string text = StrictUtf8.GetString(data.Slice(position, num));
		position += num;
		if (text.Length > maxCharacters)
		{
			throw new FormatException("String too long.");
		}
		return text;
	}

	internal static void String(Stream stream, string value)
	{
		byte[] bytes = StrictUtf8.GetBytes(value);
		VarInt(stream, bytes.Length);
		stream.Write(bytes);
	}

	internal static byte[] Handshake(int protocol, ProxyTarget target, int intention)
	{
		using MemoryStream memoryStream = new MemoryStream();
		VarInt(memoryStream, 0);
		VarInt(memoryStream, protocol);
		String(memoryStream, target.Host);
		Span<byte> span = stackalloc byte[2];
		BinaryPrimitives.WriteUInt16BigEndian(span, target.Port);
		memoryStream.Write(span);
		VarInt(memoryStream, intention);
		return memoryStream.ToArray();
	}

	internal static (int Protocol, int Intention) ReadHandshake(byte[] data)
	{
		int position = 0;
		if (VarInt(data, ref position) != 0)
		{
			throw new FormatException("Expected handshake.");
		}
		int item = VarInt(data, ref position);
		String(data, ref position, 255);
		if (position + 2 > data.Length)
		{
			throw new FormatException("Missing port.");
		}
		position += 2;
		int num = VarInt(data, ref position);
		bool flag = position != data.Length;
		if (!flag)
		{
			bool flag2 = (uint)(num - 1) <= 1u;
			flag = !flag2;
		}
		if (flag)
		{
			throw new FormatException("Unsupported handshake.");
		}
		return (Protocol: item, Intention: num);
	}

	internal static async Task<byte[]> ReadPacket(Stream stream, int max, CancellationToken ct)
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
			await stream.ReadExactlyAsync(one, ct);
			prefix[count++] = one[0];
		}
		while ((one[0] & 0x80) != 0);
		int position = 0;
		int num = VarInt(prefix.AsSpan(0, count), ref position);
		if (num < 1 || num > max)
		{
			throw new FormatException("Invalid packet size.");
		}
		byte[] packet = new byte[num];
		await stream.ReadExactlyAsync(packet, ct);
		return packet;
	}

	internal static async Task WritePacket(Stream stream, byte[] packet, CancellationToken ct)
	{
		using MemoryStream frame = new MemoryStream();
		VarInt(frame, packet.Length);
		frame.Write(packet);
		await stream.WriteAsync(frame.ToArray(), ct);
	}
}
