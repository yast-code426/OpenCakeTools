using System;

namespace CakeTools;

internal sealed class ShieldFailure : Exception
{
	internal int StatusCode { get; }

	public ShieldFailure(string message, int statusCode = 409)
	{
		StatusCode = statusCode;
		base._002Ector(message);
	}
}
