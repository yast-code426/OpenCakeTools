using System;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class AppHeartbeat : IAsyncDisposable
{
	internal const int NormalIntervalSeconds = 20;

	internal const int ForcedIntervalSeconds = 5;

	internal const int DefaultMaxConsecutiveFailures = 20;

	private readonly Func<CancellationToken, Task<bool>> supplier;

	private readonly Action<bool, string>? report;

	private readonly string version;

	private readonly object gate = new object();

	private CancellationTokenSource? lifetime;

	private Task? loop;

	private int forced;

	private int failures;

	private int consecutiveFailures;

	private int stopped;

	private long lastSuccessUnix;

	internal int MaxConsecutiveFailures { get; }

	internal bool IsRunning
	{
		get
		{
			lock (gate)
			{
				Task task = loop;
				return task != null && !task.IsCompleted;
			}
		}
	}

	internal bool Forced => Volatile.Read(in forced) != 0;

	internal bool Stopped => Volatile.Read(in stopped) != 0;

	internal int Failures => Volatile.Read(in failures);

	internal int ConsecutiveFailures => Volatile.Read(in consecutiveFailures);

	internal long LastSuccessUnix => Volatile.Read(in lastSuccessUnix);

	internal string Version => version;

	internal AppHeartbeat(Func<CancellationToken, Task<bool>> supplier, Action<bool, string>? report = null, int maxConsecutiveFailures = 20)
	{
		this.supplier = supplier ?? throw new ArgumentNullException("supplier");
		this.report = report;
		version = UpdateInstaller.CurrentVersion;
		MaxConsecutiveFailures = ((maxConsecutiveFailures <= 0) ? 20 : maxConsecutiveFailures);
	}

	internal AppHeartbeat(ShieldDllClient client, Func<string?>? sessionFactory = null, Action<bool, string>? report = null, int maxConsecutiveFailures = 20)
		: this((CancellationToken token) => client.SendHeartbeatAsync("app", sessionFactory?.Invoke(), token), report, maxConsecutiveFailures)
	{
	}

	internal static TimeSpan IntervalFor(bool forced)
	{
		return TimeSpan.FromSeconds(forced ? 5 : 20);
	}

	internal void SetForced(bool value)
	{
		Volatile.Write(ref forced, value ? 1 : 0);
		if (value)
		{
			Volatile.Write(ref stopped, 0);
		}
	}

	internal void Reset()
	{
		Volatile.Write(ref stopped, 0);
		Volatile.Write(ref consecutiveFailures, 0);
	}

	internal bool Start(Action<string>? log = null)
	{
		lock (gate)
		{
			if (lifetime != null)
			{
				return false;
			}
			lifetime = new CancellationTokenSource();
			loop = RunAsync(lifetime.Token, log);
			return true;
		}
	}

	private async Task RunAsync(CancellationToken ct, Action<string>? log)
	{
		_ = 2;
		try
		{
			await BeatOnceAsync(ct, log);
			while (!ct.IsCancellationRequested)
			{
				TimeSpan delay = IntervalFor(Forced);
				try
				{
					await Task.Delay(delay, ct);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				if (ct.IsCancellationRequested)
				{
					break;
				}
				if (Volatile.Read(in stopped) == 0)
				{
					await BeatOnceAsync(ct, log);
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex3)
		{
			SafeReport(ok: false, "心跳循环异常：" + ex3.GetType().Name);
			try
			{
				log?.Invoke("心跳循环异常退出：" + ex3.GetType().Name);
			}
			catch
			{
			}
		}
	}

	internal async Task<bool> BeatOnceAsync(CancellationToken ct, Action<string>? log = null)
	{
		bool flag;
		try
		{
			flag = await supplier(ct);
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			flag = false;
			try
			{
				log?.Invoke("心跳失败：" + ex2.GetType().Name);
			}
			catch
			{
			}
		}
		if (flag)
		{
			Volatile.Write(ref lastSuccessUnix, ShieldProtocol.UnixNow());
			Volatile.Write(ref consecutiveFailures, 0);
			Volatile.Write(ref stopped, 0);
			SafeReport(ok: true, "服务器心跳正常");
			return true;
		}
		Interlocked.Increment(ref failures);
		int num = Interlocked.Increment(ref consecutiveFailures);
		SafeReport(ok: false, "服务器心跳异常（连续 " + num + " 次）");
		try
		{
			if (num == 1 || num % 10 == 0)
			{
				log?.Invoke($"服务器心跳异常（累计 {Failures} 次）。");
			}
		}
		catch
		{
		}
		if (num >= MaxConsecutiveFailures && Interlocked.Exchange(ref stopped, 1) == 0)
		{
			SafeReport(ok: false, "服务器心跳连续异常，" + num + " 次后暂停上报；恢复网络后会自动重试。");
			try
			{
				log?.Invoke("服务器心跳连续异常，已暂停上报（软件继续运行）。");
			}
			catch
			{
			}
		}
		return false;
	}

	private void SafeReport(bool ok, string detail)
	{
		try
		{
			report?.Invoke(ok, detail);
		}
		catch
		{
		}
	}

	public async ValueTask DisposeAsync()
	{
		CancellationTokenSource source;
		Task task;
		lock (gate)
		{
			source = lifetime;
			task = loop;
			lifetime = null;
			loop = null;
		}
		if (source == null)
		{
			return;
		}
		try
		{
			source.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
		if (task != null)
		{
			try
			{
				await task.ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
			}
		}
		source.Dispose();
	}
}
