using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PeCreateRoleRequest([property: JsonRequired] string ServerId, [property: JsonRequired] string AccountId, [property: JsonRequired] string RoleName);
