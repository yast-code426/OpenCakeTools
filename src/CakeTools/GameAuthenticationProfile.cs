using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace CakeTools;

internal sealed record GameAuthenticationProfile(string GameId, string GameVersion, string BootstrapMd5, string DatFileMd5, string ModsJson, YggdrasilOptions Options, bool IsLegacyCompatibility)
{
	internal int GameType { get; init; } = 2;

	internal static readonly YggdrasilOptions HistoricalOptions = new YggdrasilOptions("1.15.30.18895", "netease", "");

	internal const string EmptyMods = "{\"mods\":[]}";

	internal static (string Bootstrap, string Dat) ReferenceHashes(string version)
	{
		return version switch
		{
			"1.7.10" => (Bootstrap: "A895FE657915D58F55919CEACD30209D", Dat: "538D33D5F35EF01736EDA30F94C61DF6"), 
			"1.8.9" => (Bootstrap: "A895FE657915D58F55919CEACD30209D", Dat: "0CF2074AA7D4B543E35A3D6BB57AF861"), 
			"1.12.2" => (Bootstrap: "A895FE657915D58F55919CEACD30209D", Dat: "51581ADD89B8AC5A0D8CCDD0E33EE1DE"), 
			"1.16" => (Bootstrap: "7B101583C3965371B89A3C9115B27526", Dat: "B0712F34B0A584D05D9D29FA68759E29"), 
			"1.18" => (Bootstrap: "C3BD2115F23F6FE4B2ADCC7FC4DEFFEA", Dat: "56677A2BB31E18246FA241FB02E16D0E"), 
			"1.20" => (Bootstrap: "2A7A476411A1687A56DC6848829C1AE4", Dat: "D285CBF97D9BA30D3C445DBF1C342634"), 
			"1.21" => (Bootstrap: "684528BF492A84489F825F5599B3E1C6", Dat: "574033E7E4841D8AC4C14D7FA5E05337"), 
			"1.21.8" => (Bootstrap: "5BF6153C69DD28951A699F7F834EFE1A", Dat: "C9906B5809A92C73299279E562A78D81"), 
			"1.21.11" => (Bootstrap: "5BF6153C69DD28951A699F7F834EFE1A", Dat: "C9906B5809A92C73299279E562A78D81"), 
			_ => throw new AuthFailure("该服务器目录版本暂无对应认证资料，未借用其他版本。"), 
		};
	}

	internal static GameAuthenticationProfile Select(string gameId, IReadOnlyList<string> versions)
	{
		return Select(gameId, versions, GameTypeProfile.Default.Value, new YggdrasilOptions("fixture-launcher", "fixture-channel", "fixture-salt"));
	}

	internal static GameAuthenticationProfile Select(string gameId, IReadOnlyList<string> versions, int gameType)
	{
		return Select(gameId, versions, gameType, new YggdrasilOptions("fixture-launcher", "fixture-channel", "fixture-salt"));
	}

	internal static GameAuthenticationProfile Select(string gameId, IReadOnlyList<string> versions, int gameType, YggdrasilOptions options)
	{
		GameTypeProfile.For(gameType).RequireManagedAuthentication();
		if (versions.Count == 0 || string.IsNullOrWhiteSpace(versions[0]))
		{
			throw new AuthFailure("服务器目录未提供首选认证版本，请刷新列表后重试。");
		}
		string text = versions[0];
		(string, string) tuple = ReferenceHashes(text);
		bool flag = ((text == "1.21.8" || text == "1.21.11") ? true : false);
		bool flag2 = flag;
		if (flag2)
		{
			tuple = ReferenceHashes("1.21");
		}
		return new GameAuthenticationProfile(gameId, text, tuple.Item1, tuple.Item2, "{\"mods\":[]}", options, flag2)
		{
			GameType = gameType
		};
	}

	public override string ToString()
	{
		return "GameAuthenticationProfile { backend-only, resources = unverified }";
	}

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("GameId = ");
		builder.Append((object?)GameId);
		builder.Append(", GameVersion = ");
		builder.Append((object?)GameVersion);
		builder.Append(", BootstrapMd5 = ");
		builder.Append((object?)BootstrapMd5);
		builder.Append(", DatFileMd5 = ");
		builder.Append((object?)DatFileMd5);
		builder.Append(", ModsJson = ");
		builder.Append((object?)ModsJson);
		builder.Append(", Options = ");
		builder.Append(Options);
		builder.Append(", IsLegacyCompatibility = ");
		builder.Append(IsLegacyCompatibility.ToString());
		return true;
	}

	[CompilerGenerated]
	private GameAuthenticationProfile(GameAuthenticationProfile original)
	{
		GameId = original.GameId;
		GameVersion = original.GameVersion;
		BootstrapMd5 = original.BootstrapMd5;
		DatFileMd5 = original.DatFileMd5;
		ModsJson = original.ModsJson;
		Options = original.Options;
		IsLegacyCompatibility = original.IsLegacyCompatibility;
		GameType = original.GameType;
	}
}
