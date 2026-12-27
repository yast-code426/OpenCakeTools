using System;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal interface IChannelLoginFlow : IAsyncDisposable
{
	Task<ChannelLoginStep> Begin(string provider, string identifier, string password, CancellationToken ct);

	Task<ChannelLoginStep> Continue(string answer, CancellationToken ct);

	Task<ChannelLoginStep> Refresh(CancellationToken ct);
}
