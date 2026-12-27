using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class NetworkLoggingSelfTest
{
	private sealed class Handler : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)
			{
				Content = new StringContent("{\"code\":403,\"subcode\":1234,\"popup\":1,\"status\":\"risk\",\"msg\":\"verify https://verify.invalid/?token=secret\",\"uid\":\"user-secret\",\"sessionid\":\"session-secret\"}", Encoding.UTF8, "text/plain")
			});
		}
	}

	private static void Check(bool value, string message)
	{
		if (!value)
		{
			throw new Exception("Network logging: " + message);
		}
	}

	internal static async Task Run()
	{
		bool previous = NetworkLog.Enabled;
		TextWriter original = Console.Out;
		string originalDirectory = Environment.CurrentDirectory;
		string testDirectory = Path.Combine(Path.GetTempPath(), "CakeTools-network-log-test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(testDirectory);
		try
		{
			Environment.CurrentDirectory = testDirectory;
			NetworkLog.Enabled = true;
			using StringWriter output = new StringWriter();
			Console.SetOut(output);
			using HttpClient client = new HttpClient(new NetworkLoggingHandler(new Handler()));
			using HttpResponseMessage response = await client.GetAsync("https://example.invalid/result?token=request-secret");
			string obj = await response.Content.ReadAsStringAsync();
			string text = output.ToString();
			Check(obj.Contains("session-secret", StringComparison.Ordinal), "response body preserved");
			Check(text.Contains("https://example.invalid/result", StringComparison.Ordinal), "safe URL logged");
			Check(!text.Contains("request-secret", StringComparison.Ordinal), "query string omitted");
			Check(text.Contains("\"code\":403", StringComparison.Ordinal) && text.Contains("\"subcode\":1234", StringComparison.Ordinal), "safe response fields logged");
			Check(!text.Contains("session-secret", StringComparison.Ordinal) && !text.Contains("user-secret", StringComparison.Ordinal) && !text.Contains("token=secret", StringComparison.Ordinal), "sensitive response values omitted");
			string text2 = File.ReadAllText(Path.Combine(testDirectory, "res.txt"));
			Check(text2.Contains("URL: https://example.invalid/result", StringComparison.Ordinal) && text2.Contains("\"code\":403", StringComparison.Ordinal), "response archive written");
		}
		finally
		{
			Environment.CurrentDirectory = originalDirectory;
			Console.SetOut(original);
			NetworkLog.Enabled = previous;
		}
	}
}
