using System;
using System.IO;
using System.Text;
using System.Threading;

namespace CakeTools;

internal static class NetworkLog
{
	private const int ConsoleResponseLimit = 16384;

	private static readonly object Gate = new object();

	private static int enabled;

	internal static bool Enabled
	{
		get
		{
			return Volatile.Read(in enabled) != 0;
		}
		set
		{
			Volatile.Write(ref enabled, value ? 1 : 0);
		}
	}

	internal static void WriteResponse(string url, int status, string reason, long elapsedMilliseconds, string response)
	{
		if (!Enabled)
		{
			return;
		}
		string text = DateTimeOffset.UtcNow.ToString("O");
		string contents = text + Environment.NewLine + "URL: " + url + Environment.NewLine + "Response: " + status + " " + reason + " " + elapsedMilliseconds + "ms" + Environment.NewLine + response + Environment.NewLine + "---" + Environment.NewLine;
		string text2 = ((response.Length > 16384) ? ("<saved to res.txt; chars=" + response.Length + ">") : response);
		lock (Gate)
		{
			try
			{
				Console.WriteLine(text + " URL=" + url + " response=" + status + " " + reason + " " + elapsedMilliseconds + "ms " + text2);
				File.AppendAllText(Path.Combine(Environment.CurrentDirectory, "res.txt"), contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			catch
			{
			}
		}
	}

	internal static void Write(string message)
	{
		if (!Enabled)
		{
			return;
		}
		lock (Gate)
		{
			try
			{
				Console.WriteLine(DateTimeOffset.UtcNow.ToString("O") + " " + message);
			}
			catch
			{
			}
		}
	}
}
