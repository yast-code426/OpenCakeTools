using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class WebGuiSelfTest
{
	private sealed class ImmediateFlow : IChannelLoginFlow, IAsyncDisposable
	{
		public Task<ChannelLoginStep> Begin(string provider, string identifier, string password, CancellationToken token)
		{
			return Task.FromResult(new ChannelLoginStep(new ChannelSession("fixture-fresh-sauth", "fixture-user", provider, DateTimeOffset.UtcNow), null));
		}

		public Task<ChannelLoginStep> Continue(string answer, CancellationToken token)
		{
			throw new NotSupportedException();
		}

		public Task<ChannelLoginStep> Refresh(CancellationToken token)
		{
			throw new NotSupportedException();
		}

		public ValueTask DisposeAsync()
		{
			return ValueTask.CompletedTask;
		}
	}

	private sealed class MemoryCredentials : IWebCredentials
	{
		internal Settings? Value;

		public Settings? Load()
		{
			return Value;
		}

		public void Save(Settings settings)
		{
			Value = settings;
		}

		public void Delete()
		{
			Value = null;
		}
	}

	private sealed class FakeForwarding : IGameProcessBridge
	{
		internal bool Fail;

		internal ForwardingRequest? Last;

		public bool IsActive { get; set; }

		public Task StopAsync(CancellationToken ct)
		{
			IsActive = false;
			return Task.CompletedTask;
		}

		public Task StartAsync(ForwardingRequest request, CancellationToken ct)
		{
			ct.ThrowIfCancellationRequested();
			if (Fail)
			{
				throw new WebGuiFailure("fixture forwarding unavailable", 409);
			}
			Last = request;
			IsActive = true;
			return Task.CompletedTask;
		}
	}

	private sealed class FakePlatform : IWebPlatform, IDisposable
	{
		internal const string GameId = "4681661234761148225";

		internal const string OtherGameId = "4672720965640489723";

		internal const string Account = "1234567";

		internal bool WrongRole;

		internal bool FailLogin;

		internal bool SlowCatalog;

		internal string FirstName = "樱花测试服";

		internal TaskCompletionSource CatalogStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

		internal int ResolveCalls;

		internal string[] Versions = new string[1] { "1.21.8" };

		internal GameAuthenticationProfile? LastAuthentication;

		public Task<PlatformSession> Login(Settings settings, CancellationToken token)
		{
			if (FailLogin)
			{
				throw new AuthFailure("fake-platform-token secret-host.internal 4681661234761148225");
			}
			return Task.FromResult(new PlatformSession("1234567", "fake-platform-token", "fake-aid", "fake-sdk-user", new Uri("https://test-auth.netease.com/"), new Uri("https://test-api.netease.com/"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UtcNow));
		}

		public async Task<IReadOnlyList<NetworkGame>> ListGames(PlatformSession session, CancellationToken token)
		{
			if (SlowCatalog)
			{
				CatalogStarted.TrySetResult();
				await Task.Delay(-1, token);
			}
			return new _003C_003Ez__ReadOnlyArray<NetworkGame>(new NetworkGame[2]
			{
				new NetworkGame("4681661234761148225", FirstName, "12", "仅用于离线测试"),
				new NetworkGame("4672720965640489723", "星空测试服", "8", "另一个服务器")
			});
		}

		public Task<NetworkGameAddress> Resolve(PlatformSession session, NetworkGame game, CancellationToken token)
		{
			ResolveCalls++;
			return Task.FromResult(new NetworkGameAddress(game, new ProxyTarget("secret-host.internal", 25566), Versions));
		}

		public Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, CancellationToken token)
		{
			return Task.FromResult((IReadOnlyList<GameRole>)new _003C_003Ez__ReadOnlySingleElementList<GameRole>(new GameRole("fake-role-id", "TestRole", (!WrongRole) ? gameId : ((gameId == "4681661234761148225") ? "4672720965640489723" : "4681661234761148225"), 2, "1234567", 0L, 0L)));
		}

		public Task<GameRole> CreateRole(PlatformSession session, string gameId, string name, CancellationToken token)
		{
			return Task.FromResult(new GameRole("fake-role-id", name, gameId, 2, "1234567", 0L, 0L));
		}

		public MinecraftProxyIdentity Identity(PlatformSession session, GameAuthenticationProfile authentication, Action<string> progress)
		{
			LastAuthentication = authentication;
			return MinecraftProxyIdentity.FromSession(session, authentication.GameId, (GameRole _, string _, CancellationToken _) => Task.FromResult(result: true));
		}

		public void Dispose()
		{
		}
	}

	private sealed class FakeProxy(Action<string> progress) : IWebProxy, IAsyncDisposable
	{
		internal bool Started;

		internal bool Disposed;

		public void Start()
		{
			Started = true;
		}

		public ValueTask DisposeAsync()
		{
			Disposed = true;
			return ValueTask.CompletedTask;
		}

		internal void Report(string text)
		{
			progress(text);
		}
	}

	private static JsonContent Body<T>(T value, JsonTypeInfo<T> typeInfo)
	{
		return JsonContent.Create(value, typeInfo);
	}

	private static void Check(bool condition, string reason)
	{
		if (!condition)
		{
			throw new Exception("WebGUI: " + reason);
		}
	}

	private static async Task MustFail(Func<Task> action, int status = 400)
	{
		try
		{
			await action();
		}
		catch (WebGuiFailure webGuiFailure)
		{
			Check(webGuiFailure.StatusCode == status, "unexpected rejection status");
			return;
		}
		throw new Exception("WebGUI: invalid operation was accepted");
	}

	private static void NoInternals(WebState state)
	{
		string text = JsonSerializer.Serialize(state, CakeJsonContext.Default.WebState);
		string[] array = new string[17]
		{
			"4681661234761148225", "4672720965640489723", "1234567", "fake-platform-token", "secret-host.internal", "fake-role-id", "CoreServer", "ApiGateway", "AuthServers", "GameId",
			"RoleUuid", "BootstrapMd5", "DatFileMd5", "ModsJson", "LauncherVersion", "CrcSalt", "684528BF492A84489F825F5599B3E1C6"
		};
		foreach (string text2 in array)
		{
			Check(!text.Contains(text2, StringComparison.Ordinal), "internal data leaked: " + text2);
		}
	}

	internal static async Task Run()
	{
		await AccountSelfTest.Run();
		await ChannelLoginFlowSelfTest.Run();
		await NetworkLoggingSelfTest.Run();
		await ForwardingScenario();
		await MultipleInstancesScenario();
		await BujidaoSelectionScenario();
		await NativeModsScenario();
		MemoryCredentials credentials = new MemoryCredentials();
		FakePlatform platform = new FakePlatform();
		FakeProxy proxy = null;
		WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), platform, credentials, (ProxyTarget _, Func<MinecraftProxyIdentity?> _, Action<string> progress) => proxy = new FakeProxy(progress), null, () => new ImmediateFlow(), null, null, new FakeForwarding
		{
			Fail = true
		});
		try
		{
			Check(!app.Snapshot().Authenticated, "initial authentication state");
			Check(app.Snapshot().CurrentVersion == UpdateInstaller.CurrentVersion, "dashboard exposes current version");
			Check(app.Snapshot().AllowServerResourcePacks, "resource requests allowed by default");
			await app.SetProxyMode(new ProxyModeRequest("package-forwarding"));
			Check(app.Snapshot().ProxyMode == "package-forwarding", "package forwarding can be selected before login");
			await MustFail(app.StartProxy, 409);
			await app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false, "1.21.8", "custom"));
			Check(!app.Snapshot().AllowServerResourcePacks, "resource policy stored in backend state");
			await app.SetProxyMode(new ProxyModeRequest("full-detach"));
			Check(app.Snapshot().ProxyMode == "full-detach" && app.Snapshot().AllowServerResourcePacks, "full detach resets forwarding resource policy");
			await MustFail(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false)), 409);
			await MustFail(app.StartProxy, 409);
			await MustFail(() => app.SelectServer("forged"), 409);
			platform.FailLogin = true;
			await MustFail(() => app.Login(new LoginRequest("test@example.invalid", "test-password", Remember: true)));
			Check(credentials.Value == null && !app.Snapshot().Authenticated, "failed login must not persist credentials");
			NoInternals(app.Snapshot());
			platform.FailLogin = false;
			await app.Login(new LoginRequest("test@example.invalid", "test-password", Remember: true));
			WebState state = app.Snapshot();
			Check(state.Authenticated && state.Servers.Length == 2 && state.SelectedServer == null, "login must load catalog without using old game id");
			Check(credentials.Value == null && app.Snapshot().HasSavedLogin, "password saved only in account vault");
			NoInternals(state);
			await MustFail(() => app.SelectServer("4681661234761148225"), 409);
			Check(platform.ResolveCalls == 0, "raw game id must not resolve");
			string oldKey = state.Servers[0].Key;
			await app.RefreshGames();
			await MustFail(() => app.SelectServer(oldKey), 409);
			await app.SelectServer(app.Snapshot().Servers[0].Key);
			state = app.Snapshot();
			Check(state.SelectedServer?.Versions.Single() == "1.21.8" && state.Roles.Length == 1, "selection resolves version and roles");
			NoInternals(state);
			await MustFail(() => app.SelectRole("fake-role-id"), 409);
			await MustFail(() => app.CreateRole(new string('a', 17)));
			await app.StartProxy();
			Check(proxy != null && proxy.Started && app.Snapshot().Running, "proxy startup");
			await MustFail(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false)), 409);
			Check(app.Snapshot().AllowServerResourcePacks, "running policy cannot change");
			FakeProxy firstProxy = proxy;
			await app.SelectServer(state.Servers[1].Key);
			await app.StartProxy();
			Check(app.Snapshot().ProxyInstances.Length == 2, "multiple selections create independent instances");
			await app.StopInstance(app.Snapshot().ProxyInstances.Last().Key);
			proxy = firstProxy;
			Check(app.Snapshot().Running && !proxy.Disposed, "stopping one instance preserves another");
			proxy.Report("挑战前压缩已协商：protocol=772, threshold=256");
			Check(app.Snapshot().Phase == "authenticating" && app.Snapshot().Events.Last().Level == "info", "safe numeric milestone is not a connection failure");
			proxy.Report("挑战前登录消息：protocol=772, opcode=secret-host.internal");
			NoInternals(app.Snapshot());
			proxy.Report("服务器已接受登录，正在进入配置与游戏阶段。");
			Check(app.Snapshot().Phase == "accepted", "listening must remain distinct from server acceptance");
			proxy.Report("fake-platform-token secret-host.internal 4681661234761148225");
			NoInternals(app.Snapshot());
			await app.StopProxy();
			Check(proxy.Disposed && !app.Snapshot().Running && app.Snapshot().LocalAddress == null, "stop releases proxy");
			proxy.Report("服务器已接受登录，正在进入配置与游戏阶段。");
			Check(app.Snapshot().Phase == "stopped", "stale proxy callbacks ignored");
			string oldRole = app.Snapshot().Roles[0].Key;
			await app.SelectServer(app.Snapshot().Servers[1].Key);
			await MustFail(() => app.SelectRole(oldRole), 409);
			platform.WrongRole = true;
			await MustFail(app.RefreshRoles, 409);
			Check(app.Snapshot().Roles.Length == 0 && app.Snapshot().SelectedRoleKey == null, "mismatched roles clear previous selection");
			platform.WrongRole = false;
			platform.SlowCatalog = true;
			Task loading = app.RefreshGames();
			await platform.CatalogStarted.Task.WaitAsync(TimeSpan.FromSeconds(3.0));
			Check(app.Snapshot().Busy != null, "pending operation visible");
			await MustFail(app.RefreshRoles, 409);
			app.Cancel();
			await MustFail(() => loading, 409);
			Check(app.Snapshot().Busy == null, "cancellation releases command gate");
			platform.SlowCatalog = false;
			await app.Logout();
			await app.Login(new LoginRequest("", "", Remember: true, UseSaved: true));
			Check(app.Snapshot().Authenticated, "saved login can be used without returning password");
			await app.ForgetSaved();
			Check(!app.Snapshot().HasSavedLogin && credentials.Value == null, "forget saved login");
			await app.Logout();
			NoInternals(app.Snapshot());
			await TestAuthenticationSelection();
			await ForwardingConfigurationSelfTest.Run();
			await TestHttp();
		}
		finally
		{
			if (app != null)
			{
				await app.DisposeAsync();
			}
		}
	}

	private static async Task ForwardingScenario()
	{
		FakeForwarding bridge = new FakeForwarding();
		WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), new FakePlatform(), new MemoryCredentials(), delegate
		{
			throw new Exception("forwarding must never create standalone authentication/proxy");
		}, null, null, null, null, bridge, (CancellationToken _) => Task.FromResult(new ForwardingPreset[1]
		{
			new ForwardingPreset("clover", "四叶草", "1.20.1", "Clover")
		}), null, null, ShieldTestFixtures.Payloads);
		try
		{
			await app.SetProxyMode(new ProxyModeRequest("package-forwarding"));
			await MustFail(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false, "1.8.9", "KKCraft")));
			await MustFail(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false, "1.20.1")));
			await app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: false, "1.20.1", "clover"));
			await app.StartProxy();
			Check(!app.Snapshot().Authenticated && app.Snapshot().Running, "forwarding starts without Cake account/server/role");
			ForwardingRequest last = bridge.Last;
			Check((object)last != null && last.Version == "1.20.1" && last.Keyword == "Clover" && !last.ForwardResourcePacks && bridge.Last.ProxyDll.Length != 0, "version, keyword and resource policy reach bridge unchanged");
			await MustFail(() => app.SetProxyOptions(new ProxyOptionsRequest(AllowServerResourcePacks: true)));
			await app.SetProxyMode(new ProxyModeRequest("full-detach"));
			Check(app.Snapshot().Running && app.Snapshot().ProxyInstances.Single().Mode == "package-forwarding", "mode changes preserve existing forwarding instance");
			await app.StopInstance(app.Snapshot().ProxyInstances.Single().Key);
			Check(!bridge.IsActive, "forwarding listener can be stopped independently");
			await app.SetProxyMode(new ProxyModeRequest("full-detach"));
			Check(app.Snapshot().AllowServerResourcePacks && !app.Snapshot().Running, "A exit releases mode and restores full-detach policy");
		}
		finally
		{
			if (app != null)
			{
				await app.DisposeAsync();
			}
		}
	}

	private static async Task MultipleInstancesScenario()
	{
		ProxyPortLease occupied = ProxyPortLease.Acquire();
		try
		{
			WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), new FakePlatform(), new MemoryCredentials(), null, null, () => new ImmediateFlow());
			try
			{
				await app.Login(new LoginRequest("test@example.invalid", "test-password"));
				await app.SelectServer(app.Snapshot().Servers[0].Key);
				await app.StartProxy();
				await app.SetProxyMode(new ProxyModeRequest("full-detach"));
				await app.SelectServer(app.Snapshot().Servers[1].Key);
				await app.StartProxy();
				ProxyInstanceOption[] rows = app.Snapshot().ProxyInstances;
				Check(rows.Length == 2 && rows[0].Port != rows[1].Port && rows.All((ProxyInstanceOption r) => r.Port != occupied.Port), "listeners skip occupied ports and each other");
				Check(rows.All((ProxyInstanceOption r) => !r.ProcessId.HasValue && !ProxyPortLease.IsAvailable(r.Port)), "pure proxies bind real sockets and expose no game process");
				await MustFail(() => app.StopInstance("unknown"), 404);
				await app.StopInstance(rows[0].Key);
				Check(app.Snapshot().ProxyInstances.Single().Key == rows[1].Key && ProxyPortLease.IsAvailable(rows[0].Port) && !ProxyPortLease.IsAvailable(rows[1].Port), "individual stop releases only its socket");
				await app.StopInstance(rows[1].Key);
				Check(!app.Snapshot().Running && app.Snapshot().ProxyInstances.Length == 0 && ProxyPortLease.IsAvailable(rows[1].Port), "last stop clears running state");
			}
			finally
			{
				if (app != null)
				{
					await app.DisposeAsync();
				}
			}
		}
		finally
		{
			if (occupied != null)
			{
				((IDisposable)occupied).Dispose();
			}
		}
	}

	private static async Task BujidaoSelectionScenario()
	{
		FakePlatform platform = new FakePlatform
		{
			FirstName = "布吉岛测试服",
			Versions = Array.Empty<string>()
		};
		WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), platform, new MemoryCredentials(), null, null, () => new ImmediateFlow());
		try
		{
			await app.Login(new LoginRequest("test@example.invalid", "test-password"));
			await MustFail(() => app.SelectServer(app.Snapshot().Servers[0].Key));
			Check(app.Snapshot().ServerNotice == null, "unsupported Bujidao selection does not add a server notice");
			platform.Versions = new string[1] { "1.21.8" };
			await app.SelectServer(app.Snapshot().Servers[1].Key);
			Check(app.Snapshot().ServerNotice == null, "choosing another server keeps server notice empty");
		}
		finally
		{
			if (app != null)
			{
				await app.DisposeAsync();
			}
		}
	}

	private static async Task NativeModsScenario()
	{
		string root = Path.Combine(Path.GetTempPath(), "CakeTools", "native-mods-webtest", Guid.NewGuid().ToString("N"));
		try
		{
			Directory.CreateDirectory(root);
			string jar = Path.Combine(root, "embeddium-0.3.31.jar");
			File.WriteAllBytes(jar, new byte[8] { 80, 75, 3, 4, 0, 0, 0, 0 });
			string text = Path.Combine(root, "notes.txt");
			File.WriteAllText(text, "not a mod");
			IReadOnlyList<string> picked = Array.Empty<string>();
			string library = Path.Combine(root, "library");
			WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), new FakePlatform(), new MemoryCredentials(), null, null, () => new ImmediateFlow(), null, null, null, null, new NativeModLibrary(library), new FixedFilePicker(() => picked));
			try
			{
				Check(app.Snapshot().NativeMods.Length == 0, "mod library starts empty");
				await MustFail(app.AddNativeMods, 409);
				await app.SetProxyMode(new ProxyModeRequest("native-launch"));
				Check(app.Snapshot().ProxyMode == "native-launch", "white-client mode can be selected");
				await MustFail(app.StartProxy, 409);
				await app.AddNativeMods();
				Check(app.Snapshot().NativeMods.Length == 0, "cancelled picker adds nothing");
				picked = new _003C_003Ez__ReadOnlyArray<string>(new string[2] { jar, text });
				await app.AddNativeMods();
				NativeModOption[] mods = app.Snapshot().NativeMods;
				Check(mods.Length == 1 && mods[0].Name == "embeddium-0.3.31.jar" && mods[0].Size == 8, "picked jar added, non-jar skipped");
				Check(app.Snapshot().Events.Last().Level == "success", "partial add reports success");
				string text2 = JsonSerializer.Serialize(app.Snapshot(), CakeJsonContext.Default.WebState);
				Check(text2.Contains("\"nativeMods\"", StringComparison.Ordinal) && !text2.Contains("native-mods-webtest", StringComparison.OrdinalIgnoreCase), "browser state lists mod names without local paths");
				await MustFail(() => app.RemoveNativeMod("..\\library\\embeddium-0.3.31.jar"));
				await using (WebGuiApplication webGuiApplication = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), new FakePlatform(), new MemoryCredentials(), null, null, () => new ImmediateFlow(), null, null, null, null, new NativeModLibrary(library)))
				{
					Check(webGuiApplication.Snapshot().NativeMods.SingleOrDefault()?.Name == "embeddium-0.3.31.jar", "mod selection persists locally across restarts");
				}
				await app.RemoveNativeMod(mods[0].Key);
				Check(app.Snapshot().NativeMods.Length == 0 && !File.Exists(Path.Combine(library, "embeddium-0.3.31.jar")), "mod removed from library");
				Check(File.Exists(jar), "removing a mod never deletes the user's original file");
				await app.SetProxyMode(new ProxyModeRequest("full-detach"));
				await MustFail(() => app.RemoveNativeMod("embeddium-0.3.31.jar"), 409);
			}
			finally
			{
				if (app != null)
				{
					await app.DisposeAsync();
				}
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

	private static async Task TestAuthenticationSelection()
	{
		FakePlatform platform = new FakePlatform
		{
			Versions = new string[2] { "1.12.2", "1.21.8" }
		};
		Func<MinecraftProxyIdentity?> identity = null;
		WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), platform, new MemoryCredentials(), delegate(ProxyTarget _, Func<MinecraftProxyIdentity?> provider, Action<string> progress)
		{
			identity = provider;
			return new FakeProxy(progress);
		}, null, () => new ImmediateFlow());
		try
		{
			await app.Login(new LoginRequest("test@example.invalid", "test-password"));
			string key = app.Snapshot().Servers[0].Key;
			await app.SelectServer(key);
			platform.Versions[0] = "1.21.11";
			await app.StartProxy();
			GameAuthenticationProfile lastAuthentication = platform.LastAuthentication;
			Check(lastAuthentication.GameVersion == "1.12.2" && lastAuthentication.GameId == "4681661234761148225" && !lastAuthentication.IsLegacyCompatibility, "directory authentication context is frozen independently of protocol");
			Check(app.Snapshot().SelectedServer.Versions[0] == "1.12.2", "resolved catalog array is not shared with browser state");
			identity();
			Check((object)lastAuthentication == platform.LastAuthentication, "connection identity reuses the frozen backend profile");
			NoInternals(app.Snapshot());
			await app.StopProxy();
			string[][] array = new string[2][]
			{
				Array.Empty<string>(),
				new string[2] { "1.16.5", "1.21.8" }
			};
			foreach (string[] versions in array)
			{
				platform.Versions = versions;
				await MustFail(() => app.SelectServer(key));
				Check(app.Snapshot().SelectedServer == null, "unsupported profile cannot leave an old selection active");
				await MustFail(app.StartProxy, 409);
			}
		}
		finally
		{
			if (app != null)
			{
				await app.DisposeAsync();
			}
		}
	}

	private static async Task TestHttp()
	{
		FakePlatform platform = new FakePlatform();
		WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), platform, new MemoryCredentials(), (ProxyTarget _, Func<MinecraftProxyIdentity?> _, Action<string> progress) => new FakeProxy(progress), null, () => new ImmediateFlow());
		try
		{
			await using WebGuiHost host = new WebGuiHost(app);
			await host.Start(initializeApplication: false);
			CookieContainer cookieContainer = new CookieContainer();
			using HttpClient client = new HttpClient(new HttpClientHandler
			{
				UseProxy = false,
				CookieContainer = cookieContainer
			})
			{
				BaseAddress = new Uri(host.Address)
			};
			using HttpResponseMessage homepage = await client.GetAsync("/");
			string text = await homepage.Content.ReadAsStringAsync();
			Check(homepage.IsSuccessStatusCode && text.Contains("<html"), "embedded index served");
			Check(homepage.Headers.Contains("Content-Security-Policy") && homepage.Headers.Contains("X-Frame-Options"), "security headers");
			string text2 = string.Join(";", homepage.Headers.GetValues("Content-Security-Policy"));
			Match styleNonce = Regex.Match(text2, "style-src 'self' 'nonce-([A-Za-z0-9+/]{24})';");
			Check(styleNonce.Success && text2.Contains("script-src 'self';") && text.Contains("nonce=\"" + styleNonce.Groups[1].Value + "\"") && !text.Contains("__CAKE_CSP_NONCE__"), "index styles trust only the per-response nonce");
			using HttpResponseMessage reloadedHomepage = await client.GetAsync("/");
			Check(!string.Join(";", reloadedHomepage.Headers.GetValues("Content-Security-Policy")).Contains(styleNonce.Groups[1].Value), "style nonce is not reused");
			using HttpResponseMessage stateWithoutSession = await client.GetAsync("/api/state");
			Check(!string.Join(";", stateWithoutSession.Headers.GetValues("Content-Security-Policy")).Contains("'nonce-"), "API responses carry no style nonce");
			using HttpResponseMessage unauthorized = await client.GetAsync("/api/state");
			Check(unauthorized.StatusCode == HttpStatusCode.Unauthorized, "unauthorized state rejected");
			using HttpRequestMessage badHost = new HttpRequestMessage(HttpMethod.Get, "/");
			badHost.Headers.Host = "evil.invalid";
			using HttpResponseMessage hostReply = await client.SendAsync(badHost);
			Check(hostReply.StatusCode == HttpStatusCode.Forbidden, "DNS rebinding Host rejected");
			using HttpRequestMessage alien = new HttpRequestMessage(HttpMethod.Get, "/api/state");
			alien.Headers.Add("Origin", "https://evil.invalid");
			using HttpResponseMessage alienReply = await client.SendAsync(alien);
			Check(alienReply.StatusCode == HttpStatusCode.Forbidden, "cross-origin request rejected");
			client.DefaultRequestHeaders.Add("Origin", host.Address);
			using HttpResponseMessage wrongBootstrap = await client.PostAsync("/api/session/bootstrap", Body(new BootstrapRequest("forged"), CakeJsonContext.Default.BootstrapRequest));
			Check(wrongBootstrap.StatusCode == HttpStatusCode.Unauthorized, "bootstrap key enforced");
			string key = host.BrowserUrl.Split("#key=")[1];
			using HttpResponseMessage bootstrap = await client.PostAsync("/api/session/bootstrap", Body(new BootstrapRequest(key), CakeJsonContext.Default.BootstrapRequest));
			Check(bootstrap.IsSuccessStatusCode, "bootstrap exchange");
			Check(bootstrap.Headers.GetValues("Set-Cookie").All((string x) => x.Contains("httponly", StringComparison.OrdinalIgnoreCase) && x.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase)), "strict HttpOnly browser cookie");
			string csrf = JsonNode.Parse(await bootstrap.Content.ReadAsStringAsync())["csrf"].GetValue<string>();
			using HttpClient repeatBrowser = new HttpClient(new HttpClientHandler
			{
				UseProxy = false,
				CookieContainer = new CookieContainer()
			})
			{
				BaseAddress = new Uri(host.Address)
			};
			repeatBrowser.DefaultRequestHeaders.Add("Origin", host.Address);
			using HttpResponseMessage repeat = await repeatBrowser.PostAsync("/api/session/bootstrap", Body(new BootstrapRequest(key), CakeJsonContext.Default.BootstrapRequest));
			Check(repeat.IsSuccessStatusCode, "launch key remains valid after browser reopen");
			using HttpResponseMessage repeatSession = await repeatBrowser.GetAsync("/api/session");
			Check(repeatSession.IsSuccessStatusCode, "reopened browser receives a new session");
			using HttpResponseMessage missingCsrf = await client.PostAsync("/api/login", Body(new LoginRequest("test@example.invalid", "test-password"), CakeJsonContext.Default.LoginRequest));
			Check(missingCsrf.StatusCode == HttpStatusCode.Forbidden, "CSRF required");
			client.DefaultRequestHeaders.Add("X-Cake-CSRF", csrf);
			using HttpResponseMessage savedCsrf = await client.GetAsync("/api/session");
			Check(savedCsrf.IsSuccessStatusCode, "page reload recovers session");
			using HttpResponseMessage login = await client.PostAsync("/api/login", Body(new LoginRequest("test@example.invalid", "test-password"), CakeJsonContext.Default.LoginRequest));
			Check(login.IsSuccessStatusCode, "HTTP login flow");
			string selection = app.Snapshot().Servers[0].Key;
			using HttpResponseMessage injected = await client.PostAsync("/api/servers/select", Body(new JsonObject
			{
				["key"] = selection,
				["gameId"] = "4681661234761148225",
				["target"] = "example.invalid:1234"
			}, CakeJsonContext.Default.JsonObject));
			Check(injected.StatusCode == HttpStatusCode.BadRequest && app.Snapshot().SelectedServer == null, "hidden advanced fields rejected, not ignored");
			using HttpResponseMessage injectedEmpty = await client.PostAsync("/api/proxy/start", Body(new JsonObject { ["gameId"] = "4681661234761148225" }, CakeJsonContext.Default.JsonObject));
			Check(injectedEmpty.StatusCode == HttpStatusCode.BadRequest, "unknown fields rejected on empty commands");
			using HttpResponseMessage form = await client.PostAsync("/api/servers/select", new FormUrlEncodedContent(new Dictionary<string, string> { ["key"] = selection }));
			Check(form.StatusCode == HttpStatusCode.UnsupportedMediaType, "form submissions rejected");
			using HttpResponseMessage oversized = await client.PostAsync("/api/login", new StringContent("{\"email\":\"" + new string('x', 17000) + "\"}", Encoding.UTF8, "application/json"));
			Check(oversized.StatusCode == HttpStatusCode.RequestEntityTooLarge, "request body bounded");
			using HttpResponseMessage selected = await client.PostAsync("/api/servers/select", Body(new SelectionRequest(selection), CakeJsonContext.Default.SelectionRequest));
			Check(selected.IsSuccessStatusCode && app.Snapshot().Roles.Length == 1, "HTTP select auto-fills internal server context");
			using HttpResponseMessage modsOutsideMode = await client.PostAsync("/api/native/mods/add", Body(new EmptyRequest(), CakeJsonContext.Default.EmptyRequest));
			Check(modsOutsideMode.StatusCode == HttpStatusCode.Conflict, "mod picker is limited to white-client mode");
			using HttpResponseMessage nativeMode = await client.PostAsync("/api/proxy/mode", Body(new ProxyModeRequest("native-launch"), CakeJsonContext.Default.ProxyModeRequest));
			Check(nativeMode.IsSuccessStatusCode && app.Snapshot().ProxyMode == "native-launch", "HTTP selects white-client mode");
			using HttpResponseMessage modsAdd = await client.PostAsync("/api/native/mods/add", Body(new EmptyRequest(), CakeJsonContext.Default.EmptyRequest));
			Check(modsAdd.IsSuccessStatusCode, "HTTP mod picker route");
			using HttpResponseMessage modsRemove = await client.PostAsync("/api/native/mods/remove", Body(new SelectionRequest("..\\x.jar"), CakeJsonContext.Default.SelectionRequest));
			Check(modsRemove.StatusCode == HttpStatusCode.BadRequest, "HTTP mod removal rejects unsafe keys");
			await DependencyRoutesScenario(client, app);
			using HttpResponseMessage state = await client.GetAsync("/api/state");
			string text3 = await state.Content.ReadAsStringAsync();
			Check(!text3.Contains("test-password") && !text3.Contains("fake-platform-token") && !text3.Contains("4681661234761148225") && !text3.Contains("secret-host.internal"), "browser response omits internal values and credentials");
			using HttpResponseMessage traversal = await client.GetAsync("/assets/not-a-file.js");
			Check(traversal.StatusCode == HttpStatusCode.NotFound, "unknown assets cannot read local files");
			await app.Shutdown();
			Check(app.Snapshot().ShuttingDown && !app.Snapshot().Authenticated, "shutdown clears memory state");
			await MustFail(() => app.Login(new LoginRequest("test@example.invalid", "test-password")), 409);
		}
		finally
		{
			if (app != null)
			{
				await app.DisposeAsync();
			}
		}
	}

	private static async Task DependencyRoutesScenario(HttpClient client, WebGuiApplication app)
	{
		Check(JsonSerializer.Serialize(app.Snapshot(), CakeJsonContext.Default.WebState).Contains("\"nativeDependenciesPath\"", StringComparison.Ordinal), "dependency folder is published to the page");
		using HttpResponseMessage invalidDirectory = await client.PostAsync("/api/native/dependencies/choose-directory", Body(new SelectionRequest("relative-folder"), CakeJsonContext.Default.SelectionRequest));
		Check(invalidDirectory.StatusCode == HttpStatusCode.BadRequest, "frontend directory route rejects relative paths");
		using HttpResponseMessage emptyDirectory = await client.PostAsync("/api/native/dependencies/choose-directory", Body(new SelectionRequest(""), CakeJsonContext.Default.SelectionRequest));
		Check(emptyDirectory.StatusCode == HttpStatusCode.BadRequest, "frontend directory route rejects empty paths without native dialogs");
		using HttpResponseMessage cloud = await client.PostAsync("/api/native/dependencies/cloud", Body(new EmptyRequest(), CakeJsonContext.Default.EmptyRequest));
		Check(cloud.StatusCode == HttpStatusCode.Conflict, "cloud dependency download requires a logged-in platform session");
		using HttpRequestMessage upload = new HttpRequestMessage(HttpMethod.Post, "/api/native/dependencies/upload?name=bjd_depends.zip")
		{
			Content = new ByteArrayContent(Encoding.UTF8.GetBytes("zip"))
		};
		using HttpResponseMessage httpResponseMessage = await client.SendAsync(upload);
		HttpStatusCode statusCode = httpResponseMessage.StatusCode;
		bool condition = ((statusCode == HttpStatusCode.BadRequest || statusCode == HttpStatusCode.NotFound || statusCode == HttpStatusCode.UnsupportedMediaType) ? true : false);
		Check(condition, "manual dependency upload route was removed: " + (int)httpResponseMessage.StatusCode);
		string text = JsonSerializer.Serialize(app.Snapshot(), CakeJsonContext.Default.WebState);
		Check(!text.Contains("upload-", StringComparison.Ordinal) && !text.Contains("install-", StringComparison.Ordinal), "dependency staging paths never leak into browser state");
	}
}
