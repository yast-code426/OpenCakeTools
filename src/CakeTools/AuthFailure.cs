using System;

namespace CakeTools;

internal class AuthFailure : Exception
{
	public AuthFailure(string message, Exception? inner = null)
		: base(message, inner)
	{
	}
}
