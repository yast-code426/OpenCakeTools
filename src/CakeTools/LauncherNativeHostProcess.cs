using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LauncherNativeHostProcess : IAsyncDisposable
{
	private readonly Process child;

	private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

	private bool disposed;

	internal int ProcessId => child.Id;

	internal bool IsRunning
	{
		get
		{
			try
			{
				return !disposed && !child.HasExited;
			}
			catch (InvalidOperationException)
			{
				return false;
			}
		}
	}

	private LauncherNativeHostProcess(Process child)
	{
		this.child = child;
	}

	internal static async Task<LauncherNativeHostProcess> Start(ProcessStartInfo start, CancellationToken cancellationToken, Func<int, CancellationToken, Task>? beforePreInit = null)
	{
		start.UseShellExecute = false;
		start.CreateNoWindow = true;
		start.RedirectStandardInput = true;
		start.RedirectStandardOutput = true;
		start.RedirectStandardError = true;
		Process process = new Process
		{
			StartInfo = start
		};
		LauncherNativeHostProcess host = new LauncherNativeHostProcess(process);
		string startupStage = "启动 JVM";
		try
		{
			process.Start();
			Drain(process.StandardError);
			using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			deadline.CancelAfter(TimeSpan.FromSeconds(20.0));
			while (true)
			{
				using JsonDocument ready = await host.Read(deadline.Token);
				if (!ready.RootElement.TryGetProperty("command", out var value))
				{
					throw new AuthFailure("认证宿主启动协议无效。");
				}
				if (value.GetString() == "startup-stage")
				{
					string text;
					switch (ready.RootElement.GetProperty("nativeCode").GetInt32())
					{
					case 4:
						if (beforePreInit == null)
						{
							throw new AuthFailure("认证宿主进入了未请求的诊断等待状态。");
						}
						await beforePreInit(process.Id, deadline.Token);
						goto end_IL_0165;
					case 1:
						text = "加载官方 Java 类";
						break;
					case 2:
						text = "加载官方 DLL";
						break;
					case 3:
						text = "执行 native preInit";
						break;
					default:
						text = "未知阶段";
						break;
					}
					startupStage = text;
					continue;
				}
				if (value.GetString() != "ready" || !ready.RootElement.GetProperty("ok").GetBoolean())
				{
					throw new AuthFailure("官方 native 认证子进程初始化失败。");
				}
				return host;
				end_IL_0165:;
			}
		}
		catch (OperationCanceledException)
		{
			await host.DisposeAsync();
			throw new AuthFailure("认证宿主初始化超时：" + startupStage + "。");
		}
		catch
		{
			await host.DisposeAsync();
			throw;
		}
	}

	internal async Task<JsonDocument> Invoke(object request, CancellationToken cancellationToken)
	{
		await gate.WaitAsync(cancellationToken);
		try
		{
			if (disposed)
			{
				throw new AuthFailure("认证子进程已结束，请重新启动代理会话。");
			}
			using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			deadline.CancelAfter(TimeSpan.FromSeconds(20.0));
			string text = JsonSerializer.Serialize(request);
			if (text.Length > 131072)
			{
				throw new ArgumentException("Native request is too large.");
			}
			await child.StandardInput.WriteLineAsync(text.AsMemory(), deadline.Token);
			await child.StandardInput.FlushAsync(deadline.Token);
			return await Read(deadline.Token);
		}
		catch (OperationCanceledException)
		{
			await DisposeAsync();
			throw new AuthFailure("官方 native 认证调用超时或被取消，请重新启动代理会话。");
		}
		catch
		{
			await DisposeAsync();
			throw;
		}
		finally
		{
			gate.Release();
		}
	}

	private async Task<JsonDocument> Read(CancellationToken token)
	{
		StringBuilder text = new StringBuilder();
		char[] buffer = new char[1];
		while (true)
		{
			if (await child.StandardOutput.ReadAsync(buffer.AsMemory(), token) == 0)
			{
				string text2 = (child.HasExited ? $"0x{child.ExitCode:X8}" : "尚未结束");
				throw new AuthFailure("官方 native 认证子进程已关闭通信，退出状态：" + text2 + "。");
			}
			if (buffer[0] == '\n')
			{
				break;
			}
			if (text.Length >= 131072)
			{
				throw new AuthFailure("Native 认证响应长度异常。");
			}
			if (buffer[0] != '\r')
			{
				text.Append(buffer[0]);
			}
		}
		return JsonDocument.Parse(text.ToString());
	}

	private static async Task Drain(StreamReader reader)
	{
		try
		{
			char[] buffer = new char[4096];
			while (await reader.ReadAsync(buffer) != 0)
			{
			}
		}
		catch (IOException)
		{
		}
		catch (ObjectDisposedException)
		{
		}
	}

	public async ValueTask DisposeAsync()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		try
		{
			if (!child.HasExited)
			{
				child.Kill(entireProcessTree: true);
			}
		}
		catch (InvalidOperationException)
		{
		}
		try
		{
			await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5.0));
		}
		catch (Exception ex2) when (((ex2 is InvalidOperationException || ex2 is TimeoutException) ? 1 : 0) != 0)
		{
		}
		child.Dispose();
	}
}
