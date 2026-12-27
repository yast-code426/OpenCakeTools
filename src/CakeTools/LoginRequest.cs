using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record LoginRequest(string Email = "", string Password = "", bool Remember = false, bool UseSaved = false)
{
	public override string ToString()
	{
		return "LoginRequest{credentials=redacted}";
	}
}
