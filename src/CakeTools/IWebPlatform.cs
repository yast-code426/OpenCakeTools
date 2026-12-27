using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal interface IWebPlatform : IDisposable
{
	Task<PlatformSession> Login(Settings settings, CancellationToken token);

	Task<PlatformSession> LoginChannel(ChannelSession session, CancellationToken token)
	{
		return Login(new Settings(1, "", "", session.Sauth), token);
	}

	Task<PlatformSession?> LoginWithToken(CachedSession cached, CancellationToken token)
	{
		return Task.FromResult<PlatformSession>(null);
	}

	Task<Uri?> Artwork(PlatformSession session, NetworkGame game, CancellationToken token)
	{
		return Task.FromResult<Uri>(null);
	}

	Task<IReadOnlyList<NetworkGame>> ListGames(PlatformSession session, CancellationToken token);

	Task<NetworkGameAddress> Resolve(PlatformSession session, NetworkGame game, CancellationToken token);

	Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, CancellationToken token);

	Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, int gameType, CancellationToken token)
	{
		if (gameType != GameTypeProfile.Default.Value)
		{
			throw new AuthFailure($"GameType {gameType} 尚未有此平台实现。");
		}
		return ListRoles(session, gameId, token);
	}

	Task<GameRole> CreateRole(PlatformSession session, string gameId, string name, CancellationToken token);

	Task<GameRole> CreateRole(PlatformSession session, string gameId, int gameType, string name, CancellationToken token)
	{
		if (gameType != GameTypeProfile.Default.Value)
		{
			throw new AuthFailure($"GameType {gameType} 尚未有此平台实现。");
		}
		return CreateRole(session, gameId, name, token);
	}

	MinecraftProxyIdentity Identity(PlatformSession session, GameAuthenticationProfile authentication, Action<string> progress);

	Task StartGame(PlatformSession session, string gameId, int gameType, CancellationToken token)
	{
		return Task.CompletedTask;
	}
}
