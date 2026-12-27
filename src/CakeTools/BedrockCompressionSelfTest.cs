using System;
using System.Linq;
using CakeTools.BedrockProtocol;

namespace CakeTools;

internal static class BedrockCompressionSelfTest
{
	private static void Check(bool ok, string reason)
	{
		if (!ok)
		{
			throw new Exception("BedrockCompression: " + reason);
		}
	}

	internal static void Run()
	{
		byte[] array = new byte[3000];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (byte)(i * 7);
		}
		byte[] array2 = BedrockCompression.Compress(array, CompressionAlgorithm.Deflate, 512);
		Check(array2[0] == 0, "compressed payload starts with the 0x00 marker");
		Check(array2[1] != 120, "compressed payload is raw deflate, not zlib");
		Check(BedrockCompression.Decompress(array2, CompressionAlgorithm.Deflate).SequenceEqual(array), "raw deflate round-trip");
		byte[] array3 = new byte[5] { 1, 2, 3, 4, 5 };
		byte[] array4 = BedrockCompression.Compress(array3, CompressionAlgorithm.Deflate, 512);
		Check(array4[0] == 0, "small packets use the same 0x00 marker");
		Check(BedrockCompression.Decompress(array4, CompressionAlgorithm.Deflate).SequenceEqual(array3), "small round-trip");
		byte[] array5 = new byte[5] { 12, 143, 1, 0, 2 };
		Check(BedrockCompression.Decompress(array5, CompressionAlgorithm.Deflate).SequenceEqual(array5), "packets without the marker pass through");
		byte[] array6 = BedrockCompression.Compress(array, CompressionAlgorithm.None, 512);
		Check(array6.Length == array.Length, "algorithm none has no marker");
		Check(BedrockCompression.Decompress(array6, CompressionAlgorithm.None).SequenceEqual(array), "none round-trip");
	}
}
