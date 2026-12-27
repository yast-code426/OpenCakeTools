namespace CakeTools;

internal sealed record WebGuiLaunchOptions(string Mode, int? LauncherPid = null, string? SessionId = null, bool Prepare = false);
