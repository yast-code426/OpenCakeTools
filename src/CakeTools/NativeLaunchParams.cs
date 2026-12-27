namespace CakeTools;

internal sealed record NativeLaunchParams(string RoleName, string RoleUuid, uint UserId, string Token, string RealGameId, int LauncherControlPort, int ModSocketPort, string FilterKey, string FilterPath, int TimeDelta = 0, string? JavaAgentJar = null, string? JavaAgentArgs = null, string? HostsFile = null);
