using System.Collections.Generic;

namespace CakeTools;

internal sealed record StoredAccount(string Id, string Name, string Provider, string Identifier, AccountCredential? Login, Dictionary<string, string> RolePreferences)
{
	public override string ToString()
	{
		return "StoredAccount { credentials = [redacted] }";
	}
}
