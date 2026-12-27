namespace CakeTools;

internal interface ISessionTokenStore
{
	CachedSession? Load(string accountId);

	void Save(string accountId, CachedSession session);

	void Remove(string accountId);
}
