using System;

namespace CakeTools;

internal sealed record StatusEvent(long Sequence, DateTimeOffset Time, string Level, string Message);
