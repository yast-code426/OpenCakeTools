using System.Net.Sockets;

namespace CakeTools;

internal static class NetworkStreamExtensions
{
	internal static void TryWriteEmptyShutdown(this NetworkStream stream)
	{
		try
		{
			stream.Socket.Shutdown(SocketShutdown.Send);
		}
		catch
		{
		}
	}
}
