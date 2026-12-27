using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AuthContinueRequest(string Key, string Answer)
{
	public override string ToString()
	{
		return "AuthContinueRequest { answer = [redacted] }";
	}
}
