namespace CakeTools;

internal interface IWebCredentials
{
	Settings? Load();

	void Save(Settings settings);

	void Delete();
}
