using System;

namespace CakeTools;

internal sealed record CachedSession(string UserId, string Token, string Aid, string SdkUserId, string? ChannelSauth, DateTimeOffset SavedAt)
{
	public override string ToString()
	{
		return "CachedSession { token = [redacted] }";
	}
}
