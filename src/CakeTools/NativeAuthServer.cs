using System.Net;

namespace CakeTools;

internal sealed record NativeAuthServer(IPAddress Address, int Port, string ServerType)
{
	public override string ToString()
	{
		return $"{Address}:{Port} ({ServerType})";
	}
}
