using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed record MinecraftProxyIdentity(string RoleName, Guid RoleUuid, Func<string, CancellationToken, Task<bool>> Authenticate, Func<ValueTask>? ReleaseAuthentication = null)
{
	internal static MinecraftProxyIdentity FromSession(PlatformSession session, string gameId, Func<GameRole, string, CancellationToken, Task<bool>> authenticate)
	{
		return FromSession(session, gameId, GameTypeProfile.Default.Value, authenticate);
	}

	internal static MinecraftProxyIdentity FromSession(PlatformSession session, string gameId, int gameType, Func<GameRole, string, CancellationToken, Task<bool>> authenticate)
	{
		GameTypeProfile.For(gameType).RequireManagedAuthentication();
		ArgumentNullException.ThrowIfNull(session, "session");
		ArgumentNullException.ThrowIfNull(authenticate, "authenticate");
		GameRole role = session.SelectedRole ?? throw new AuthFailure("请先选择目标服务器角色。");
		if (role.UserId != session.UserId || role.GameId != gameId || role.GameType != gameType)
		{
			throw new AuthFailure("所选角色不属于当前账号或目标服务器。");
		}
		if (!uint.TryParse(session.UserId, out var result))
		{
			throw new AuthFailure("平台账号 ID 超出已验证的 native 身份范围。");
		}
		if (string.IsNullOrWhiteSpace(role.Name) || role.Name.Length > 16 || role.Name.Any(char.IsControl))
		{
			throw new AuthFailure("所选角色名不符合游戏登录格式。");
		}
		Guid roleUuid = new NativeUidCipher().EncodeRoleProfileCandidate(role.Name, result);
		return new MinecraftProxyIdentity(role.Name, roleUuid, (string hash, CancellationToken ct) => authenticate(role, hash, ct));
	}
}
