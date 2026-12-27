namespace CakeTools;

internal sealed record ChannelLoginStep(ChannelSession? Session, ChannelChallenge? Challenge)
{
	public override string ToString()
	{
		return "ChannelLoginStep { credentials = [redacted] }";
	}
}
