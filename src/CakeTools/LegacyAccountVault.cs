namespace CakeTools;

internal sealed record LegacyAccountVault(int Version, LegacyStoredAccount[] Accounts);
