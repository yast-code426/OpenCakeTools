using System.Text.Json.Serialization;

namespace CakeTools;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AccountLoginRequest(string Key, bool StopProxy = false);
