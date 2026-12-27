namespace CakeTools;

internal sealed record PeSettings(bool MitmEnabled = true, bool AllowLan = false, string RelayProtocol = "844")
{
	internal static PeSettings Default => new PeSettings();
}
