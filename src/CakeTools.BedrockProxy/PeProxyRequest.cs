namespace CakeTools.BedrockProxy;

internal sealed record PeProxyRequest(string ServerId, string AccountId, string RoleId, string? Password, string? ServerName, bool MitmEnabled = true, bool AllowLan = false, string? Socks5Address = null, int Socks5Port = 0, bool JavaBridge = false, bool BedrockGateway = false, int BedrockGatewayPort = 19132);
