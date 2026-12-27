using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class FixedFilePicker(Func<IReadOnlyList<string>> pick) : INativeFilePicker
{
	public Task<IReadOnlyList<string>> PickFiles(string title, CancellationToken token)
	{
		return Task.FromResult(pick());
	}
}
