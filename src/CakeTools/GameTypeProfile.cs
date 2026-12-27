namespace CakeTools;

internal sealed record GameTypeProfile(int Value, bool ManagedAuthentication, bool LauncherNativeAuthentication, bool ScheduledInitialization)
{
	internal static GameTypeProfile Default => For(2);

	internal static GameTypeProfile For(int value)
	{
		return value switch
		{
			2 => new GameTypeProfile(2, ManagedAuthentication: true, LauncherNativeAuthentication: true, ScheduledInitialization: true), 
			8 => new GameTypeProfile(8, ManagedAuthentication: false, LauncherNativeAuthentication: false, ScheduledInitialization: true), 
			_ => new GameTypeProfile(value, ManagedAuthentication: false, LauncherNativeAuthentication: false, ScheduledInitialization: false), 
		};
	}

	internal void RequireManagedAuthentication()
	{
		if (!ManagedAuthentication)
		{
			throw new AuthFailure($"GameType {Value} 尚未有完整的全脱认证路径。");
		}
	}

	internal void RequireLauncherNativeAuthentication()
	{
		if (!LauncherNativeAuthentication)
		{
			throw new AuthFailure($"GameType {Value} 尚未有完整的启动器 native 生命周期。");
		}
	}
}
