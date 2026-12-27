using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AuthBeginRequest(string Provider, string Identifier, string Password = "", bool Remember = false, string Name = "", string? AccountKey = null)
{
	public override string ToString()
	{
		return "AuthBeginRequest { credentials = [redacted] }";
	}
}
