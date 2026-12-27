using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace CakeTools;

internal sealed class WindowsAccountStore : IAccountStore
{
	private readonly string path;

	internal WindowsAccountStore(string? path = null)
	{
		this.path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "accounts-v1.dpapi");
	}

	public StoredAccount[] Load()
	{
		if (!File.Exists(path))
		{
			return Array.Empty<StoredAccount>();
		}
		if (new FileInfo(path).Length > 4194304)
		{
			throw new InvalidDataException("Account vault too large.");
		}
		byte[] array = ConfigStore.Transform(File.ReadAllBytes(path), protect: false);
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(array);
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement value;
			int num = (rootElement.TryGetProperty("Version", out value) ? value.GetInt32() : rootElement.GetProperty("version").GetInt32());
			AccountVault accountVault;
			if (num == 1)
			{
				LegacyAccountVault legacyAccountVault = JsonSerializer.Deserialize(array, CakeAccountJsonContext.Default.LegacyAccountVault) ?? throw new InvalidDataException();
				if (legacyAccountVault.Accounts == null || legacyAccountVault.Accounts.Any((LegacyStoredAccount x) => x == null))
				{
					throw new InvalidDataException();
				}
				accountVault = new AccountVault(2, legacyAccountVault.Accounts.Select(delegate(LegacyStoredAccount x)
				{
					string id = x.Id;
					string name = x.Name;
					string provider = x.Provider;
					string identifier = x.Identifier;
					Settings login = x.Login;
					object login2;
					if ((object)login != null && login.Mode == 0)
					{
						string password = login.Password;
						if (password != null && password.Length > 0 && x.Provider == "email")
						{
							login2 = new AccountCredential(login.Password);
							goto IL_005d;
						}
					}
					login2 = null;
					goto IL_005d;
					IL_005d:
					return new StoredAccount(id, name, provider, identifier, (AccountCredential?)login2, x.RolePreferences);
				}).ToArray());
			}
			else
			{
				accountVault = JsonSerializer.Deserialize(array, CakeAccountJsonContext.Default.AccountVault) ?? throw new InvalidDataException();
			}
			AccountVaultRules.Validate(accountVault);
			if (num == 1)
			{
				Save(accountVault.Accounts);
				return Load();
			}
			return accountVault.Accounts;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
	}

	public void Save(StoredAccount[] accounts)
	{
		if (accounts.Length > 100)
		{
			throw new InvalidDataException("Too many accounts.");
		}
		byte[] array = JsonSerializer.SerializeToUtf8Bytes(new AccountVault(2, accounts), CakeAccountJsonContext.Default.AccountVault);
		string sourceFileName = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			byte[] array2 = ConfigStore.Transform(array, protect: true);
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			using (FileStream fileStream = new FileStream(sourceFileName, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				fileStream.Write(array2);
				fileStream.Flush(flushToDisk: true);
			}
			byte[] array3 = ConfigStore.Transform(File.ReadAllBytes(sourceFileName), protect: false);
			try
			{
				if (!array.AsSpan().SequenceEqual(array3))
				{
					throw new InvalidDataException("Vault verification failed.");
				}
			}
			finally
			{
				CryptographicOperations.ZeroMemory(array3);
			}
			File.Move(sourceFileName, path, overwrite: true);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
			if (File.Exists(sourceFileName))
			{
				File.Delete(sourceFileName);
			}
		}
	}
}
