using System;

namespace CakeTools;

internal sealed record WebDiagnostic(long Sequence, DateTimeOffset Time, string Code, string Stage, string Message, string Category, int? Protocol);
