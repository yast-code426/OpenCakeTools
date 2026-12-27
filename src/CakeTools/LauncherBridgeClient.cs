using System;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LauncherBridgeClient(int launcherPid)
{
	internal int LauncherPid => launcherPid;

	internal async Task<JsonDocument> Request(object request, CancellationToken cancellationToken)
	{
		using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		timeout.CancelAfter(TimeSpan.FromSeconds(8.0));
		using NamedPipeClientStream pipe = new NamedPipeClientStream(".", "SakuraLauncher-" + launcherPid, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
		await pipe.ConnectAsync(timeout.Token);
		using StreamWriter writer = new StreamWriter(pipe, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 4096, leaveOpen: true)
		{
			AutoFlush = true
		};
		using StreamReader reader = new StreamReader(pipe, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);
		await writer.WriteLineAsync(JsonSerializer.Serialize(request).AsMemory(), timeout.Token);
		StringBuilder text = new StringBuilder();
		char[] buffer = new char[1];
		while (true)
		{
			if (await reader.ReadAsync(buffer.AsMemory(), timeout.Token) == 0)
			{
				throw new AuthFailure("启动器认证桥连接已关闭。");
			}
			if (buffer[0] == '\n')
			{
				break;
			}
			if (text.Length >= 262144)
			{
				throw new AuthFailure("启动器认证桥响应过长。");
			}
			if (buffer[0] != '\r')
			{
				text.Append(buffer[0]);
			}
		}
		JsonDocument jsonDocument = JsonDocument.Parse(text.ToString());
		if (!jsonDocument.RootElement.TryGetProperty("ok", out var value) || !value.GetBoolean())
		{
			jsonDocument.Dispose();
			throw new AuthFailure("启动器认证桥拒绝请求，请确认登录会话与代理版本。");
		}
		return jsonDocument;
	}
}
