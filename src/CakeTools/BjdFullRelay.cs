using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class BjdFullRelay
{
	internal const int LimboPort = 25571;

	internal const int ProxyPort = 25565;

	private static Process? limbo;

	private static readonly object logGate = new object();

	internal static string DataRoot { get; } = "D:\\Desktop\\cake-tools";

	internal static string LimboDirectory => Path.Combine(DataRoot, "fakeworld-server");

	internal static string InjectorPath => Path.Combine(DataRoot, "package-forwarding", "build", "Release", "CakeFakeWorldInjector.exe");

	internal static string RedirectDllPath => Path.Combine(DataRoot, "package-forwarding", "build", "Release", "MinecraftProxy_1.20.1_fakeworld.dll");

	private static bool Listening(int port)
	{
		try
		{
			using TcpClient tcpClient = new TcpClient();
			return tcpClient.ConnectAsync("127.0.0.1", port).Wait(TimeSpan.FromMilliseconds(300.0)) && tcpClient.Connected;
		}
		catch
		{
			return false;
		}
	}

	internal static void EnsureLimbo(string javaExe, Action<string>? progress = null)
	{
		if (Listening(25571))
		{
			progress?.Invoke($"假世界已在 {25571} 运行。");
			return;
		}
		string text = Path.Combine(LimboDirectory, "NanoLimbo.jar");
		if (!File.Exists(text))
		{
			throw new WebGuiFailure("缺少假世界服务端：" + text, 409);
		}
		List<string> list = new List<string>();
		if (!string.IsNullOrWhiteSpace(javaExe))
		{
			list.Add(javaExe);
		}
		string[] array = new string[2] { "C:\\Program Files\\Eclipse Adoptium", "C:\\Program Files\\Java" };
		foreach (string path in array)
		{
			try
			{
				if (Directory.Exists(path))
				{
					string[] directories = Directory.GetDirectories(path, "jdk-21*");
					foreach (string path2 in directories)
					{
						list.Add(Path.Combine(path2, "bin", "javaw.exe"));
					}
				}
			}
			catch
			{
			}
		}
		list.Add("javaw.exe");
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			if (item.Contains('\\') && !File.Exists(item))
			{
				continue;
			}
			progress?.Invoke($"正在启动假世界（{25571}）…");
			Process process = null;
			try
			{
				process = Process.Start(new ProcessStartInfo(item)
				{
					Arguments = "-Xmx128M -jar NanoLimbo.jar",
					WorkingDirectory = LimboDirectory,
					UseShellExecute = false,
					CreateNoWindow = true,
					RedirectStandardError = true
				});
			}
			catch (Exception ex)
			{
				list2.Add(item + ": " + ex.Message);
				continue;
			}
			if (process == null)
			{
				list2.Add(item + ": 进程启动失败");
				continue;
			}
			for (int k = 0; k < 60; k++)
			{
				if (Listening(25571))
				{
					break;
				}
				Thread.Sleep(150);
				if (process.HasExited)
				{
					break;
				}
			}
			if (Listening(25571))
			{
				limbo = process;
				progress?.Invoke($"假世界已就绪：127.0.0.1:{25571}（{Path.GetFileName(item)}）");
				return;
			}
			try
			{
				if (!process.HasExited)
				{
					string text2 = process.StandardError.ReadToEnd();
					if (!string.IsNullOrWhiteSpace(text2))
					{
						list2.Add(item + ": " + text2.Trim());
					}
					process.Kill(entireProcessTree: true);
				}
			}
			catch
			{
			}
		}
		throw new WebGuiFailure($"假世界未能在 {25571} 启动。需要 Java 21（游戏自带的是 Java 17，无法加载 NanoLimbo）。尝试记录：{string.Join(" | ", list2)}", 409);
	}

	internal static void RequireProxy(int port, Action<string>? progress = null)
	{
		if (port <= 0 || port > 65535)
		{
			port = 25565;
		}
		for (int i = 0; i < 20; i++)
		{
			if (Listening(port))
			{
				break;
			}
			Thread.Sleep(100);
		}
		if (Listening(port))
		{
			progress?.Invoke($"认证代理已在 127.0.0.1:{port} 运行。");
			return;
		}
		throw new WebGuiFailure($"认证代理未监听 127.0.0.1:{port}，请检查代理启动结果后再拉起白端。", 409);
	}

	internal static void StartEarlyInjector(Action<string>? progress = null)
	{
		if (!File.Exists(InjectorPath))
		{
			throw new WebGuiFailure("缺少注入器：" + InjectorPath, 409);
		}
		if (!File.Exists(RedirectDllPath))
		{
			throw new WebGuiFailure("缺少重定向 DLL：" + RedirectDllPath, 409);
		}
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools");
		Directory.CreateDirectory(text);
		string logPath = Path.Combine(text, "inject.log");
		Process process = Process.Start(new ProcessStartInfo(InjectorPath)
		{
			Arguments = "--wait --include-existing --dll \"" + RedirectDllPath + "\" --timeout-ms 1800000",
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		});
		if (process != null)
		{
			process.OutputDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				if (e.Data != null)
				{
					AppendLog(logPath, e.Data);
				}
			};
			process.ErrorDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				if (e.Data != null)
				{
					AppendLog(logPath, e.Data);
				}
			};
			process.BeginOutputReadLine();
			process.BeginErrorReadLine();
		}
		progress?.Invoke("早期注入器已启动（拉起客户端前就绪，日志：" + logPath + "）");
	}

	internal static void InjectRedirectByWindow(string windowTitle = "布吉岛", Action<string>? progress = null)
	{
		if (!File.Exists(InjectorPath))
		{
			throw new WebGuiFailure("缺少注入器：" + InjectorPath, 409);
		}
		if (!File.Exists(RedirectDllPath))
		{
			throw new WebGuiFailure("缺少重定向 DLL：" + RedirectDllPath, 409);
		}
		progress?.Invoke("正在等待“" + windowTitle + "”窗口并注入重定向组件…");
		ProcessStartInfo processStartInfo = new ProcessStartInfo(InjectorPath)
		{
			Arguments = $"--window \"{windowTitle}\" --dll \"{RedirectDllPath}\" --timeout-ms 900000",
			UseShellExecute = false,
			CreateNoWindow = true
		};
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools");
		Directory.CreateDirectory(text);
		string logPath = Path.Combine(text, "inject.log");
		processStartInfo.RedirectStandardOutput = true;
		processStartInfo.RedirectStandardError = true;
		Process injector = Process.Start(processStartInfo);
		if (injector != null)
		{
			injector.OutputDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				if (e.Data != null)
				{
					AppendLog(logPath, e.Data);
				}
			};
			injector.ErrorDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				if (e.Data != null)
				{
					AppendLog(logPath, e.Data);
				}
			};
			injector.BeginOutputReadLine();
			injector.BeginErrorReadLine();
		}
		progress?.Invoke("注入器已启动（日志：" + logPath + "）");
		if (injector != null)
		{
			Task.Run(delegate
			{
				WatchInjection(injector, progress);
			});
		}
	}

	private static void WatchInjection(Process injector, Action<string>? progress)
	{
		string text = Path.Combine(Path.GetTempPath(), "cake-inject.log");
		long num = 0L;
		try
		{
			if (File.Exists(text))
			{
				num = new FileInfo(text).Length;
			}
		}
		catch
		{
		}
		DateTime dateTime = DateTime.UtcNow.AddMinutes(5.0);
		while (DateTime.UtcNow < dateTime)
		{
			Thread.Sleep(500);
			try
			{
				if (File.Exists(text))
				{
					using FileStream fileStream = new FileStream(text, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
					if (fileStream.Length > num)
					{
						fileStream.Seek(num, SeekOrigin.Begin);
						using StreamReader streamReader = new StreamReader(fileStream);
						string text2 = streamReader.ReadToEnd();
						num = fileStream.Length;
						if (text2.Contains("injected into"))
						{
							progress?.Invoke("重定向组件注入成功。");
							return;
						}
					}
				}
			}
			catch
			{
			}
			bool flag;
			try
			{
				flag = injector.HasExited;
			}
			catch
			{
				flag = true;
			}
			if (flag)
			{
				progress?.Invoke("注入器已退出但没有成功记录，请查看 " + text);
				return;
			}
		}
		progress?.Invoke("注入等待超时（5 分钟未见窗口），请查看 " + text);
	}

	private static void AppendLog(string path, string line)
	{
		lock (logGate)
		{
			try
			{
				File.AppendAllText(path, $"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}");
			}
			catch
			{
			}
		}
	}

	internal static void StopLimbo()
	{
		try
		{
			limbo?.Kill(entireProcessTree: true);
		}
		catch
		{
		}
		limbo = null;
	}
}
