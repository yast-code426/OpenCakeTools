using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class WebPlatform : IWebPlatform, IDisposable
{
	private readonly HttpClient http = new HttpClient(new NetworkLoggingHandler(new HttpClientHandler
	{
		AllowAutoRedirect = false
	}))
	{
		Timeout = TimeSpan.FromSeconds(25.0)
	};

	private PlatformAuth Api => new PlatformAuth(http);

	public async Task<PlatformSession> Login(Settings settings, CancellationToken token)
	{
		ChannelAuth channelAuth = new ChannelAuth(http);
		ChannelSession channelSession = ((settings.Mode != 0) ? (await channelAuth.ExistingSauth(settings.Sauth, token)) : (await channelAuth.Email(settings.Email, settings.Password, token)));
		ChannelSession channel = channelSession;
		return await Api.Login(channel, token);
	}

	public Task<PlatformSession> LoginChannel(ChannelSession session, CancellationToken token)
	{
		return Api.Login(session, token);
	}

	public Task<PlatformSession?> LoginWithToken(CachedSession cached, CancellationToken token)
	{
		return Api.RestoreSession(cached, token);
	}

	public Task<Uri?> Artwork(PlatformSession session, NetworkGame game, CancellationToken token)
	{
		return Api.NetworkGameArtwork(session, game, token);
	}

	public Task<IReadOnlyList<NetworkGame>> ListGames(PlatformSession session, CancellationToken token)
	{
		return Api.ListNetworkGames(session, token);
	}

	public Task<NetworkGameAddress> Resolve(PlatformSession session, NetworkGame game, CancellationToken token)
	{
		return Api.ResolveNetworkGame(session, game, token);
	}

	public Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, CancellationToken token)
	{
		return Api.ListRoles(session, gameId, token);
	}

	public Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, int gameType, CancellationToken token)
	{
		return Api.ListRoles(session, gameId, gameType, token);
	}

	public Task<GameRole> CreateRole(PlatformSession session, string gameId, string name, CancellationToken token)
	{
		return Api.CreateRole(session, gameId, name, token);
	}

	public Task<GameRole> CreateRole(PlatformSession session, string gameId, int gameType, string name, CancellationToken token)
	{
		return Api.CreateRole(session, gameId, gameType, name, token);
	}

	public MinecraftProxyIdentity Identity(PlatformSession session, GameAuthenticationProfile authentication, Action<string> progress)
	{
		return ManagedGameAuthentication.Create(session, authentication, Api, progress);
	}

	public Task StartGame(PlatformSession session, string gameId, int gameType, CancellationToken token)
	{
		return Api.StartGame(session, gameId, gameType, token);
	}

	public void Dispose()
	{
		http.Dispose();
	}
}
