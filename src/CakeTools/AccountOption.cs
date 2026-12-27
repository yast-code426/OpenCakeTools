namespace CakeTools;

internal sealed record AccountOption(string Key, string Name, string Provider, string Identifier, bool HasSavedLogin)
{
	public bool CanLogin { get; init; }
}
