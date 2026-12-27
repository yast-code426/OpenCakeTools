using System;

namespace CakeTools;

internal sealed record LauncherRoleIdentity(string AccountId, string GameId, string RoleName, Guid RoleUuid, string SessionId);
