using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PeServersRequest([property: JsonRequired] string Mode, string? Keyword = null, string? AccountId = null);
