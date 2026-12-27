namespace CakeTools;

internal sealed record GameRole(string EntityId, string Name, string GameId, int GameType, string UserId, long CreateTime, long ExpireTime)
{
	public override string ToString()
	{
		return Name;
	}
}
