using System.Collections.Generic;

namespace CakeTools;

internal sealed record LegacySessionTokenVault(int Version, Dictionary<string, CachedSession> Entries);
