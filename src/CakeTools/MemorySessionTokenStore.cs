using System;
using System.Collections.Generic;

namespace CakeTools;

internal sealed class MemorySessionTokenStore : ISessionTokenStore
{
	private readonly Dictionary<string, CachedSession> entries = new Dictionary<string, CachedSession>(StringComparer.Ordinal);

	public CachedSession? Load(string accountId)
	{
		return entries.GetValueOrDefault(accountId);
	}

	public void Save(string accountId, CachedSession session)
	{
		entries[accountId] = session;
	}

	public void Remove(string accountId)
	{
		entries.Remove(accountId);
	}
}
