using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class ForwardingConfigurationSelfTest
{
	private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> handle) : HttpMessageHandler()
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			return Task.FromResult(handle(request));
		}
	}

	private sealed class Bridge : IGameProcessBridge
	{
		internal ForwardingRequest? Last;

		public bool IsActive { get; set; }

		public Task StopAsync(CancellationToken ct)
		{
			IsActive = false;
			return Task.CompletedTask;
		}

		public Task StartAsync(ForwardingRequest request, CancellationToken token)
		{
			Last = request;
			IsActive = true;
			CryptographicOperations.ZeroMemory(request.ProxyDll);
			if (request.HwidDll != null)
			{
				CryptographicOperations.ZeroMemory(request.HwidDll);
			}
			return Task.CompletedTask;
		}
	}

	private sealed class Credentials : IWebCredentials
	{
		public Settings? Load()
		{
			return null;
		}

		public void Save(Settings settings)
		{
		}

		public void Delete()
		{
		}
	}

	private static void Check(bool condition, string reason)
	{
		if (!condition)
		{
			throw new Exception("Forwarding config: " + reason);
		}
	}

	private static async Task Rejected(Func<Task> action)
	{
		try
		{
			await action();
		}
		catch (WebGuiFailure)
		{
			return;
		}
		throw new Exception("Forwarding config: invalid selection accepted");
	}

	internal static async Task Run()
	{
		string payload = "{\"presets\":[{\"id\":\"fixture\",\"name\":\"云端测试服\",\"version\":\"1.20.1\",\"keyword\":\"private-title-marker\"}]}";
		using HttpClient http = new HttpClient(new Handler(delegate(HttpRequestMessage request)
		{
			Check(request.RequestUri.Query.Contains("forwarding-presets"), "wrong remote route");
			Check(request.Headers.Contains("X-Cake-Signature"), "unsigned remote config");
			return new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(payload)
			};
		}))
		{
			BaseAddress = new Uri("https://fixture.invalid")
		};
		RemoteConfigService remote = new RemoteConfigService(http);
		ForwardingPreset[] rows = await remote.FetchForwardingPresets(CancellationToken.None);
		Check(rows.Single().Keyword == "private-title-marker", "preset parser lost target");
		Bridge bridge = new Bridge();
		WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), null, new Credentials(), null, null, null, null, null, bridge, (CancellationToken _) => Task.FromResult(rows), null, null, ShieldTestFixtures.Payloads);
		try
		{
			await app.SetProxyMode(new ProxyModeRequest("package-forwarding"));
			string text = JsonSerializer.Serialize(app.Snapshot(), CakeJsonContext.Default.WebState);
			Check(!text.Contains("private-title-marker") && !text.Contains("keyword", StringComparison.OrdinalIgnoreCase), "private keyword leaked into browser state");
			await Rejected(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false, "1.21.8", "fixture")));
			await app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false, "1.20.1", "fixture"));
			rows = new ForwardingPreset[1]
			{
				new ForwardingPreset("fixture", "云端测试服", "1.21.8", "updated-private-title")
			};
			await app.StartProxy();
			ForwardingRequest last = bridge.Last;
			Check((object)last != null && last.Version == "1.21.8" && last.Keyword == "updated-private-title" && !last.ForwardResourcePacks && bridge.Last.ProxyDll.Length != 0, "start did not resolve latest cloud version/title");
			bridge.IsActive = false;
			await app.StopProxy();
			rows = Array.Empty<ForwardingPreset>();
			await Rejected(app.StartProxy);
			Check(!bridge.IsActive, "removed preset still launched");
			await app.RefreshForwarding();
			await Rejected(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: true, "1.20.1", "custom", "@window:123:456:789")));
			await Rejected(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: true, "1.20.1", "custom", "Java\nWindow")));
			await Rejected(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: true, "1.20.1", "custom", new string('x', 101))));
			await app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: true, "1.20.1", "custom", "   "));
			await Rejected(app.StartProxy);
			Check(!bridge.IsActive, "empty custom title still launched");
			await app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: true, "1.20.1", "custom", "  Example Java Window  "));
			Check(app.Snapshot().ForwardingWindowTitle == "Example Java Window", "custom window title not trimmed");
			await app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false, "1.21.8", "custom"));
			Check(app.Snapshot().ForwardingWindowTitle == "Example Java Window", "omitted title cleared the saved title");
			await app.StartProxy();
			last = bridge.Last;
			Check((object)last != null && last.Version == "1.21.8" && last.Keyword == "Example Java Window" && !last.ForwardResourcePacks, "typed window title not passed as the match keyword");
			bridge.IsActive = false;
			await app.StopProxy();
			payload = "{\"presets\":[{\"id\":\"fixture\",\"name\":\"无效\",\"version\":\"1.8.9\",\"keyword\":\"title\"}]}";
			bool invalid = false;
			try
			{
				await remote.FetchForwardingPresets(CancellationToken.None);
			}
			catch (AuthFailure)
			{
				invalid = true;
			}
			Check(invalid, "unsupported remote DLL accepted");
		}
		finally
		{
			if (app != null)
			{
				await app.DisposeAsync();
			}
		}
	}
}
