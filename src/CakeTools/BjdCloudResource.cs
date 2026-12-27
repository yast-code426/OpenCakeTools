using System;

namespace CakeTools;

internal sealed record BjdCloudResource(string Name, Uri Url, string Md5, string Kind);
