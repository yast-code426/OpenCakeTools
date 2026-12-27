using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal interface INativeFilePicker
{
	Task<IReadOnlyList<string>> PickFiles(string title, CancellationToken token);
}
