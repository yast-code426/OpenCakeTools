using System;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace CakeTools;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		if (args.Length == 2 && args[0] == "--self-test")
		{
			Elevation.Suppressed = true;
			try
			{
				SelfTest.Run().GetAwaiter().GetResult();
				File.WriteAllText(args[1], "PASS\n");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(args[1], ex.ToString());
				Environment.ExitCode = 1;
				return;
			}
		}
		if (args.Length == 2 && args[0] == "--web-self-test")
		{
			Elevation.Suppressed = true;
			try
			{
				WebGuiSelfTest.Run().GetAwaiter().GetResult();
				File.WriteAllText(args[1], "PASS\n");
				return;
			}
			catch (Exception ex2)
			{
				File.WriteAllText(args[1], ex2.ToString());
				Environment.ExitCode = 1;
				return;
			}
		}
		if (args.Length >= 2 && args[0] == "--pe-join-probe")
		{
			string serverId = ((args.Length > 2) ? args[2] : "4638866978460665031");
			string mode = ((args.Length > 3) ? args[3] : "upstream");
			string accountId = ((args.Length > 4) ? args[4] : null);
			try
			{
				Environment.ExitCode = PeJoinProbe.RunAsync(args[1], serverId, mode, accountId).GetAwaiter().GetResult();
				return;
			}
			catch (Exception ex3)
			{
				File.WriteAllText(args[1], ex3.ToString());
				Environment.ExitCode = 1;
				return;
			}
		}
		RunShielded(args);
	}

	private static void RunShielded(string[] args)
	{
		args = args.Where((string arg) => arg != "--run-as-admin").ToArray();
		try
		{
			ProcessProtection.Start(delegate(string message)
			{
				WriteShieldLine(message);
			});
		}
		catch (Exception ex)
		{
			WriteShieldLine("运行时防护初始化失败（已跳过）：" + ex.GetType().Name);
		}
		try
		{
			ProcessProtection.RefreshDumpGuard(delegate(string message)
			{
				WriteShieldLine(message);
			});
		}
		catch
		{
		}
		Elevation.ElevationResult elevationResult;
		try
		{
			elevationResult = Elevation.EnsureAdministrator(args);
		}
		catch (Exception ex2)
		{
			elevationResult = new Elevation.ElevationResult(Elevation.ElevationOutcome.Failed, "申请管理员权限失败（" + ex2.GetType().Name + "），继续以普通权限运行。");
		}
		if (elevationResult.Outcome == Elevation.ElevationOutcome.Relaunched)
		{
			WriteShieldLine(elevationResult.Message);
			return;
		}
		WriteShieldLine(elevationResult.Message);
		args = args.Where((string arg) => arg != "--no-elevate").ToArray();
		try
		{
			Start(args);
		}
		catch (Exception ex3)
		{
			Console.Error.WriteLine("Cake Tools 启动失败（" + ex3.GetType().Name + "），未继续启动。请关闭后重试。");
			Environment.ExitCode = 1;
		}
	}

	private static void WriteShieldLine(string message)
	{
		try
		{
			if (message.Length > 0)
			{
				Console.WriteLine(message);
			}
		}
		catch
		{
		}
	}

	private static void Start(string[] args)
	{
		WebGuiLaunchOptions options;
		int result3;
		if (args.Length == 3 && args[0] == "--launcher-backed-session" && int.TryParse(args[1], out var result) && Guid.TryParseExact(args[2], "N", out var _))
		{
			options = new WebGuiLaunchOptions("launcher-session", result, args[2]);
		}
		else if (args.Length == 2 && args[0] == "--prepare-launcher" && int.TryParse(args[1], out result3))
		{
			options = new WebGuiLaunchOptions("launcher", result3, null, Prepare: true);
		}
		else
		{
			bool flag = args.Length == 1;
			if (flag)
			{
				string text = args[0];
				bool flag2 = ((text == "--standalone" || text == "--standalone-research") ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				options = new WebGuiLaunchOptions("standalone");
			}
			else
			{
				if (args.Length != 0)
				{
					Console.Error.WriteLine("参数无效或数量错误；未启动 WebGUI。支持 --standalone、--prepare-launcher <pid>、--launcher-backed-session <pid> <sessionId>、--self-test <output>、--web-self-test <output>。");
					Environment.ExitCode = 1;
					return;
				}
				options = new WebGuiLaunchOptions("standalone");
			}
		}
		Console.OutputEncoding = Encoding.UTF8;
		Console.Title = "Cake Tools — WebUI";
		try
		{
			string value = WindowsIdentity.GetCurrent().User.Value;
			using Mutex mutex = new Mutex(initiallyOwned: false, "Global\\CakeTools.WebGui." + value);
			bool flag3;
			try
			{
				flag3 = mutex.WaitOne(0);
			}
			catch (AbandonedMutexException)
			{
				flag3 = true;
			}
			if (!flag3)
			{
				Console.Error.WriteLine("Cake Tools 已在运行，请使用原来的控制台窗口和 WebUI。未启动第二个后台。");
				Environment.ExitCode = 2;
				return;
			}
			try
			{
				WebGuiHost.Run(options).GetAwaiter().GetResult();
			}
			finally
			{
				mutex.ReleaseMutex();
			}
		}
		catch (Exception ex2)
		{
			Console.Error.WriteLine("Cake Tools 启动或运行失败（" + ex2.GetType().Name + "），未继续启动。请关闭后重试。");
			Environment.ExitCode = 1;
		}
	}
}
