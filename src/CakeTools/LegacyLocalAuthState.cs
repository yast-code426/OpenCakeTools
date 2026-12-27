namespace CakeTools;

internal enum LegacyLocalAuthState
{
	Idle,
	Authenticating,
	Authenticated,
	Rejected,
	Ended,
	Faulted
}
