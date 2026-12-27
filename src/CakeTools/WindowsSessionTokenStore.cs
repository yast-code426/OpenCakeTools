using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace CakeTools;

internal sealed class WindowsSessionTokenStore : ISessionTokenStore
{
	private readonly string path;

	private readonly object gate = new object();

	internal WindowsSessionTokenStore(string? path = null)
	{
		this.path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "session-tokens.dpapi");
	}

	public CachedSession? Load(string accountId)
	{
		if (!ReadAll().TryGetValue(accountId, out CachedSession value))
		{
			return null;
		}
		return value;
	}

	public void Save(string accountId, CachedSession session)
	{
		lock (gate)
		{
			Dictionary<string, CachedSession> dictionary = ReadAll();
			dictionary[accountId] = session;
			WriteAll(dictionary);
		}
	}

	public void Remove(string accountId)
	{
		lock (gate)
		{
			Dictionary<string, CachedSession> dictionary = ReadAll();
			if (dictionary.Remove(accountId))
			{
				WriteAll(dictionary);
			}
		}
	}

	private Dictionary<string, CachedSession> ReadAll()
	{
		if (!File.Exists(path))
		{
			return new Dictionary<string, CachedSession>(StringComparer.Ordinal);
		}
		if (new FileInfo(path).Length > 1048576)
		{
			throw new InvalidDataException("Session token vault too large.");
		}
		byte[] array = ConfigStore.Transform(File.ReadAllBytes(path), protect: false);
		try
		{
			SessionTokenVault sessionTokenVault = JsonSerializer.Deserialize(array, SessionTokenJson.Default.SessionTokenVault) ?? throw new InvalidDataException();
			if (sessionTokenVault.Version != 1 || sessionTokenVault.Entries == null)
			{
				throw new InvalidDataException();
			}
			Dictionary<string, CachedSession> dictionary = new Dictionary<string, CachedSession>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, CachedSession> entry in sessionTokenVault.Entries)
			{
				entry.Deconstruct(out var key, out var value);
				string text = key;
				CachedSession cachedSession = value;
				int length = text.Length;
				bool flag = ((length < 1 || length > 64) ? true : false);
				if (!flag && !text.Any(char.IsControl) && !(cachedSession == null) && !string.IsNullOrEmpty(cachedSession.UserId) && cachedSession.UserId.Length <= 64 && !cachedSession.UserId.Any(char.IsControl) && !string.IsNullOrEmpty(cachedSession.Token) && cachedSession.Token.Length <= 512 && !cachedSession.Token.Any(char.IsControl) && cachedSession.Aid.Length <= 64 && cachedSession.SdkUserId.Length <= 128 && (cachedSession.ChannelSauth == null || cachedSession.ChannelSauth.Length <= 16384))
				{
					dictionary[text] = cachedSession;
				}
			}
			return dictionary;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
		}
	}

	private void WriteAll(Dictionary<string, CachedSession> entries)
	{
		byte[] array = JsonSerializer.SerializeToUtf8Bytes(new SessionTokenVault(1, entries), SessionTokenJson.Default.SessionTokenVault);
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
