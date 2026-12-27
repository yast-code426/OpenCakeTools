using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record ProxyOptionsRequest([property: JsonRequired] bool AllowServerResourcePacks, string Version = "1.21.8", string PresetKey = "", string? WindowTitle = null);
