namespace CakeTools;

internal sealed record NetworkGame(string Id, string Name, string OnlineCount, string Summary)
{
	public override string ToString()
	{
		return Name;
	}
}
