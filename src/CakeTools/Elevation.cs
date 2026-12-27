using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Text;

namespace CakeTools;

internal static class Elevation
{
	internal enum ElevationOutcome
	{
		NotNeeded,
		Skipped,
		Declined,
		Failed,
		Relaunched
	}

	internal sealed record ElevationResult(ElevationOutcome Outcome, string Message)
	{
		internal bool ShouldExit => Outcome == ElevationOutcome.Relaunched;

		[CompilerGenerated]
		private bool PrintMembers(StringBuilder builder)
		{
			RuntimeHelpers.EnsureSufficientExecutionStack();
			builder.Append("Outcome = ");
			builder.Append(Outcome.ToString());
			builder.Append(", Message = ");
			builder.Append((object?)Message);
			return true;
		}
	}

	internal const string NoElevateSwitch = "--no-elevate";

	internal const string RunAsAdminSwitch = "--run-as-admin";

	private const uint MB_YESNO = 4u;

	private const uint MB_ICONQUESTION = 32u;

	private const uint MB_SETFOREGROUND = 65536u;

	private const uint MB_TOPMOST = 262144u;

	private const int IDYES = 6;

	internal static bool Suppressed { get; set; }

	internal static bool IsAdministrator()
	{
		try
		{
			using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
			return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
		}
		catch
		{
			return false;
		}
	}

	internal static bool ShouldSkip(string[] args)
	{
		foreach (string text in args)
		{
			bool flag;
			switch (text)
			{
			case "--self-test":
			case "--web-self-test":
			case "--no-elevate":
			case "--run-as-admin":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				return true;
			}
			if (text.StartsWith("--prepare-launcher", StringComparison.Ordinal) || text.StartsWith("--launcher-backed-session", StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	internal static ElevationResult EnsureAdministrator(string[] args, Func<string, string?>? environment = null)
	{
		if (environment == null)
		{
			environment = Environment.GetEnvironmentVariable;
		}
		try
		{
			if (IsAdministrator())
			{
				return new ElevationResult(ElevationOutcome.NotNeeded, "已以管理员身份运行。");
			}
			if (ShouldSkip(args))
			{
				return new ElevationResult(ElevationOutcome.Skipped, "");
			}
			if (environment("CAKE_NO_ELEVATE") == "1")
			{
				return new ElevationResult(ElevationOutcome.Skipped, "已按环境变量跳过管理员权限申请，部分功能可能受限。");
			}
			if (!Environment.UserInteractive)
			{
				return new ElevationResult(ElevationOutcome.Skipped, "当前会话无交互桌面，已跳过管理员权限申请。");
			}
			if (Win32.MessageBoxW(IntPtr.Zero, "Cake Tools 需要管理员权限才能完成包转发注入与硬件标识采集。\r\n\r\n是否以管理员身份重新启动？\r\n（选择“否”将继续运行，但部分功能可能受限。）", "Cake Tools", 327716u) != 6)
			{
				return new ElevationResult(ElevationOutcome.Declined, "已继续以普通权限运行，部分功能可能受限。");
			}
			return Relaunch(args);
		}
		catch (Exception ex)
		{
			return new ElevationResult(ElevationOutcome.Failed, "申请管理员权限失败（" + ex.GetType().Name + "），继续以普通权限运行。");
		}
	}

	internal static ElevationResult Relaunch(string[] args)
	{
		try
		{
			string processPath = Environment.ProcessPath;
			if (string.IsNullOrEmpty(processPath))
			{
				return new ElevationResult(ElevationOutcome.Failed, "无法定位当前程序，继续以普通权限运行。");
			}
			ProcessStartInfo processStartInfo = new ProcessStartInfo(processPath)
			{
				UseShellExecute = true,
				Verb = "runas",
				WorkingDirectory = Environment.CurrentDirectory
			};
			foreach (string item in args)
			{
				processStartInfo.ArgumentList.Add(item);
			}
			processStartInfo.ArgumentList.Add("--run-as-admin");
			using Process process = Process.Start(processStartInfo);
			if (process == null)
			{
				return new ElevationResult(ElevationOutcome.Failed, "管理员实例启动失败，继续以普通权限运行。");
			}
			return new ElevationResult(ElevationOutcome.Relaunched, "已以管理员权限重新启动，正在关闭当前实例。");
		}
		catch (Win32Exception ex)
		{
			return new ElevationResult(ElevationOutcome.Failed, (ex.NativeErrorCode == 1223) ? "已取消管理员权限授权，继续以普通权限运行，部分功能可能受限。" : ("启动管理员实例失败（" + ex.NativeErrorCode + "），继续以普通权限运行。"));
		}
		catch (Exception ex2)
		{
			return new ElevationResult(ElevationOutcome.Failed, "启动管理员实例失败（" + ex2.GetType().Name + "），继续以普通权限运行。");
		}
	}

	internal static bool Require(string action)
	{
		if (Suppressed || IsAdministrator())
		{
			return true;
		}
		throw new WebGuiFailure("“" + action + "”需要管理员权限，请关闭后选择“以管理员身份重新启动”。", 409);
	}

	internal static void SelfCheck()
	{
		Check(ShouldSkip(new string[2] { "--self-test", "out.txt" }), "self-test never elevates");
		Check(ShouldSkip(new string[2] { "--web-self-test", "out.txt" }), "web self-test never elevates");
		Check(ShouldSkip(new string[2] { "--prepare-launcher", "123" }), "launcher child never elevates");
		Check(ShouldSkip(new string[3] { "--launcher-backed-session", "1", "00000000000000000000000000000000" }), "launcher session never elevates");
		Check(ShouldSkip(new string[2] { "--standalone", "--no-elevate" }), "explicit opt-out honoured");
		Check(!ShouldSkip(new string[1] { "--standalone" }), "a normal standalone launch may ask");
		Check(!ShouldSkip(Array.Empty<string>()), "an empty command line may ask");
		bool flag = IsAdministrator();
		try
		{
			Check(Require("测试操作") || !flag, "Require passes only for administrators");
		}
		catch (WebGuiFailure webGuiFailure)
		{
			Check(!flag && webGuiFailure.StatusCode == 409, "Require refuses non-administrators with 409");
		}
		ElevationOutcome outcome = EnsureAdministrator(new string[2] { "--self-test", "out.txt" }).Outcome;
		bool ok = (uint)outcome <= 1u;
		Check(ok, "EnsureAdministrator self-test outcome");
		static void Check(bool flag2, string reason)
		{
			if (!flag2)
			{
				throw new Exception("Elevation: " + reason);
			}
		}
	}
}
