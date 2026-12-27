using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CakeTools.BedrockProxy;

internal static class BedrockChunkTranslator
{
	internal sealed record ParsedChunk(int ChunkX, int ChunkZ, int SubChunkCount, int[] Blocks, int NonAir);

	internal const int SectionCount = 24;

	private const int FallbackBlock = 1;

	private static Dictionary<string, int>? javaBlocks;

	private static readonly object Gate = new object();

	private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["grass"] = "grass_block",
		["grass_path"] = "dirt_path",
		["flowing_water"] = "water",
		["flowing_lava"] = "lava",
		["stonebrick"] = "stone_bricks",
		["stonebrick_slab"] = "stone_brick_slab",
		["stone_slab"] = "smooth_stone_slab",
		["double_stone_slab"] = "smooth_stone_slab",
		["wooden_slab"] = "oak_slab",
		["double_wooden_slab"] = "oak_slab",
		["planks"] = "oak_planks",
		["wood"] = "oak_wood",
		["log"] = "oak_log",
		["log2"] = "dark_oak_log",
		["leaves"] = "oak_leaves",
		["leaves2"] = "dark_oak_leaves",
		["sapling"] = "oak_sapling",
		["fence"] = "oak_fence",
		["fence_gate"] = "oak_fence_gate",
		["wooden_door"] = "oak_door",
		["trapdoor"] = "oak_trapdoor",
		["wooden_pressure_plate"] = "oak_pressure_plate",
		["wooden_button"] = "oak_button",
		["carpet"] = "white_carpet",
		["stained_glass"] = "white_stained_glass",
		["stained_glass_pane"] = "white_stained_glass_pane",
		["stained_hardened_clay"] = "white_terracotta",
		["concrete"] = "white_concrete",
		["concrete_powder"] = "white_concrete_powder",
		["wool"] = "white_wool",
		["tallgrass"] = "short_grass",
		["double_plant"] = "sunflower",
		["yellow_flower"] = "dandelion",
		["red_flower"] = "poppy",
		["waterlily"] = "lily_pad",
		["reeds"] = "sugar_cane",
		["snow_layer"] = "snow",
		["lit_furnace"] = "furnace",
		["lit_pumpkin"] = "jack_o_lantern",
		["noteblock"] = "note_block",
		["melon_block"] = "melon",
		["pumpkin"] = "carved_pumpkin",
		["brick_block"] = "bricks",
		["hardened_clay"] = "terracotta",
		["end_bricks"] = "end_stone_bricks",
		["nether_brick"] = "nether_bricks",
		["monster_egg"] = "infested_stone",
		["mob_spawner"] = "spawner",
		["frame"] = "air",
		["unknown"] = "air"
	};

	private static string[]? runtimeNames;

	private static string[]? canonicalNames;

	internal static int RuntimePaletteCount
	{
		get
		{
			string[]? obj = runtimeNames ?? canonicalNames;
			if (obj == null)
			{
				return 0;
			}
			return obj.Length;
		}
	}

	internal static int ResolveBlock(string bedrockName)
	{
		string text = (bedrockName.StartsWith("minecraft:", StringComparison.Ordinal) ? bedrockName.Substring(10) : bedrockName);
		if (text.Length == 0)
		{
			return 1;
		}
		Dictionary<string, int> dictionary = LoadTable();
		if (dictionary.Count == 0)
		{
			return 1;
		}
		if (Aliases.TryGetValue(text, out string value))
		{
			text = value;
		}
		if (dictionary.TryGetValue("minecraft:" + text, out var value2))
		{
			return value2;
		}
		string[] array = new string[3] { "oak_", "stone_", "white_" };
		foreach (string text2 in array)
		{
			if (dictionary.TryGetValue("minecraft:" + text2 + text, out value2))
			{
				return value2;
			}
		}
		return 1;
	}

	private static Dictionary<string, int> LoadTable()
	{
		if (javaBlocks != null)
		{
			return javaBlocks;
		}
		lock (Gate)
		{
			if (javaBlocks != null)
			{
				return javaBlocks;
			}
			Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
			try
			{
				using Stream stream = typeof(BedrockChunkTranslator).Assembly.GetManifestResourceStream("CakeTools.Bedrock.java_blocks_1214.tsv");
				if (stream != null)
				{
					using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
					string text;
					while ((text = streamReader.ReadLine()) != null)
					{
						int num = text.IndexOf('\t');
						if (num > 0 && int.TryParse(text.Substring(num + 1), out var result))
						{
							dictionary[text.Substring(0, num)] = result;
						}
					}
				}
			}
			catch
			{
			}
			javaBlocks = dictionary;
			return dictionary;
		}
	}

	internal static void SetRuntimePalette(IReadOnlyList<string> names)
	{
		runtimeNames = names.ToArray();
	}

	private static string[] LoadCanonicalNames()
	{
		if (canonicalNames != null)
		{
			return canonicalNames;
		}
		lock (Gate)
		{
			if (canonicalNames != null)
			{
				return canonicalNames;
			}
			List<string> list = new List<string>();
			try
			{
				using Stream stream = typeof(BedrockChunkTranslator).Assembly.GetManifestResourceStream("CakeTools.Bedrock.bedrock_block_palette.tsv");
				if (stream != null)
				{
					using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
					string text;
					while ((text = streamReader.ReadLine()) != null)
					{
						int num = text.IndexOf('\t');
						list.Add((num < 0) ? "" : text.Substring(num + 1));
					}
				}
			}
			catch
			{
			}
			canonicalNames = list.ToArray();
			return canonicalNames;
		}
	}

	internal static ParsedChunk? TryParse(byte[] payload, Action<string> log)
	{
		try
		{
			int offset = 0;
			int num = ReadZigZag(payload, ref offset);
			int num2 = ReadZigZag(payload, ref offset);
			int value = ReadZigZag(payload, ref offset);
			int num3 = ReadVarInt(payload, ref offset);
			int num4;
			if (num3 >= 0)
			{
				num4 = num3;
			}
			else
			{
				if (num3 == -2)
				{
					offset += 2;
				}
				num4 = 24;
			}
			if (num4 < 0 || num4 > 64)
			{
				return null;
			}
			bool flag = payload[offset++] != 0;
			int num5 = 0;
			if (flag)
			{
				num5 = ReadVarInt(payload, ref offset);
				if (num5 < 0 || num5 > 4096)
				{
					return null;
				}
				offset += num5 * 8;
			}
			int num6 = ReadVarInt(payload, ref offset);
			if (num6 < 0 || offset + num6 > payload.Length)
			{
				return null;
			}
			byte[] array = new byte[num6];
			Buffer.BlockCopy(payload, offset, array, 0, num6);
			int[] array2 = new int[98304];
			int num7 = 0;
			int num8 = 0;
			int offset2 = 0;
			int num9 = 0;
			for (int i = 0; i < num4; i++)
			{
				if (offset2 >= array.Length)
				{
					break;
				}
				byte b = array[offset2++];
				num9 |= 1 << Math.Min((int)b, 30);
				int num10 = i;
				int num11;
				switch (b)
				{
				case 9:
					num11 = array[offset2++];
					num10 = array[offset2++] + 4;
					break;
				case 8:
					num11 = array[offset2++];
					break;
				default:
					log($"LevelChunk: 不支持的子区块版本 {b}");
					return null;
				}
				switch (num11)
				{
				default:
					return null;
				case 1:
				case 2:
				case 3:
				case 4:
				{
					if (num10 < 0 || num10 >= 24)
					{
						num10 = i;
					}
					for (int j = 0; j < num11; j++)
					{
						bool flag2 = j == 0;
						if (!ReadLayer(array, ref offset2, num10, flag2 ? array2 : null, flag2, out var nonAir, log))
						{
							return null;
						}
						if (flag2)
						{
							num7 += nonAir;
						}
					}
					num8++;
					break;
				}
				case 0:
					break;
				}
			}
			log($"LevelChunk ({num},{num2}) dim={value} subChunks={num3} sections={num8} nonAir={num7} versions=0x{num9:X} caching={flag} blobs={num5}");
			return new ParsedChunk(num, num2, num3, array2, num7);
		}
		catch (Exception ex)
		{
			log("LevelChunk 解析失败: " + ex.GetType().Name + ": " + ex.Message);
			return null;
		}
	}

	private static bool ReadLayer(byte[] data, ref int offset, int section, int[]? target, bool useLayer, out int nonAir, Action<string> log)
	{
		nonAir = 0;
		byte num = data[offset++];
		int num2 = num >> 1;
		bool runtime = (num & 1) != 0;
		if (num2 == 127)
		{
			return true;
		}
		if (num2 == 0)
		{
			int count = 1;
			int[] array = ReadPaletteEntries(data, ref offset, runtime, count, log);
			if (array == null)
			{
				return false;
			}
			if (useLayer && target != null)
			{
				int num3 = array[0];
				if (num3 != 0)
				{
					for (int i = 0; i < 4096; i++)
					{
						int num4 = i & 0xF;
						int num5 = (i >> 4) & 0xF;
						int num6 = i >> 8;
						target[section * 4096 + ((num4 << 8) | (num5 << 4) | num6)] = num3;
					}
					nonAir += 4096;
				}
			}
			return true;
		}
		if (num2 > 16)
		{
			return false;
		}
		int num7 = 32 / num2;
		int num8 = (4096 + num7 - 1) / num7;
		if (offset + num8 * 4 > data.Length)
		{
			return false;
		}
		int[] array2 = new int[4096];
		int num9 = 0;
		for (int j = 0; j < num8; j++)
		{
			uint num10 = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + j * 4));
			int num11 = 0;
			while (num11 < num7 && num9 < 4096)
			{
				array2[num9] = (int)(num10 >> num11 * num2) & ((1 << num2) - 1);
				num11++;
				num9++;
			}
		}
		offset += num8 * 4;
		int num12 = ReadZigZag(data, ref offset);
		if (num12 < 0 || num12 > 4096)
		{
			return false;
		}
		int[] array3 = ReadPaletteEntries(data, ref offset, runtime, num12, log);
		if (array3 == null)
		{
			return false;
		}
		if (useLayer && target != null)
		{
			for (int k = 0; k < 4096; k++)
			{
				int num13 = array2[k];
				int num14 = ((num13 >= 0 && num13 < num12) ? array3[num13] : 0);
				if (num14 != 0)
				{
					int num15 = k & 0xF;
					int num16 = (k >> 4) & 0xF;
					int num17 = k >> 8;
					target[section * 4096 + ((num15 << 8) | (num16 << 4) | num17)] = num14;
					nonAir++;
				}
			}
		}
		return true;
	}

	private static int[]? ReadPaletteEntries(byte[] data, ref int offset, bool runtime, int count, Action<string> log)
	{
		int[] array = new int[count];
		for (int i = 0; i < count; i++)
		{
			if (runtime)
			{
				int runtimeId = ReadZigZag(data, ref offset);
				array[i] = ResolveRuntimeId(runtimeId);
			}
			else
			{
				string text = ReadPaletteName(data, ref offset);
				array[i] = ((!string.IsNullOrEmpty(text)) ? ResolveBlock(text) : 0);
			}
		}
		return array;
	}

	internal static List<string>? ParseBlockPalette(byte[] payload)
	{
		try
		{
			int offset = 0;
			int num = ReadVarInt(payload, ref offset);
			if (num <= 0 || num > 20000)
			{
				return null;
			}
			List<string> list = new List<string>(num);
			for (int i = 0; i < num; i++)
			{
				list.Add(ReadPaletteName(payload, ref offset) ?? "");
			}
			return list;
		}
		catch
		{
			return null;
		}
	}

	private static int ResolveRuntimeId(int runtimeId)
	{
		string[] array = runtimeNames ?? LoadCanonicalNames();
		if (runtimeId < 0 || runtimeId >= array.Length)
		{
			return 1;
		}
		string text = array[runtimeId];
		if (!string.IsNullOrEmpty(text))
		{
			return ResolveBlock(text);
		}
		return 0;
	}

	private static string? ReadPaletteName(byte[] payload, ref int offset)
	{
		if (payload[offset++] != 10)
		{
			throw new InvalidDataException("palette entry is not a compound");
		}
		string result = null;
		while (true)
		{
			byte b = payload[offset++];
			if (b == 0)
			{
				break;
			}
			int num = ReadVarInt(payload, ref offset);
			string text = Encoding.UTF8.GetString(payload, offset, num);
			offset += num;
			if (b == 8)
			{
				int num2 = ReadVarInt(payload, ref offset);
				string text2 = Encoding.UTF8.GetString(payload, offset, num2);
				offset += num2;
				if (text == "name")
				{
					result = text2;
				}
			}
			else
			{
				SkipNbtValue(payload, ref offset, b);
			}
		}
		return result;
	}

	private static void SkipNbtValue(byte[] data, ref int offset, byte tag)
	{
		switch (tag)
		{
		case 1:
			offset++;
			break;
		case 2:
		case 3:
		case 4:
			ReadVarInt(data, ref offset);
			break;
		case 5:
			offset += 4;
			break;
		case 6:
			offset += 8;
			break;
		case 7:
		case 8:
		{
			int num5 = ReadVarInt(data, ref offset);
			offset += num5;
			break;
		}
		case 9:
		{
			byte tag2 = data[offset++];
			int num4 = ReadVarInt(data, ref offset);
			for (int i = 0; i < num4; i++)
			{
				SkipNbtValue(data, ref offset, tag2);
			}
			break;
		}
		case 10:
			while (true)
			{
				byte b = data[offset++];
				if (b != 0)
				{
					int num3 = ReadVarInt(data, ref offset);
					offset += num3;
					SkipNbtValue(data, ref offset, b);
					continue;
				}
				break;
			}
			break;
		case 11:
		{
			int num2 = ReadVarInt(data, ref offset);
			offset += num2 * 4;
			break;
		}
		case 12:
		{
			int num = ReadVarInt(data, ref offset);
			offset += num * 8;
			break;
		}
		default:
			throw new InvalidDataException($"bad nbt tag {tag}");
		}
	}

	private static int ReadZigZag(byte[] data, ref int offset)
	{
		int num = ReadVarInt(data, ref offset);
		return (num >> 1) ^ -(num & 1);
	}

	private static int ReadVarInt(byte[] data, ref int offset)
	{
		int num = 0;
		int num2 = 0;
		while (offset < data.Length)
		{
			byte b = data[offset++];
			num |= (b & 0x7F) << num2;
			if ((b & 0x80) == 0)
			{
				return num;
			}
			num2 += 7;
			if (num2 > 35)
			{
				throw new InvalidDataException("varint too long");
			}
		}
		throw new InvalidDataException("truncated varint");
	}
}
