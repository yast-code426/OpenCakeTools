using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PeServerDetailRequest([property: JsonRequired] string ServerId);
