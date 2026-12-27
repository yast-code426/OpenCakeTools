using System;
using System.Linq;

namespace CakeTools;

internal sealed class MemoryAccountStore : IAccountStore
{
	private StoredAccount[] accounts = Array.Empty<StoredAccount>();

	public StoredAccount[] Load()
	{
		return accounts.ToArray();
	}

	public void Save(StoredAccount[] value)
	{
		accounts = value.ToArray();
	}
}
