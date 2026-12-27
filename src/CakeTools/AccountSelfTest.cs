using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class AccountSelfTest
{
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

	private sealed class Flow : IChannelLoginFlow, IAsyncDisposable
	{
		internal static int Begins;

		public Task<ChannelLoginStep> Begin(string provider, string identifier, string password, CancellationToken ct)
		{
			Begins++;
			Check(provider != "phone" || password == "", "phone password must not be passed to API");
			return Task.FromResult(new ChannelLoginStep(null, new ChannelChallenge("sms", "测试验证码")));
		}

		public Task<ChannelLoginStep> Continue(string answer, CancellationToken ct)
		{
			return Task.FromResult(new ChannelLoginStep(new ChannelSession("private-sauth", "private-channel-user", "test", DateTimeOffset.UtcNow), null));
		}

		public Task<ChannelLoginStep> Refresh(CancellationToken ct)
		{
			return Begin("", "", "", ct);
		}

		public ValueTask DisposeAsync()
		{
			return ValueTask.CompletedTask;
		}
	}

	private sealed class Platform : IWebPlatform, IDisposable
	{
		internal int ChannelLogins;

		public Task<PlatformSession> Login(Settings settings, CancellationToken token)
		{
			throw new Exception("legacy login bypass");
		}

		public Task<PlatformSession> LoginChannel(ChannelSession session, CancellationToken token)
		{
			ChannelLogins++;
			return Task.FromResult(new PlatformSession("private-platform-user", "private-token", "private-aid", "private-sdk", new Uri("https://example.invalid"), new Uri("https://example.invalid"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UtcNow));
		}

		public Task<IReadOnlyList<NetworkGame>> ListGames(PlatformSession session, CancellationToken token)
		{
			return Task.FromResult((IReadOnlyList<NetworkGame>)Array.Empty<NetworkGame>());
		}

		public Task<NetworkGameAddress> Resolve(PlatformSession session, NetworkGame game, CancellationToken token)
		{
			throw new NotSupportedException();
		}

		public Task<IReadOnlyList<GameRole>> ListRoles(PlatformSession session, string gameId, CancellationToken token)
		{
			throw new NotSupportedException();
		}

		public Task<GameRole> CreateRole(PlatformSession session, string gameId, string name, CancellationToken token)
		{
			throw new NotSupportedException();
		}

		public MinecraftProxyIdentity Identity(PlatformSession session, GameAuthenticationProfile authentication, Action<string> progress)
		{
			throw new NotSupportedException();
		}

		public void Dispose()
		{
		}
	}

	private static void Check(bool value, string message)
	{
		if (!value)
		{
			throw new Exception("Accounts: " + message);
		}
	}

	internal static async Task Run()
	{
		MemoryAccountStore store = new MemoryAccountStore();
		Platform platform = new Platform();
		await using WebGuiApplication app = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), platform, new Credentials(), null, store, () => new Flow());
		string text = CookieAuth.Normalize("{\"sauth_json\":\"{\\\"sdkuid\\\":\\\"fixture-user\\\",\\\"sessionid\\\":\\\"fixture-session\\\",\\\"login_channel\\\":\\\"netease\\\"}\"}");
		Check(text.Contains("fixture-user") && !text.Contains("sauth_json"), "WPF cookie wrapper normalization");
		try
		{
			CookieAuth.Normalize("{}");
			throw new Exception("invalid cookie accepted");
		}
		catch (AuthFailure)
		{
		}
		await app.SetNetworkLogging(new NetworkLoggingRequest(Enabled: true));
		Check(app.Snapshot().NetworkLogging && NetworkLog.Enabled, "network logging can be enabled");
		await app.SetNetworkLogging(new NetworkLoggingRequest(Enabled: false));
		Check(!app.Snapshot().NetworkLogging && !NetworkLog.Enabled, "network logging defaults back to off");
		await app.BeginAuth(new AuthBeginRequest("phone", "13800000000", "", Remember: true, "账号一"));
		WebChallenge challenge = app.Snapshot().Challenge;
		Check(app.Snapshot().Busy == null && !app.Snapshot().Authenticated, "waiting challenge releases command gate");
		await app.ContinueAuth(new AuthContinueRequest(challenge.Key, "123456"));
		string first = app.Snapshot().ActiveAccountKey;
		Check(store.Load().Length == 1 && store.Load()[0].Login == null, "channel only vault persistence");
		await app.BeginAuth(new AuthBeginRequest("phone", "13900000000", "", Remember: false, "账号二"));
		await app.ContinueAuth(new AuthContinueRequest(app.Snapshot().Challenge.Key, "123456"));
		Check(store.Load().Length == 2 && store.Load().All((StoredAccount x) => x.Login == null), "remember scope isolated");
		await app.RenameAccount(new AccountRenameRequest(first, "改名"));
		await app.LoginAccount(new AccountLoginRequest(first));
		Check(!app.Snapshot().Authenticated && app.Snapshot().Challenge != null, "switch requires fresh SMS");
		await app.ContinueAuth(new AuthContinueRequest(app.Snapshot().Challenge.Key, "123456"));
		Check(app.Snapshot().AccountLabel == "改名", "opaque selection and rename preserve identity");
		await app.LoginAccount(new AccountLoginRequest(first));
		await app.ContinueAuth(new AuthContinueRequest(app.Snapshot().Challenge.Key, "123456"));
		Check(Flow.Begins == 4 && platform.ChannelLogins == 4, "same-account activation refreshes channel and platform");
		await using (WebGuiApplication restarted = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), new Platform(), new Credentials(), null, store, () => new Flow()))
		{
			Check(!restarted.Snapshot().Authenticated, "restart is unauthenticated");
			await restarted.LoginAccount(new AccountLoginRequest(restarted.Snapshot().Accounts[0].Key));
			Check(restarted.Snapshot().Challenge != null && !restarted.Snapshot().Authenticated, "restart requires fresh SMS");
		}
		string text2 = JsonSerializer.Serialize(app.Snapshot(), CakeJsonContext.Default.WebState);
		Check(!text2.Contains("private-") && !text2.Contains("13800000000"), "safe browser DTOs");
		await app.BeginAuth(new AuthBeginRequest("", "", "", Remember: false, "", first));
		await app.ContinueAuth(new AuthContinueRequest(app.Snapshot().Challenge.Key, "123456"));
		Check(app.Snapshot().Accounts.Length == 2 && app.Snapshot().ActiveAccountKey == first, "reverification preserves opaque account identity");
		await app.ForgetAccount(first);
		Check(store.Load().All((StoredAccount x) => x.Login == null), "forget only selected credentials");
		await app.DeleteAccount(first);
		Check(!app.Snapshot().Authenticated && app.Snapshot().Accounts.Length == 1, "delete active account clears session");
		await app.BeginAuth(new AuthBeginRequest("phone", "13800000000"));
		string stale = app.Snapshot().Challenge.Key;
		await app.CancelAuth();
		try
		{
			await app.ContinueAuth(new AuthContinueRequest(stale, "123456"));
			throw new Exception("stale challenge accepted");
		}
		catch (WebGuiFailure)
		{
		}
		MemoryAccountStore passwords = new MemoryAccountStore();
		await using (WebGuiApplication restarted = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), new Platform(), new Credentials(), null, passwords, () => new Flow()))
		{
			await restarted.BeginAuth(new AuthBeginRequest("email", "test@example.invalid", "fixture-password", Remember: true));
			await restarted.ContinueAuth(new AuthContinueRequest(restarted.Snapshot().Challenge.Key, "123456"));
			AccountOption accountOption = restarted.Snapshot().Accounts.Single();
			Check(accountOption.HasSavedLogin && accountOption.CanLogin && passwords.Load()[0].Login?.Password == "fixture-password", "password persistence");
			await restarted.ForgetAccount(accountOption.Key);
			Check(!restarted.Snapshot().Accounts.Single().CanLogin && passwords.Load()[0].Login == null, "forget clears disk and memory");
			await restarted.BeginAuth(new AuthBeginRequest("email", "test@example.invalid", "fixture-password"));
			await restarted.ContinueAuth(new AuthContinueRequest(restarted.Snapshot().Challenge.Key, "123456"));
			Check(restarted.Snapshot().Accounts.Single().CanLogin && !restarted.Snapshot().Accounts.Single().HasSavedLogin, "optional memory password");
		}
		await using (WebGuiApplication webGuiApplication = new WebGuiApplication(new WebGuiLaunchOptions("standalone"), new Platform(), new Credentials(), null, passwords, () => new Flow()))
		{
			Check(!webGuiApplication.Snapshot().Authenticated && !webGuiApplication.Snapshot().Accounts.Single().CanLogin, "memory password lost on restart");
		}
		Check(ServerArtworkDownload.IsPublic(IPAddress.Parse("8.8.8.8")), "public artwork address");
		string[] array = new string[6] { "127.0.0.1", "10.1.2.3", "169.254.169.254", "::1", "::ffff:192.168.1.1", "2002:7f00:1::" };
		foreach (string text3 in array)
		{
			Check(!ServerArtworkDownload.IsPublic(IPAddress.Parse(text3)), "reject private artwork " + text3);
		}
		Check(ServerArtworkDownload.Validate("<svg/>"u8.ToArray()) == null, "reject active image format");
		string text4 = Path.Combine(Path.GetTempPath(), "CakeTools-vault-test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text4);
		try
		{
			string path = Path.Combine(text4, "test.dpapi");
			WindowsAccountStore windowsAccountStore = new WindowsAccountStore(path);
			windowsAccountStore.Save(store.Load());
			Check(windowsAccountStore.Load().Length == 1, "DPAPI round trip");
			LegacyAccountVault value = new LegacyAccountVault(1, new LegacyStoredAccount[2]
			{
				new LegacyStoredAccount("email-id", "email", "email", "test@example.invalid", new Settings(0, "test@example.invalid", "fixture-password", ""), new Dictionary<string, string>()),
				new LegacyStoredAccount("old-id", "old", "4399", "fixture-user", new Settings(1, "", "", "fixture-sauth"), new Dictionary<string, string>())
			});
			File.WriteAllBytes(path, ConfigStore.Transform(JsonSerializer.SerializeToUtf8Bytes(value, CakeAccountJsonContext.Default.LegacyAccountVault), protect: true));
			StoredAccount[] array2 = windowsAccountStore.Load();
			Check(array2[0].Login?.Password == "fixture-password" && array2[1].Login == null, "v1 passwords migrate; sauth discarded");
			byte[] array3 = ConfigStore.Transform(File.ReadAllBytes(path), protect: false);
			try
			{
				string text5 = Encoding.UTF8.GetString(array3);
				Check(text5.Contains("\"Version\":2") && !text5.Contains("fixture-sauth"), "encrypted v2 migration removes session");
			}
			finally
			{
				CryptographicOperations.ZeroMemory(array3);
			}
			File.WriteAllBytes(path, new byte[4] { 0, 1, 2, 3 });
			try
			{
				windowsAccountStore.Load();
				throw new Exception("corrupt vault accepted");
			}
			catch (CryptographicException)
			{
			}
		}
		finally
		{
			Directory.Delete(text4, recursive: true);
		}
	}
}
