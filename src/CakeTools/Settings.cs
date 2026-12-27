namespace CakeTools;

internal sealed record Settings(int Mode, string Email, string Password, string Sauth, string Target = "", bool EnableProxy = false, string GameId = "4672720965640489723")
{
	public override string ToString()
	{
		return "Settings { credentials = [redacted] }";
	}
}
