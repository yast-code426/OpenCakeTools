using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class ScriptedFilePicker(IReadOnlyList<string> result) : INativeFilePicker
{
	public Task<IReadOnlyList<string>> PickFiles(string title, CancellationToken token)
	{
		return Task.FromResult(result);
	}
}
