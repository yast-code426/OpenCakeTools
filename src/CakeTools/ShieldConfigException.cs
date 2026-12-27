using System;

namespace CakeTools;

internal sealed class ShieldConfigException : Exception
{
	public ShieldConfigException(string message)
		: base(message)
	{
	}
}
