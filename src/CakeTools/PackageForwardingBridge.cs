using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class PackageForwardingBridge : IGameProcessBridge
{
	internal const string HelperResource = "CakeTools.Forwarding.injector.exe";

	internal const int HelperTimeoutSeconds = 0;

	internal const string ShieldSwitch = "--shield";

	internal const uint FrameProxyDll = 1u;

	internal const uint FrameHwidDll = 2u;

	internal const uint FrameProxyConfig = 3u;

	internal const uint FrameHwidConfig = 4u;

	internal const int MaxFramePayload = 33554432;

	internal const int MaxConfigPayload = 8192;

	private int pid;

	private int port;

	private bool stopped;

	private long created;

	private readonly object sync = new object();

	private readonly Func<string> helperSource;

	public bool IsActive
	{
		get
		{
			lock (sync)
			{
				if (pid == 0 || stopped)
				{
					return false;
				}
				nint num = Win32.OpenProcess(4096u, inherit: false, pid);
				if (num == IntPtr.Zero)
				{
					return false;
				}
				try
				{
					uint code;
					long creation;
					long exit;
					long kernel;
					long user;
					return Win32.GetExitCodeProcess(num, out code) && code == 259 && Win32.GetProcessTimes(num, out creation, out exit, out kernel, out user) && creation == created;
				}
				finally
				{
					Win32.CloseHandle(num);
				}
			}
		}
	}

	internal static int MapModeFor(string version)
	{
		return 0;
	}

	internal PackageForwardingBridge(Func<string>? helperExecutableSource = null)
	{
		helperSource = helperExecutableSource ?? new Func<string>(ExtractHelper);
	}

	public async Task StartAsync(ForwardingRequest request, CancellationToken ct)
	{
		ArgumentNullException.ThrowIfNull(request, "request");
		bool flag;
		switch (request.Version)
		{
		case "1.20.1":
		case "1.21.8":
		case "1.21.11":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			throw new WebGuiFailure("包转发仅支持 A 端 1.20.1、1.21.8 或 1.21.11。");
		}
		if (string.IsNullOrWhiteSpace(request.Keyword) || request.Keyword.Length > 100 || request.Keyword.Any(char.IsControl))
		{
			throw new WebGuiFailure("窗口关键词需为 1–100 个非控制字符。");
		}
		int listenPort = request.ListenPort;
		if ((listenPort <= 0 || listenPort > 65535) ? true : false)
		{
			throw new WebGuiFailure("监听端口无效。");
		}
		ValidateFrames(request);
		string root = Path.Combine(Path.GetTempPath(), "CakeTools", "forwarding", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		string helper = "";
		bool helperDeleted = false;
		List<string> outputLines;
		List<string> errorLines;
		object transcriptGate;
		try
		{
			helper = Path.Combine(root, "CakePacketInjector.exe");
			File.Copy(helperSource(), helper, overwrite: true);
			ProcessStartInfo processStartInfo = new ProcessStartInfo(helper)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				WorkingDirectory = root
			};
			processStartInfo.ArgumentList.Add("--shield");
			processStartInfo.ArgumentList.Add(request.Keyword);
			processStartInfo.ArgumentList.Add(request.ForwardResourcePacks ? "1" : "0");
			processStartInfo.ArgumentList.Add(request.ListenPort.ToString(CultureInfo.InvariantCulture));
			processStartInfo.ArgumentList.Add(request.InjectHwid ? "1" : "0");
			processStartInfo.ArgumentList.Add(MapModeFor(request.Version).ToString(CultureInfo.InvariantCulture));
			processStartInfo.ArgumentList.Add(request.WaitForJoin ? "1" : "0");
			ct.ThrowIfCancellationRequested();
			using Process process = Process.Start(processStartInfo) ?? throw new WebGuiFailure("无法启动包转发助手。");
			outputLines = new List<string>();
			errorLines = new List<string>();
			transcriptGate = new object();
			process.OutputDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				Capture(e.Data, isError: false);
			};
			process.ErrorDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				Capture(e.Data, isError: true);
			};
			process.BeginOutputReadLine();
			process.BeginErrorReadLine();
			try
			{
				await WriteFramesAsync(process.StandardInput.BaseStream, request, ct);
				process.StandardInput.Close();
			}
			catch (Exception ex) when (((ex is IOException || ex is ObjectDisposedException || ex is InvalidOperationException) ? 1 : 0) != 0)
			{
				try
				{
					process.StandardInput.Close();
				}
				catch
				{
				}
			}
			using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
			try
			{
				await process.WaitForExitAsync(deadline.Token);
			}
			catch (OperationCanceledException)
			{
				try
				{
					process.Kill();
					await process.WaitForExitAsync();
				}
				catch
				{
				}
				throw new WebGuiFailure("已停止等待。若注入已开始，请重启 A 端后重试；游戏进程未被关闭。", 409);
			}
			process.WaitForExit();
			helperDeleted = TryDelete(helper);
			string text;
			string text2;
			lock (transcriptGate)
			{
				text = string.Join("\n", outputLines);
				text2 = string.Join("\n", errorLines);
			}
			try
			{
				string text3 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools");
				Directory.CreateDirectory(text3);
				File.AppendAllText(Path.Combine(text3, "forwarding.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] keyword={request.Keyword} port={request.ListenPort} map={MapModeFor(request.Version)} waitJoin={request.WaitForJoin} hwid={request.InjectHwid} exit={process.ExitCode}{Environment.NewLine}stdout:{Environment.NewLine}{text}{Environment.NewLine}stderr:{Environment.NewLine}{text2}{Environment.NewLine}{Environment.NewLine}");
			}
			catch
			{
			}
			string text4 = (from line in text.Split('\n')
				select line.Trim()).FirstOrDefault((string line) => line.StartsWith("READY:", StringComparison.Ordinal));
			if (process.ExitCode != 0 || text4 == null)
			{
				throw new WebGuiFailure(Failure(text, text2), 409);
			}
			if (request.InjectHwid && !text.Split('\n').Any((string line) => line.Trim() == "DLL2:LOADED"))
			{
				throw new WebGuiFailure("DLL2 未确认加载成功，请重启白端后重试。", 409);
			}
			string[] array = text4.Split(':');
			if (array.Length != 3 || !int.TryParse(array[1], out var result) || !long.TryParse(array[2], NumberStyles.None, CultureInfo.InvariantCulture, out var result2))
			{
				throw new WebGuiFailure("包转发助手未返回有效的游戏进程。", 409);
			}
			lock (sync)
			{
				pid = result;
				created = result2;
				port = request.ListenPort;
				stopped = false;
			}
			if (!IsActive)
			{
				throw new WebGuiFailure("A 端已退出，请重新启动后注入。", 409);
			}
		}
		finally
		{
			request.Scrub();
			if (!helperDeleted && helper.Length > 0)
			{
				ScheduleDelete(helper);
			}
			try
			{
				Directory.Delete(root, recursive: true);
			}
			catch
			{
			}
		}
		void Capture(string? raw, bool isError)
		{
			if (raw != null)
			{
				string text5 = raw.Trim();
				bool flag2 = text5.StartsWith("STAGE:", StringComparison.Ordinal);
				string item = (flag2 ? (text5 + " @" + DateTime.Now.ToString("HH:mm:ss.fff")) : raw);
				lock (transcriptGate)
				{
					(isError ? errorLines : outputLines).Add(item);
				}
				if (flag2)
				{
					try
					{
						request.Progress?.Invoke(text5);
					}
					catch
					{
					}
				}
			}
		}
	}

	private static async Task WriteFramesAsync(Stream input, ForwardingRequest request, CancellationToken ct)
	{
		await WriteFrameAsync(input, 1u, request.ProxyDll, ct);
		byte[] proxyConfig = request.ProxyConfig;
		if (proxyConfig != null)
		{
			await WriteFrameAsync(input, 3u, proxyConfig, ct);
		}
		byte[] hwidDll = request.HwidDll;
		if (hwidDll != null)
		{
			await WriteFrameAsync(input, 2u, hwidDll, ct);
		}
		byte[] hwidConfig = request.HwidConfig;
		if (hwidConfig != null)
		{
			await WriteFrameAsync(input, 4u, hwidConfig, ct);
		}
		await input.FlushAsync(ct);
	}

	private static async Task WriteFrameAsync(Stream input, uint kind, byte[] payload, CancellationToken ct)
	{
		byte[] header = new byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(header, kind);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), (uint)payload.Length);
		try
		{
			await input.WriteAsync(header, ct);
			await input.WriteAsync(payload, ct);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(header);
		}
	}

	private static void ValidateFrames(ForwardingRequest request)
	{
		int num = request.ProxyDll.Length;
		if ((num < 1024 || num > 33554432) ? true : false)
		{
			throw new WebGuiFailure("包转发组件大小无效，请重新下载后重试。", 409);
		}
		if (request.ProxyDll[0] != 77 || request.ProxyDll[1] != 90)
		{
			throw new WebGuiFailure("包转发组件不是有效的 DLL，请重新下载后重试。", 409);
		}
		uint version;
		uint magic2;
		if (request.InjectHwid || request.HwidDll != null || request.HwidConfig != null)
		{
			byte[] hwidDll = request.HwidDll;
			if (hwidDll != null)
			{
				int num2 = hwidDll.Length;
				if (num2 > 1024 && num2 <= 33554432 && request.HwidDll[0] == 77 && request.HwidDll[1] == 90)
				{
					byte[] hwidConfig = request.HwidConfig;
					if (hwidConfig == null || !ShieldProtocol.TryReadHeader(hwidConfig, out var _, out version, out magic2))
					{
						throw new WebGuiFailure("HWID 注入配置无效，请重新下载后重试。", 409);
					}
					goto IL_00ee;
				}
			}
			throw new WebGuiFailure("HWID 组件大小无效，请重新下载后重试。", 409);
		}
		goto IL_00ee;
		IL_00ee:
		byte[] proxyConfig = request.ProxyConfig;
		if (proxyConfig != null && (proxyConfig.Length > 8192 || !ShieldProtocol.TryReadHeader(proxyConfig, out magic2, out version, out var listenPort) || listenPort != request.ListenPort))
		{
			throw new WebGuiFailure("包转发注入配置无效，请重新下载后重试。", 409);
		}
	}

	private static bool TryDelete(string path)
	{
		try
		{
			File.Delete(path);
			return !File.Exists(path);
		}
		catch
		{
			return false;
		}
	}

	private static void ScheduleDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch
		{
		}
		if (!File.Exists(path))
		{
			return;
		}
		Task.Run(async delegate
		{
			for (int attempt = 0; attempt < 20; attempt++)
			{
				if (!File.Exists(path))
				{
					break;
				}
				await Task.Delay(250);
				try
				{
					File.Delete(path);
				}
				catch
				{
				}
			}
		});
	}

	public async Task StopAsync(CancellationToken ct)
	{
		if (!IsActive)
		{
			return;
		}
		string name;
		lock (sync)
		{
			name = $"Local\\CakeTools.Forwarding.Stop.{pid}.{created}";
		}
		try
		{
			using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting(name);
			eventWaitHandle.Set();
		}
		catch (WaitHandleCannotBeOpenedException)
		{
			throw new WebGuiFailure("此 A 端不支持停止监听，请退出 A 端。", 409);
		}
		int i = 0;
		while (i < 100)
		{
			if (!IsActive || ProxyPortLease.IsAvailable(port))
			{
				lock (sync)
				{
					stopped = true;
					return;
				}
			}
			await Task.Delay(100, ct);
			int num = i + 1;
			i = num;
		}
		throw new WebGuiFailure("包转发尚未停止监听，请退出 A 端后重试。", 409);
	}

	private static string Failure(string output, string diagnostics)
	{
		string text = "";
		string[] array = diagnostics.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (!text2.StartsWith("manualmap:", StringComparison.Ordinal))
			{
				continue;
			}
			string text3 = text2.Substring(10).Trim();
			if (text3.Length > 0 && text3.Length <= 120)
			{
				text = "\n（诊断：" + new string(text3.Where((char c) => c >= ' ' && c <= '~').ToArray()) + "）";
			}
			break;
		}
		if (output.Contains("DLL2_FAILED", StringComparison.Ordinal))
		{
			return "包转发已注入，但 DLL2 注入失败，请重启白端后重试。" + text;
		}
		if (output.Contains("PORT_IN_USE", StringComparison.Ordinal))
		{
			return "选定端口刚被其他程序占用，请重新启动此实例以分配可用端口。";
		}
		if (output.Contains("MULTIPLE_WINDOWS", StringComparison.Ordinal))
		{
			return "找到多个标题匹配的 Java 窗口，请关闭多余的窗口，或输入更具体的窗口标题。";
		}
		if (output.Contains("WINDOW_EXPIRED", StringComparison.Ordinal))
		{
			return "白端窗口已变化，请重新启动白端后重试。";
		}
		if (output.Contains("WINDOW_NOT_FOUND", StringComparison.Ordinal))
		{
			return "30 秒内未找到标题匹配的 Java 游戏窗口，请确认 A 端已启动且窗口标题填写正确（区分大小写）。";
		}
		if (output.Contains("PROCESS_EXPIRED", StringComparison.Ordinal))
		{
			return "白端进程已退出或与记录不一致，请重新启动白端后再试。";
		}
		if (output.Contains("JVM_NOT_READY", StringComparison.Ordinal))
		{
			return "白端的 JVM 未在 3 分钟内启动完成，请确认选的是游戏 javaw 进程。";
		}
		if (output.Contains("ALREADY_ATTEMPTED", StringComparison.Ordinal))
		{
			return "此 A 端已尝试注入，请完全退出并重启 A 端，避免重复注入。";
		}
		if (output.Contains("ACCESS_DENIED", StringComparison.Ordinal) || output.Contains("INJECTION_FAILED", StringComparison.Ordinal))
		{
			return "无法注入 A 端：请右键 Cake Tools 选择“以管理员身份运行”（官方启动器拉起的客户端是高完整性进程，普通权限无法写入），并确认 A 端是 64 位 Java 客户端。重试前请重启 A 端。" + text;
		}
		if (output.Contains("WRONG_ARCHITECTURE", StringComparison.Ordinal))
		{
			return "A 端需使用 64 位 Java，请重新选择匹配的游戏运行环境。" + text;
		}
		if (output.Contains("PROTOCOL", StringComparison.Ordinal))
		{
			return "包转发助手未接收到有效的内存帧，请重新下载组件后重试。";
		}
		return "注入后未确认该 A 端监听选定端口。请完全重启 A 端后重试。";
	}

	private static string ExtractHelper()
	{
		string text = Path.Combine(Path.GetTempPath(), "CakeTools", "helper-" + Guid.NewGuid().ToString("N") + ".exe");
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CakeTools.Forwarding.injector.exe") ?? throw new WebGuiFailure("构建缺少包转发组件，请使用完整发布版本。", 409);
		using FileStream fileStream = File.Create(text);
		stream.CopyTo(fileStream);
		fileStream.Flush(flushToDisk: true);
		return text;
	}

	internal static async Task VerifyEmbeddedPayloads()
	{
		string root = Path.Combine(Path.GetTempPath(), "CakeTools", "payload-check", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		try
		{
			string text = Path.Combine(root, "injector.exe");
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CakeTools.Forwarding.injector.exe") ?? throw new InvalidDataException("内嵌组件缺失：CakeTools.Forwarding.injector.exe"))
			{
				using FileStream destination = File.Create(text);
				stream.CopyTo(destination);
			}
			using (FileStream fileStream = File.OpenRead(text))
			{
				if (fileStream.Length < 1024 || fileStream.ReadByte() != 77 || fileStream.ReadByte() != 90)
				{
					throw new InvalidDataException("内嵌组件释放失败：injector.exe");
				}
			}
			using Process process = Process.Start(new ProcessStartInfo(text)
			{
				UseShellExecute = false,
				CreateNoWindow = true
			}) ?? throw new InvalidDataException("无法运行内嵌助手。");
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
			try
			{
				await process.WaitForExitAsync(timeout.Token);
			}
			catch (OperationCanceledException)
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
				throw new InvalidDataException("内嵌助手未在超时内退出。");
			}
			if (process.ExitCode != 2)
			{
				throw new InvalidDataException("内嵌助手入口未返回预期参数校验结果。");
			}
		}
		finally
		{
			try
			{
				Directory.Delete(root, recursive: true);
			}
			catch
			{
			}
		}
	}
}
