using System;

namespace CakeTools;

internal interface IWebProxy : IAsyncDisposable
{
	void Start();
}
