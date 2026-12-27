using System;
using System.IO;
using System.Linq;

namespace CakeTools;

internal static class AccountVaultRules
{
	internal static StoredAccount[] Validate(AccountVault vault)
	{
		if (vault.Version != 2 || vault.Accounts == null || vault.Accounts.Length > 100 || vault.Accounts.Any(delegate(StoredAccount x)
		{
			bool flag = x == null || string.IsNullOrEmpty(x.Id) || x.RolePreferences == null || x.Name == null || x.Name.Length > 40 || x.Name.Any(char.IsControl);
			if (!flag)
			{
				bool flag2;
				switch (x.Provider)
				{
				case "email":
				case "4399":
				case "phone":
				case "cookie":
				case "legacy":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = !flag2;
			}
			bool flag3 = flag || x.Identifier == null || x.Identifier.Length > 254 || x.Identifier.Any(char.IsControl);
			if (!flag3)
			{
				bool flag2 = x.Login != null;
				if (flag2)
				{
					string provider = x.Provider;
					bool flag4 = ((provider == "phone" || provider == "legacy") ? true : false);
					flag2 = flag4 || string.IsNullOrEmpty(x.Login.Password) || x.Login.Password.Length > ((x.Provider == "cookie") ? 16384 : 1024);
				}
				flag3 = flag2;
			}
			return flag3;
		}) || vault.Accounts.Select((StoredAccount x) => x.Id).Distinct<string>(StringComparer.Ordinal).Count() != vault.Accounts.Length)
		{
			throw new InvalidDataException("Invalid account vault.");
		}
		return vault.Accounts;
	}
}
