using System;

namespace CakeTools;

internal sealed record ChannelSession(string Sauth, string UserId, string Channel, DateTimeOffset Created)
{
	public override string ToString()
	{
		return "ChannelSession { credentials = [redacted] }";
	}
}
