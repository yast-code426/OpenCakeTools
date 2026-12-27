using System;

namespace CakeTools;

internal static class GameTypeProfileSelfTest
{
	private static void Check(bool condition, string message)
	{
		if (!condition)
		{
			throw new Exception("GameType profile: " + message);
		}
	}

	internal static void Run()
	{
		GameTypeProfile gameTypeProfile = GameTypeProfile.For(2);
		Check(gameTypeProfile.ManagedAuthentication && gameTypeProfile.LauncherNativeAuthentication && gameTypeProfile.ScheduledInitialization, "GameType 2 capability");
		GameTypeProfile gameTypeProfile2 = GameTypeProfile.For(8);
		Check(!gameTypeProfile2.ManagedAuthentication && !gameTypeProfile2.LauncherNativeAuthentication && gameTypeProfile2.ScheduledInitialization, "GameType 8 remains scheduled-only");
		GameTypeProfile gameTypeProfile3 = GameTypeProfile.For(1);
		Check(!gameTypeProfile3.ManagedAuthentication && !gameTypeProfile3.LauncherNativeAuthentication, "unknown GameType must not inherit Java capability");
		try
		{
			gameTypeProfile3.RequireManagedAuthentication();
			throw new Exception("unknown GameType accepted");
		}
		catch (AuthFailure)
		{
		}
		LauncherCompatibilityProfile launcherCompatibilityProfile = LauncherCompatibilityProfile.Select("1.21", "50.0.33", 2);
		Check(!launcherCompatibilityProfile.NativeJoin && launcherCompatibilityProfile.ScheduledInitialization && launcherCompatibilityProfile.ForgeVersionMajor == 50, "1.21 declared Forge profile remains scheduled-only");
		LauncherCompatibilityProfile launcherCompatibilityProfile2 = LauncherCompatibilityProfile.Select("1.21", "51.0.33", 2);
		Check(!launcherCompatibilityProfile2.NativeJoin && launcherCompatibilityProfile2.ScheduledInitialization && launcherCompatibilityProfile2.ForgeVersionMajor == 51, "1.21 loaded Forge profile remains scheduled-only");
		LauncherCompatibilityProfile launcherCompatibilityProfile3 = LauncherCompatibilityProfile.Select("1.21.8", "50.0.33", 2);
		Check(launcherCompatibilityProfile3.NativeJoin && launcherCompatibilityProfile3.GameVersion == "1.21.8", "legacy launcher profile");
		LauncherCompatibilityProfile launcherCompatibilityProfile4 = LauncherCompatibilityProfile.Select("1.21", "50.0.33", 8);
		Check(!launcherCompatibilityProfile4.NativeJoin && launcherCompatibilityProfile4.ScheduledInitialization, "scheduled profile remains explicit");
		(string, string, int)[] array = new(string, string, int)[2]
		{
			("1.20", "50.0.33", 2),
			("1.21", "50.0.33", 1)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, int) tuple = array[i];
			try
			{
				LauncherCompatibilityProfile.Select(tuple.Item1, tuple.Item2, tuple.Item3);
				throw new Exception("unsupported launcher profile accepted");
			}
			catch (AuthFailure)
			{
			}
		}
	}
}
