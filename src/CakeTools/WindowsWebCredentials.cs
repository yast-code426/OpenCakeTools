namespace CakeTools;

internal sealed class WindowsWebCredentials : IWebCredentials
{
	public Settings? Load()
	{
		return ConfigStore.Load();
	}

	public void Save(Settings settings)
	{
		ConfigStore.Save(settings);
	}

	public void Delete()
	{
		ConfigStore.Delete();
	}
}
