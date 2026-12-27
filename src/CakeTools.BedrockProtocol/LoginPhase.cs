namespace CakeTools.BedrockProtocol;

internal enum LoginPhase
{
	Initial,
	WaitingNetworkSettings,
	WaitingServerHandshake,
	WaitingPlayStatus,
	WaitingResourcePacks,
	WaitingResourcePackStack,
	WaitingStartGame,
	Connected
}
