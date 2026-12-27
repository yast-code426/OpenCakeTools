using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace CakeTools;

internal sealed record ConnectionDiagnostic(string Code, string Stage, int Intention, int? Protocol, string Category, string SafeMessage, string Correlation, TimeSpan Elapsed)
{
	internal static ConnectionDiagnostic Failure(Exception error, string stage, int intention, int? protocol, string correlation, TimeSpan elapsed, bool cancelled = false)
	{
		if (error is ConnectionFailure connectionFailure)
		{
			return connectionFailure.Diagnostic with
			{
				Correlation = correlation,
				Elapsed = elapsed
			};
		}
		string text = ((error is OperationCanceledException) ? (cancelled ? "cancelled" : "timeout") : ((error is EndOfStreamException) ? "eof" : ((error is SocketException) ? "network" : ((error is IOException) ? "io" : ((error is CryptographicException) ? "crypto" : ((!(error is FormatException) && !(error is DecoderFallbackException)) ? ((!(error is AuthFailure)) ? "internal" : "authentication") : "malformed"))))));
		string text2 = text;
		text = ((!(error is AuthFailure)) ? (text2 switch
		{
			"cancelled" => "连接已取消。", 
			"timeout" => "连接阶段超时。", 
			"eof" => "对端在完成协议消息前关闭了连接。", 
			"malformed" => "对端返回了无效或截断的协议消息。", 
			"crypto" => "服务器加密挑战或加密操作无效。", 
			_ => "连接在当前阶段中断。", 
		}) : SafeReason.Sanitize(error.Message));
		string safeMessage = text;
		return new ConnectionDiagnostic("connection." + text2, stage, intention, protocol, text2, safeMessage, correlation, elapsed);
	}
}
