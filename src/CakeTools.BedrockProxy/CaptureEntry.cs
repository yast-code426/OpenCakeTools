namespace CakeTools.BedrockProxy;

internal sealed class CaptureEntry
{
	public string Timestamp { get; set; } = "";

	public string PacketName { get; set; } = "";

	public int PacketId { get; set; }

	public string Direction { get; set; } = "";

	public int BodyLength { get; set; }

	public string BodyBase64 { get; set; } = "";
}
