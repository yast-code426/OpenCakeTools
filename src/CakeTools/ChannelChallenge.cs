namespace CakeTools;

internal sealed record ChannelChallenge(string Kind, string Message, string? ImageDataUrl = null, string? Destination = null, string? Content = null, string? VerificationUrl = null)
{
	public override string ToString()
	{
		return "ChannelChallenge { details = [redacted] }";
	}
}
