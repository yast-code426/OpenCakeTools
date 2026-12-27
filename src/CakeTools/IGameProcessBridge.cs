using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal interface IGameProcessBridge
{
	bool IsActive { get; }

	Task StopAsync(CancellationToken ct);

	Task StartAsync(ForwardingRequest request, CancellationToken ct);
}
