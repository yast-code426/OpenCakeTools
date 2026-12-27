namespace CakeTools;

internal sealed record YggdrasilProfile(ulong GameId, string GameVersion, string BootstrapMd5, string DatFileMd5, string ModsJson, uint UserId, string UserToken);
