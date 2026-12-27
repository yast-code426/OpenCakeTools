using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record ProxyModeRequest([property: JsonRequired] string Mode);
