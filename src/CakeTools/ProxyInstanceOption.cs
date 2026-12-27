using System;

namespace CakeTools;

internal sealed record ProxyInstanceOption(string Key, string Mode, string Server, string? Role, string Host, int Port, int? InternalPort, int? ProcessId, DateTimeOffset Started, string Status);
