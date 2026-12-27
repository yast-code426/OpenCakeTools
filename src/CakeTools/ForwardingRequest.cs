using System;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal sealed record ForwardingRequest(string Version, string Keyword, bool ForwardResourcePacks, int ListenPort, byte[] ProxyDll, byte[]? HwidDll = null, byte[]? ProxyConfig = null, byte[]? HwidConfig = null, bool WaitForJoin = false, Action<string>? Progress = null)
{
	internal bool InjectHwid
	{
		get
		{
			if (HwidDll != null)
			{
				return HwidConfig != null;
			}
			return false;
		}
	}

	internal void Scrub()
	{
		Wipe(ProxyDll);
		Wipe(HwidDll);
		Wipe(ProxyConfig);
		Wipe(HwidConfig);
	}

	private static void Wipe(byte[]? buffer)
	{
		try
		{
			if (buffer != null)
			{
				CryptographicOperations.ZeroMemory(buffer);
			}
		}
		catch
		{
		}
	}

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Version = ");
		builder.Append((object?)Version);
		builder.Append(", Keyword = ");
		builder.Append((object?)Keyword);
		builder.Append(", ForwardResourcePacks = ");
		builder.Append(ForwardResourcePacks.ToString());
		builder.Append(", ListenPort = ");
		builder.Append(ListenPort.ToString());
		builder.Append(", ProxyDll = ");
		builder.Append(ProxyDll);
		builder.Append(", HwidDll = ");
		builder.Append(HwidDll);
		builder.Append(", ProxyConfig = ");
		builder.Append(ProxyConfig);
		builder.Append(", HwidConfig = ");
		builder.Append(HwidConfig);
		builder.Append(", WaitForJoin = ");
		builder.Append(WaitForJoin.ToString());
		builder.Append(", Progress = ");
		builder.Append(Progress);
		return true;
	}
}
