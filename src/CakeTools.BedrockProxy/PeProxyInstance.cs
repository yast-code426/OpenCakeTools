using System;

namespace CakeTools.BedrockProxy;

internal sealed record PeProxyInstance(string Id, string Mode, string ListenEndpoint, string RemoteEndpoint, bool HasClient, string? ClientAddress, int? ClientPort, bool MitmEnabled, bool AllowLan, DateTimeOffset StartedAt, string? CaptureFilePath);
