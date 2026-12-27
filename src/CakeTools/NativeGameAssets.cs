using System.Runtime.CompilerServices;

namespace CakeTools;

internal sealed record NativeGameAssets(string GameDir, string Version, string JavaExe, string NativesDir, string RuntimeDir, string VersionJar, string ClasspathRaw, string ModulePathRaw, string? WorkingDir = null, string? ClientId = null, string? Xuid = null)
{
	internal const string BujidaoGameId = "4661334467366178884";

	internal const string LauncherVersion = "1.15.34.21425";

	internal const string Channel = "a50_sdk_cn";

	internal const string ForgeVersion = "47.3.0";

	internal const string McVersion = "1.20.1";

	internal const string McpVersion = "20230612.114412";

	internal const string ModernVersion = "1.21.11";

	internal const string FullDetachVersion = "1.21.11";

	[CompilerGenerated]
	private NativeGameAssets(NativeGameAssets original)
	{
		GameDir = original.GameDir;
		Version = original.Version;
		JavaExe = original.JavaExe;
		NativesDir = original.NativesDir;
		RuntimeDir = original.RuntimeDir;
		VersionJar = original.VersionJar;
		ClasspathRaw = original.ClasspathRaw;
		ModulePathRaw = original.ModulePathRaw;
		WorkingDir = original.WorkingDir;
		ClientId = original.ClientId;
		Xuid = original.Xuid;
	}
}
