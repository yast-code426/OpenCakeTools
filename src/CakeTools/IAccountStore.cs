namespace CakeTools;

internal interface IAccountStore
{
	StoredAccount[] Load();

	void Save(StoredAccount[] accounts);
}
