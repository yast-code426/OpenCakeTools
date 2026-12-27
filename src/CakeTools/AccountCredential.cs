namespace CakeTools;

internal sealed record AccountCredential(string Password)
{
	public override string ToString()
	{
		return "AccountCredential { password = [redacted] }";
	}
}
