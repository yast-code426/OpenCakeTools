using System;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class WebProxy : IWebProxy, IAsyncDisposable
{
	private readonly MinecraftProxy proxy = new MinecraftProxy(target, listenPort, identity, progress, diagnostic, allowServerResourcePacks);

	public WebProxy(ProxyTarget target, Func<MinecraftProxyIdentity?> identity, Action<string> progress, Action<ConnectionDiagnostic>? diagnostic = null, bool allowServerResourcePacks = true, int listenPort = 25565)
	{
	}

	public void Start()
	{
		proxy.Start();
	}

	public ValueTask DisposeAsync()
	{
		return proxy.DisposeAsync();
	}
}
