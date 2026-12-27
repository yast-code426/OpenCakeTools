using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class UpdateInstaller
{
	private const long MaxPackageBytes = 536870912L;

	private const string ReplacementScript = "@echo off\nsetlocal EnableExtensions\nset \"APP=%~1\"\nset \"NEW=%~2\"\nset \"ROOT=%~3\"\nset \"PID=%~4\"\nset \"BACKUP=%APP%.cake-backup\"\nset \"MOVED=0\"\nfor /l %%N in (1,1,60) do (\n  tasklist /fi \"PID eq %PID%\" /nh | findstr /c:\"%PID%\" >nul 2>&1 || goto stopped\n  timeout /t 1 /nobreak >nul\n)\ngoto rollback\n:stopped\nif exist \"%BACKUP%\" del /f /q \"%BACKUP%\" >nul 2>&1\nmove /y \"%APP%\" \"%BACKUP%\" >nul 2>&1 || goto rollback\nset \"MOVED=1\"\nmove /y \"%NEW%\" \"%APP%\" >nul 2>&1 || goto rollback\nif not exist \"%APP%\" goto rollback\nstart \"\" \"%APP%\"\nif errorlevel 1 goto rollback\nif exist \"%BACKUP%\" del /f /q \"%BACKUP%\" >nul 2>&1\nrmdir /s /q \"%ROOT%\" >nul 2>&1\n del /f /q \"%~f0\" >nul 2>&1\nexit /b 0\n:rollback\nif \"%MOVED%\"==\"1\" if exist \"%APP%\" del /f /q \"%APP%\" >nul 2>&1\nif \"%MOVED%\"==\"1\" if exist \"%BACKUP%\" move /y \"%BACKUP%\" \"%APP%\" >nul 2>&1\nrmdir /s /q \"%ROOT%\" >nul 2>&1\n del /f /q \"%~f0\" >nul 2>&1\nexit /b 1";

	internal static string CurrentVersion => typeof(UpdateInstaller).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

	internal static async Task<PreparedUpdate> DownloadAndPrepare(UpdateManifest manifest, CancellationToken token)
	{
		if (manifest.Size <= 0 || manifest.Size > 536870912 || !Regex.IsMatch(manifest.Sha256, "^[A-Fa-f0-9]{64}$") || manifest.PackageUrl.Scheme != Uri.UriSchemeHttps || !string.Equals(manifest.PackageUrl.Host, new Uri("https://api.ctcake.gay/").Host, StringComparison.OrdinalIgnoreCase))
		{
			throw new AuthFailure("更新清单无效。");
		}
		string root = Path.Combine(Path.GetTempPath(), "CakeTools-update-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(root);
		string zip = Path.Combine(root, "package.zip");
		try
		{
			using HttpClient http = new HttpClient(new NetworkLoggingHandler(new HttpClientHandler()))
			{
				Timeout = TimeSpan.FromMinutes(5.0)
			};
			UriBuilder uriBuilder = new UriBuilder(manifest.PackageUrl);
			string text = uriBuilder.Query.TrimStart('?');
			uriBuilder.Query = ((text.Length == 0) ? "" : (text + "&")) + "ts=" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
			using HttpResponseMessage response = await http.GetAsync(uriBuilder.Uri, HttpCompletionOption.ResponseHeadersRead, token);
			response.EnsureSuccessStatusCode();
			await using (Stream input = await response.Content.ReadAsStreamAsync(token))
			{
				await using FileStream output = new FileStream(zip, FileMode.CreateNew, FileAccess.Write, FileShare.None);
				byte[] buffer = new byte[65536];
				long total = 0L;
				int num;
				while ((num = await input.ReadAsync(buffer, token)) != 0)
				{
					total += num;
					if (total > manifest.Size || total > 536870912)
					{
						throw new AuthFailure("更新包过大。");
					}
					await output.WriteAsync(buffer.AsMemory(0, num), token);
				}
				if (total != manifest.Size)
				{
					throw new AuthFailure("更新包大小校验失败。");
				}
			}
			string hash;
			await using (FileStream output = File.OpenRead(zip))
			{
				hash = Convert.ToHexString(await SHA256.HashDataAsync(output, token));
			}
			if (!hash.Equals(manifest.Sha256, StringComparison.OrdinalIgnoreCase))
			{
				throw new AuthFailure("更新包校验失败。");
			}
			string text2 = Path.Combine(root, "new");
			Directory.CreateDirectory(text2);
			ZipFile.ExtractToDirectory(zip, text2);
			string[] files = Directory.GetFiles(text2, "CakeTools.exe", SearchOption.AllDirectories);
			if (files.Length != 1)
			{
				throw new AuthFailure("更新包必须包含且只能包含一个 CakeTools.exe。");
			}
			return new PreparedUpdate(root, files[0]);
		}
		catch
		{
			TryDelete(root);
			throw;
		}
	}

	internal static void LaunchReplacement(PreparedUpdate update, int processId)
	{
		string text = Environment.ProcessPath ?? "";
		if (!text.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(text))
		{
			throw new AuthFailure("当前运行方式不支持自动更新，请使用发布版 CakeTools.exe。");
		}
		string text2 = Path.Combine(Path.GetTempPath(), "CakeTools-update-" + Guid.NewGuid().ToString("N") + ".cmd");
		File.WriteAllText(text2, "@echo off\nsetlocal EnableExtensions\nset \"APP=%~1\"\nset \"NEW=%~2\"\nset \"ROOT=%~3\"\nset \"PID=%~4\"\nset \"BACKUP=%APP%.cake-backup\"\nset \"MOVED=0\"\nfor /l %%N in (1,1,60) do (\n  tasklist /fi \"PID eq %PID%\" /nh | findstr /c:\"%PID%\" >nul 2>&1 || goto stopped\n  timeout /t 1 /nobreak >nul\n)\ngoto rollback\n:stopped\nif exist \"%BACKUP%\" del /f /q \"%BACKUP%\" >nul 2>&1\nmove /y \"%APP%\" \"%BACKUP%\" >nul 2>&1 || goto rollback\nset \"MOVED=1\"\nmove /y \"%NEW%\" \"%APP%\" >nul 2>&1 || goto rollback\nif not exist \"%APP%\" goto rollback\nstart \"\" \"%APP%\"\nif errorlevel 1 goto rollback\nif exist \"%BACKUP%\" del /f /q \"%BACKUP%\" >nul 2>&1\nrmdir /s /q \"%ROOT%\" >nul 2>&1\n del /f /q \"%~f0\" >nul 2>&1\nexit /b 0\n:rollback\nif \"%MOVED%\"==\"1\" if exist \"%APP%\" del /f /q \"%APP%\" >nul 2>&1\nif \"%MOVED%\"==\"1\" if exist \"%BACKUP%\" move /y \"%BACKUP%\" \"%APP%\" >nul 2>&1\nrmdir /s /q \"%ROOT%\" >nul 2>&1\n del /f /q \"%~f0\" >nul 2>&1\nexit /b 1", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		try
		{
			if (Process.Start(new ProcessStartInfo
			{
				FileName = (Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe"),
				UseShellExecute = false,
				CreateNoWindow = true,
				ArgumentList = 
				{
					"/d",
					"/c",
					text2,
					text,
					update.Executable,
					update.Root,
					processId.ToString(CultureInfo.InvariantCulture)
				}
			}) == null)
			{
				throw new AuthFailure("无法启动更新后处理程序。");
			}
		}
		catch
		{
			TryDelete(text2);
			throw;
		}
	}

	internal static void TryDelete(string path)
	{
		try
		{
			if (Directory.Exists(path))
			{
				Directory.Delete(path, recursive: true);
			}
			else if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}
}
