namespace CakeTools.RakNet;

internal readonly record struct RakNetFrame(byte Reliability, byte[] Body, int OrderingChannel, int OrderingIndex, bool HasSplit, int SplitId, int SplitIndex, int SplitCount);
