using System;

namespace CakeTools;

internal sealed class ConnectionFailure : AuthFailure
{
	internal ConnectionDiagnostic Diagnostic { get; }

	internal ConnectionFailure(ConnectionDiagnostic diagnostic, Exception? inner = null)
		: base(diagnostic.SafeMessage, inner)
	{
		Diagnostic = diagnostic;
	}
}
