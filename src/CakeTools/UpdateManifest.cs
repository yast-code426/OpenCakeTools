using System;

namespace CakeTools;

internal sealed record UpdateManifest(string Version, bool Mandatory, string NotesMarkdown, Uri PackageUrl, string Sha256, long Size);
