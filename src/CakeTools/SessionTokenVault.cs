using System.Collections.Generic;

namespace CakeTools;

internal sealed record SessionTokenVault(int Version, Dictionary<string, CachedSession> Entries);
