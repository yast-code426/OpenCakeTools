using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProxy;

namespace CakeTools;

internal sealed class WebGuiApplication : IAsyncDisposable
{
	private sealed record ServerReadiness(NetworkGameAddress Address, GameAuthenticationProfile Authentication);

	private sealed class ProxyInstance
	{
		internal readonly string Key = Guid.NewGuid().ToString("N");

		internal readonly DateTimeOffset Started = DateTimeOffset.UtcNow;

		internal readonly string Mode;

		internal readonly string Server;

		internal readonly string? Role;

		internal readonly int Port;

		internal int? InternalPort;

		internal IWebProxy? Proxy;

		internal IGameProcessBridge? Bridge;

		internal NativeLaunchHandle? Process;

		internal int LaunchedPid;

		internal bool Stopping;

		public ProxyInstance(string mode, string server, string? role, int port)
		{
			Mode = mode;
			Server = server;
			Role = role;
			Port = port;
			base._002Ector();
		}

		internal ProxyInstanceOption Option()
		{
			return new ProxyInstanceOption(Key, Mode, Server, Role, "127.0.0.1", Port, InternalPort, (LaunchedPid > 0) ? new int?(LaunchedPid) : Process?.ProcessId, Started, Stopping ? "stopping" : "running");
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass75_0
	{
		public IGameProcessBridge forwarding;

		public WebGuiApplication _003C_003E4__this;

		internal IGameProcessBridge _003C_002Ector_003Eb__1()
		{
			return forwarding ?? new PackageForwardingBridge();
		}

		internal IWebProxy _003C_002Ector_003Eb__5(ProxyTarget target, Func<MinecraftProxyIdentity?> identity, Action<string> progress)
		{
			return new WebProxy(target, identity, progress, new _003C_003Ec__DisplayClass75_1
			{
				CS_0024_003C_003E8__locals1 = this,
				generation = _003C_003E4__this.proxyGeneration
			}._003C_002Ector_003Eb__6);
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass75_1
	{
		public int generation;

		public _003C_003Ec__DisplayClass75_0 CS_0024_003C_003E8__locals1;

		internal void _003C_002Ector_003Eb__6(ConnectionDiagnostic diagnostic)
		{
			CS_0024_003C_003E8__locals1._003C_003E4__this.ReceiveDiagnostic(generation, diagnostic);
		}
	}

	private readonly Func<Uri, CancellationToken, Task<ServerArtwork?>> artworkDownload;

	private readonly SemaphoreSlim imageDownloads = new SemaphoreSlim(2, 2);

	private readonly Dictionary<string, ServerArtwork?> imageCache = new Dictionary<string, ServerArtwork>(StringComparer.Ordinal);

	private PlatformSession? imageOwner;

	private IReadOnlyDictionary<string, NetworkGame> imageCatalog = new Dictionary<string, NetworkGame>();

	private readonly IAccountStore accountStore;

	private readonly ISessionTokenStore sessionTokens;

	private readonly Func<IChannelLoginFlow> channelFactory;

	private readonly Dictionary<string, StoredAccount> accounts = new Dictionary<string, StoredAccount>(StringComparer.Ordinal);

	private readonly Dictionary<string, AccountCredential> memoryLogins = new Dictionary<string, AccountCredential>(StringComparer.Ordinal);

	private string? activeAccountKey;

	private bool accountStoreFailed;

	private IChannelLoginFlow? channelFlow;

	private AuthBeginRequest? pendingLogin;

	private DateTimeOffset challengeDeadline;

	private readonly WebGuiLaunchOptions options;

	private readonly IWebPlatform platform;

	private readonly IWebCredentials credentials;

	private readonly Func<string, CancellationToken, Task<YggdrasilOptions>> authenticationOptions;

	private readonly bool updateServiceEnabled;

	private readonly ShieldRuntime? shield;

	private readonly Func<string, ShieldPayloads>? shieldPayloads;

	private readonly Func<ProxyTarget, Func<MinecraftProxyIdentity?>, Action<string>, IWebProxy> proxyFactory;

	private readonly SemaphoreSlim commands = new SemaphoreSlim(1, 1);

	private readonly object sync = new object();

	private readonly CancellationTokenSource lifetime = new CancellationTokenSource();

	private readonly Dictionary<string, NetworkGame> games = new Dictionary<string, NetworkGame>(StringComparer.Ordinal);

	private readonly Dictionary<string, ServerReadiness?> readiness = new Dictionary<string, ServerReadiness>(StringComparer.Ordinal);

	private readonly Dictionary<string, GameRole> roles = new Dictionary<string, GameRole>(StringComparer.Ordinal);

	private readonly Dictionary<string, int> launchers = new Dictionary<string, int>(StringComparer.Ordinal);

	private readonly Queue<StatusEvent> events = new Queue<StatusEvent>();

	private WebState state;

	private Settings? saved;

	private PlatformSession? session;

	private NetworkGameAddress? selected;

	private GameAuthenticationProfile? selectedAuthentication;

	private IWebProxy? proxy;

	private readonly IGameProcessBridge forwarding;

	private LauncherBackedSession? launcherSession;

	private NativeLaunchHandle? nativeLaunch;

	private readonly NativeModLibrary modLibrary;

	private readonly INativeFilePicker filePicker;

	private int pickingMods;

	private LauncherBridgeClient? armedBridge;

	private CancellationTokenSource? operation;

	private UpdateManifest? updateManifest;

	private long sequence;

	private int proxyGeneration;

	private bool disposed;

	private int legacyPort = 25565;

	private DateTimeOffset legacyStarted = DateTimeOffset.UtcNow;

	private readonly Func<CancellationToken, Task<ForwardingPreset[]>> forwardingCatalog;

	private readonly Dictionary<string, ForwardingPreset> forwardingPresets = new Dictionary<string, ForwardingPreset>(StringComparer.Ordinal);

	private readonly Dictionary<string, ProxyInstance> instances = new Dictionary<string, ProxyInstance>(StringComparer.Ordinal);

	private readonly Func<IGameProcessBridge> forwardingFactory;

	private readonly bool customProxyFactory;

	private int dependencyRescan;

	private BedrockProxyManager? peProxyManager;

	private PeGameLaunch? peGameLaunch;

	private PeSettings peSettings = PeSettings.Default;

	private string editionMode = "java";

	internal async Task<ServerArtwork?> Artwork(string key, CancellationToken token)
	{
		PlatformSession account;
		NetworkGame game;
		lock (sync)
		{
			account = session;
			if (account == null || account != imageOwner || !imageCatalog.TryGetValue(key, out game))
			{
				return null;
			}
			if (imageCache.TryGetValue(key, out ServerArtwork value))
			{
				return value;
			}
		}
		if (!(await imageDownloads.WaitAsync(0, token)))
		{
			return null;
		}
		ServerArtwork image = null;
		try
		{
			using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.Token);
			deadline.CancelAfter(TimeSpan.FromSeconds(12.0));
			Uri uri = await platform.Artwork(account, game, deadline.Token);
			if (uri != null)
			{
				image = await artworkDownload(uri, deadline.Token);
			}
		}
		catch (Exception ex) when (!(ex is OutOfMemoryException))
		{
		}
		finally
		{
			imageDownloads.Release();
		}
		lock (sync)
		{
			if (account != session || !imageCatalog.ContainsKey(key))
			{
				return null;
			}
			if (imageCache.Count >= 64)
			{
				imageCache.Remove(imageCache.Keys.First());
			}
			imageCache[key] = image;
		}
		return image;
	}

	private void InitializeAccounts()
	{
		try
		{
			StoredAccount[] array = accountStore.Load();
			foreach (StoredAccount value in array)
			{
				accounts.Add(NewKey(), value);
			}
			if (accounts.Count == 0 && saved != null)
			{
				StoredAccount storedAccount = new StoredAccount(Guid.NewGuid().ToString("N"), "已保存的账号", (saved.Mode == 0) ? "email" : "legacy", saved.Email, (saved.Mode == 0 && saved.Password.Length > 0) ? new AccountCredential(saved.Password) : null, new Dictionary<string, string>());
				accountStore.Save(new StoredAccount[1] { storedAccount });
				if (JsonSerializer.Serialize(accountStore.Load().Single(), CakeJsonContext.Default.StoredAccount) != JsonSerializer.Serialize(storedAccount, CakeJsonContext.Default.StoredAccount))
				{
					throw new InvalidDataException();
				}
				accounts.Add(NewKey(), storedAccount);
				if (accountStore is WindowsAccountStore)
				{
					credentials.Delete();
					saved = null;
					UpdateSaved();
				}
			}
			PublishAccounts();
			UpdateSaved();
		}
		catch
		{
			accountStoreFailed = true;
			Note("账号仓库无法读取，已禁止覆盖。请保留本机账号文件并检查 Windows 用户与文件权限。", "error");
		}
	}

	private static string MaskIdentifier(string identifier)
	{
		int num = identifier.IndexOf('@');
		if (num > 0)
		{
			return identifier.Substring(0, 1) + "***" + identifier.Substring(num);
		}
		if (identifier.Length <= 4)
		{
			return "***";
		}
		return identifier.Substring(0, 2) + "***" + identifier.Substring(identifier.Length - 2);
	}

	private void PublishAccounts()
	{
		Update((WebState s) => s with
		{
			Accounts = accounts.Select<KeyValuePair<string, StoredAccount>, AccountOption>((KeyValuePair<string, StoredAccount> x) => new AccountOption(x.Key, x.Value.Name, x.Value.Provider, MaskIdentifier(x.Value.Identifier), x.Value.Login != null)
			{
				CanLogin = (x.Value.Provider == "phone" || x.Value.Login != null || memoryLogins.ContainsKey(x.Key))
			}).ToArray(),
			ActiveAccountKey = activeAccountKey
		});
	}

	private void PersistAccounts(Dictionary<string, StoredAccount> next)
	{
		if (accountStoreFailed)
		{
			throw new WebGuiFailure("账号仓库无法读取，不能覆盖现有数据。", 409);
		}
		accountStore.Save(next.Values.ToArray());
		accounts.Clear();
		foreach (KeyValuePair<string, StoredAccount> item in next)
		{
			accounts.Add(item.Key, item.Value);
		}
		PublishAccounts();
		UpdateSaved();
	}

	private StoredAccount RequireAccount(string key)
	{
		if (key == null || !accounts.TryGetValue(key, out StoredAccount value))
		{
			throw new WebGuiFailure("账号选项已失效，请重新选择。", 409);
		}
		return value;
	}

	private static string AccountName(string value, string fallback)
	{
		string text = value.Trim();
		if (text.Length == 0)
		{
			text = fallback;
		}
		int length = text.Length;
		bool flag = ((length < 1 || length > 40) ? true : false);
		if (flag || text.Any(char.IsControl))
		{
			throw new WebGuiFailure("账号名称需为 1–40 个可见字符。");
		}
		return text;
	}

	private async Task ClearChallenge()
	{
		IChannelLoginFlow channelLoginFlow = channelFlow;
		channelFlow = null;
		pendingLogin = null;
		Update((WebState s) => s with
		{
			Challenge = null
		});
		if (channelLoginFlow != null)
		{
			await channelLoginFlow.DisposeAsync();
		}
	}

	internal Task BeginAuth(AuthBeginRequest request)
	{
		return Command("登录账号", async delegate(CancellationToken token)
		{
			Standalone();
			NotRunning();
			await BeginAuthCore(request, token);
		});
	}

	private async Task BeginAuthCore(AuthBeginRequest request, CancellationToken token)
	{
		if (accountStoreFailed)
		{
			throw new WebGuiFailure("账号仓库无法读取，不能添加账号。", 409);
		}
		if (request.AccountKey != null)
		{
			StoredAccount storedAccount = RequireAccount(request.AccountKey);
			request = request with
			{
				Provider = ((storedAccount.Provider == "legacy") ? request.Provider : storedAccount.Provider),
				Identifier = ((storedAccount.Provider == "legacy") ? request.Identifier : storedAccount.Identifier),
				Name = storedAccount.Name
			};
		}
		bool flag;
		switch (request.Provider)
		{
		case "email":
		case "4399":
		case "phone":
		case "cookie":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag || request.Identifier.Length > 254 || request.Identifier.Any(char.IsControl) || request.Password.Length > ((request.Provider == "cookie") ? 16384 : 1024))
		{
			throw new WebGuiFailure("请检查登录渠道和账号信息。");
		}
		if (request.Provider == "cookie")
		{
			await ApplyCookieLogin(request with
			{
				Identifier = "cookie"
			}, token);
			return;
		}
		int length = request.Identifier.Length;
		if ((length < 1 || length > 254) ? true : false)
		{
			throw new WebGuiFailure("请检查登录渠道和账号信息。");
		}
		AccountName(request.Name, "新账号");
		await ClearChallenge();
		session = null;
		activeAccountKey = null;
		ClearSelection();
		games.Clear();
		Update((WebState s) => s with
		{
			Authenticated = false,
			AccountLabel = null,
			Servers = Array.Empty<ServerOption>()
		});
		PublishAccounts();
		pendingLogin = request with
		{
			Identifier = request.Identifier.Trim()
		};
		channelFlow = channelFactory();
		challengeDeadline = DateTimeOffset.UtcNow.AddMinutes(5.0);
		try
		{
			await ApplyChannelStep(await channelFlow.Begin(request.Provider, request.Identifier.Trim(), (request.Provider == "phone") ? "" : request.Password, token), token);
		}
		catch
		{
			await ClearChallenge();
			throw;
		}
	}

	private async Task ApplyCookieLogin(AuthBeginRequest request, CancellationToken token)
	{
		string sauth = CookieAuth.Normalize(request.Password);
		await ClearChallenge();
		session = null;
		activeAccountKey = null;
		ClearSelection();
		games.Clear();
		Update((WebState s) => s with
		{
			Authenticated = false,
			AccountLabel = null,
			Servers = Array.Empty<ServerOption>()
		});
		PlatformSession authenticated = await platform.Login(new Settings(1, "", "", sauth), token);
		token.ThrowIfCancellationRequested();
		string text = request.AccountKey ?? accounts.FirstOrDefault<KeyValuePair<string, StoredAccount>>((KeyValuePair<string, StoredAccount> x) => x.Value.Provider == "cookie" && x.Value.Identifier == "cookie").Key ?? NewKey();
		accounts.TryGetValue(text, out StoredAccount value);
		AccountCredential accountCredential = new AccountCredential(sauth);
		StoredAccount value2 = new StoredAccount(value?.Id ?? Guid.NewGuid().ToString("N"), AccountName(request.Name, value?.Name ?? "Cookie 账号"), "cookie", "cookie", request.Remember ? accountCredential : null, value?.RolePreferences ?? new Dictionary<string, string>());
		Dictionary<string, StoredAccount> next = new Dictionary<string, StoredAccount>(accounts, StringComparer.Ordinal) { [text] = value2 };
		PersistAccounts(next);
		if (request.Remember)
		{
			memoryLogins.Remove(text);
		}
		else
		{
			memoryLogins[text] = accountCredential;
		}
		await ActivateAccount(text, authenticated, token);
	}

	private void RequireChallenge(string key)
	{
		if (channelFlow == null || pendingLogin == null || Snapshot().Challenge?.Key != key || DateTimeOffset.UtcNow >= challengeDeadline)
		{
			throw new WebGuiFailure("验证已过期或已取消，请重新登录。", 409);
		}
	}

	internal Task ContinueAuth(AuthContinueRequest request)
	{
		return Command("登录账号", async delegate(CancellationToken token)
		{
			try
			{
				RequireChallenge(request.Key);
				if (request.Answer.Length > 2048 || request.Answer.Any(char.IsControl))
				{
					throw new WebGuiFailure("验证码格式无效。");
				}
				ChannelLoginStep step = await channelFlow.Continue(request.Answer, token);
				await ApplyChannelStep(step, token);
			}
			catch
			{
				await ClearChallenge();
				throw;
			}
		});
	}

	internal Task RefreshAuth(string key)
	{
		return Command("登录账号", async delegate(CancellationToken token)
		{
			try
			{
				RequireChallenge(key);
				ChannelLoginStep step = await channelFlow.Refresh(token);
				await ApplyChannelStep(step, token);
			}
			catch
			{
				await ClearChallenge();
				throw;
			}
		});
	}

	internal Task CancelAuth()
	{
		return Command("取消验证", (CancellationToken _) => ClearChallenge(), cancelPending: true);
	}

	private async Task ApplyChannelStep(ChannelLoginStep step, CancellationToken token)
	{
		if (step.Session == null)
		{
			ChannelChallenge challenge = step.Challenge ?? throw new AuthFailure("渠道未提供验证步骤。");
			Update((WebState s) => s with
			{
				Challenge = new WebChallenge(NewKey(), challenge.Kind, challenge.Message, challenge.ImageDataUrl, challenge.Destination, challenge.Content, challenge.VerificationUrl)
			});
			Note("请完成账号验证，等待验证期间可以取消。");
			return;
		}
		AuthBeginRequest request = pendingLogin;
		PlatformSession authenticated = await platform.LoginChannel(step.Session, token);
		token.ThrowIfCancellationRequested();
		AccountCredential accountCredential = ((request.Provider != "phone" && request.Password.Length > 0) ? new AccountCredential(request.Password) : null);
		string key = request.AccountKey ?? accounts.FirstOrDefault<KeyValuePair<string, StoredAccount>>((KeyValuePair<string, StoredAccount> x) => x.Value.Provider == request.Provider && x.Value.Identifier == request.Identifier).Key ?? NewKey();
		accounts.TryGetValue(key, out StoredAccount value);
		StoredAccount account = new StoredAccount(value?.Id ?? Guid.NewGuid().ToString("N"), AccountName(request.Name, value?.Name ?? MaskIdentifier(request.Identifier)), request.Provider, request.Identifier, request.Remember ? accountCredential : null, value?.RolePreferences ?? new Dictionary<string, string>());
		Dictionary<string, StoredAccount> next = new Dictionary<string, StoredAccount>(accounts, StringComparer.Ordinal) { [key] = account };
		PersistAccounts(next);
		if (accountCredential != null)
		{
			memoryLogins[key] = accountCredential;
		}
		else
		{
			memoryLogins.Remove(key);
		}
		await ClearChallenge();
		await ActivateAccount(key, authenticated, token);
		if (account.Provider == "phone")
		{
			SaveSessionToken(account.Id, authenticated);
		}
	}

	private async Task ActivateAccount(string key, PlatformSession authenticated, CancellationToken token)
	{
		session = authenticated;
		activeAccountKey = key;
		ClearSelection();
		games.Clear();
		Update((WebState s) => s with
		{
			Authenticated = true,
			AccountLabel = accounts[key].Name,
			Servers = Array.Empty<ServerOption>(),
			Phase = "idle",
			Diagnostics = Array.Empty<WebDiagnostic>()
		});
		PublishAccounts();
		try
		{
			await LoadGames(token);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch
		{
			Note("账号已登录，但服务器列表暂时无法读取，请刷新重试。", "error");
		}
	}

	internal Task LoginAccount(AccountLoginRequest request)
	{
		return Command("登录账号", async delegate(CancellationToken token)
		{
			Standalone();
			StoredAccount account = RequireAccount(request.Key);
			if (proxy != null && !request.StopProxy)
			{
				throw new WebGuiFailure("切换账号前需要确认停止代理。", 409);
			}
			AccountCredential login = memoryLogins.GetValueOrDefault(request.Key) ?? account.Login;
			if (account.Provider != "phone" && login == null)
			{
				throw new WebGuiFailure("此账号需要重新验证登录。", 409);
			}
			if (proxy != null)
			{
				await StopProxyCore();
			}
			bool flag = account.Provider == "phone";
			if (flag)
			{
				flag = await TryCachedSession(request.Key, account, token);
			}
			if (!flag)
			{
				await BeginAuthCore(new AuthBeginRequest(account.Provider, account.Identifier, login?.Password ?? "", account.Login != null, account.Name, request.Key), token);
			}
		});
	}

	private async Task<bool> TryCachedSession(string key, StoredAccount account, CancellationToken token)
	{
		CachedSession cachedSession;
		try
		{
			cachedSession = sessionTokens.Load(account.Id);
		}
		catch
		{
			return false;
		}
		if (cachedSession == null)
		{
			return false;
		}
		try
		{
			PlatformSession platformSession = await platform.LoginWithToken(cachedSession, token);
			if (platformSession == null)
			{
				sessionTokens.Remove(account.Id);
				Note("登录令牌已失效，需要重新验证。");
				return false;
			}
			await ActivateAccount(key, platformSession, token);
			return true;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			try
			{
				sessionTokens.Remove(account.Id);
			}
			catch
			{
			}
			Note("令牌登录失败，需要重新验证：" + ex2.Message, "error");
			return false;
		}
	}

	private void SaveSessionToken(string accountId, PlatformSession authenticated)
	{
		try
		{
			sessionTokens.Save(accountId, new CachedSession(authenticated.UserId, authenticated.Token, authenticated.Aid, authenticated.SdkUserId, authenticated.ChannelSauth, DateTimeOffset.UtcNow));
		}
		catch (Exception ex)
		{
			Note("登录令牌保存失败：" + ex.Message, "error");
		}
	}

	internal Task RenameAccount(AccountRenameRequest request)
	{
		return Command("重命名账号", delegate
		{
			Standalone();
			StoredAccount storedAccount = RequireAccount(request.Key);
			StoredAccount renamed = storedAccount with
			{
				Name = AccountName(request.Name, storedAccount.Name)
			};
			Dictionary<string, StoredAccount> next = new Dictionary<string, StoredAccount>(accounts, StringComparer.Ordinal) { [request.Key] = renamed };
			PersistAccounts(next);
			if (activeAccountKey == request.Key)
			{
				Update((WebState s) => s with
				{
					AccountLabel = renamed.Name
				});
			}
			return Task.CompletedTask;
		});
	}

	internal Task ForgetAccount(string key)
	{
		return Command("忘记账号登录", async delegate
		{
			Standalone();
			StoredAccount storedAccount = RequireAccount(key);
			Dictionary<string, StoredAccount> next = new Dictionary<string, StoredAccount>(accounts, StringComparer.Ordinal) { [key] = storedAccount with
			{
				Login = null
			} };
			PersistAccounts(next);
			memoryLogins.Remove(key);
			PublishAccounts();
			try
			{
				sessionTokens.Remove(storedAccount.Id);
			}
			catch
			{
			}
			if (pendingLogin?.AccountKey == key)
			{
				await ClearChallenge();
			}
		});
	}

	internal Task DeleteAccount(string key)
	{
		return Command("删除账号", async delegate
		{
			Standalone();
			StoredAccount storedAccount = RequireAccount(key);
			try
			{
				sessionTokens.Remove(storedAccount.Id);
			}
			catch
			{
			}
			if (activeAccountKey == key)
			{
				NotRunning();
				await ClearChallenge();
			}
			if (pendingLogin?.AccountKey == key)
			{
				await ClearChallenge();
			}
			Dictionary<string, StoredAccount> dictionary = new Dictionary<string, StoredAccount>(accounts, StringComparer.Ordinal);
			dictionary.Remove(key);
			PersistAccounts(dictionary);
			memoryLogins.Remove(key);
			if (activeAccountKey == key)
			{
				session = null;
				activeAccountKey = null;
				ClearSelection();
				games.Clear();
				Update((WebState s) => s with
				{
					Authenticated = false,
					AccountLabel = null,
					Servers = Array.Empty<ServerOption>()
				});
			}
			PublishAccounts();
		});
	}

	private string RolePreferenceKey()
	{
		return LoggedIn().UserId + ":" + Selected().Game.Id;
	}

	private void SaveRolePreference()
	{
		if (activeAccountKey != null && !(session?.SelectedRole == null))
		{
			StoredAccount storedAccount = accounts[activeAccountKey];
			Dictionary<string, string> rolePreferences = new Dictionary<string, string>(storedAccount.RolePreferences) { [RolePreferenceKey()] = session.SelectedRole.EntityId };
			Dictionary<string, StoredAccount> next = new Dictionary<string, StoredAccount>(accounts, StringComparer.Ordinal) { [activeAccountKey] = storedAccount with
			{
				RolePreferences = rolePreferences
			} };
			PersistAccounts(next);
		}
	}

	internal WebGuiApplication(WebGuiLaunchOptions options, IWebPlatform? platform = null, IWebCredentials? credentials = null, Func<ProxyTarget, Func<MinecraftProxyIdentity?>, Action<string>, IWebProxy>? proxyFactory = null, IAccountStore? accountStore = null, Func<IChannelLoginFlow>? channelFactory = null, Func<Uri, CancellationToken, Task<ServerArtwork?>>? artworkDownload = null, Func<string, CancellationToken, Task<YggdrasilOptions>>? authenticationOptions = null, IGameProcessBridge? forwarding = null, Func<CancellationToken, Task<ForwardingPreset[]>>? forwardingCatalog = null, NativeModLibrary? modLibrary = null, INativeFilePicker? filePicker = null, Func<string, ShieldPayloads>? shieldPayloads = null, ISessionTokenStore? sessionTokenStore = null)
	{
		WebGuiApplication webGuiApplication = this;
		this.options = options;
		this.modLibrary = modLibrary ?? ((platform != null) ? new NativeModLibrary(Path.Combine(Path.GetTempPath(), "CakeTools", "test-mods", Guid.NewGuid().ToString("N"))) : new NativeModLibrary());
		INativeFilePicker nativeFilePicker = filePicker;
		if (nativeFilePicker == null)
		{
			if (platform == null)
			{
				INativeFilePicker nativeFilePicker2 = new WindowsNativeFilePicker();
				nativeFilePicker = nativeFilePicker2;
			}
			else
			{
				INativeFilePicker nativeFilePicker2 = new FixedFilePicker(() => Array.Empty<string>());
				nativeFilePicker = nativeFilePicker2;
			}
		}
		this.filePicker = nativeFilePicker;
		this.shieldPayloads = shieldPayloads;
		this.platform = platform ?? new WebPlatform();
		this.forwarding = forwarding ?? new PackageForwardingBridge();
		forwardingFactory = () => forwarding ?? new PackageForwardingBridge();
		customProxyFactory = proxyFactory != null;
		this.forwardingCatalog = forwardingCatalog ?? ((platform != null) ? ((Func<CancellationToken, Task<ForwardingPreset[]>>)((CancellationToken _) => Task.FromResult(Array.Empty<ForwardingPreset>()))) : new Func<CancellationToken, Task<ForwardingPreset[]>>(new RemoteConfigService().FetchForwardingPresets));
		updateServiceEnabled = platform == null;
		if (updateServiceEnabled)
		{
			shield = new ShieldRuntime(null, ReportHeartbeat);
		}
		this.credentials = credentials ?? new WindowsWebCredentials();
		IAccountStore obj = accountStore;
		if (obj == null)
		{
			if (credentials != null)
			{
				IAccountStore accountStore2 = new MemoryAccountStore();
				obj = accountStore2;
			}
			else
			{
				IAccountStore accountStore2 = new WindowsAccountStore();
				obj = accountStore2;
			}
		}
		this.accountStore = obj;
		ISessionTokenStore sessionTokenStore2 = sessionTokenStore;
		if (sessionTokenStore2 == null)
		{
			if (platform == null)
			{
				ISessionTokenStore sessionTokenStore3 = new WindowsSessionTokenStore();
				sessionTokenStore2 = sessionTokenStore3;
			}
			else
			{
				ISessionTokenStore sessionTokenStore3 = new MemorySessionTokenStore();
				sessionTokenStore2 = sessionTokenStore3;
			}
		}
		sessionTokens = sessionTokenStore2;
		this.channelFactory = channelFactory ?? ((Func<IChannelLoginFlow>)(() => new ChannelLoginFlow()));
		this.artworkDownload = artworkDownload ?? new Func<Uri, CancellationToken, Task<ServerArtwork>>(ServerArtworkDownload.Download);
		this.authenticationOptions = authenticationOptions ?? ((platform != null) ? ((Func<string, CancellationToken, Task<YggdrasilOptions>>)((string _, CancellationToken _) => Task.FromResult(new YggdrasilOptions("fixture-launcher", "fixture-channel", "fixture-salt")))) : new Func<string, CancellationToken, Task<YggdrasilOptions>>(new RemoteConfigService().FetchAuthenticationOptions));
		NetworkLog.Enabled = false;
		_003C_003Ec__DisplayClass75_0 CS_0024_003C_003E8__locals0;
		this.proxyFactory = proxyFactory ?? ((Func<ProxyTarget, Func<MinecraftProxyIdentity>, Action<string>, IWebProxy>)((ProxyTarget target, Func<MinecraftProxyIdentity?> identity, Action<string> progress) => new WebProxy(target, identity, progress, delegate(ConnectionDiagnostic diagnostic)
		{
			webGuiApplication.ReceiveDiagnostic(Unsafe.As<_003C_003Ec__DisplayClass75_0, int>(ref CS_0024_003C_003E8__locals0), diagnostic);
		})));
		state = new WebState(options.Mode, null, Authenticated: false, null, HasSavedLogin: false, null, Array.Empty<ServerOption>(), null, Array.Empty<RoleOption>(), null, Running: false, null, "idle", "准备就绪，登录后选择想去的服务器。", Array.Empty<StatusEvent>(), Array.Empty<LauncherOption>(), Armed: false, ShuttingDown: false)
		{
			CurrentVersion = UpdateInstaller.CurrentVersion,
			NativeDependenciesReady = (platform == null && NativeDependencies.IsInstalled)
		};
		if (platform == null)
		{
			try
			{
				state = state with
				{
					NativeDependenciesPath = (NativeDependencies.IsInstalled ? SafeInstallRoot() : (NativeGameLaunch.ProbeOfficialRuntimeDir() ?? SafeInstallRoot())),
					NativeDependenciesReady = (NativeDependencies.IsInstalled || NativeGameLaunch.ProbeOfficialRuntimeDir() != null)
				};
			}
			catch
			{
			}
		}
		if (options.Mode == "standalone")
		{
			try
			{
				saved = this.credentials.Load();
			}
			catch
			{
				Note("本机保存的登录无法读取，请重新登录。", "error");
			}
			UpdateSaved();
			InitializeAccounts();
			PublishNativeMods();
		}
	}

	internal WebState Snapshot()
	{
		lock (sync)
		{
			return state with
			{
				Events = events.ToArray(),
				ProxyInstances = instances.Values.Select((ProxyInstance i) => i.Option()).Concat((proxy == null) ? ((IEnumerable<ProxyInstanceOption>)Array.Empty<ProxyInstanceOption>()) : ((IEnumerable<ProxyInstanceOption>)new ProxyInstanceOption[1]
				{
					new ProxyInstanceOption("launcher-session", "launcher-session", "启动器会话", null, "127.0.0.1", legacyPort, null, null, legacyStarted, "running")
				})).ToArray()
			};
		}
	}

	private void Update(Func<WebState, WebState> change)
	{
		lock (sync)
		{
			state = change(state);
		}
	}

	private void Note(string message, string level = "info", string? phase = null)
	{
		lock (sync)
		{
			state = state with
			{
				Message = message,
				Phase = (phase ?? state.Phase)
			};
			events.Enqueue(new StatusEvent(++sequence, DateTimeOffset.UtcNow, level, message));
			while (events.Count > 80)
			{
				events.Dequeue();
			}
		}
	}

	private static string NewKey()
	{
		return Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
	}

	private void UpdateSaved()
	{
		Update((WebState s) => s with
		{
			HasSavedLogin = accounts.Values.Any((StoredAccount x) => x.Login != null),
			SavedEmail = null
		});
	}

	private void Standalone()
	{
		if (options.Mode != "standalone")
		{
			throw new WebGuiFailure("此操作不适用于当前启动方式。", 409);
		}
	}

	private PlatformSession LoggedIn()
	{
		Standalone();
		return session ?? throw new WebGuiFailure("请先登录账号。", 409);
	}

	private void NotRunning()
	{
		if (options.Mode != "standalone" && (proxy != null || forwarding.IsActive))
		{
			throw new WebGuiFailure("请先停止代理；包转发需完全退出 A 端后再更改连接。", 409);
		}
	}

	private NetworkGameAddress Selected()
	{
		return selected ?? throw new WebGuiFailure("请先从列表选择服务器。", 409);
	}

	private void ClearSelection()
	{
		selected = null;
		selectedAuthentication = null;
		roles.Clear();
		if (session != null)
		{
			session.SelectedRole = null;
		}
		Update((WebState s) => s with
		{
			SelectedServer = null,
			Roles = Array.Empty<RoleOption>(),
			SelectedRoleKey = null,
			ServerNotice = null
		});
	}

	private async Task Command(string name, Func<CancellationToken, Task> action, bool cancelPending = false)
	{
		if (cancelPending)
		{
			Cancel();
		}
		if (cancelPending)
		{
			await commands.WaitAsync();
		}
		else if (!(await commands.WaitAsync(0)))
		{
			throw new WebGuiFailure("正在处理上一步操作，请稍候或取消。", 409);
		}
		CancellationTokenSource pending = null;
		try
		{
			if (Snapshot().ShuttingDown || disposed)
			{
				throw new WebGuiFailure("程序正在退出。", 409);
			}
			if (name != "安装更新" && (updateManifest?.Mandatory ?? false))
			{
				throw new WebGuiFailure("请先安装必须更新的版本。", 409);
			}
			pending = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
			pending.CancelAfter((name == "下载布吉岛依赖") ? TimeSpan.FromMinutes(60.0) : ((name == "启动代理") ? TimeSpan.FromMinutes(5.0) : TimeSpan.FromSeconds(90.0)));
			lock (sync)
			{
				operation = pending;
				state = state with
				{
					Busy = name
				};
			}
			await action(pending.Token);
		}
		catch (OperationCanceledException)
		{
			string message = ((name == "创建角色") ? "操作已取消或超时；创建请求可能已生效，请刷新角色确认。" : "操作已取消或超时，请重试。");
			Note(message);
			throw new WebGuiFailure(message, 409);
		}
		catch (WebGuiFailure webGuiFailure)
		{
			Note(webGuiFailure.Message, "error", (name == "启动代理") ? "error" : null);
			throw;
		}
		catch (Exception error)
		{
			string message2 = FriendlyFailure(name, error);
			Note(message2, "error");
			throw new WebGuiFailure(message2);
		}
		finally
		{
			lock (sync)
			{
				operation = null;
				state = state with
				{
					Busy = null
				};
			}
			pending?.Dispose();
			commands.Release();
		}
	}

	private static string FriendlyFailure(string name, Exception error)
	{
		if (error is SocketException && name == "启动代理")
		{
			return "本地连接端口已被占用，请先关闭其他代理后重试。";
		}
		if (name == "登录账号" && error is AuthFailure authFailure)
		{
			if (authFailure.Message.StartsWith("4399 ", StringComparison.Ordinal))
			{
				return authFailure.Message;
			}
			if (authFailure.Message.Contains("OTP") || authFailure.Message.Contains("验证码") || authFailure.Message.Contains("锁定"))
			{
				return "账号登录需要额外验证或授权，请先通过账号的正常登录流程完成验证后重试。";
			}
			return "账号登录未完成，请检查登录信息、账号状态和网络后重试。";
		}
		return name switch
		{
			"读取服务器" => "服务器列表暂时无法读取，请检查网络后刷新重试。", 
			"选择服务器" => "暂时无法准备所选服务器，请刷新列表后重新选择。", 
			"创建角色" => "角色创建未完成，请检查名称是否可用，并刷新列表确认是否已创建。", 
			"刷新角色" => "角色列表暂时无法读取，请稍后刷新重试。", 
			"准备启动器" => "无法准备启动器，请确认已登录适配版启动器后重试。", 
			"建立启动器会话" => "启动器会话无法建立，请检查本机游戏依赖，并从启动器重新启动。", 
			_ => name + "未完成，请检查当前状态后重试。", 
		};
	}

	internal void Cancel()
	{
		CancellationTokenSource cancellationTokenSource;
		lock (sync)
		{
			cancellationTokenSource = operation;
		}
		try
		{
			cancellationTokenSource?.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	internal async Task Initialize()
	{
		_ = 4;
		try
		{
			if (updateServiceEnabled)
			{
				ReportTelemetry("app_start");
				if (shield != null)
				{
					await shield.EnsureStarted();
				}
				await RefreshUpdate(lifetime.Token);
			}
			if (options.Mode == "launcher-session")
			{
				await StartLauncherSession();
			}
			else
			{
				if (!(options.Mode == "launcher"))
				{
					return;
				}
				await RefreshLaunchers();
				if (options.Prepare && options.LauncherPid.HasValue)
				{
					string key = launchers.FirstOrDefault<KeyValuePair<string, int>>((KeyValuePair<string, int> x) => x.Value == options.LauncherPid).Key;
					if (key != null)
					{
						await PrepareLauncher(key);
					}
					else
					{
						Note("指定的启动器尚未运行，请启动并登录后刷新。", "error");
					}
				}
			}
		}
		catch (WebGuiFailure)
		{
		}
	}

	private static string? SafeInstallRoot()
	{
		try
		{
			return NativeDependencies.InstallRoot;
		}
		catch
		{
			return null;
		}
	}

	private void ReportHeartbeat(bool ok, string detail)
	{
		Update(delegate(WebState s)
		{
			WebState obj = s with
			{
				HeartbeatStatus = (ok ? "normal" : "failed"),
				HeartbeatDetail = detail
			};
			long? num = shield?.Heartbeat.LastSuccessUnix;
			long? lastHeartbeatUnix;
			if (num.HasValue)
			{
				long valueOrDefault = num.GetValueOrDefault();
				if (valueOrDefault > 0)
				{
					lastHeartbeatUnix = valueOrDefault;
					goto IL_007b;
				}
			}
			lastHeartbeatUnix = s.LastHeartbeatUnix;
			goto IL_007b;
			IL_007b:
			obj.LastHeartbeatUnix = lastHeartbeatUnix;
			obj.HeartbeatForced = shield?.Heartbeat.Forced ?? false;
			return obj;
		});
	}

	internal void SetShieldForced(bool forced)
	{
		if (shield != null)
		{
			try
			{
				shield.SetForced(forced);
			}
			catch
			{
			}
			Update((WebState s) => s with
			{
				HeartbeatForced = forced
			});
		}
	}

	private async Task ReportTelemetry(string eventName)
	{
		try
		{
			await new RemoteConfigService().ReportTelemetry(eventName, CancellationToken.None);
		}
		catch
		{
		}
	}

	private async Task RefreshUpdate(CancellationToken token)
	{
		UpdateManifest manifest = null;
		Announcement announcement = null;
		try
		{
			manifest = await new RemoteConfigService().CheckForUpdate(UpdateInstaller.CurrentVersion, token);
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
			return;
		}
		catch
		{
			Note("暂时无法检查更新，当前版本仍可继续使用。");
		}
		try
		{
			announcement = await new RemoteConfigService().CheckAnnouncement(token);
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
			return;
		}
		catch
		{
		}
		lock (sync)
		{
			updateManifest = manifest;
		}
		Update((WebState s) => s with
		{
			UpdateAvailable = (manifest != null),
			UpdateMandatory = (manifest?.Mandatory ?? false),
			UpdateVersion = manifest?.Version,
			UpdateNotes = manifest?.NotesMarkdown,
			Announcement = announcement
		});
		if (manifest != null)
		{
			Note(manifest.Mandatory ? "发现必须安装的新版本，请先更新后继续使用。" : "发现新版本，可以在页面中选择更新。");
		}
	}

	internal Task InstallUpdate()
	{
		return Command("安装更新", async delegate(CancellationToken token)
		{
			if (!updateServiceEnabled)
			{
				throw new WebGuiFailure("当前测试模式不支持在线更新。", 409);
			}
			if (Snapshot().Running)
			{
				Note("正在停止本地代理，然后准备安装更新…");
				await StopProxyCore();
				Note("本地代理已停止，正在下载并校验更新包…");
			}
			UpdateManifest manifest = updateManifest ?? throw new WebGuiFailure("当前没有可安装的更新。", 409);
			PreparedUpdate prepared = null;
			try
			{
				Note("正在下载并校验更新包，请稍候…");
				prepared = await UpdateInstaller.DownloadAndPrepare(manifest, token);
				UpdateInstaller.LaunchReplacement(prepared, Environment.ProcessId);
				Update((WebState s) => s with
				{
					ShuttingDown = true,
					UpdateAvailable = false
				});
				lifetime.Cancel();
				Note("更新包已校验，工具即将退出并替换文件。", "success");
			}
			catch
			{
				if (prepared != null)
				{
					UpdateInstaller.TryDelete(prepared.Root);
				}
				throw;
			}
		});
	}

	internal Task Login(LoginRequest request)
	{
		return Command("登录账号", async delegate(CancellationToken token)
		{
			Standalone();
			NotRunning();
			if (session != null)
			{
				throw new WebGuiFailure("请先退出当前账号。", 409);
			}
			Settings settings;
			if (request.UseSaved)
			{
				StoredAccount storedAccount = accounts.Values.FirstOrDefault((StoredAccount x) => x.Provider == "email" && x.Login != null) ?? throw new WebGuiFailure("尚未保存登录，请先填写邮箱和密码。");
				settings = new Settings(0, storedAccount.Identifier, storedAccount.Login.Password, "");
			}
			else
			{
				string text = request.Email?.Trim() ?? "";
				int length = text.Length;
				bool flag = ((length < 3 || length > 254) ? true : false);
				if (flag || !text.Contains('@') || text.Any(char.IsControl) || string.IsNullOrEmpty(request.Password) || request.Password.Length > 1024)
				{
					throw new WebGuiFailure("请填写有效的邮箱和密码。");
				}
				settings = new Settings(0, text, request.Password, "");
			}
			if (settings.Mode != 0)
			{
				throw new WebGuiFailure("旧登录信息需要重新验证。", 409);
			}
			await BeginAuthCore(new AuthBeginRequest("email", settings.Email, settings.Password, request.Remember), token);
		});
	}

	private static long OnlineCountValue(string value)
	{
		string text = (value ?? "").Trim().Replace(",", "", StringComparison.Ordinal);
		if (long.TryParse(text, out var result))
		{
			return result;
		}
		if (text.Length == 0)
		{
			return 0L;
		}
		double num = 1.0;
		string text2 = text;
		char c = text2[text2.Length - 1];
		bool flag;
		switch (c)
		{
		case 'K':
		case 'M':
		case 'k':
		case 'm':
		case '万':
		case '亿':
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			int num2;
			switch (c)
			{
			case '万':
				num2 = 10000;
				break;
			case '亿':
				num2 = 100000000;
				break;
			case 'K':
			case 'k':
				num2 = 1000;
				break;
			default:
				num2 = 1000000;
				break;
			}
			num = num2;
			string text3 = text;
			text = text3.Substring(0, text3.Length - 1).Trim();
		}
		if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			return 0L;
		}
		return (long)Math.Max(0.0, result2 * num);
	}

	private async Task<ServerReadiness> PrepareServer(PlatformSession account, NetworkGame game, Func<string, Task<YggdrasilOptions>> getAuthenticationOptions, CancellationToken token)
	{
		NetworkGameAddress resolved = await platform.Resolve(account, game, token);
		if (resolved.Game.Id != game.Id)
		{
			throw new AuthFailure("服务器信息发生变化，请刷新后重试。");
		}
		int gameType = resolved.GameType ?? GameTypeProfile.Default.Value;
		GameTypeProfile.For(gameType).RequireManagedAuthentication();
		if (resolved.Versions.Length == 0)
		{
			throw new AuthFailure("服务器目录未提供首选认证版本，请刷新列表后重试。");
		}
		YggdrasilOptions yggdrasilOptions = await getAuthenticationOptions(resolved.Versions[0]);
		GameAuthenticationProfile authentication = GameAuthenticationProfile.Select(game.Id, resolved.Versions, gameType, yggdrasilOptions);
		return new ServerReadiness(resolved with
		{
			Versions = resolved.Versions.ToArray()
		}, authentication);
	}

	private async Task AssessServerSupport(PlatformSession account, IReadOnlyList<NetworkGame> catalog, CancellationToken token)
	{
		readiness.Clear();
		Dictionary<string, Task<YggdrasilOptions>> optionTasks = new Dictionary<string, Task<YggdrasilOptions>>(StringComparer.Ordinal);
		SemaphoreSlim gate = new SemaphoreSlim(6, 6);
		try
		{
			(string, ServerReadiness)[] array = await Task.WhenAll(catalog.Select(async delegate(NetworkGame game)
			{
				await gate.WaitAsync(token);
				try
				{
					_ = 1;
					try
					{
						string id = game.Id;
						return (Id: id, value: await PrepareServer(account, game, GetAuthenticationOptions, token));
					}
					catch (OperationCanceledException) when (token.IsCancellationRequested)
					{
						throw;
					}
					catch
					{
						return ((string Id, ServerReadiness value))(Id: game.Id, value: null);
					}
				}
				finally
				{
					gate.Release();
				}
			}));
			for (int num = 0; num < array.Length; num++)
			{
				(string, ServerReadiness) tuple = array[num];
				readiness[tuple.Item1] = tuple.Item2;
			}
		}
		finally
		{
			if (gate != null)
			{
				((IDisposable)gate).Dispose();
			}
		}
		Task<YggdrasilOptions> GetAuthenticationOptions(string version)
		{
			lock (optionTasks)
			{
				if (!optionTasks.TryGetValue(version, out Task<YggdrasilOptions> value))
				{
					value = (optionTasks[version] = authenticationOptions(version, token));
				}
				return value;
			}
		}
	}

	private async Task LoadGames(CancellationToken token)
	{
		PlatformSession account = LoggedIn();
		ClearSelection();
		games.Clear();
		readiness.Clear();
		Update((WebState s) => s with
		{
			Servers = Array.Empty<ServerOption>()
		});
		IReadOnlyList<NetworkGame> catalog = await platform.ListGames(account, token);
		token.ThrowIfCancellationRequested();
		if (updateServiceEnabled)
		{
			await AssessServerSupport(account, catalog, token);
		}
		ServerReadiness value2;
		NetworkGame[] array = (from game in catalog
			orderby readiness.TryGetValue(game.Id, out value2) && value2 != null descending, OnlineCountValue(game.OnlineCount) descending
			select game).ThenBy<NetworkGame, string>((NetworkGame game) => game.Name, StringComparer.Ordinal).ToArray();
		foreach (NetworkGame value in array)
		{
			games.Add(NewKey(), value);
		}
		lock (sync)
		{
			imageOwner = account;
			imageCatalog = new Dictionary<string, NetworkGame>(games, StringComparer.Ordinal);
			imageCache.Clear();
		}
		Update((WebState s) => s with
		{
			Servers = games.Select<KeyValuePair<string, NetworkGame>, ServerOption>((KeyValuePair<string, NetworkGame> x) => new ServerOption(x.Key, x.Value.Name, x.Value.Summary, x.Value.OnlineCount, "/api/servers/" + x.Key + "/image")).ToArray()
		});
		Note((catalog.Count == 0) ? "账号的服务器列表为空，可以稍后刷新。" : "服务器列表已就绪，已优先显示当前认证配置支持的服务器。", "success");
	}

	internal Task RefreshGames()
	{
		return Command("读取服务器", async delegate(CancellationToken token)
		{
			LoggedIn();
			NotRunning();
			await LoadGames(token);
		});
	}

	internal Task SelectServer(string key)
	{
		return Command("选择服务器", async delegate(CancellationToken token)
		{
			PlatformSession account = LoggedIn();
			NotRunning();
			if (key == null || !games.TryGetValue(key, out NetworkGame game))
			{
				throw new WebGuiFailure("服务器选项已失效，请刷新列表重新选择。", 409);
			}
			ClearSelection();
			Note("正在准备服务器并读取角色…");
			ServerReadiness serverReadiness2;
			try
			{
				ServerReadiness value;
				ServerReadiness serverReadiness = ((!readiness.TryGetValue(game.Id, out value) || !(value != null)) ? (await PrepareServer(account, game, (string version) => authenticationOptions(version, token), token)) : value);
				serverReadiness2 = serverReadiness;
			}
			catch (AuthFailure authFailure)
			{
				throw new WebGuiFailure(authFailure.Message);
			}
			token.ThrowIfCancellationRequested();
			NetworkGameAddress resolved = serverReadiness2.Address;
			GameAuthenticationProfile authentication = serverReadiness2.Authentication;
			selected = resolved;
			selectedAuthentication = authentication;
			Update((WebState s) => s with
			{
				SelectedServer = new SelectedServer(key, game.Name, game.Summary, resolved.Versions.ToArray())
			});
			await LoadRoles(token);
			if (saved != null)
			{
				string text = (resolved.Target.Host.Contains(':') ? ("[" + resolved.Target.Host + "]") : resolved.Target.Host);
				Settings settings = saved with
				{
					Target = text + ":" + resolved.Target.Port,
					GameId = game.Id,
					EnableProxy = true
				};
				credentials.Save(settings);
				saved = settings;
			}
			Note((roles.Count == 0) ? "已选择服务器，请先创建角色。" : "服务器和角色已就绪，可以启动代理。", "success");
		});
	}

	private async Task LoadRoles(CancellationToken token, string? preferred = null)
	{
		PlatformSession account = LoggedIn();
		NetworkGameAddress server = Selected();
		if (preferred == null)
		{
			preferred = account.SelectedRole?.EntityId;
		}
		if (preferred == null && activeAccountKey != null)
		{
			preferred = accounts[activeAccountKey].RolePreferences.GetValueOrDefault(RolePreferenceKey());
		}
		roles.Clear();
		account.SelectedRole = null;
		Update((WebState s) => s with
		{
			Roles = Array.Empty<RoleOption>(),
			SelectedRoleKey = null
		});
		IReadOnlyList<GameRole> readOnlyList = await platform.ListRoles(account, server.Game.Id, selectedAuthentication?.GameType ?? GameTypeProfile.Default.Value, token);
		token.ThrowIfCancellationRequested();
		foreach (GameRole item in readOnlyList)
		{
			if (item.UserId != account.UserId || item.GameId != server.Game.Id || item.GameType != (selectedAuthentication?.GameType ?? GameTypeProfile.Default.Value))
			{
				throw new WebGuiFailure("角色列表发生变化，请重新选择服务器。", 409);
			}
		}
		foreach (GameRole item2 in readOnlyList)
		{
			roles.Add(NewKey(), item2);
		}
		KeyValuePair<string, GameRole> chosen = roles.FirstOrDefault<KeyValuePair<string, GameRole>>((KeyValuePair<string, GameRole> x) => x.Value.EntityId == preferred);
		if (chosen.Key == null && preferred == null)
		{
			chosen = roles.FirstOrDefault();
		}
		account.SelectedRole = chosen.Value;
		Update((WebState s) => s with
		{
			Roles = roles.Select<KeyValuePair<string, GameRole>, RoleOption>((KeyValuePair<string, GameRole> x) => new RoleOption(x.Key, x.Value.Name)).ToArray(),
			SelectedRoleKey = chosen.Key
		});
	}

	internal Task RefreshRoles()
	{
		return Command("刷新角色", async delegate(CancellationToken token)
		{
			LoggedIn();
			NotRunning();
			Selected();
			await LoadRoles(token);
			Note("角色列表已刷新。", "success");
		});
	}

	internal Task SelectRole(string key)
	{
		return Command("选择角色", delegate
		{
			PlatformSession platformSession = LoggedIn();
			NotRunning();
			NetworkGameAddress networkGameAddress = Selected();
			if (key == null || !roles.TryGetValue(key, out GameRole value) || value.UserId != platformSession.UserId || value.GameId != networkGameAddress.Game.Id || value.GameType != (selectedAuthentication?.GameType ?? GameTypeProfile.Default.Value))
			{
				throw new WebGuiFailure("角色选项已失效，请刷新后重新选择。", 409);
			}
			platformSession.SelectedRole = value;
			SaveRolePreference();
			Update((WebState s) => s with
			{
				SelectedRoleKey = key
			});
			Note("角色已选择。", "success");
			return Task.CompletedTask;
		});
	}

	internal Task CreateRole(string name)
	{
		return Command("创建角色", async delegate(CancellationToken token)
		{
			PlatformSession platformSession = LoggedIn();
			NotRunning();
			NetworkGameAddress networkGameAddress = Selected();
			name = name?.Trim() ?? "";
			int length = name.Length;
			bool flag = ((length < 1 || length > 16) ? true : false);
			if (flag || name.Any(char.IsControl))
			{
				throw new WebGuiFailure("角色名需为 1–16 个字符，且不能包含控制字符。");
			}
			Note("正在创建角色，请不要重复提交…");
			GameRole gameRole = await platform.CreateRole(platformSession, networkGameAddress.Game.Id, selectedAuthentication?.GameType ?? GameTypeProfile.Default.Value, name, token);
			token.ThrowIfCancellationRequested();
			await LoadRoles(token, gameRole.EntityId);
			SaveRolePreference();
			Note("角色已创建并选中。", "success");
		});
	}

	internal Task SetNetworkLogging(NetworkLoggingRequest request)
	{
		return Command("更改网络日志", delegate
		{
			NetworkLog.Enabled = request.Enabled;
			Update((WebState s) => s with
			{
				NetworkLogging = request.Enabled
			});
			Note(request.Enabled ? "已开启脱敏网络日志，将记录后端外部请求。" : "已关闭网络日志。", "success");
			return Task.CompletedTask;
		});
	}

	internal Task SetProxyMode(ProxyModeRequest request)
	{
		return Command("更改连接模式", async delegate(CancellationToken token)
		{
			Standalone();
			NotRunning();
			bool flag;
			switch (request.Mode)
			{
			case "full-detach":
			case "full-detach-agent":
			case "full-detach-net":
			case "package-forwarding":
			case "native-launch":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				throw new WebGuiFailure("连接模式无效。");
			}
			Update((WebState s) => s with
			{
				ProxyMode = request.Mode,
				AllowServerResourcePacks = true
			});
			string message = request.Mode switch
			{
				"package-forwarding" => "包转发模式已选择。请选择服务器预设或输入游戏窗口标题，然后启动注入。此模式使用官方客户端的账号。", 
				"native-launch" => "白端模式已选择：直接用本机官方客户端（含官方反作弊）启动布吉岛，无需包转发。请先登录并选好角色，可按需添加自选 mod。", 
				"full-detach-agent" => "【实验】全脱·Java Agent：白端局域网中继跑在游戏 JVM 内部（-javaagent），不向游戏进程注入任何 DLL。仅供测试。", 
				"full-detach-net" => "【实验】全脱·网络重定向：服务器域名经 JDK hosts 文件指向本机 TCP 中继，完全不触碰游戏进程。仅供测试。", 
				_ => "全脱模式已选择。", 
			};
			Note(message);
			if (request.Mode == "package-forwarding")
			{
				await LoadForwardingCatalog(token, required: false);
			}
		});
	}

	internal Task SetProxyOptions(ProxyOptionsRequest request)
	{
		return Command("更改包转发设置", delegate
		{
			Standalone();
			NotRunning();
			if (Snapshot().ProxyMode != "package-forwarding")
			{
				throw new WebGuiFailure("此设置仅支持包转发模式。", 409);
			}
			if (Snapshot().Armed)
			{
				throw new WebGuiFailure("请先取消准备。", 409);
			}
			if (request.PresetKey == "custom")
			{
				bool flag;
				switch (request.Version)
				{
				case "1.20.1":
				case "1.21.8":
				case "1.21.11":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (!flag)
				{
					throw new WebGuiFailure("A 端版本无效。");
				}
				string title = ((request.WindowTitle == null) ? Snapshot().ForwardingWindowTitle : ForwardingTitle(request.WindowTitle));
				Update((WebState s) => s with
				{
					ForwardingPresetKey = "custom",
					ForwardingVersion = request.Version,
					ForwardingWindowTitle = title,
					AllowServerResourcePacks = request.AllowServerResourcePacks
				});
			}
			else
			{
				if (!forwardingPresets.TryGetValue(request.PresetKey, out ForwardingPreset preset))
				{
					throw new WebGuiFailure("请选择有效的云端服务器预设。");
				}
				if (request.Version != preset.Version)
				{
					throw new WebGuiFailure("服务器预设的 DLL 版本由管理员配置，请刷新预设。");
				}
				Update((WebState s) => s with
				{
					ForwardingPresetKey = preset.Id,
					ForwardingVersion = preset.Version,
					AllowServerResourcePacks = request.AllowServerResourcePacks
				});
			}
			Note("包转发设置已保存；资源包策略将在本次注入时生效。");
			return Task.CompletedTask;
		});
	}

	internal async Task AddNativeMods()
	{
		NativeModsEditable();
		if (Interlocked.CompareExchange(ref pickingMods, 1, 0) != 0)
		{
			throw new WebGuiFailure("文件选择框已打开，请先完成选择。", 409);
		}
		IReadOnlyList<string> picked;
		try
		{
			picked = await filePicker.PickFiles("选择要附加到白端的 mod（可多选 .jar）", lifetime.Token);
		}
		finally
		{
			Interlocked.Exchange(ref pickingMods, 0);
		}
		if (picked.Count == 0)
		{
			Note("未选择 mod 文件。");
			return;
		}
		await Command("添加 mod", delegate
		{
			NativeModsEditable();
			var (num, message) = modLibrary.AddFiles(picked);
			PublishNativeMods();
			Note(message, (num > 0) ? "success" : "error");
			return Task.CompletedTask;
		});
	}

	internal Task RemoveNativeMod(string key)
	{
		return Command("移除 mod", delegate
		{
			NativeModsEditable();
			modLibrary.Remove(key);
			PublishNativeMods();
			Note("已移除 mod。", "success");
			return Task.CompletedTask;
		});
	}

	private void NativeModsEditable()
	{
		Standalone();
		if (Snapshot().ProxyMode != "native-launch")
		{
			throw new WebGuiFailure("mod 仅在白端模式中使用，请先切换到白端。", 409);
		}
		if (proxy != null || nativeLaunch != null)
		{
			throw new WebGuiFailure("请先停止白端，再修改 mod。", 409);
		}
	}

	private void PublishNativeMods()
	{
		NativeModOption[] mods = (from m in modLibrary.List()
			select new NativeModOption(m.Key, m.Name, m.Size)).ToArray();
		Update((WebState s) => s with
		{
			NativeMods = mods
		});
	}

	internal Task StartProxy()
	{
		return Command("启动代理", async delegate(CancellationToken token)
		{
			if (options.Mode != "standalone")
			{
				throw new WebGuiFailure("此会话由启动器自动建立代理。", 409);
			}
			await StartManagedInstance(token);
		});
	}

	private void ProxyProgress(int generation, string text)
	{
		lock (sync)
		{
			if (generation == proxyGeneration && state.Running && !state.ShuttingDown)
			{
				if (text.Length <= 100 && Regex.IsMatch(text, "\\A(?:(?:目标 TCP 已连接|握手与登录起始已发送)：protocol=[0-9]{1,4}|挑战前登录消息：protocol=[0-9]{1,4}, opcode=[0-9]{1,10}|(?:挑战前压缩已协商|登录压缩已同步)：protocol=[0-9]{1,4}, threshold=[0-9]{1,10})。?\\z", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50.0)))
				{
					Note(text, "info", "authenticating");
					return;
				}
				var (message, phase, level) = text switch
				{
					"收到原版客户端连接，正在连接目标服务器…" => ("收到客户端连接，正在连接服务器…", "authenticating", "info"), 
					"已收到服务器加密挑战，正在进行会话认证…" => ("正在验证游戏会话…", "authenticating", "info"), 
					"正在使用独立 C# 认证处理服务器挑战…" => ("正在验证游戏会话…", "authenticating", "info"), 
					"认证节点已接受请求，正在等待游戏服务器确认…" => ("验证请求已提交，正在等待游戏服务器确认…", "authenticating", "info"), 
					"会话认证已通过，正在等待服务器接受登录。" => ("会话验证已通过，等待服务器接受登录…", "authenticating", "info"), 
					"服务器已接受登录，正在进入配置与游戏阶段。" => ("服务器已接受登录，正在进入配置与游戏阶段。", "accepted", "success"), 
					"服务器拒绝了本次登录，原版客户端将显示具体原因。" => ("服务器未接受本次登录，请查看游戏客户端提示。", "error", "error"), 
					_ => ("连接未完成，请查看游戏客户端提示后重新连接。", "error", "error"), 
				};
				Note(message, level, phase);
			}
		}
	}

	private async Task StopProxyCore()
	{
		ProxyInstance[] array;
		lock (sync)
		{
			array = instances.Values.ToArray();
		}
		ProxyInstance[] array2 = array;
		foreach (ProxyInstance instance in array2)
		{
			await StopInstanceCore(instance, CancellationToken.None);
		}
		NativeLaunchHandle nativeLaunchHandle = nativeLaunch;
		if (nativeLaunchHandle != null)
		{
			NativeGameLaunch.ForceKillProcessTree(nativeLaunchHandle.ProcessId);
			nativeLaunchHandle.ForceKill();
			for (int i = 0; i < 20; i++)
			{
				if (!forwarding.IsActive)
				{
					break;
				}
				await Task.Delay(100);
			}
		}
		if (forwarding.IsActive && !Snapshot().ShuttingDown)
		{
			throw new WebGuiFailure("代理仍在运行，请稍后重试或在多进程管理中强制结束该进程。", 409);
		}
		Interlocked.Increment(ref proxyGeneration);
		IWebProxy webProxy = proxy;
		proxy = null;
		Update((WebState s) => s with
		{
			Running = false,
			LocalAddress = null,
			Phase = "stopped"
		});
		try
		{
			if (webProxy != null)
			{
				await webProxy.DisposeAsync();
			}
		}
		finally
		{
			NativeLaunchHandle nativeLaunchHandle2 = nativeLaunch;
			nativeLaunch = null;
			if (nativeLaunchHandle2 != null)
			{
				await nativeLaunchHandle2.DisposeAsync();
			}
			LauncherBackedSession launcherBackedSession = launcherSession;
			launcherSession = null;
			if (launcherBackedSession != null)
			{
				await launcherBackedSession.DisposeAsync();
			}
		}
	}

	internal Task KillLaunched()
	{
		return Command("结束后台客户端", async delegate
		{
			ProxyInstance proxyInstance;
			lock (sync)
			{
				proxyInstance = instances.Values.LastOrDefault((ProxyInstance i) => i.Process != null);
			}
			if (proxyInstance != null)
			{
				await StopInstanceCore(proxyInstance, CancellationToken.None);
				Note("后台客户端已结束。");
			}
			else
			{
				NativeLaunchHandle? obj = nativeLaunch ?? throw new WebGuiFailure("当前没有本工具拉起的后台客户端。", 409);
				NativeGameLaunch.ForceKillProcessTree(obj.ProcessId);
				obj.ForceKill();
				await StopProxyCore();
				Note("后台客户端已结束。");
			}
		});
	}

	private async Task MonitorNativeLaunch(int generation, NativeLaunchHandle handle)
	{
		try
		{
			while (!lifetime.IsCancellationRequested && handle.IsGameRunning)
			{
				await Task.Delay(1500, lifetime.Token);
			}
		}
		catch (OperationCanceledException)
		{
			return;
		}
		IWebProxy webProxy;
		lock (sync)
		{
			if (lifetime.IsCancellationRequested || generation != proxyGeneration)
			{
				return;
			}
			webProxy = proxy;
			proxy = null;
			nativeLaunch = null;
			state = state with
			{
				Running = false,
				LocalAddress = null,
				Phase = "stopped"
			};
		}
		if (webProxy != null)
		{
			await webProxy.DisposeAsync();
		}
		await handle.DisposeAsync();
		Note("游戏已退出，native 代理已停止。");
	}

	private async Task MonitorForwarding(int generation)
	{
		try
		{
			while (!lifetime.IsCancellationRequested && forwarding.IsActive)
			{
				await Task.Delay(1000, lifetime.Token);
			}
			lock (sync)
			{
				if (!lifetime.IsCancellationRequested && generation == proxyGeneration)
				{
					Update((WebState s) => s with
					{
						Running = false,
						LocalAddress = null,
						Phase = "stopped"
					});
					Note("A 端已退出，包转发结束。");
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
	}

	internal Task StopProxy()
	{
		return Command("停止代理", async delegate
		{
			await StopProxyCore();
			Note((options.Mode == "launcher-session") ? "代理已停止。再次连接请从启动器建立新会话。" : "代理已停止，可更换服务器或角色。", "success");
		}, cancelPending: true);
	}

	internal Task Logout()
	{
		return Command("退出账号", async delegate
		{
			Standalone();
			await StopProxyCore();
			await ClearChallenge();
			session = null;
			activeAccountKey = null;
			ClearSelection();
			games.Clear();
			PublishAccounts();
			Update((WebState s) => s with
			{
				Authenticated = false,
				AccountLabel = null,
				Servers = Array.Empty<ServerOption>(),
				Phase = "idle"
			});
			Note("已退出账号，内存中的登录会话已清除。", "success");
		}, cancelPending: true);
	}

	internal Task ForgetSaved()
	{
		return Command("清除保存的登录", delegate
		{
			Standalone();
			Dictionary<string, StoredAccount> next = accounts.ToDictionary<KeyValuePair<string, StoredAccount>, string, StoredAccount>((KeyValuePair<string, StoredAccount> x) => x.Key, (KeyValuePair<string, StoredAccount> x) => x.Value with
			{
				Login = null
			}, StringComparer.Ordinal);
			PersistAccounts(next);
			memoryLogins.Clear();
			PublishAccounts();
			credentials.Delete();
			saved = null;
			UpdateSaved();
			Note("已删除本机保存的登录。", "success");
			return Task.CompletedTask;
		});
	}

	internal Task RefreshLaunchers()
	{
		return Command("读取启动器", delegate
		{
			if (options.Mode != "launcher")
			{
				throw new WebGuiFailure("此模式不需要选择启动器。", 409);
			}
			launchers.Clear();
			Process[] processes = Process.GetProcesses();
			foreach (Process process in processes)
			{
				using (process)
				{
					try
					{
						string processName = process.ProcessName;
						if ((processName == "WPFLauncher" || processName == "WPFLauncher.Gray") ? true : false)
						{
							launchers.Add(NewKey(), process.Id);
						}
					}
					catch (InvalidOperationException)
					{
					}
					catch (Win32Exception)
					{
					}
				}
			}
			Update((WebState s) => s with
			{
				Launchers = launchers.Select<KeyValuePair<string, int>, LauncherOption>((KeyValuePair<string, int> x, int num) => new LauncherOption(x.Key, "WPFL 启动器 " + (num + 1))).ToArray()
			});
			Note((launchers.Count == 0) ? "尚未找到启动器，请启动并登录适配版 WPFL 后刷新。" : "请选择已登录的启动器，准备连接会话。");
			return Task.CompletedTask;
		});
	}

	internal Task PrepareLauncher(string key)
	{
		return Command("准备启动器", async delegate(CancellationToken token)
		{
			if (options.Mode != "launcher" || key == null || !launchers.TryGetValue(key, out var pid))
			{
				throw new WebGuiFailure("启动器选项已失效，请刷新列表。", 409);
			}
			await DisarmCore(token);
			string executable = Environment.ProcessPath ?? throw new WebGuiFailure("无法确定程序位置，请重新启动工具。");
			LauncherBridgeClient launcherBridgeClient = new LauncherBridgeClient(pid);
			armedBridge = launcherBridgeClient;
			try
			{
				using (await launcherBridgeClient.Request(new
				{
					command = "arm",
					executable = executable
				}, token))
				{
				}
			}
			catch (object obj)
			{
				using CancellationTokenSource cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(8.0));
				_ = 2;
				try
				{
					await DisarmCore(cleanup.Token);
				}
				catch
				{
				}
				ExceptionDispatchInfo.Capture((obj as Exception) ?? throw obj).Throw();
			}
			Update((WebState s) => s with
			{
				Armed = true
			});
			Note("准备完成。请在启动器列表选择服务器和角色并启动，将自动打开代理页面。仅明确登记的启动版本与 GameType 会进入 native bridge。", "success");
		});
	}

	private async Task DisarmCore(CancellationToken token)
	{
		if (armedBridge == null)
		{
			return;
		}
		using (await armedBridge.Request(new
		{
			command = "disarm"
		}, token))
		{
			armedBridge = null;
			Update((WebState s) => s with
			{
				Armed = false
			});
		}
	}

	internal Task DisarmLauncher()
	{
		return Command("取消准备", async delegate(CancellationToken token)
		{
			if (options.Mode != "launcher")
			{
				throw new WebGuiFailure("此模式无需取消准备。", 409);
			}
			await DisarmCore(token);
			Note("已取消启动器准备。", "success");
		}, cancelPending: true);
	}

	private Task StartLauncherSession()
	{
		return Command("建立启动器会话", async delegate(CancellationToken token)
		{
			Note("正在接收启动器会话并建立本地代理…");
			LauncherBackedSession pendingSession = null;
			IWebProxy pendingProxy = null;
			try
			{
				pendingSession = await LauncherBackedSession.Create(options.LauncherPid.Value, options.SessionId, LauncherHostResource.Extract(), token);
				MinecraftProxyIdentity identity = await LauncherBackedIdentity.Create(pendingSession, pendingSession.Identity.GameId, token);
				int generation = Interlocked.Increment(ref proxyGeneration);
				using ProxyPortLease proxyPortLease = ProxyPortLease.Acquire();
				legacyPort = proxyPortLease.Port;
				legacyStarted = DateTimeOffset.UtcNow;
				pendingProxy = InstanceProxy(pendingSession.Target, () => identity, delegate(string text)
				{
					ProxyProgress(generation, text);
				}, legacyPort);
				proxyPortLease.Dispose();
				token.ThrowIfCancellationRequested();
				pendingProxy.Start();
				launcherSession = pendingSession;
				proxy = pendingProxy;
				Update((WebState s) => s with
				{
					Authenticated = true,
					AccountLabel = "启动器账号",
					Roles = new RoleOption[1]
					{
						new RoleOption("current", identity.RoleName)
					},
					SelectedRoleKey = "current",
					Running = true,
					LocalAddress = $"127.0.0.1:{legacyPort}",
					Phase = "listening"
				});
				Note("代理已启动，请保持启动器运行，并使用与服务器匹配的客户端连接本地地址。仅明确登记的启动版本与 GameType 会进入 native bridge。", "success");
			}
			catch
			{
				if (pendingProxy != null)
				{
					await pendingProxy.DisposeAsync();
				}
				if (pendingSession != null)
				{
					await pendingSession.DisposeAsync();
				}
				throw;
			}
		});
	}

	internal async Task Exit()
	{
		if (updateManifest?.Mandatory ?? false)
		{
			throw new WebGuiFailure("请先安装必须更新的版本。", 409);
		}
		await Shutdown();
	}

	internal async Task Shutdown()
	{
		Update((WebState s) => s with
		{
			ShuttingDown = true
		});
		lifetime.Cancel();
		Cancel();
		await commands.WaitAsync();
		try
		{
			if (disposed)
			{
				return;
			}
			try
			{
				await StopProxyCore();
				await ClearChallenge();
			}
			finally
			{
				using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8.0));
				try
				{
					await DisarmCore(deadline.Token);
				}
				catch
				{
				}
				session = null;
				selected = null;
				saved = null;
				activeAccountKey = null;
				memoryLogins.Clear();
				games.Clear();
				roles.Clear();
				launchers.Clear();
				lock (sync)
				{
					imageCatalog = new Dictionary<string, NetworkGame>();
					imageCache.Clear();
				}
				platform.Dispose();
				disposed = true;
				if (shield != null)
				{
					await shield.DisposeAsync();
				}
				Update((WebState s) => s with
				{
					Authenticated = false,
					AccountLabel = null,
					Servers = Array.Empty<ServerOption>(),
					SelectedServer = null,
					Roles = Array.Empty<RoleOption>(),
					SelectedRoleKey = null,
					Launchers = Array.Empty<LauncherOption>(),
					Armed = false,
					Busy = null
				});
			}
		}
		finally
		{
			commands.Release();
		}
	}

	public async ValueTask DisposeAsync()
	{
		await Shutdown();
	}

	private void ReceiveDiagnostic(int generation, ConnectionDiagnostic diagnostic)
	{
		lock (sync)
		{
			if (disposed || generation != proxyGeneration)
			{
				return;
			}
			WebDiagnostic element = new WebDiagnostic(++sequence, DateTimeOffset.UtcNow, diagnostic.Code, diagnostic.Stage, diagnostic.SafeMessage, diagnostic.Category, diagnostic.Protocol);
			state = state with
			{
				Diagnostics = state.Diagnostics.Append(element).TakeLast(40).ToArray()
			};
			if (diagnostic.Intention == 2 && !(diagnostic.Category == "success"))
			{
				string category = diagnostic.Category;
				if ((!(category == "info") && !(category == "cancelled")) || 1 == 0)
				{
					Note(diagnostic.SafeMessage, "error", "error");
				}
			}
		}
	}

	private async Task LoadForwardingCatalog(CancellationToken token, bool required)
	{
		try
		{
			ForwardingPreset[] rows = await forwardingCatalog(token);
			forwardingPresets.Clear();
			ForwardingPreset[] array = rows;
			foreach (ForwardingPreset forwardingPreset in array)
			{
				forwardingPresets.Add(forwardingPreset.Id, forwardingPreset);
			}
			Update(delegate(WebState s)
			{
				string text = s.ForwardingPresetKey;
				if (text != "custom" && !forwardingPresets.ContainsKey(text))
				{
					text = (required ? "" : (rows.FirstOrDefault()?.Id ?? "custom"));
				}
				ForwardingPreset value;
				return s with
				{
					ForwardingPresets = rows.Select((ForwardingPreset p) => new ForwardingPresetOption(p.Id, p.Name, p.Version)).ToArray(),
					ForwardingPresetKey = text,
					ForwardingVersion = (forwardingPresets.TryGetValue(text, out value) ? value.Version : s.ForwardingVersion),
					ForwardingConfigMessage = ((rows.Length == 0) ? "暂无启用的云端服务器预设，可选择自定义窗口标题。" : null)
				};
			});
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch
		{
			Update((WebState s) => s with
			{
				ForwardingConfigMessage = "云端预设暂时无法读取，请刷新重试，或选择自定义窗口标题。"
			});
			if (required)
			{
				throw new WebGuiFailure("云端预设暂时无法读取，请刷新重试。", 409);
			}
		}
	}

	internal Task RefreshForwarding()
	{
		return Command("刷新包转发预设", async delegate(CancellationToken token)
		{
			Standalone();
			NotRunning();
			await LoadForwardingCatalog(token, required: false);
		});
	}

	private static string ForwardingTitle(string title)
	{
		string text = title.Trim();
		if (text.Length > 100 || text.Any(char.IsControl) || text.StartsWith("@window:", StringComparison.Ordinal))
		{
			throw new WebGuiFailure("窗口标题最多 100 个字符，且不能包含控制字符。");
		}
		return text;
	}

	private async Task<string> ResolveForwardingTarget(CancellationToken token)
	{
		WebState settings = Snapshot();
		if (settings.ForwardingPresetKey == "custom")
		{
			if (settings.ForwardingWindowTitle.Length == 0)
			{
				throw new WebGuiFailure("请输入游戏窗口标题。", 409);
			}
			return settings.ForwardingWindowTitle;
		}
		if (forwardingPresets.TryGetValue(settings.ForwardingPresetKey, out ForwardingPreset cached))
		{
			using (CancellationTokenSource refresh = CancellationTokenSource.CreateLinkedTokenSource(token))
			{
				refresh.CancelAfter(TimeSpan.FromSeconds(2.0));
				bool refreshedOk = false;
				try
				{
					await LoadForwardingCatalog(refresh.Token, required: true);
					refreshedOk = true;
				}
				catch (OperationCanceledException) when (!token.IsCancellationRequested)
				{
				}
				catch (WebGuiFailure)
				{
				}
				if (forwardingPresets.TryGetValue(settings.ForwardingPresetKey, out ForwardingPreset value))
				{
					return value.Keyword;
				}
				if (refreshedOk)
				{
					throw new WebGuiFailure("所选服务器预设已下线，请重新选择。", 409);
				}
				return cached.Keyword;
			}
		}
		await LoadForwardingCatalog(token, required: true);
		if (!forwardingPresets.TryGetValue(settings.ForwardingPresetKey, out ForwardingPreset value2))
		{
			throw new WebGuiFailure("所选服务器预设已下线，请重新选择。", 409);
		}
		return value2.Keyword;
	}

	private ShieldPayloads CreatePayloads(string version)
	{
		return shieldPayloads?.Invoke(version) ?? new ShieldPayloads(new ShieldDllClient(), version, null, Environment.GetEnvironmentVariable("CAKE_SHIELD_BASE"));
	}

	private IWebProxy InstanceProxy(ProxyTarget target, Func<MinecraftProxyIdentity?> identity, Action<string> progress, int port)
	{
		if (!customProxyFactory)
		{
			return new WebProxy(target, identity, progress, null, allowServerResourcePacks: true, port);
		}
		return proxyFactory(target, identity, progress);
	}

	private void ForwardingStage(string stage)
	{
		string text = stage switch
		{
			"STAGE:window-matched" => "已匹配到游戏窗口，开始注入包转发组件…", 
			"STAGE:waiting-jvm" => "游戏 JVM 已就绪，准备注入…", 
			"STAGE:injecting" => "正在注入包转发组件…", 
			"STAGE:proxy-injected" => "包转发组件已注入，正在等待监听器就绪…", 
			"STAGE:listener-ready" => "包转发监听器已就绪，正在注入 HWID 组件…", 
			_ => null, 
		};
		if (text != null)
		{
			Note(text, "info", "waiting-game");
		}
	}

	private void PublishInstances()
	{
		lock (sync)
		{
			ProxyInstance proxyInstance = instances.Values.LastOrDefault();
			state = state with
			{
				Running = (instances.Count > 0 || proxy != null),
				LocalAddress = ((proxyInstance != null) ? $"127.0.0.1:{proxyInstance.Port}" : ((proxy == null) ? null : state.LocalAddress))
			};
		}
	}

	private static string WriteHostsRedirect(string host)
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "native");
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "hosts-" + Guid.NewGuid().ToString("N") + ".txt");
		File.WriteAllText(text2, "127.0.0.1 " + host + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return text2;
	}

	private async Task StartManagedInstance(CancellationToken token)
	{
		Standalone();
		WebState settings = Snapshot();
		string mode = settings.ProxyMode;
		int[] excluded;
		lock (sync)
		{
			excluded = instances.Values.SelectMany((ProxyInstance i) => i.InternalPort.HasValue ? new int[2]
			{
				i.Port,
				i.InternalPort.Value
			} : new int[1] { i.Port }).ToArray();
		}
		using ProxyPortLease lease = ProxyPortLease.Acquire(25565, excluded);
		int port = ((mode == "full-detach-net") ? 25565 : lease.Port);
		ProxyInstance instance = new ProxyInstance(mode, (!(mode == "package-forwarding")) ? Selected().Game.Name : (settings.ForwardingPresets.FirstOrDefault((ForwardingPresetOption p) => p.Key == settings.ForwardingPresetKey)?.Name ?? "自定义 A 端"), (mode == "package-forwarding") ? null : LoggedIn().SelectedRole?.Name, port);
		Action<string> progress = delegate(string text3)
		{
			lock (sync)
			{
				if (instances.ContainsKey(instance.Key))
				{
					ProxyProgress(proxyGeneration, text3);
				}
			}
		};
		try
		{
			string text;
			if (mode == "package-forwarding")
			{
				Elevation.Require("包转发注入");
				string target = await ResolveForwardingTarget(token);
				settings = Snapshot();
				instance.Bridge = forwardingFactory();
				Note("正在准备本地包转发组件并等待 A 端窗口…", "info", "waiting-game");
				using ShieldPayloads payloads = CreatePayloads(settings.ForwardingVersion);
				await payloads.LoadProxyAsync(settings.ForwardingVersion, token);
				Note(payloads.UsingEmbedded ? ("已加载内嵌包转发组件（" + settings.ForwardingVersion + "，无需联网），等待 A 端窗口…") : ("已加载本地包转发组件（" + settings.ForwardingVersion + "），等待 A 端窗口…"), "info", "waiting-game");
				lease.Dispose();
				bool waitForJoin = false;
				await instance.Bridge.StartAsync(payloads.BuildProxyRequest(target, instance.Port, settings.AllowServerResourcePacks, waitForJoin, ForwardingStage), token);
			}
			else
			{
				PlatformSession platformSession = LoggedIn();
				NetworkGameAddress networkGameAddress = Selected();
				GameRole role = platformSession.SelectedRole;
				if (role == null || !roles.Values.Contains(role))
				{
					throw new WebGuiFailure("请先选择一个角色。", 409);
				}
				if (role.Name.Length > 16)
				{
					throw new WebGuiFailure("此角色名称超过当前客户端支持的长度，请选择其他角色。", 409);
				}
				GameAuthenticationProfile authentication = selectedAuthentication ?? throw new WebGuiFailure("认证资料已失效，请重新选择服务器。", 409);
				if (authentication.GameId != networkGameAddress.Game.Id)
				{
					throw new WebGuiFailure("服务器信息已变化，请重新选择服务器。", 409);
				}
				PlatformSession account = new PlatformSession(platformSession.UserId, platformSession.Token, platformSession.Aid, platformSession.SdkUserId, platformSession.CoreServer, platformSession.ApiGateway, platformSession.AuthServers, platformSession.Created)
				{
					SelectedRole = role,
					ChannelSauth = platformSession.ChannelSauth
				};
				bool flag = networkGameAddress.Game.Id == "4661334467366178884";
				if (mode == "native-launch" && !flag)
				{
					throw new WebGuiFailure("白端模式当前仅支持布吉岛。", 409);
				}
				text = mode;
				bool flag2 = ((text == "full-detach-agent" || text == "full-detach-net") ? true : false);
				if (flag2 && !flag)
				{
					throw new WebGuiFailure("实验全脱模式当前仅支持布吉岛。", 409);
				}
				bool shadow = flag && mode == "full-detach";
				string target = (flag ? NativeGameLaunch.ResolveClientVersion() : "1.20.1");
				if (!flag)
				{
					platform.Identity(account, authentication, progress);
				}
				using ProxyPortLease internalLease = (shadow ? ProxyPortLease.Acquire(instance.Port + 1) : null);
				int upstreamPort = internalLease?.Port ?? instance.Port;
				instance.InternalPort = internalLease?.Port;
				if (shadow)
				{
					instance.Proxy = null;
					internalLease.Dispose();
					lease.Dispose();
				}
				else if (mode == "full-detach-net")
				{
					instance.Proxy = new TcpRelayProxy(networkGameAddress.Target, instance.Port, progress);
					lease.Dispose();
					token.ThrowIfCancellationRequested();
					try
					{
						instance.Proxy.Start();
					}
					catch (SocketException ex)
					{
						throw new WebGuiFailure($"端口 {instance.Port} 被占用，无法启动网络重定向：{ex.Message}", 409);
					}
					Note($"【实验】网络重定向已监听 127.0.0.1:{instance.Port}（未注入 DLL）。", "info", "listening");
				}
				else if (mode == "full-detach-agent")
				{
					instance.Proxy = null;
					lease.Dispose();
				}
				else
				{
					instance.Proxy = InstanceProxy(networkGameAddress.Target, () => platform.Identity(account, authentication, progress), progress, upstreamPort);
					lease.Dispose();
					token.ThrowIfCancellationRequested();
					instance.Proxy.Start();
				}
				if (flag)
				{
					try
					{
						await platform.StartGame(account, networkGameAddress.Game.Id, authentication.GameType, token);
						Note("已向平台登记本次游戏启动。", "info", "waiting-game");
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception ex3)
					{
						Note("平台游戏启动登记失败（继续尝试启动白端）：" + ex3.Message, "info", "waiting-game");
					}
					string javaAgentJar = null;
					string javaAgentArgs = null;
					string hostsFile = null;
					if (mode == "full-detach-agent")
					{
						javaAgentJar = AgentResource.Extract();
						javaAgentArgs = "pc.bjdmc.net,25565," + instance.Port.ToString(CultureInfo.InvariantCulture);
						Note("【实验】白端将以 -javaagent 方式在中继（JVM 内建监听，不注入 DLL）…", "info", "waiting-game");
					}
					else if (mode == "full-detach-net")
					{
						hostsFile = WriteHostsRedirect("pc.bjdmc.net");
						Note("【实验】服务器域名将通过 JDK hosts 文件重定向到本机中继（不注入 DLL）…", "info", "waiting-game");
					}
					ProxyInstance proxyInstance = instance;
					proxyInstance.Process = await NativeGameLaunch.LaunchAsync(account, role, delegate(string message)
					{
						Note(message, "info", "waiting-game");
					}, token, shadow, shadow ? null : modLibrary.EnabledPaths(), upstreamPort, javaAgentJar, javaAgentArgs, hostsFile);
					instance.LaunchedPid = instance.Process.ProcessId;
					if (instance.LaunchedPid > 0)
					{
						Note($"已记录游戏进程 PID {instance.LaunchedPid}。");
					}
					if (shadow)
					{
						Note("正在注入包转发组件（按进程直接注入，不再等待游戏窗口或进服）（需要管理员权限）…", "info", "waiting-game");
						try
						{
							using ShieldPayloads payloads = CreatePayloads(target);
							await payloads.LoadProxyAsync(target, token, includeHwid: true);
							instance.Bridge = forwardingFactory();
							string keyword = instance.Process.TryGetProcessToken() ?? throw new WebGuiFailure("无法获取白端进程标识，请重启白端后重试。", 409);
							await instance.Bridge.StartAsync(payloads.BuildProxyRequest(keyword, instance.Port, forwardResourcePacks: false, waitForJoin: false, ForwardingStage), token);
							Note("包转发已注入白端（" + target + "，包转发 + HWID 两个组件），B 端可连接本机地址。", "info", "waiting-game");
						}
						catch (Exception ex4)
						{
							instance.Bridge = null;
							Note("包转发注入失败：" + ex4.Message + " 白端保持运行，可查看日志后重试。", "error", "waiting-game");
						}
					}
				}
			}
			lock (sync)
			{
				instances.Add(instance.Key, instance);
			}
			PublishInstances();
			if (mode == "full-detach" && instance.Process != null)
			{
				SetShieldForced(forced: true);
			}
			Update((WebState s) => s with
			{
				Phase = "listening"
			});
			switch (mode)
			{
			case "full-detach":
				if (instance.Process != null)
				{
					text = $"正在拉起影子端，请等待影子端启动后进入 127.0.0.1:{instance.Port}。";
					break;
				}
				goto default;
			case "full-detach-agent":
				text = $"【实验】Java Agent 中继已在白端 JVM 内启动，B 端连接 127.0.0.1:{instance.Port}（未注入 DLL）。";
				break;
			case "full-detach-net":
				text = $"【实验】网络重定向已启动，A/B 均连接 127.0.0.1:{instance.Port}（未注入 DLL）。";
				break;
			default:
				text = $"代理已启动。连接地址：127.0.0.1:{instance.Port}。";
				break;
			}
			string text2 = text;
			Note(text2 + "可在多进程管理中单独关闭。", "success");
			if (updateServiceEnabled && mode != "package-forwarding")
			{
				ReportTelemetry("game_start");
			}
			MonitorInstance(instance);
		}
		catch
		{
			if (instance.Process != null)
			{
				instance.Process.ForceKill();
				await instance.Process.DisposeAsync();
			}
			IGameProcessBridge bridge = instance.Bridge;
			if (bridge != null && bridge.IsActive)
			{
				try
				{
					await instance.Bridge.StopAsync(CancellationToken.None);
				}
				catch
				{
				}
			}
			if (instance.Proxy != null)
			{
				await instance.Proxy.DisposeAsync();
			}
			throw;
		}
	}

	internal Task StopInstance(string key)
	{
		return Command("关闭代理实例", async delegate(CancellationToken token)
		{
			if (key == "launcher-session" && proxy != null)
			{
				await StopProxyCore();
				Note("启动器代理已关闭。", "success");
			}
			else
			{
				ProxyInstance instance;
				lock (sync)
				{
					instance = instances.GetValueOrDefault(key) ?? throw new WebGuiFailure("此代理已关闭，请刷新列表。", 404);
				}
				await StopInstanceCore(instance, token);
				Note($"代理 127.0.0.1:{instance.Port} 已关闭。", "success", (instances.Count == 0) ? "stopped" : "listening");
			}
		});
	}

	private async Task StopInstanceCore(ProxyInstance instance, CancellationToken token)
	{
		lock (sync)
		{
			if (instance.Stopping)
			{
				return;
			}
			instance.Stopping = true;
		}
		try
		{
			IGameProcessBridge bridge = instance.Bridge;
			if (bridge != null && bridge.IsActive)
			{
				await instance.Bridge.StopAsync(token);
			}
			if (instance.Proxy != null)
			{
				await instance.Proxy.DisposeAsync();
			}
			int num = ((instance.LaunchedPid > 0) ? instance.LaunchedPid : (instance.Process?.ProcessId ?? 0));
			if (num > 0)
			{
				NativeGameLaunch.ForceKillProcessTree(num);
			}
			if (instance.Process != null)
			{
				instance.Process.ForceKill();
				await instance.Process.DisposeAsync();
			}
			lock (sync)
			{
				instances.Remove(instance.Key);
			}
			PublishInstances();
			lock (sync)
			{
				if (!instances.Values.Any((ProxyInstance i) => i.Mode == "full-detach" && i.Process != null))
				{
					SetShieldForced(forced: false);
				}
			}
		}
		finally
		{
			lock (sync)
			{
				instance.Stopping = false;
			}
		}
	}

	private async Task MonitorInstance(ProxyInstance instance)
	{
		if (instance.Process == null && instance.Bridge == null)
		{
			return;
		}
		try
		{
			while (!lifetime.IsCancellationRequested)
			{
				await Task.Delay(1500, lifetime.Token);
				lock (sync)
				{
					if (!instances.ContainsKey(instance.Key))
					{
						break;
					}
				}
				bool num = instance.Process?.IsGameRunning ?? false;
				bool flag = instance.Bridge?.IsActive ?? false;
				if (num || flag)
				{
					continue;
				}
				await commands.WaitAsync(lifetime.Token);
				try
				{
					lock (sync)
					{
						if (!instances.ContainsKey(instance.Key))
						{
							break;
						}
					}
					await StopInstanceCore(instance, lifetime.Token);
					Note($"127.0.0.1:{instance.Port} 的游戏进程已退出，代理已关闭。");
					break;
				}
				finally
				{
					commands.Release();
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch
		{
			Note($"代理 127.0.0.1:{instance.Port} 自动清理未完成，请在多进程管理中关闭。", "error");
		}
	}

	private void RefreshDependencyStatus()
	{
		bool ready = false;
		string source = null;
		string detail = null;
		string java = null;
		string client = null;
		string path;
		try
		{
			path = NativeDependencies.InstallRoot;
			if (NativeDependencies.ManagedRoot() != null)
			{
				ready = true;
				source = "local";
			}
			else
			{
				string text = NativeDependencies.CloudRoot();
				if (text != null)
				{
					ready = true;
					source = "cloud";
					path = text;
				}
				else if (NativeDependencies.Discover() != null)
				{
					ready = true;
					source = "official";
					path = NativeGameLaunch.ProbeOfficialRuntimeDir() ?? path;
				}
				else
				{
					detail = NativeDependencies.MissingMessage;
				}
			}
			if (ready)
			{
				client = NativeGameLaunch.ResolveClientVersion();
				string path2 = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path))) ?? path;
				java = NativeGameLaunch.FindJava21(Path.Combine(path, "jre")) ?? NativeGameLaunch.FindJava21(Path.Combine(path2, "ext"));
			}
		}
		catch (WebGuiFailure webGuiFailure)
		{
			path = NativeDependencies.InstallRoot;
			detail = webGuiFailure.Message;
		}
		Update((WebState s) => s with
		{
			NativeDependenciesReady = ready,
			NativeDependenciesPath = path,
			NativeDependenciesSource = source,
			NativeDependenciesDetail = detail,
			NativeDependenciesClientVersion = client,
			NativeDependenciesJavaPath = java
		});
	}

	private string EnsureDependencyTarget()
	{
		Standalone();
		if (Snapshot().Running || nativeLaunch != null || instances.Count > 0)
		{
			throw new WebGuiFailure("请先停止布吉岛白端（或全脱实例），再更改或修复运行依赖。", 409);
		}
		return NativeDependencies.InstallRoot;
	}

	internal Task InstallNativeDependenciesFromCloud()
	{
		return Command("云下载布吉岛依赖", async delegate(CancellationToken token)
		{
			string root = EnsureDependencyTarget();
			PlatformSession platformSession = LoggedIn();
			PlatformSession platformSession2 = new PlatformSession(platformSession.UserId, platformSession.Token, platformSession.Aid, platformSession.SdkUserId, platformSession.CoreServer, platformSession.ApiGateway, platformSession.AuthServers, platformSession.Created)
			{
				ChannelSauth = platformSession.ChannelSauth
			};
			string clientVersion = NativeGameLaunch.ResolveClientVersion();
			Note("正在按网易官方资源清单准备布吉岛客户端…", "info", "installing-dependencies");
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromMinutes(30.0)
			};
			http.DefaultRequestHeaders.UserAgent.ParseAdd("WPFLauncher/1.15.34.21425");
			string text = await BjdCloudInstall.InstallAsync(http, platformSession2, "4661334467366178884", root, clientVersion, delegate(string message)
			{
				Note(message, "info", "installing-dependencies");
			}, token);
			Interlocked.Increment(ref dependencyRescan);
			RefreshDependencyStatus();
			Note("布吉岛依赖已下载到 " + text + "，可以直接启动白端或全脱。", "success", "idle");
		}, cancelPending: true);
	}

	internal Task ChooseNativeDependenciesDirectory(string picked)
	{
		return Command("更改依赖解压目录", delegate(CancellationToken token)
		{
			Standalone();
			if (string.IsNullOrWhiteSpace(picked))
			{
				throw new WebGuiFailure("请输入解压目录的绝对路径。");
			}
			picked = picked.Trim();
			if (!Path.IsPathFullyQualified(picked))
			{
				throw new WebGuiFailure("请选择本机绝对路径目录。");
			}
			picked = Path.TrimEndingDirectorySeparator(Path.GetFullPath(picked));
			string text = Path.TrimEndingDirectorySeparator(Path.GetFullPath(NativeDependencies.InstallRoot));
			if (string.Equals(picked, text, StringComparison.OrdinalIgnoreCase))
			{
				throw new WebGuiFailure("解压目录未变化。", 409);
			}
			if (NativeDependencies.IsInstalled)
			{
				if (Snapshot().Running || nativeLaunch != null || instances.Count > 0)
				{
					throw new WebGuiFailure("请先停止正在运行的布吉岛实例，再迁移运行依赖。", 409);
				}
				Note("正在把已校验的运行依赖迁移到 " + picked + "…");
				try
				{
					MoveInstalledDependencies(text, picked, token);
				}
				catch (IOException)
				{
					throw new WebGuiFailure("迁移运行依赖失败，请检查目标目录权限与磁盘空间后重试。", 409);
				}
				catch (UnauthorizedAccessException)
				{
					throw new WebGuiFailure("没有权限写入所选目录，请改用其他目录或以管理员身份运行。", 409);
				}
			}
			NativeDependencies.WriteInstallRoot(picked);
			RefreshDependencyStatus();
			Note("解压目录已设置为 " + picked + "。", "success");
			return Task.CompletedTask;
		}, cancelPending: true);
	}

	internal Task ResetNativeDependenciesDirectory()
	{
		return Command("恢复默认解压目录", delegate
		{
			Standalone();
			string text = NativeDependencies.DefaultRoot();
			string text2 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(NativeDependencies.InstallRoot));
			if (string.Equals(text, text2, StringComparison.OrdinalIgnoreCase))
			{
				throw new WebGuiFailure("解压目录已是默认的 " + text + "。", 409);
			}
			if (NativeDependencies.IsInstalled && (Snapshot().Running || nativeLaunch != null || instances.Count > 0))
			{
				throw new WebGuiFailure("请先停止正在运行的布吉岛实例，再迁移运行依赖。", 409);
			}
			if (NativeDependencies.IsInstalled)
			{
				Note("正在把已校验的运行依赖迁移到默认目录 " + text + "…");
				try
				{
					MoveInstalledDependencies(text2, text, CancellationToken.None);
				}
				catch (IOException)
				{
					throw new WebGuiFailure("迁移运行依赖失败，请检查目标目录权限与磁盘空间后重试。", 409);
				}
				catch (UnauthorizedAccessException)
				{
					throw new WebGuiFailure("没有权限写入默认目录，请改用其他目录或以管理员身份运行。", 409);
				}
			}
			NativeDependencies.WriteInstallRoot(text);
			RefreshDependencyStatus();
			Note("解压目录已恢复为默认的 " + text + "。", "success");
			return Task.CompletedTask;
		}, cancelPending: true);
	}

	private static void MoveInstalledDependencies(string from, string to, CancellationToken token)
	{
		string text = Path.TrimEndingDirectorySeparator(Path.GetFullPath(from));
		string text2 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(to));
		if (text2.StartsWith(text + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || text.StartsWith(text2 + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
		{
			throw new WebGuiFailure("新目录不能与原依赖目录相互包含。");
		}
		Directory.CreateDirectory(to);
		if (new string[4] { "bjd-runtime.json", "game", "jre", ".bjd-source.json" }.Any((string name) => File.Exists(Path.Combine(to, name)) || Directory.Exists(Path.Combine(to, name))))
		{
			throw new WebGuiFailure("目标目录已有依赖文件，请选择空目录，避免覆盖。", 409);
		}
		string text3 = Path.Combine(to, ".bjd-move-" + Guid.NewGuid().ToString("N").Substring(0, 12));
		Directory.CreateDirectory(text3);
		try
		{
			foreach (string item in from name in new string[4] { "bjd-runtime.json", "game", "jre", ".bjd-source.json" }
				select Path.Combine(@from, name) into entry
				where File.Exists(entry) || Directory.Exists(entry)
				select entry)
			{
				token.ThrowIfCancellationRequested();
				string to2 = Path.Combine(text3, Path.GetFileName(item));
				CopyEntry(item, to2, token);
			}
			foreach (string item2 in Directory.EnumerateFileSystemEntries(text3))
			{
				string text4 = Path.Combine(to, Path.GetFileName(item2));
				if (Directory.Exists(item2))
				{
					Directory.Move(item2, text4);
				}
				else
				{
					File.Move(item2, text4);
				}
			}
		}
		catch
		{
			try
			{
				if (Directory.Exists(text3))
				{
					Directory.Delete(text3, recursive: true);
				}
			}
			catch
			{
			}
			throw;
		}
		try
		{
			if (Directory.Exists(text3))
			{
				Directory.Delete(text3, recursive: false);
			}
		}
		catch
		{
		}
		if (string.Equals(Path.TrimEndingDirectorySeparator(from), Path.TrimEndingDirectorySeparator(to), StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		try
		{
			if (Directory.Exists(from) && !Directory.EnumerateFileSystemEntries(from).Any())
			{
				Directory.Delete(from, recursive: false);
			}
		}
		catch
		{
		}
	}

	private static void CopyEntry(string from, string to, CancellationToken token)
	{
		token.ThrowIfCancellationRequested();
		if (Directory.Exists(from))
		{
			Directory.CreateDirectory(to);
			{
				foreach (string item in from name in new string[4] { "bjd-runtime.json", "game", "jre", ".bjd-source.json" }
					select Path.Combine(@from, name) into entry
					where File.Exists(entry) || Directory.Exists(entry)
					select entry)
				{
					CopyEntry(item, Path.Combine(to, Path.GetFileName(item)), token);
				}
				return;
			}
		}
		File.Copy(from, to, overwrite: false);
	}

	internal void SetEditionMode(string edition)
	{
		string text = edition;
		if ((!(text == "java") && !(text == "bedrock")) || 1 == 0)
		{
			throw new WebGuiFailure("无效的版本模式，仅支持 java 或 bedrock。");
		}
		if (peProxyManager != null && peProxyManager.GetStats().Count > 0)
		{
			throw new WebGuiFailure("有代理正在运行，请先关闭所有代理后再切换模式。");
		}
		editionMode = edition;
		peGameLaunch = null;
		Update((WebState s) => s with
		{
			EditionMode = edition
		});
		Note((edition == "bedrock") ? "已切换到基岩版模式。" : "已切换到 Java 版模式。", "success");
	}

	internal string GetEditionMode()
	{
		return editionMode;
	}

	private HttpClient CreatePeHttp()
	{
		return new HttpClient(new NetworkLoggingHandler(new HttpClientHandler()));
	}

	private BedrockProxyManager EnsurePeProxyManager()
	{
		if (peProxyManager != null)
		{
			return peProxyManager;
		}
		peProxyManager = new BedrockProxyManager();
		peProxyManager.OnLog += delegate(string msg)
		{
			Note(msg);
		};
		return peProxyManager;
	}

	private PeGameLaunch EnsurePeGameLaunch()
	{
		if (peGameLaunch != null)
		{
			return peGameLaunch;
		}
		HttpClient http = CreatePeHttp();
		peGameLaunch = new PeGameLaunch(new PlatformAuth(http), EnsurePeProxyManager(), authenticationOptions, editionMode == "bedrock", http);
		peGameLaunch.OnLog += delegate(string msg)
		{
			Note(msg);
		};
		return peGameLaunch;
	}

	internal async Task<PeServersResponse> ListPeServers(PeServersRequest request, CancellationToken ct)
	{
		PlatformSession platformSession = LoggedIn();
		IReadOnlyList<PeServer> source;
		if (editionMode == "bedrock")
		{
			G79PeNetworkApi g79PeNetworkApi = new G79PeNetworkApi(CreatePeHttp());
			IReadOnlyList<PeServer> readOnlyList = ((!(request.Mode == "rental")) ? (await g79PeNetworkApi.ListNetworkServersAsync(platformSession, request.Keyword, ct)) : (await g79PeNetworkApi.ListRentalServersAsync(platformSession, request.Keyword, ct)));
			source = readOnlyList;
		}
		else
		{
			PlatformAuth platformAuth = new PlatformAuth(CreatePeHttp());
			IReadOnlyList<PeServer> readOnlyList = ((!(request.Mode == "rental")) ? (await platformAuth.ListPeNetworkServers(platformSession, request.Keyword, ct)) : (await platformAuth.ListPeRentalServers(platformSession, request.Keyword, ct)));
			source = readOnlyList;
		}
		return new PeServersResponse(source.Select((PeServer s) => new PeServerOption(s.EntityId, s.Name, s.Brief, s.OnlineCount, s.ImageUrl)).ToArray());
	}

	internal async Task<PeServerDetailResponse> GetPeServerDetail(PeServerDetailRequest request, CancellationToken ct)
	{
		PlatformSession platformSession = LoggedIn();
		PeServerDetail peServerDetail = ((!(editionMode == "bedrock")) ? (await new PlatformAuth(CreatePeHttp()).GetPeServerDetail(platformSession, request.ServerId, ct)) : (await new G79PeNetworkApi(CreatePeHttp()).GetServerDetailAsync(platformSession, request.ServerId, ct)));
		return new PeServerDetailResponse(new PeServerDetailOption(peServerDetail.EntityId, peServerDetail.Name, peServerDetail.Brief, peServerDetail.OnlineCount, peServerDetail.ImageUrl, peServerDetail.Versions, peServerDetail.ServerAddress));
	}

	internal async Task<PeRolesResponse> ListPeRoles(PeRolesRequest request, CancellationToken ct)
	{
		PlatformSession platformSession = LoggedIn();
		return new PeRolesResponse((await new PlatformAuth(CreatePeHttp()).ListPeRoles(platformSession, request.ServerId, ct)).Select((PeRole r) => new PeRoleOption(r.RoleId, r.Name)).ToArray());
	}

	internal async Task<PeRolesResponse> CreatePeRole(PeCreateRoleRequest request, CancellationToken ct)
	{
		PlatformSession sess = LoggedIn();
		PlatformAuth auth = new PlatformAuth(CreatePeHttp());
		await auth.CreatePeRole(sess, request.ServerId, request.RoleName, ct);
		return new PeRolesResponse((await auth.ListPeRoles(sess, request.ServerId, ct)).Select((PeRole r) => new PeRoleOption(r.RoleId, r.Name)).ToArray());
	}

	internal async Task<PeLaunchResponse> LaunchPeProxy(PeLaunchRequest request, CancellationToken ct)
	{
		PlatformSession platformSession = LoggedIn();
		try
		{
			PeProxyRequest request2 = new PeProxyRequest(request.ServerId, request.AccountId, request.RoleId, request.Password, request.ServerName, request.MitmEnabled, request.AllowLan, null, 0, request.JavaBridge, request.BedrockGateway, request.BedrockGatewayPort);
			return new PeLaunchResponse(ToPeOption(await EnsurePeGameLaunch().LaunchAsync(platformSession, request2, ct)));
		}
		catch (WebGuiFailure)
		{
			throw;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (AuthFailure authFailure)
		{
			throw new WebGuiFailure("启动基岩代理失败：" + authFailure.Message, 502);
		}
		catch (Exception ex2)
		{
			throw new WebGuiFailure("启动基岩代理失败：" + ex2.GetType().Name + ": " + ex2.Message, 500);
		}
	}

	internal PeProxiesResponse ListPeProxies()
	{
		BedrockProxyManager bedrockProxyManager = EnsurePeProxyManager();
		PeProxyInstance[] source = bedrockProxyManager.ListProxies();
		PeProxyStats stats = bedrockProxyManager.GetStats();
		return new PeProxiesResponse(source.Select(ToPeOption).ToArray(), new PeProxyStatsOption(stats.Count, stats.MitmCount, stats.ConnectedCount));
	}

	internal async Task StopPeProxy(string id)
	{
		await EnsurePeProxyManager().StopProxyAsync(id);
	}

	internal async Task<int> StopAllPeProxies()
	{
		return await EnsurePeProxyManager().StopAllAsync();
	}

	internal PeCapturesResponse ListPeCaptures()
	{
		return new PeCapturesResponse(EnsurePeProxyManager().ListCaptures());
	}

	internal void UpdatePeSettings(PeSettings settings)
	{
		peSettings = settings;
	}

	internal PeSettings GetPeSettings()
	{
		return peSettings;
	}

	private static PeProxyInstanceOption ToPeOption(PeProxyInstance i)
	{
		return new PeProxyInstanceOption(i.Id, i.Mode, i.ListenEndpoint, i.RemoteEndpoint, i.HasClient, i.ClientAddress, i.ClientPort, i.MitmEnabled, i.AllowLan, i.StartedAt.ToString("o"), i.CaptureFilePath);
	}
}
