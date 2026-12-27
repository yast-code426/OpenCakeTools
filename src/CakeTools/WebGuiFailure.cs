using System;

namespace CakeTools;

internal sealed class WebGuiFailure : Exception
{
	internal int StatusCode { get; }

	public WebGuiFailure(string message, int statusCode = 400)
	{
		StatusCode = statusCode;
		base._002Ector(message);
	}
}
