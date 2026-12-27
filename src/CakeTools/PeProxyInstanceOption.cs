namespace CakeTools;

internal sealed record PeProxyInstanceOption(string Id, string Mode, string ListenEndpoint, string RemoteEndpoint, bool HasClient, string? ClientAddress, int? ClientPort, bool MitmEnabled, bool AllowLan, string StartedAt, string? CaptureFilePath);
