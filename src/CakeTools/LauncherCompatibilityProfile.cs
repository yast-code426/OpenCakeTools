namespace CakeTools;

internal sealed record LauncherCompatibilityProfile(string GameVersion, int ForgeVersionMajor, int GameType, bool NativeJoin, bool ScheduledInitialization)
{
	internal static LauncherCompatibilityProfile Select(string gameVersion, string forgeVersion, int gameType)
	{
		if (!int.TryParse(forgeVersion.Split('.', 2)[0], out var result) || result < 1)
		{
			throw new AuthFailure("启动器 Forge 版本格式无效。");
		}
		if (!(gameVersion == "1.21"))
		{
			if (gameVersion == "1.21.8")
			{
				switch (gameType)
				{
				case 2:
					return new LauncherCompatibilityProfile("1.21.8", result, 2, NativeJoin: true, ScheduledInitialization: false);
				case 8:
					return new LauncherCompatibilityProfile("1.21.8", result, 8, NativeJoin: false, ScheduledInitialization: true);
				}
			}
		}
		else
		{
			if ((uint)(result - 50) <= 1u && gameType == 2)
			{
				return new LauncherCompatibilityProfile("1.21", result, 2, NativeJoin: false, ScheduledInitialization: true);
			}
			if (gameType == 8)
			{
				return new LauncherCompatibilityProfile("1.21", result, 8, NativeJoin: false, ScheduledInitialization: true);
			}
		}
		throw new AuthFailure($"未适配的启动器版本或 GameType（version={gameVersion}, GameType={gameType}）。");
	}
}
