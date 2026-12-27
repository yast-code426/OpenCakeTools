using System.Runtime.CompilerServices;
using System.Text;

namespace CakeTools;

internal sealed record NetworkGameAddress(NetworkGame Game, ProxyTarget Target, string[] Versions)
{
	internal int? GameType { get; init; }

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Game = ");
		builder.Append(Game);
		builder.Append(", Target = ");
		builder.Append(Target);
		builder.Append(", Versions = ");
		builder.Append(Versions);
		return true;
	}
}
