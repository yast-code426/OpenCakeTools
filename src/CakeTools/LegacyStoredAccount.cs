using System.Collections.Generic;

namespace CakeTools;

internal sealed record LegacyStoredAccount(string Id, string Name, string Provider, string Identifier, Settings? Login, Dictionary<string, string> RolePreferences)
{
	public override string ToString()
	{
		return "LegacyStoredAccount { credentials = [redacted] }";
	}
}
