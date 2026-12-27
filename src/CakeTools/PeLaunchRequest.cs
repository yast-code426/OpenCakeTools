using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PeLaunchRequest([property: JsonRequired] string ServerId, [property: JsonRequired] string AccountId, [property: JsonRequired] string RoleId, string? Password = null, string? ServerName = null, bool MitmEnabled = true, bool AllowLan = false, bool JavaBridge = false, bool BedrockGateway = false, int BedrockGatewayPort = 19132);
