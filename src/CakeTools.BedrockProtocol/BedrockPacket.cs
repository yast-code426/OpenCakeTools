using System.Runtime.CompilerServices;
using System.Text;

namespace CakeTools.BedrockProtocol;

internal readonly record struct BedrockPacket(int Id, byte[] Payload)
{
	internal string Name => BedrockPacketId.Name(Id);

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("Id = ");
		builder.Append(Id.ToString());
		builder.Append(", Payload = ");
		builder.Append(Payload);
		return true;
	}
}
