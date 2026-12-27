using System;

namespace CakeTools;

internal sealed class ShieldPayloadException : Exception
{
	public ShieldPayloadException(string message)
		: base(message)
	{
	}
}
