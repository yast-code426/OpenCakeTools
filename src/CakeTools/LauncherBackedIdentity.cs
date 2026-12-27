using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class LauncherBackedIdentity
{
	internal static async Task<MinecraftProxyIdentity> Create(ILauncherNativeSession launcher, string selectedGameId, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(launcher, "launcher");
		LauncherRoleIdentity identity = await launcher.GetIdentity(cancellationToken);
		Validate(identity, selectedGameId);
		return new MinecraftProxyIdentity(identity.RoleName, identity.RoleUuid, async delegate(string hash, CancellationToken token)
		{
			if (string.IsNullOrEmpty(hash) || hash.Length > 41 || !Regex.IsMatch(hash, "\\A-?[0-9a-f]{1,40}\\z"))
			{
				throw new AuthFailure("服务器认证哈希格式无效。");
			}
			if (await launcher.GetIdentity(token) != identity)
			{
				throw new AuthFailure("启动器账号、角色或登录会话已改变，请重新连接代理。");
			}
			return await launcher.Join(identity, hash, token);
		}, launcher.ReleaseAuthentication);
	}

	private static void Validate(LauncherRoleIdentity identity, string selectedGameId)
	{
		if (string.IsNullOrWhiteSpace(identity.AccountId) || string.IsNullOrWhiteSpace(identity.SessionId) || string.IsNullOrWhiteSpace(selectedGameId) || identity.GameId != selectedGameId)
		{
			throw new AuthFailure("启动器登录会话或目标游戏不匹配。");
		}
		if (identity.RoleUuid == Guid.Empty || string.IsNullOrWhiteSpace(identity.RoleName) || identity.RoleName.Length > 16 || identity.RoleName.Any(char.IsControl))
		{
			throw new AuthFailure("启动器未提供有效的游戏角色身份。");
		}
	}
}
