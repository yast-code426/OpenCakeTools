using System;
using CakeTools.BedrockProxy;

namespace CakeTools;

internal static class BedrockChunkSelfTest
{
	private static void Check(bool ok, string reason)
	{
		if (!ok)
		{
			throw new Exception("BedrockChunk: " + reason);
		}
	}

	internal static void Run()
	{
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:air") == 0, "air resolves to 0");
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:stone") == 1, "stone resolves to its vanilla id");
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:dirt") > 0, "dirt resolves");
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:water") > 0, "water resolves");
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:grass") == BedrockChunkTranslator.ResolveBlock("minecraft:grass_block"), "grass aliases to grass_block");
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:log") > 0, "legacy log aliases");
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:flowing_water") == BedrockChunkTranslator.ResolveBlock("minecraft:water"), "flowing_water aliases to water");
		Check(BedrockChunkTranslator.ResolveBlock("minecraft:not_a_real_block") > 0, "unknown falls back to stone");
	}
}
