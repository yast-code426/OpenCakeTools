using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PeRolesRequest([property: JsonRequired] string ServerId, [property: JsonRequired] string AccountId);
