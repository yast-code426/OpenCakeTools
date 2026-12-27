namespace CakeTools.BedrockProtocol;

internal enum CompressionAlgorithm : byte
{
	Deflate = 0,
	Snappy = 1,
	None = byte.MaxValue
}
