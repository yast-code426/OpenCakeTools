using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal interface ILauncherNativeSession
{
	Task<LauncherRoleIdentity> GetIdentity(CancellationToken cancellationToken);

	Task<bool> Join(LauncherRoleIdentity identity, string serverHash, CancellationToken cancellationToken);

	ValueTask ReleaseAuthentication()
	{
		return ValueTask.CompletedTask;
	}
}
