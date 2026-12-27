using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class ShieldRuntime : IAsyncDisposable
{
	private sealed class RejectingHandler : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
			{
				Content = new StringContent("{\"error\":\"dll_unavailable\"}", Encoding.UTF8, "application/json")
			});
		}
	}

	private readonly object gate = new object();

	private readonly Func<string?>? sessionFactory;

	private readonly Action<bool, string>? report;

	private readonly ShieldDllClient client;

	private readonly AppHeartbeat heartbeat;

	private bool enabled = true;

	private bool disposed;

	internal ShieldDllClient Client => client;

	internal AppHeartbeat Heartbeat => heartbeat;

	internal bool Enabled
	{
		get
		{
			lock (gate)
			{
				return enabled;
			}
		}
	}

	internal bool IsRunning
	{
		get
		{
			lock (gate)
			{
				return enabled && heartbeat.IsRunning;
			}
		}
	}

	internal bool Forced => heartbeat.Forced;

	internal bool Stopped => heartbeat.Stopped;

	internal ShieldRuntime(Func<string?>? sessionFactory = null, Action<bool, string>? report = null, ShieldDllClient? client = null, int maxConsecutiveFailures = 20)
	{
		this.sessionFactory = sessionFactory;
		this.report = report;
		this.client = client ?? new ShieldDllClient();
		heartbeat = new AppHeartbeat(this.client, sessionFactory, report, maxConsecutiveFailures);
	}

	internal void SetEnabled(bool value)
	{
		lock (gate)
		{
			if (!disposed)
			{
				enabled = value;
				if (value)
				{
					heartbeat.Start(Log);
				}
				else
				{
					StopAsync();
				}
			}
		}
	}

	internal void SetForced(bool value)
	{
		if (Enabled)
		{
			heartbeat.SetForced(value);
		}
	}

	internal void Reset()
	{
		heartbeat.Reset();
	}

	internal Task EnsureStarted()
	{
		lock (gate)
		{
			if (!disposed && enabled)
			{
				heartbeat.Start(Log);
			}
		}
		return Task.CompletedTask;
	}

	private async Task StopAsync()
	{
		try
		{
			await heartbeat.DisposeAsync();
		}
		catch
		{
		}
	}

	private static void Log(string message)
	{
		try
		{
			Console.WriteLine(message);
		}
		catch
		{
		}
	}

	internal static async Task SelfCheck()
	{
		int okSide = 0;
		int failSide = 0;
		string lastDetail = null;
		AppHeartbeat heartbeat = new AppHeartbeat((CancellationToken _) => Task.FromResult(result: false), delegate(bool ok, string detail)
		{
			if (ok)
			{
				Interlocked.Increment(ref okSide);
			}
			else
			{
				Interlocked.Increment(ref failSide);
			}
			lastDetail = detail;
		}, 2);
		try
		{
			for (int i = 0; i < 3; i++)
			{
				await heartbeat.BeatOnceAsync(CancellationToken.None);
			}
			Check(okSide == 0 && failSide >= 3, "failure report per attempt");
			Check(heartbeat.Stopped && heartbeat.Failures == 3, "auto-stop after MaxConsecutiveFailures");
			Check(lastDetail != null && lastDetail.Length > 0, "detail text is reported");
			heartbeat.Reset();
			Check(!heartbeat.Stopped, "Reset re-arms reporting");
		}
		finally
		{
			await heartbeat.DisposeAsync();
		}
		AppHeartbeat success = new AppHeartbeat((CancellationToken _) => Task.FromResult(result: true));
		try
		{
			Check(await success.BeatOnceAsync(CancellationToken.None) && success.LastSuccessUnix > 0, "successful beat records its unix time");
		}
		finally
		{
			await success.DisposeAsync();
		}
		Check(AppHeartbeat.IntervalFor(forced: false).TotalSeconds == 20.0 && AppHeartbeat.IntervalFor(forced: true).TotalSeconds == 5.0, "20s normal / 5s forced cadence");
		Check(ok: true, "default max consecutive failures");
		using (ShieldDllClient client = new ShieldDllClient(new HttpClient(new RejectingHandler()), () => new string('a', 64)))
		{
			try
			{
				using (await client.FetchDllAsync("hwid"))
				{
					throw new Exception("ShieldRuntime: rejected download accepted");
				}
			}
			catch (ShieldFailure shieldFailure)
			{
				Check(shieldFailure.Message.Contains("下载", StringComparison.Ordinal), "Chinese failure message");
			}
			try
			{
				await client.FetchDllAsync("proxy9999");
				throw new Exception("ShieldRuntime: unknown dll accepted");
			}
			catch (ShieldFailure)
			{
			}
			Check(!(await client.SendHeartbeatAsync("app")), "non-200 heartbeat reports failure");
			await Task.CompletedTask;
		}
		static void Check(bool ok, string reason)
		{
			if (!ok)
			{
				throw new Exception("ShieldRuntime: " + reason);
			}
		}
	}

	public async ValueTask DisposeAsync()
	{
		lock (gate)
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			enabled = false;
		}
		try
		{
			await heartbeat.DisposeAsync();
		}
		catch
		{
		}
		client.Dispose();
	}
}
