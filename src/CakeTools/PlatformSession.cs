using System;
using System.Collections.Generic;

namespace CakeTools;

internal sealed class PlatformSession(string userId, string token, string aid, string sdkUserId, Uri coreServer, Uri apiGateway, IReadOnlyList<NativeAuthServer> authServers, DateTimeOffset created)
{
	internal string UserId { get; } = userId;

	internal string Token { get; } = token;

	internal string Aid { get; } = aid;

	internal string SdkUserId { get; } = sdkUserId;

	internal Uri CoreServer { get; } = coreServer;

	internal Uri ApiGateway { get; } = apiGateway;

	internal IReadOnlyList<NativeAuthServer> AuthServers { get; } = authServers;

	internal GameRole? SelectedRole { get; set; }

	internal DateTimeOffset Created { get; } = created;

	internal string? ChannelSauth { get; set; }

	public override string ToString()
	{
		return "PlatformSession{credentials=redacted}";
	}
}
