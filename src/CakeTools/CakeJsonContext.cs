using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace CakeTools;

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = false)]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(Settings))]
[JsonSerializable(typeof(StoredAccount))]
[JsonSerializable(typeof(StoredAccount[]))]
[JsonSerializable(typeof(AccountVault))]
[JsonSerializable(typeof(LegacyAccountVault))]
[JsonSerializable(typeof(WebState))]
[JsonSerializable(typeof(NativeModOption))]
[JsonSerializable(typeof(Announcement))]
[JsonSerializable(typeof(AuthBeginRequest))]
[JsonSerializable(typeof(AuthContinueRequest))]
[JsonSerializable(typeof(AccountLoginRequest))]
[JsonSerializable(typeof(AccountRenameRequest))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(SelectionRequest))]
[JsonSerializable(typeof(CreateRoleRequest))]
[JsonSerializable(typeof(BootstrapRequest))]
[JsonSerializable(typeof(EmptyRequest))]
[JsonSerializable(typeof(ProxyOptionsRequest))]
[JsonSerializable(typeof(ProxyModeRequest))]
[JsonSerializable(typeof(NetworkLoggingRequest))]
[JsonSerializable(typeof(ErrorResponse))]
[JsonSerializable(typeof(CsrfResponse))]
[JsonSerializable(typeof(PeServersRequest))]
[JsonSerializable(typeof(PeServerDetailRequest))]
[JsonSerializable(typeof(PeRolesRequest))]
[JsonSerializable(typeof(PeCreateRoleRequest))]
[JsonSerializable(typeof(PeLaunchRequest))]
[JsonSerializable(typeof(PeServersResponse))]
[JsonSerializable(typeof(PeServerDetailResponse))]
[JsonSerializable(typeof(PeRolesResponse))]
[JsonSerializable(typeof(PeLaunchResponse))]
[JsonSerializable(typeof(PeProxiesResponse))]
[JsonSerializable(typeof(PeCapturesResponse))]
[JsonSerializable(typeof(PeSettings))]
[JsonSerializable(typeof(EditionModeRequest))]
[JsonSerializable(typeof(JsonObject))]
[GeneratedCode("System.Text.Json.SourceGeneration", "8.0.14.42015")]
internal class CakeJsonContext : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<bool>? _Boolean;

	private JsonTypeInfo<AccountCredential>? _AccountCredential;

	private JsonTypeInfo<AccountLoginRequest>? _AccountLoginRequest;

	private JsonTypeInfo<AccountOption>? _AccountOption;

	private JsonTypeInfo<AccountOption[]>? _AccountOptionArray;

	private JsonTypeInfo<AccountRenameRequest>? _AccountRenameRequest;

	private JsonTypeInfo<AccountVault>? _AccountVault;

	private JsonTypeInfo<Announcement>? _Announcement;

	private JsonTypeInfo<AuthBeginRequest>? _AuthBeginRequest;

	private JsonTypeInfo<AuthContinueRequest>? _AuthContinueRequest;

	private JsonTypeInfo<BootstrapRequest>? _BootstrapRequest;

	private JsonTypeInfo<CreateRoleRequest>? _CreateRoleRequest;

	private JsonTypeInfo<CsrfResponse>? _CsrfResponse;

	private JsonTypeInfo<EditionModeRequest>? _EditionModeRequest;

	private JsonTypeInfo<EmptyRequest>? _EmptyRequest;

	private JsonTypeInfo<ErrorResponse>? _ErrorResponse;

	private JsonTypeInfo<ForwardingPresetOption>? _ForwardingPresetOption;

	private JsonTypeInfo<ForwardingPresetOption[]>? _ForwardingPresetOptionArray;

	private JsonTypeInfo<LauncherOption>? _LauncherOption;

	private JsonTypeInfo<LauncherOption[]>? _LauncherOptionArray;

	private JsonTypeInfo<LegacyAccountVault>? _LegacyAccountVault;

	private JsonTypeInfo<LegacyStoredAccount>? _LegacyStoredAccount;

	private JsonTypeInfo<LegacyStoredAccount[]>? _LegacyStoredAccountArray;

	private JsonTypeInfo<LoginRequest>? _LoginRequest;

	private JsonTypeInfo<NativeModOption>? _NativeModOption;

	private JsonTypeInfo<NativeModOption[]>? _NativeModOptionArray;

	private JsonTypeInfo<NetworkLoggingRequest>? _NetworkLoggingRequest;

	private JsonTypeInfo<PeCapturesResponse>? _PeCapturesResponse;

	private JsonTypeInfo<PeCreateRoleRequest>? _PeCreateRoleRequest;

	private JsonTypeInfo<PeLaunchRequest>? _PeLaunchRequest;

	private JsonTypeInfo<PeLaunchResponse>? _PeLaunchResponse;

	private JsonTypeInfo<PeProxiesResponse>? _PeProxiesResponse;

	private JsonTypeInfo<PeProxyInstanceOption>? _PeProxyInstanceOption;

	private JsonTypeInfo<PeProxyInstanceOption[]>? _PeProxyInstanceOptionArray;

	private JsonTypeInfo<PeProxyStatsOption>? _PeProxyStatsOption;

	private JsonTypeInfo<PeRoleOption>? _PeRoleOption;

	private JsonTypeInfo<PeRoleOption[]>? _PeRoleOptionArray;

	private JsonTypeInfo<PeRolesRequest>? _PeRolesRequest;

	private JsonTypeInfo<PeRolesResponse>? _PeRolesResponse;

	private JsonTypeInfo<PeServerDetailOption>? _PeServerDetailOption;

	private JsonTypeInfo<PeServerDetailRequest>? _PeServerDetailRequest;

	private JsonTypeInfo<PeServerDetailResponse>? _PeServerDetailResponse;

	private JsonTypeInfo<PeServerOption>? _PeServerOption;

	private JsonTypeInfo<PeServerOption[]>? _PeServerOptionArray;

	private JsonTypeInfo<PeServersRequest>? _PeServersRequest;

	private JsonTypeInfo<PeServersResponse>? _PeServersResponse;

	private JsonTypeInfo<PeSettings>? _PeSettings;

	private JsonTypeInfo<ProxyInstanceOption>? _ProxyInstanceOption;

	private JsonTypeInfo<ProxyInstanceOption[]>? _ProxyInstanceOptionArray;

	private JsonTypeInfo<ProxyModeRequest>? _ProxyModeRequest;

	private JsonTypeInfo<ProxyOptionsRequest>? _ProxyOptionsRequest;

	private JsonTypeInfo<RoleOption>? _RoleOption;

	private JsonTypeInfo<RoleOption[]>? _RoleOptionArray;

	private JsonTypeInfo<SelectedServer>? _SelectedServer;

	private JsonTypeInfo<SelectionRequest>? _SelectionRequest;

	private JsonTypeInfo<ServerOption>? _ServerOption;

	private JsonTypeInfo<ServerOption[]>? _ServerOptionArray;

	private JsonTypeInfo<Settings>? _Settings;

	private JsonTypeInfo<StatusEvent>? _StatusEvent;

	private JsonTypeInfo<StatusEvent[]>? _StatusEventArray;

	private JsonTypeInfo<StoredAccount>? _StoredAccount;

	private JsonTypeInfo<StoredAccount[]>? _StoredAccountArray;

	private JsonTypeInfo<WebChallenge>? _WebChallenge;

	private JsonTypeInfo<WebDiagnostic>? _WebDiagnostic;

	private JsonTypeInfo<WebDiagnostic[]>? _WebDiagnosticArray;

	private JsonTypeInfo<WebState>? _WebState;

	private JsonTypeInfo<Dictionary<string, string>>? _DictionaryStringString;

	private JsonTypeInfo<DateTimeOffset>? _DateTimeOffset;

	private JsonTypeInfo<JsonObject>? _JsonObject;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<int?>? _NullableInt32;

	private JsonTypeInfo<long>? _Int64;

	private JsonTypeInfo<long?>? _NullableInt64;

	private JsonTypeInfo<string>? _String;

	private JsonTypeInfo<string[]>? _StringArray;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		WriteIndented = false
	};

	private static readonly JsonEncodedText PropName_password = JsonEncodedText.Encode("password");

	private static readonly JsonEncodedText PropName_key = JsonEncodedText.Encode("key");

	private static readonly JsonEncodedText PropName_stopProxy = JsonEncodedText.Encode("stopProxy");

	private static readonly JsonEncodedText PropName_name = JsonEncodedText.Encode("name");

	private static readonly JsonEncodedText PropName_provider = JsonEncodedText.Encode("provider");

	private static readonly JsonEncodedText PropName_identifier = JsonEncodedText.Encode("identifier");

	private static readonly JsonEncodedText PropName_hasSavedLogin = JsonEncodedText.Encode("hasSavedLogin");

	private static readonly JsonEncodedText PropName_canLogin = JsonEncodedText.Encode("canLogin");

	private static readonly JsonEncodedText PropName_version = JsonEncodedText.Encode("version");

	private static readonly JsonEncodedText PropName_accounts = JsonEncodedText.Encode("accounts");

	private static readonly JsonEncodedText PropName_id = JsonEncodedText.Encode("id");

	private static readonly JsonEncodedText PropName_title = JsonEncodedText.Encode("title");

	private static readonly JsonEncodedText PropName_body = JsonEncodedText.Encode("body");

	private static readonly JsonEncodedText PropName_remember = JsonEncodedText.Encode("remember");

	private static readonly JsonEncodedText PropName_accountKey = JsonEncodedText.Encode("accountKey");

	private static readonly JsonEncodedText PropName_answer = JsonEncodedText.Encode("answer");

	private static readonly JsonEncodedText PropName_csrf = JsonEncodedText.Encode("csrf");

	private static readonly JsonEncodedText PropName_edition = JsonEncodedText.Encode("edition");

	private static readonly JsonEncodedText PropName_error = JsonEncodedText.Encode("error");

	private static readonly JsonEncodedText PropName_login = JsonEncodedText.Encode("login");

	private static readonly JsonEncodedText PropName_rolePreferences = JsonEncodedText.Encode("rolePreferences");

	private static readonly JsonEncodedText PropName_email = JsonEncodedText.Encode("email");

	private static readonly JsonEncodedText PropName_useSaved = JsonEncodedText.Encode("useSaved");

	private static readonly JsonEncodedText PropName_size = JsonEncodedText.Encode("size");

	private static readonly JsonEncodedText PropName_enabled = JsonEncodedText.Encode("enabled");

	private static readonly JsonEncodedText PropName_files = JsonEncodedText.Encode("files");

	private static readonly JsonEncodedText PropName_serverId = JsonEncodedText.Encode("serverId");

	private static readonly JsonEncodedText PropName_accountId = JsonEncodedText.Encode("accountId");

	private static readonly JsonEncodedText PropName_roleName = JsonEncodedText.Encode("roleName");

	private static readonly JsonEncodedText PropName_roleId = JsonEncodedText.Encode("roleId");

	private static readonly JsonEncodedText PropName_serverName = JsonEncodedText.Encode("serverName");

	private static readonly JsonEncodedText PropName_mitmEnabled = JsonEncodedText.Encode("mitmEnabled");

	private static readonly JsonEncodedText PropName_allowLan = JsonEncodedText.Encode("allowLan");

	private static readonly JsonEncodedText PropName_javaBridge = JsonEncodedText.Encode("javaBridge");

	private static readonly JsonEncodedText PropName_bedrockGateway = JsonEncodedText.Encode("bedrockGateway");

	private static readonly JsonEncodedText PropName_bedrockGatewayPort = JsonEncodedText.Encode("bedrockGatewayPort");

	private static readonly JsonEncodedText PropName_instance = JsonEncodedText.Encode("instance");

	private static readonly JsonEncodedText PropName_proxies = JsonEncodedText.Encode("proxies");

	private static readonly JsonEncodedText PropName_stats = JsonEncodedText.Encode("stats");

	private static readonly JsonEncodedText PropName_mode = JsonEncodedText.Encode("mode");

	private static readonly JsonEncodedText PropName_listenEndpoint = JsonEncodedText.Encode("listenEndpoint");

	private static readonly JsonEncodedText PropName_remoteEndpoint = JsonEncodedText.Encode("remoteEndpoint");

	private static readonly JsonEncodedText PropName_hasClient = JsonEncodedText.Encode("hasClient");

	private static readonly JsonEncodedText PropName_clientAddress = JsonEncodedText.Encode("clientAddress");

	private static readonly JsonEncodedText PropName_clientPort = JsonEncodedText.Encode("clientPort");

	private static readonly JsonEncodedText PropName_startedAt = JsonEncodedText.Encode("startedAt");

	private static readonly JsonEncodedText PropName_captureFilePath = JsonEncodedText.Encode("captureFilePath");

	private static readonly JsonEncodedText PropName_count = JsonEncodedText.Encode("count");

	private static readonly JsonEncodedText PropName_mitmCount = JsonEncodedText.Encode("mitmCount");

	private static readonly JsonEncodedText PropName_connectedCount = JsonEncodedText.Encode("connectedCount");

	private static readonly JsonEncodedText PropName_roles = JsonEncodedText.Encode("roles");

	private static readonly JsonEncodedText PropName_entityId = JsonEncodedText.Encode("entityId");

	private static readonly JsonEncodedText PropName_brief = JsonEncodedText.Encode("brief");

	private static readonly JsonEncodedText PropName_onlineCount = JsonEncodedText.Encode("onlineCount");

	private static readonly JsonEncodedText PropName_imageUrl = JsonEncodedText.Encode("imageUrl");

	private static readonly JsonEncodedText PropName_versions = JsonEncodedText.Encode("versions");

	private static readonly JsonEncodedText PropName_serverAddress = JsonEncodedText.Encode("serverAddress");

	private static readonly JsonEncodedText PropName_detail = JsonEncodedText.Encode("detail");

	private static readonly JsonEncodedText PropName_keyword = JsonEncodedText.Encode("keyword");

	private static readonly JsonEncodedText PropName_servers = JsonEncodedText.Encode("servers");

	private static readonly JsonEncodedText PropName_relayProtocol = JsonEncodedText.Encode("relayProtocol");

	private static readonly JsonEncodedText PropName_server = JsonEncodedText.Encode("server");

	private static readonly JsonEncodedText PropName_role = JsonEncodedText.Encode("role");

	private static readonly JsonEncodedText PropName_host = JsonEncodedText.Encode("host");

	private static readonly JsonEncodedText PropName_port = JsonEncodedText.Encode("port");

	private static readonly JsonEncodedText PropName_internalPort = JsonEncodedText.Encode("internalPort");

	private static readonly JsonEncodedText PropName_processId = JsonEncodedText.Encode("processId");

	private static readonly JsonEncodedText PropName_started = JsonEncodedText.Encode("started");

	private static readonly JsonEncodedText PropName_status = JsonEncodedText.Encode("status");

	private static readonly JsonEncodedText PropName_allowServerResourcePacks = JsonEncodedText.Encode("allowServerResourcePacks");

	private static readonly JsonEncodedText PropName_presetKey = JsonEncodedText.Encode("presetKey");

	private static readonly JsonEncodedText PropName_windowTitle = JsonEncodedText.Encode("windowTitle");

	private static readonly JsonEncodedText PropName_summary = JsonEncodedText.Encode("summary");

	private static readonly JsonEncodedText PropName_sauth = JsonEncodedText.Encode("sauth");

	private static readonly JsonEncodedText PropName_target = JsonEncodedText.Encode("target");

	private static readonly JsonEncodedText PropName_enableProxy = JsonEncodedText.Encode("enableProxy");

	private static readonly JsonEncodedText PropName_gameId = JsonEncodedText.Encode("gameId");

	private static readonly JsonEncodedText PropName_sequence = JsonEncodedText.Encode("sequence");

	private static readonly JsonEncodedText PropName_time = JsonEncodedText.Encode("time");

	private static readonly JsonEncodedText PropName_level = JsonEncodedText.Encode("level");

	private static readonly JsonEncodedText PropName_message = JsonEncodedText.Encode("message");

	private static readonly JsonEncodedText PropName_kind = JsonEncodedText.Encode("kind");

	private static readonly JsonEncodedText PropName_imageDataUrl = JsonEncodedText.Encode("imageDataUrl");

	private static readonly JsonEncodedText PropName_destination = JsonEncodedText.Encode("destination");

	private static readonly JsonEncodedText PropName_content = JsonEncodedText.Encode("content");

	private static readonly JsonEncodedText PropName_verificationUrl = JsonEncodedText.Encode("verificationUrl");

	private static readonly JsonEncodedText PropName_code = JsonEncodedText.Encode("code");

	private static readonly JsonEncodedText PropName_stage = JsonEncodedText.Encode("stage");

	private static readonly JsonEncodedText PropName_category = JsonEncodedText.Encode("category");

	private static readonly JsonEncodedText PropName_protocol = JsonEncodedText.Encode("protocol");

	private static readonly JsonEncodedText PropName_busy = JsonEncodedText.Encode("busy");

	private static readonly JsonEncodedText PropName_authenticated = JsonEncodedText.Encode("authenticated");

	private static readonly JsonEncodedText PropName_accountLabel = JsonEncodedText.Encode("accountLabel");

	private static readonly JsonEncodedText PropName_savedEmail = JsonEncodedText.Encode("savedEmail");

	private static readonly JsonEncodedText PropName_selectedServer = JsonEncodedText.Encode("selectedServer");

	private static readonly JsonEncodedText PropName_selectedRoleKey = JsonEncodedText.Encode("selectedRoleKey");

	private static readonly JsonEncodedText PropName_running = JsonEncodedText.Encode("running");

	private static readonly JsonEncodedText PropName_localAddress = JsonEncodedText.Encode("localAddress");

	private static readonly JsonEncodedText PropName_phase = JsonEncodedText.Encode("phase");

	private static readonly JsonEncodedText PropName_events = JsonEncodedText.Encode("events");

	private static readonly JsonEncodedText PropName_launchers = JsonEncodedText.Encode("launchers");

	private static readonly JsonEncodedText PropName_armed = JsonEncodedText.Encode("armed");

	private static readonly JsonEncodedText PropName_shuttingDown = JsonEncodedText.Encode("shuttingDown");

	private static readonly JsonEncodedText PropName_activeAccountKey = JsonEncodedText.Encode("activeAccountKey");

	private static readonly JsonEncodedText PropName_challenge = JsonEncodedText.Encode("challenge");

	private static readonly JsonEncodedText PropName_diagnostics = JsonEncodedText.Encode("diagnostics");

	private static readonly JsonEncodedText PropName_proxyMode = JsonEncodedText.Encode("proxyMode");

	private static readonly JsonEncodedText PropName_forwardingVersion = JsonEncodedText.Encode("forwardingVersion");

	private static readonly JsonEncodedText PropName_forwardingPresetKey = JsonEncodedText.Encode("forwardingPresetKey");

	private static readonly JsonEncodedText PropName_forwardingPresets = JsonEncodedText.Encode("forwardingPresets");

	private static readonly JsonEncodedText PropName_forwardingWindowTitle = JsonEncodedText.Encode("forwardingWindowTitle");

	private static readonly JsonEncodedText PropName_forwardingConfigMessage = JsonEncodedText.Encode("forwardingConfigMessage");

	private static readonly JsonEncodedText PropName_serverNotice = JsonEncodedText.Encode("serverNotice");

	private static readonly JsonEncodedText PropName_proxyInstances = JsonEncodedText.Encode("proxyInstances");

	private static readonly JsonEncodedText PropName_nativeMods = JsonEncodedText.Encode("nativeMods");

	private static readonly JsonEncodedText PropName_nativeDependenciesReady = JsonEncodedText.Encode("nativeDependenciesReady");

	private static readonly JsonEncodedText PropName_nativeDependenciesPath = JsonEncodedText.Encode("nativeDependenciesPath");

	private static readonly JsonEncodedText PropName_nativeDependenciesSource = JsonEncodedText.Encode("nativeDependenciesSource");

	private static readonly JsonEncodedText PropName_nativeDependenciesDetail = JsonEncodedText.Encode("nativeDependenciesDetail");

	private static readonly JsonEncodedText PropName_nativeDependenciesClientVersion = JsonEncodedText.Encode("nativeDependenciesClientVersion");

	private static readonly JsonEncodedText PropName_nativeDependenciesJavaPath = JsonEncodedText.Encode("nativeDependenciesJavaPath");

	private static readonly JsonEncodedText PropName_heartbeatStatus = JsonEncodedText.Encode("heartbeatStatus");

	private static readonly JsonEncodedText PropName_heartbeatDetail = JsonEncodedText.Encode("heartbeatDetail");

	private static readonly JsonEncodedText PropName_lastHeartbeatUnix = JsonEncodedText.Encode("lastHeartbeatUnix");

	private static readonly JsonEncodedText PropName_heartbeatForced = JsonEncodedText.Encode("heartbeatForced");

	private static readonly JsonEncodedText PropName_updateAvailable = JsonEncodedText.Encode("updateAvailable");

	private static readonly JsonEncodedText PropName_updateMandatory = JsonEncodedText.Encode("updateMandatory");

	private static readonly JsonEncodedText PropName_updateVersion = JsonEncodedText.Encode("updateVersion");

	private static readonly JsonEncodedText PropName_updateNotes = JsonEncodedText.Encode("updateNotes");

	private static readonly JsonEncodedText PropName_announcement = JsonEncodedText.Encode("announcement");

	private static readonly JsonEncodedText PropName_networkLogging = JsonEncodedText.Encode("networkLogging");

	private static readonly JsonEncodedText PropName_currentVersion = JsonEncodedText.Encode("currentVersion");

	private static readonly JsonEncodedText PropName_editionMode = JsonEncodedText.Encode("editionMode");

	public JsonTypeInfo<bool> Boolean => _Boolean ?? (_Boolean = (JsonTypeInfo<bool>)base.Options.GetTypeInfo(typeof(bool)));

	public JsonTypeInfo<AccountCredential> AccountCredential => _AccountCredential ?? (_AccountCredential = (JsonTypeInfo<AccountCredential>)base.Options.GetTypeInfo(typeof(AccountCredential)));

	public JsonTypeInfo<AccountLoginRequest> AccountLoginRequest => _AccountLoginRequest ?? (_AccountLoginRequest = (JsonTypeInfo<AccountLoginRequest>)base.Options.GetTypeInfo(typeof(AccountLoginRequest)));

	public JsonTypeInfo<AccountOption> AccountOption => _AccountOption ?? (_AccountOption = (JsonTypeInfo<AccountOption>)base.Options.GetTypeInfo(typeof(AccountOption)));

	public JsonTypeInfo<AccountOption[]> AccountOptionArray => _AccountOptionArray ?? (_AccountOptionArray = (JsonTypeInfo<AccountOption[]>)base.Options.GetTypeInfo(typeof(AccountOption[])));

	public JsonTypeInfo<AccountRenameRequest> AccountRenameRequest => _AccountRenameRequest ?? (_AccountRenameRequest = (JsonTypeInfo<AccountRenameRequest>)base.Options.GetTypeInfo(typeof(AccountRenameRequest)));

	public JsonTypeInfo<AccountVault> AccountVault => _AccountVault ?? (_AccountVault = (JsonTypeInfo<AccountVault>)base.Options.GetTypeInfo(typeof(AccountVault)));

	public JsonTypeInfo<Announcement> Announcement => _Announcement ?? (_Announcement = (JsonTypeInfo<Announcement>)base.Options.GetTypeInfo(typeof(Announcement)));

	public JsonTypeInfo<AuthBeginRequest> AuthBeginRequest => _AuthBeginRequest ?? (_AuthBeginRequest = (JsonTypeInfo<AuthBeginRequest>)base.Options.GetTypeInfo(typeof(AuthBeginRequest)));

	public JsonTypeInfo<AuthContinueRequest> AuthContinueRequest => _AuthContinueRequest ?? (_AuthContinueRequest = (JsonTypeInfo<AuthContinueRequest>)base.Options.GetTypeInfo(typeof(AuthContinueRequest)));

	public JsonTypeInfo<BootstrapRequest> BootstrapRequest => _BootstrapRequest ?? (_BootstrapRequest = (JsonTypeInfo<BootstrapRequest>)base.Options.GetTypeInfo(typeof(BootstrapRequest)));

	public JsonTypeInfo<CreateRoleRequest> CreateRoleRequest => _CreateRoleRequest ?? (_CreateRoleRequest = (JsonTypeInfo<CreateRoleRequest>)base.Options.GetTypeInfo(typeof(CreateRoleRequest)));

	public JsonTypeInfo<CsrfResponse> CsrfResponse => _CsrfResponse ?? (_CsrfResponse = (JsonTypeInfo<CsrfResponse>)base.Options.GetTypeInfo(typeof(CsrfResponse)));

	public JsonTypeInfo<EditionModeRequest> EditionModeRequest => _EditionModeRequest ?? (_EditionModeRequest = (JsonTypeInfo<EditionModeRequest>)base.Options.GetTypeInfo(typeof(EditionModeRequest)));

	public JsonTypeInfo<EmptyRequest> EmptyRequest => _EmptyRequest ?? (_EmptyRequest = (JsonTypeInfo<EmptyRequest>)base.Options.GetTypeInfo(typeof(EmptyRequest)));

	public JsonTypeInfo<ErrorResponse> ErrorResponse => _ErrorResponse ?? (_ErrorResponse = (JsonTypeInfo<ErrorResponse>)base.Options.GetTypeInfo(typeof(ErrorResponse)));

	public JsonTypeInfo<ForwardingPresetOption> ForwardingPresetOption => _ForwardingPresetOption ?? (_ForwardingPresetOption = (JsonTypeInfo<ForwardingPresetOption>)base.Options.GetTypeInfo(typeof(ForwardingPresetOption)));

	public JsonTypeInfo<ForwardingPresetOption[]> ForwardingPresetOptionArray => _ForwardingPresetOptionArray ?? (_ForwardingPresetOptionArray = (JsonTypeInfo<ForwardingPresetOption[]>)base.Options.GetTypeInfo(typeof(ForwardingPresetOption[])));

	public JsonTypeInfo<LauncherOption> LauncherOption => _LauncherOption ?? (_LauncherOption = (JsonTypeInfo<LauncherOption>)base.Options.GetTypeInfo(typeof(LauncherOption)));

	public JsonTypeInfo<LauncherOption[]> LauncherOptionArray => _LauncherOptionArray ?? (_LauncherOptionArray = (JsonTypeInfo<LauncherOption[]>)base.Options.GetTypeInfo(typeof(LauncherOption[])));

	public JsonTypeInfo<LegacyAccountVault> LegacyAccountVault => _LegacyAccountVault ?? (_LegacyAccountVault = (JsonTypeInfo<LegacyAccountVault>)base.Options.GetTypeInfo(typeof(LegacyAccountVault)));

	public JsonTypeInfo<LegacyStoredAccount> LegacyStoredAccount => _LegacyStoredAccount ?? (_LegacyStoredAccount = (JsonTypeInfo<LegacyStoredAccount>)base.Options.GetTypeInfo(typeof(LegacyStoredAccount)));

	public JsonTypeInfo<LegacyStoredAccount[]> LegacyStoredAccountArray => _LegacyStoredAccountArray ?? (_LegacyStoredAccountArray = (JsonTypeInfo<LegacyStoredAccount[]>)base.Options.GetTypeInfo(typeof(LegacyStoredAccount[])));

	public JsonTypeInfo<LoginRequest> LoginRequest => _LoginRequest ?? (_LoginRequest = (JsonTypeInfo<LoginRequest>)base.Options.GetTypeInfo(typeof(LoginRequest)));

	public JsonTypeInfo<NativeModOption> NativeModOption => _NativeModOption ?? (_NativeModOption = (JsonTypeInfo<NativeModOption>)base.Options.GetTypeInfo(typeof(NativeModOption)));

	public JsonTypeInfo<NativeModOption[]> NativeModOptionArray => _NativeModOptionArray ?? (_NativeModOptionArray = (JsonTypeInfo<NativeModOption[]>)base.Options.GetTypeInfo(typeof(NativeModOption[])));

	public JsonTypeInfo<NetworkLoggingRequest> NetworkLoggingRequest => _NetworkLoggingRequest ?? (_NetworkLoggingRequest = (JsonTypeInfo<NetworkLoggingRequest>)base.Options.GetTypeInfo(typeof(NetworkLoggingRequest)));

	public JsonTypeInfo<PeCapturesResponse> PeCapturesResponse => _PeCapturesResponse ?? (_PeCapturesResponse = (JsonTypeInfo<PeCapturesResponse>)base.Options.GetTypeInfo(typeof(PeCapturesResponse)));

	public JsonTypeInfo<PeCreateRoleRequest> PeCreateRoleRequest => _PeCreateRoleRequest ?? (_PeCreateRoleRequest = (JsonTypeInfo<PeCreateRoleRequest>)base.Options.GetTypeInfo(typeof(PeCreateRoleRequest)));

	public JsonTypeInfo<PeLaunchRequest> PeLaunchRequest => _PeLaunchRequest ?? (_PeLaunchRequest = (JsonTypeInfo<PeLaunchRequest>)base.Options.GetTypeInfo(typeof(PeLaunchRequest)));

	public JsonTypeInfo<PeLaunchResponse> PeLaunchResponse => _PeLaunchResponse ?? (_PeLaunchResponse = (JsonTypeInfo<PeLaunchResponse>)base.Options.GetTypeInfo(typeof(PeLaunchResponse)));

	public JsonTypeInfo<PeProxiesResponse> PeProxiesResponse => _PeProxiesResponse ?? (_PeProxiesResponse = (JsonTypeInfo<PeProxiesResponse>)base.Options.GetTypeInfo(typeof(PeProxiesResponse)));

	public JsonTypeInfo<PeProxyInstanceOption> PeProxyInstanceOption => _PeProxyInstanceOption ?? (_PeProxyInstanceOption = (JsonTypeInfo<PeProxyInstanceOption>)base.Options.GetTypeInfo(typeof(PeProxyInstanceOption)));

	public JsonTypeInfo<PeProxyInstanceOption[]> PeProxyInstanceOptionArray => _PeProxyInstanceOptionArray ?? (_PeProxyInstanceOptionArray = (JsonTypeInfo<PeProxyInstanceOption[]>)base.Options.GetTypeInfo(typeof(PeProxyInstanceOption[])));

	public JsonTypeInfo<PeProxyStatsOption> PeProxyStatsOption => _PeProxyStatsOption ?? (_PeProxyStatsOption = (JsonTypeInfo<PeProxyStatsOption>)base.Options.GetTypeInfo(typeof(PeProxyStatsOption)));

	public JsonTypeInfo<PeRoleOption> PeRoleOption => _PeRoleOption ?? (_PeRoleOption = (JsonTypeInfo<PeRoleOption>)base.Options.GetTypeInfo(typeof(PeRoleOption)));

	public JsonTypeInfo<PeRoleOption[]> PeRoleOptionArray => _PeRoleOptionArray ?? (_PeRoleOptionArray = (JsonTypeInfo<PeRoleOption[]>)base.Options.GetTypeInfo(typeof(PeRoleOption[])));

	public JsonTypeInfo<PeRolesRequest> PeRolesRequest => _PeRolesRequest ?? (_PeRolesRequest = (JsonTypeInfo<PeRolesRequest>)base.Options.GetTypeInfo(typeof(PeRolesRequest)));

	public JsonTypeInfo<PeRolesResponse> PeRolesResponse => _PeRolesResponse ?? (_PeRolesResponse = (JsonTypeInfo<PeRolesResponse>)base.Options.GetTypeInfo(typeof(PeRolesResponse)));

	public JsonTypeInfo<PeServerDetailOption> PeServerDetailOption => _PeServerDetailOption ?? (_PeServerDetailOption = (JsonTypeInfo<PeServerDetailOption>)base.Options.GetTypeInfo(typeof(PeServerDetailOption)));

	public JsonTypeInfo<PeServerDetailRequest> PeServerDetailRequest => _PeServerDetailRequest ?? (_PeServerDetailRequest = (JsonTypeInfo<PeServerDetailRequest>)base.Options.GetTypeInfo(typeof(PeServerDetailRequest)));

	public JsonTypeInfo<PeServerDetailResponse> PeServerDetailResponse => _PeServerDetailResponse ?? (_PeServerDetailResponse = (JsonTypeInfo<PeServerDetailResponse>)base.Options.GetTypeInfo(typeof(PeServerDetailResponse)));

	public JsonTypeInfo<PeServerOption> PeServerOption => _PeServerOption ?? (_PeServerOption = (JsonTypeInfo<PeServerOption>)base.Options.GetTypeInfo(typeof(PeServerOption)));

	public JsonTypeInfo<PeServerOption[]> PeServerOptionArray => _PeServerOptionArray ?? (_PeServerOptionArray = (JsonTypeInfo<PeServerOption[]>)base.Options.GetTypeInfo(typeof(PeServerOption[])));

	public JsonTypeInfo<PeServersRequest> PeServersRequest => _PeServersRequest ?? (_PeServersRequest = (JsonTypeInfo<PeServersRequest>)base.Options.GetTypeInfo(typeof(PeServersRequest)));

	public JsonTypeInfo<PeServersResponse> PeServersResponse => _PeServersResponse ?? (_PeServersResponse = (JsonTypeInfo<PeServersResponse>)base.Options.GetTypeInfo(typeof(PeServersResponse)));

	public JsonTypeInfo<PeSettings> PeSettings => _PeSettings ?? (_PeSettings = (JsonTypeInfo<PeSettings>)base.Options.GetTypeInfo(typeof(PeSettings)));

	public JsonTypeInfo<ProxyInstanceOption> ProxyInstanceOption => _ProxyInstanceOption ?? (_ProxyInstanceOption = (JsonTypeInfo<ProxyInstanceOption>)base.Options.GetTypeInfo(typeof(ProxyInstanceOption)));

	public JsonTypeInfo<ProxyInstanceOption[]> ProxyInstanceOptionArray => _ProxyInstanceOptionArray ?? (_ProxyInstanceOptionArray = (JsonTypeInfo<ProxyInstanceOption[]>)base.Options.GetTypeInfo(typeof(ProxyInstanceOption[])));

	public JsonTypeInfo<ProxyModeRequest> ProxyModeRequest => _ProxyModeRequest ?? (_ProxyModeRequest = (JsonTypeInfo<ProxyModeRequest>)base.Options.GetTypeInfo(typeof(ProxyModeRequest)));

	public JsonTypeInfo<ProxyOptionsRequest> ProxyOptionsRequest => _ProxyOptionsRequest ?? (_ProxyOptionsRequest = (JsonTypeInfo<ProxyOptionsRequest>)base.Options.GetTypeInfo(typeof(ProxyOptionsRequest)));

	public JsonTypeInfo<RoleOption> RoleOption => _RoleOption ?? (_RoleOption = (JsonTypeInfo<RoleOption>)base.Options.GetTypeInfo(typeof(RoleOption)));

	public JsonTypeInfo<RoleOption[]> RoleOptionArray => _RoleOptionArray ?? (_RoleOptionArray = (JsonTypeInfo<RoleOption[]>)base.Options.GetTypeInfo(typeof(RoleOption[])));

	public JsonTypeInfo<SelectedServer> SelectedServer => _SelectedServer ?? (_SelectedServer = (JsonTypeInfo<SelectedServer>)base.Options.GetTypeInfo(typeof(SelectedServer)));

	public JsonTypeInfo<SelectionRequest> SelectionRequest => _SelectionRequest ?? (_SelectionRequest = (JsonTypeInfo<SelectionRequest>)base.Options.GetTypeInfo(typeof(SelectionRequest)));

	public JsonTypeInfo<ServerOption> ServerOption => _ServerOption ?? (_ServerOption = (JsonTypeInfo<ServerOption>)base.Options.GetTypeInfo(typeof(ServerOption)));

	public JsonTypeInfo<ServerOption[]> ServerOptionArray => _ServerOptionArray ?? (_ServerOptionArray = (JsonTypeInfo<ServerOption[]>)base.Options.GetTypeInfo(typeof(ServerOption[])));

	public JsonTypeInfo<Settings> Settings => _Settings ?? (_Settings = (JsonTypeInfo<Settings>)base.Options.GetTypeInfo(typeof(Settings)));

	public JsonTypeInfo<StatusEvent> StatusEvent => _StatusEvent ?? (_StatusEvent = (JsonTypeInfo<StatusEvent>)base.Options.GetTypeInfo(typeof(StatusEvent)));

	public JsonTypeInfo<StatusEvent[]> StatusEventArray => _StatusEventArray ?? (_StatusEventArray = (JsonTypeInfo<StatusEvent[]>)base.Options.GetTypeInfo(typeof(StatusEvent[])));

	public JsonTypeInfo<StoredAccount> StoredAccount => _StoredAccount ?? (_StoredAccount = (JsonTypeInfo<StoredAccount>)base.Options.GetTypeInfo(typeof(StoredAccount)));

	public JsonTypeInfo<StoredAccount[]> StoredAccountArray => _StoredAccountArray ?? (_StoredAccountArray = (JsonTypeInfo<StoredAccount[]>)base.Options.GetTypeInfo(typeof(StoredAccount[])));

	public JsonTypeInfo<WebChallenge> WebChallenge => _WebChallenge ?? (_WebChallenge = (JsonTypeInfo<WebChallenge>)base.Options.GetTypeInfo(typeof(WebChallenge)));

	public JsonTypeInfo<WebDiagnostic> WebDiagnostic => _WebDiagnostic ?? (_WebDiagnostic = (JsonTypeInfo<WebDiagnostic>)base.Options.GetTypeInfo(typeof(WebDiagnostic)));

	public JsonTypeInfo<WebDiagnostic[]> WebDiagnosticArray => _WebDiagnosticArray ?? (_WebDiagnosticArray = (JsonTypeInfo<WebDiagnostic[]>)base.Options.GetTypeInfo(typeof(WebDiagnostic[])));

	public JsonTypeInfo<WebState> WebState => _WebState ?? (_WebState = (JsonTypeInfo<WebState>)base.Options.GetTypeInfo(typeof(WebState)));

	public JsonTypeInfo<Dictionary<string, string>> DictionaryStringString => _DictionaryStringString ?? (_DictionaryStringString = (JsonTypeInfo<Dictionary<string, string>>)base.Options.GetTypeInfo(typeof(Dictionary<string, string>)));

	public JsonTypeInfo<DateTimeOffset> DateTimeOffset => _DateTimeOffset ?? (_DateTimeOffset = (JsonTypeInfo<DateTimeOffset>)base.Options.GetTypeInfo(typeof(DateTimeOffset)));

	public JsonTypeInfo<JsonObject> JsonObject => _JsonObject ?? (_JsonObject = (JsonTypeInfo<JsonObject>)base.Options.GetTypeInfo(typeof(JsonObject)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)base.Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<int?> NullableInt32 => _NullableInt32 ?? (_NullableInt32 = (JsonTypeInfo<int?>)base.Options.GetTypeInfo(typeof(int?)));

	public JsonTypeInfo<long> Int64 => _Int64 ?? (_Int64 = (JsonTypeInfo<long>)base.Options.GetTypeInfo(typeof(long)));

	public JsonTypeInfo<long?> NullableInt64 => _NullableInt64 ?? (_NullableInt64 = (JsonTypeInfo<long?>)base.Options.GetTypeInfo(typeof(long?)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public JsonTypeInfo<string[]> StringArray => _StringArray ?? (_StringArray = (JsonTypeInfo<string[]>)base.Options.GetTypeInfo(typeof(string[])));

	public static CakeJsonContext Default { get; } = new CakeJsonContext(new JsonSerializerOptions(s_defaultOptions));

	protected override JsonSerializerOptions? GeneratedSerializerOptions { get; } = s_defaultOptions;

	private JsonTypeInfo<bool> Create_Boolean(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<bool> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<bool>(options, JsonMetadataServices.BooleanConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<AccountCredential> Create_AccountCredential(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountCredential> jsonTypeInfo))
		{
			JsonObjectInfoValues<AccountCredential> objectInfo = new JsonObjectInfoValues<AccountCredential>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AccountCredential((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AccountCredentialPropInit(options),
				ConstructorParameterMetadataInitializer = AccountCredentialCtorParamInit,
				SerializeHandler = AccountCredentialSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AccountCredentialPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountCredential),
			Converter = null,
			Getter = (object obj) => ((AccountCredential)obj).Password,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Password",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void AccountCredentialSerializeHandler(Utf8JsonWriter writer, AccountCredential? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_password, value.Password);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AccountCredentialCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Password",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<AccountLoginRequest> Create_AccountLoginRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountLoginRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<AccountLoginRequest> objectInfo = new JsonObjectInfoValues<AccountLoginRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AccountLoginRequest((string)args[0], (bool)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AccountLoginRequestPropInit(options),
				ConstructorParameterMetadataInitializer = AccountLoginRequestCtorParamInit,
				SerializeHandler = AccountLoginRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AccountLoginRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountLoginRequest),
			Converter = null,
			Getter = (object obj) => ((AccountLoginRequest)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<bool> propertyInfo2 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountLoginRequest),
			Converter = null,
			Getter = (object obj) => ((AccountLoginRequest)obj).StopProxy,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "StopProxy",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void AccountLoginRequestSerializeHandler(Utf8JsonWriter writer, AccountLoginRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteBoolean(PropName_stopProxy, value.StopProxy);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AccountLoginRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "StopProxy",
				ParameterType = typeof(bool),
				Position = 1,
				HasDefaultValue = true,
				DefaultValue = false
			}
		};
	}

	private JsonTypeInfo<AccountOption> Create_AccountOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<AccountOption> objectInfo = new JsonObjectInfoValues<AccountOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AccountOption((string)args[0], (string)args[1], (string)args[2], (string)args[3], (bool)args[4])
				{
					CanLogin = (bool)args[5]
				},
				PropertyMetadataInitializer = (JsonSerializerContext _) => AccountOptionPropInit(options),
				ConstructorParameterMetadataInitializer = AccountOptionCtorParamInit,
				SerializeHandler = AccountOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AccountOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountOption),
			Converter = null,
			Getter = (object obj) => ((AccountOption)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountOption),
			Converter = null,
			Getter = (object obj) => ((AccountOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountOption),
			Converter = null,
			Getter = (object obj) => ((AccountOption)obj).Provider,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Provider",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountOption),
			Converter = null,
			Getter = (object obj) => ((AccountOption)obj).Identifier,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Identifier",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountOption),
			Converter = null,
			Getter = (object obj) => ((AccountOption)obj).HasSavedLogin,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HasSavedLogin",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<bool> propertyInfo6 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountOption),
			Converter = null,
			Getter = (object obj) => ((AccountOption)obj).CanLogin,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "CanLogin",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void AccountOptionSerializeHandler(Utf8JsonWriter writer, AccountOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_provider, value.Provider);
		writer.WriteString(PropName_identifier, value.Identifier);
		writer.WriteBoolean(PropName_hasSavedLogin, value.HasSavedLogin);
		writer.WriteBoolean(PropName_canLogin, value.CanLogin);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AccountOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Provider",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Identifier",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "HasSavedLogin",
				ParameterType = typeof(bool),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "CanLogin",
				ParameterType = typeof(bool),
				Position = 5
			}
		};
	}

	private JsonTypeInfo<AccountOption[]> Create_AccountOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<AccountOption[]> collectionInfo = new JsonCollectionInfoValues<AccountOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = AccountOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void AccountOptionArraySerializeHandler(Utf8JsonWriter writer, AccountOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			AccountOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<AccountRenameRequest> Create_AccountRenameRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountRenameRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<AccountRenameRequest> objectInfo = new JsonObjectInfoValues<AccountRenameRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AccountRenameRequest((string)args[0], (string)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AccountRenameRequestPropInit(options),
				ConstructorParameterMetadataInitializer = AccountRenameRequestCtorParamInit,
				SerializeHandler = AccountRenameRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AccountRenameRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountRenameRequest),
			Converter = null,
			Getter = (object obj) => ((AccountRenameRequest)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountRenameRequest),
			Converter = null,
			Getter = (object obj) => ((AccountRenameRequest)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void AccountRenameRequestSerializeHandler(Utf8JsonWriter writer, AccountRenameRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AccountRenameRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<AccountVault> Create_AccountVault(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountVault> jsonTypeInfo))
		{
			JsonObjectInfoValues<AccountVault> objectInfo = new JsonObjectInfoValues<AccountVault>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AccountVault((int)args[0], (StoredAccount[])args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AccountVaultPropInit(options),
				ConstructorParameterMetadataInitializer = AccountVaultCtorParamInit,
				SerializeHandler = AccountVaultSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AccountVaultPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountVault),
			Converter = null,
			Getter = (object obj) => ((AccountVault)obj).Version,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<StoredAccount[]> propertyInfo2 = new JsonPropertyInfoValues<StoredAccount[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountVault),
			Converter = null,
			Getter = (object obj) => ((AccountVault)obj).Accounts,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Accounts",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void AccountVaultSerializeHandler(Utf8JsonWriter writer, AccountVault? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_version, value.Version);
		writer.WritePropertyName(PropName_accounts);
		StoredAccountArraySerializeHandler(writer, value.Accounts);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AccountVaultCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Version",
				ParameterType = typeof(int),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "Accounts",
				ParameterType = typeof(StoredAccount[]),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<Announcement> Create_Announcement(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Announcement> jsonTypeInfo))
		{
			JsonObjectInfoValues<Announcement> objectInfo = new JsonObjectInfoValues<Announcement>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new Announcement((string)args[0], (string)args[1], (string)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AnnouncementPropInit(options),
				ConstructorParameterMetadataInitializer = AnnouncementCtorParamInit,
				SerializeHandler = AnnouncementSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AnnouncementPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Announcement),
			Converter = null,
			Getter = (object obj) => ((Announcement)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Announcement),
			Converter = null,
			Getter = (object obj) => ((Announcement)obj).Title,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Title",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Announcement),
			Converter = null,
			Getter = (object obj) => ((Announcement)obj).Body,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Body",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void AnnouncementSerializeHandler(Utf8JsonWriter writer, Announcement? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_id, value.Id);
		writer.WriteString(PropName_title, value.Title);
		writer.WriteString(PropName_body, value.Body);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AnnouncementCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Title",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Body",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<AuthBeginRequest> Create_AuthBeginRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AuthBeginRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<AuthBeginRequest> objectInfo = new JsonObjectInfoValues<AuthBeginRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AuthBeginRequest((string)args[0], (string)args[1], (string)args[2], (bool)args[3], (string)args[4], (string)args[5]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AuthBeginRequestPropInit(options),
				ConstructorParameterMetadataInitializer = AuthBeginRequestCtorParamInit,
				SerializeHandler = AuthBeginRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AuthBeginRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthBeginRequest),
			Converter = null,
			Getter = (object obj) => ((AuthBeginRequest)obj).Provider,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Provider",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthBeginRequest),
			Converter = null,
			Getter = (object obj) => ((AuthBeginRequest)obj).Identifier,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Identifier",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthBeginRequest),
			Converter = null,
			Getter = (object obj) => ((AuthBeginRequest)obj).Password,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Password",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<bool> propertyInfo4 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthBeginRequest),
			Converter = null,
			Getter = (object obj) => ((AuthBeginRequest)obj).Remember,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Remember",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthBeginRequest),
			Converter = null,
			Getter = (object obj) => ((AuthBeginRequest)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthBeginRequest),
			Converter = null,
			Getter = (object obj) => ((AuthBeginRequest)obj).AccountKey,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AccountKey",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void AuthBeginRequestSerializeHandler(Utf8JsonWriter writer, AuthBeginRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_provider, value.Provider);
		writer.WriteString(PropName_identifier, value.Identifier);
		writer.WriteString(PropName_password, value.Password);
		writer.WriteBoolean(PropName_remember, value.Remember);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_accountKey, value.AccountKey);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AuthBeginRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "Provider",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Identifier",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Password",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new JsonParameterInfoValues
			{
				Name = "Remember",
				ParameterType = typeof(bool),
				Position = 3,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new JsonParameterInfoValues
			{
				Name = "AccountKey",
				ParameterType = typeof(string),
				Position = 5,
				HasDefaultValue = true,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<AuthContinueRequest> Create_AuthContinueRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AuthContinueRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<AuthContinueRequest> objectInfo = new JsonObjectInfoValues<AuthContinueRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AuthContinueRequest((string)args[0], (string)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AuthContinueRequestPropInit(options),
				ConstructorParameterMetadataInitializer = AuthContinueRequestCtorParamInit,
				SerializeHandler = AuthContinueRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AuthContinueRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthContinueRequest),
			Converter = null,
			Getter = (object obj) => ((AuthContinueRequest)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AuthContinueRequest),
			Converter = null,
			Getter = (object obj) => ((AuthContinueRequest)obj).Answer,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Answer",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void AuthContinueRequestSerializeHandler(Utf8JsonWriter writer, AuthContinueRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_answer, value.Answer);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AuthContinueRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Answer",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<BootstrapRequest> Create_BootstrapRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<BootstrapRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<BootstrapRequest> objectInfo = new JsonObjectInfoValues<BootstrapRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new BootstrapRequest((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => BootstrapRequestPropInit(options),
				ConstructorParameterMetadataInitializer = BootstrapRequestCtorParamInit,
				SerializeHandler = BootstrapRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] BootstrapRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(BootstrapRequest),
			Converter = null,
			Getter = (object obj) => ((BootstrapRequest)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void BootstrapRequestSerializeHandler(Utf8JsonWriter writer, BootstrapRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] BootstrapRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<CreateRoleRequest> Create_CreateRoleRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<CreateRoleRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<CreateRoleRequest> objectInfo = new JsonObjectInfoValues<CreateRoleRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new CreateRoleRequest((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => CreateRoleRequestPropInit(options),
				ConstructorParameterMetadataInitializer = CreateRoleRequestCtorParamInit,
				SerializeHandler = CreateRoleRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] CreateRoleRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CreateRoleRequest),
			Converter = null,
			Getter = (object obj) => ((CreateRoleRequest)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void CreateRoleRequestSerializeHandler(Utf8JsonWriter writer, CreateRoleRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_name, value.Name);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] CreateRoleRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<CsrfResponse> Create_CsrfResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<CsrfResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<CsrfResponse> objectInfo = new JsonObjectInfoValues<CsrfResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new CsrfResponse((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => CsrfResponsePropInit(options),
				ConstructorParameterMetadataInitializer = CsrfResponseCtorParamInit,
				SerializeHandler = CsrfResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] CsrfResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CsrfResponse),
			Converter = null,
			Getter = (object obj) => ((CsrfResponse)obj).Csrf,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Csrf",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void CsrfResponseSerializeHandler(Utf8JsonWriter writer, CsrfResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_csrf, value.Csrf);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] CsrfResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Csrf",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<EditionModeRequest> Create_EditionModeRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<EditionModeRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<EditionModeRequest> objectInfo = new JsonObjectInfoValues<EditionModeRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new EditionModeRequest((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => EditionModeRequestPropInit(options),
				ConstructorParameterMetadataInitializer = EditionModeRequestCtorParamInit,
				SerializeHandler = EditionModeRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] EditionModeRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(EditionModeRequest),
			Converter = null,
			Getter = (object obj) => ((EditionModeRequest)obj).Edition,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Edition",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		return array;
	}

	private void EditionModeRequestSerializeHandler(Utf8JsonWriter writer, EditionModeRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_edition, value.Edition);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] EditionModeRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Edition",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<EmptyRequest> Create_EmptyRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<EmptyRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<EmptyRequest> objectInfo = new JsonObjectInfoValues<EmptyRequest>
			{
				ObjectCreator = () => new EmptyRequest(),
				ObjectWithParameterizedConstructorCreator = null,
				PropertyMetadataInitializer = (JsonSerializerContext _) => EmptyRequestPropInit(options),
				ConstructorParameterMetadataInitializer = null,
				SerializeHandler = EmptyRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] EmptyRequestPropInit(JsonSerializerOptions options)
	{
		return new JsonPropertyInfo[0];
	}

	private void EmptyRequestSerializeHandler(Utf8JsonWriter writer, EmptyRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteEndObject();
	}

	private JsonTypeInfo<ErrorResponse> Create_ErrorResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ErrorResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<ErrorResponse> objectInfo = new JsonObjectInfoValues<ErrorResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ErrorResponse((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ErrorResponsePropInit(options),
				ConstructorParameterMetadataInitializer = ErrorResponseCtorParamInit,
				SerializeHandler = ErrorResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ErrorResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ErrorResponse),
			Converter = null,
			Getter = (object obj) => ((ErrorResponse)obj).Error,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Error",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void ErrorResponseSerializeHandler(Utf8JsonWriter writer, ErrorResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_error, value.Error);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ErrorResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Error",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<ForwardingPresetOption> Create_ForwardingPresetOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ForwardingPresetOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<ForwardingPresetOption> objectInfo = new JsonObjectInfoValues<ForwardingPresetOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ForwardingPresetOption((string)args[0], (string)args[1], (string)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ForwardingPresetOptionPropInit(options),
				ConstructorParameterMetadataInitializer = ForwardingPresetOptionCtorParamInit,
				SerializeHandler = ForwardingPresetOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ForwardingPresetOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForwardingPresetOption),
			Converter = null,
			Getter = (object obj) => ((ForwardingPresetOption)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForwardingPresetOption),
			Converter = null,
			Getter = (object obj) => ((ForwardingPresetOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ForwardingPresetOption),
			Converter = null,
			Getter = (object obj) => ((ForwardingPresetOption)obj).Version,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void ForwardingPresetOptionSerializeHandler(Utf8JsonWriter writer, ForwardingPresetOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_version, value.Version);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ForwardingPresetOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Version",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<ForwardingPresetOption[]> Create_ForwardingPresetOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ForwardingPresetOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<ForwardingPresetOption[]> collectionInfo = new JsonCollectionInfoValues<ForwardingPresetOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = ForwardingPresetOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ForwardingPresetOptionArraySerializeHandler(Utf8JsonWriter writer, ForwardingPresetOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			ForwardingPresetOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<LauncherOption> Create_LauncherOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LauncherOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<LauncherOption> objectInfo = new JsonObjectInfoValues<LauncherOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new LauncherOption((string)args[0], (string)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => LauncherOptionPropInit(options),
				ConstructorParameterMetadataInitializer = LauncherOptionCtorParamInit,
				SerializeHandler = LauncherOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LauncherOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LauncherOption),
			Converter = null,
			Getter = (object obj) => ((LauncherOption)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LauncherOption),
			Converter = null,
			Getter = (object obj) => ((LauncherOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void LauncherOptionSerializeHandler(Utf8JsonWriter writer, LauncherOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] LauncherOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<LauncherOption[]> Create_LauncherOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LauncherOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<LauncherOption[]> collectionInfo = new JsonCollectionInfoValues<LauncherOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = LauncherOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void LauncherOptionArraySerializeHandler(Utf8JsonWriter writer, LauncherOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			LauncherOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<LegacyAccountVault> Create_LegacyAccountVault(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LegacyAccountVault> jsonTypeInfo))
		{
			JsonObjectInfoValues<LegacyAccountVault> objectInfo = new JsonObjectInfoValues<LegacyAccountVault>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new LegacyAccountVault((int)args[0], (LegacyStoredAccount[])args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => LegacyAccountVaultPropInit(options),
				ConstructorParameterMetadataInitializer = LegacyAccountVaultCtorParamInit,
				SerializeHandler = LegacyAccountVaultSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LegacyAccountVaultPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyAccountVault),
			Converter = null,
			Getter = (object obj) => ((LegacyAccountVault)obj).Version,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<LegacyStoredAccount[]> propertyInfo2 = new JsonPropertyInfoValues<LegacyStoredAccount[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyAccountVault),
			Converter = null,
			Getter = (object obj) => ((LegacyAccountVault)obj).Accounts,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Accounts",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void LegacyAccountVaultSerializeHandler(Utf8JsonWriter writer, LegacyAccountVault? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_version, value.Version);
		writer.WritePropertyName(PropName_accounts);
		LegacyStoredAccountArraySerializeHandler(writer, value.Accounts);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] LegacyAccountVaultCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Version",
				ParameterType = typeof(int),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "Accounts",
				ParameterType = typeof(LegacyStoredAccount[]),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<LegacyStoredAccount> Create_LegacyStoredAccount(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LegacyStoredAccount> jsonTypeInfo))
		{
			JsonObjectInfoValues<LegacyStoredAccount> objectInfo = new JsonObjectInfoValues<LegacyStoredAccount>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new LegacyStoredAccount((string)args[0], (string)args[1], (string)args[2], (string)args[3], (Settings)args[4], (Dictionary<string, string>)args[5]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => LegacyStoredAccountPropInit(options),
				ConstructorParameterMetadataInitializer = LegacyStoredAccountCtorParamInit,
				SerializeHandler = LegacyStoredAccountSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LegacyStoredAccountPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Provider,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Provider",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Identifier,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Identifier",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<Settings> propertyInfo5 = new JsonPropertyInfoValues<Settings>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Login,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Login",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<Dictionary<string, string>> propertyInfo6 = new JsonPropertyInfoValues<Dictionary<string, string>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).RolePreferences,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RolePreferences",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void LegacyStoredAccountSerializeHandler(Utf8JsonWriter writer, LegacyStoredAccount? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_id, value.Id);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_provider, value.Provider);
		writer.WriteString(PropName_identifier, value.Identifier);
		writer.WritePropertyName(PropName_login);
		SettingsSerializeHandler(writer, value.Login);
		writer.WritePropertyName(PropName_rolePreferences);
		DictionaryStringStringSerializeHandler(writer, value.RolePreferences);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] LegacyStoredAccountCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Provider",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Identifier",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Login",
				ParameterType = typeof(Settings),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "RolePreferences",
				ParameterType = typeof(Dictionary<string, string>),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<LegacyStoredAccount[]> Create_LegacyStoredAccountArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LegacyStoredAccount[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<LegacyStoredAccount[]> collectionInfo = new JsonCollectionInfoValues<LegacyStoredAccount[]>
			{
				ObjectCreator = null,
				SerializeHandler = LegacyStoredAccountArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void LegacyStoredAccountArraySerializeHandler(Utf8JsonWriter writer, LegacyStoredAccount[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			LegacyStoredAccountSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<LoginRequest> Create_LoginRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LoginRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<LoginRequest> objectInfo = new JsonObjectInfoValues<LoginRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new LoginRequest((string)args[0], (string)args[1], (bool)args[2], (bool)args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => LoginRequestPropInit(options),
				ConstructorParameterMetadataInitializer = LoginRequestCtorParamInit,
				SerializeHandler = LoginRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LoginRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[4];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LoginRequest),
			Converter = null,
			Getter = (object obj) => ((LoginRequest)obj).Email,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Email",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LoginRequest),
			Converter = null,
			Getter = (object obj) => ((LoginRequest)obj).Password,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Password",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<bool> propertyInfo3 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LoginRequest),
			Converter = null,
			Getter = (object obj) => ((LoginRequest)obj).Remember,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Remember",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<bool> propertyInfo4 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LoginRequest),
			Converter = null,
			Getter = (object obj) => ((LoginRequest)obj).UseSaved,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UseSaved",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		return array;
	}

	private void LoginRequestSerializeHandler(Utf8JsonWriter writer, LoginRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_email, value.Email);
		writer.WriteString(PropName_password, value.Password);
		writer.WriteBoolean(PropName_remember, value.Remember);
		writer.WriteBoolean(PropName_useSaved, value.UseSaved);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] LoginRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "Email",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new JsonParameterInfoValues
			{
				Name = "Password",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new JsonParameterInfoValues
			{
				Name = "Remember",
				ParameterType = typeof(bool),
				Position = 2,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "UseSaved",
				ParameterType = typeof(bool),
				Position = 3,
				HasDefaultValue = true,
				DefaultValue = false
			}
		};
	}

	private JsonTypeInfo<NativeModOption> Create_NativeModOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<NativeModOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<NativeModOption> objectInfo = new JsonObjectInfoValues<NativeModOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new NativeModOption((string)args[0], (string)args[1], (long)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => NativeModOptionPropInit(options),
				ConstructorParameterMetadataInitializer = NativeModOptionCtorParamInit,
				SerializeHandler = NativeModOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] NativeModOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(NativeModOption),
			Converter = null,
			Getter = (object obj) => ((NativeModOption)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(NativeModOption),
			Converter = null,
			Getter = (object obj) => ((NativeModOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<long> propertyInfo3 = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(NativeModOption),
			Converter = null,
			Getter = (object obj) => ((NativeModOption)obj).Size,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Size",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void NativeModOptionSerializeHandler(Utf8JsonWriter writer, NativeModOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteNumber(PropName_size, value.Size);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] NativeModOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Size",
				ParameterType = typeof(long),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = 0L
			}
		};
	}

	private JsonTypeInfo<NativeModOption[]> Create_NativeModOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<NativeModOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<NativeModOption[]> collectionInfo = new JsonCollectionInfoValues<NativeModOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = NativeModOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void NativeModOptionArraySerializeHandler(Utf8JsonWriter writer, NativeModOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			NativeModOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<NetworkLoggingRequest> Create_NetworkLoggingRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<NetworkLoggingRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<NetworkLoggingRequest> objectInfo = new JsonObjectInfoValues<NetworkLoggingRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new NetworkLoggingRequest((bool)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => NetworkLoggingRequestPropInit(options),
				ConstructorParameterMetadataInitializer = NetworkLoggingRequestCtorParamInit,
				SerializeHandler = NetworkLoggingRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] NetworkLoggingRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<bool> propertyInfo = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(NetworkLoggingRequest),
			Converter = null,
			Getter = (object obj) => ((NetworkLoggingRequest)obj).Enabled,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Enabled",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		return array;
	}

	private void NetworkLoggingRequestSerializeHandler(Utf8JsonWriter writer, NetworkLoggingRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteBoolean(PropName_enabled, value.Enabled);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] NetworkLoggingRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Enabled",
				ParameterType = typeof(bool),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = false
			}
		};
	}

	private JsonTypeInfo<PeCapturesResponse> Create_PeCapturesResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeCapturesResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeCapturesResponse> objectInfo = new JsonObjectInfoValues<PeCapturesResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeCapturesResponse((string[])args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeCapturesResponsePropInit(options),
				ConstructorParameterMetadataInitializer = PeCapturesResponseCtorParamInit,
				SerializeHandler = PeCapturesResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeCapturesResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string[]> propertyInfo = new JsonPropertyInfoValues<string[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeCapturesResponse),
			Converter = null,
			Getter = (object obj) => ((PeCapturesResponse)obj).Files,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Files",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void PeCapturesResponseSerializeHandler(Utf8JsonWriter writer, PeCapturesResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_files);
		StringArraySerializeHandler(writer, value.Files);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeCapturesResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Files",
				ParameterType = typeof(string[]),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeCreateRoleRequest> Create_PeCreateRoleRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeCreateRoleRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeCreateRoleRequest> objectInfo = new JsonObjectInfoValues<PeCreateRoleRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeCreateRoleRequest((string)args[0], (string)args[1], (string)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeCreateRoleRequestPropInit(options),
				ConstructorParameterMetadataInitializer = PeCreateRoleRequestCtorParamInit,
				SerializeHandler = PeCreateRoleRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeCreateRoleRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeCreateRoleRequest),
			Converter = null,
			Getter = (object obj) => ((PeCreateRoleRequest)obj).ServerId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ServerId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeCreateRoleRequest),
			Converter = null,
			Getter = (object obj) => ((PeCreateRoleRequest)obj).AccountId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AccountId",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeCreateRoleRequest),
			Converter = null,
			Getter = (object obj) => ((PeCreateRoleRequest)obj).RoleName,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RoleName",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsRequired = true;
		return array;
	}

	private void PeCreateRoleRequestSerializeHandler(Utf8JsonWriter writer, PeCreateRoleRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_serverId, value.ServerId);
		writer.WriteString(PropName_accountId, value.AccountId);
		writer.WriteString(PropName_roleName, value.RoleName);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeCreateRoleRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "ServerId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "AccountId",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "RoleName",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeLaunchRequest> Create_PeLaunchRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeLaunchRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeLaunchRequest> objectInfo = new JsonObjectInfoValues<PeLaunchRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeLaunchRequest((string)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4], (bool)args[5], (bool)args[6], (bool)args[7], (bool)args[8], (int)args[9]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeLaunchRequestPropInit(options),
				ConstructorParameterMetadataInitializer = PeLaunchRequestCtorParamInit,
				SerializeHandler = PeLaunchRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeLaunchRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[10];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).ServerId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ServerId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).AccountId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AccountId",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).RoleId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RoleId",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		array[2].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).Password,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Password",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).ServerName,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ServerName",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<bool> propertyInfo6 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).MitmEnabled,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MitmEnabled",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<bool> propertyInfo7 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).AllowLan,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AllowLan",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<bool> propertyInfo8 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).JavaBridge,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "JavaBridge",
			JsonPropertyName = null
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<bool> propertyInfo9 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).BedrockGateway,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "BedrockGateway",
			JsonPropertyName = null
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		JsonPropertyInfoValues<int> propertyInfo10 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchRequest),
			Converter = null,
			Getter = (object obj) => ((PeLaunchRequest)obj).BedrockGatewayPort,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "BedrockGatewayPort",
			JsonPropertyName = null
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		return array;
	}

	private void PeLaunchRequestSerializeHandler(Utf8JsonWriter writer, PeLaunchRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_serverId, value.ServerId);
		writer.WriteString(PropName_accountId, value.AccountId);
		writer.WriteString(PropName_roleId, value.RoleId);
		writer.WriteString(PropName_password, value.Password);
		writer.WriteString(PropName_serverName, value.ServerName);
		writer.WriteBoolean(PropName_mitmEnabled, value.MitmEnabled);
		writer.WriteBoolean(PropName_allowLan, value.AllowLan);
		writer.WriteBoolean(PropName_javaBridge, value.JavaBridge);
		writer.WriteBoolean(PropName_bedrockGateway, value.BedrockGateway);
		writer.WriteNumber(PropName_bedrockGatewayPort, value.BedrockGatewayPort);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeLaunchRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[10]
		{
			new JsonParameterInfoValues
			{
				Name = "ServerId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "AccountId",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "RoleId",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Password",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = true,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ServerName",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = true,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "MitmEnabled",
				ParameterType = typeof(bool),
				Position = 5,
				HasDefaultValue = true,
				DefaultValue = true
			},
			new JsonParameterInfoValues
			{
				Name = "AllowLan",
				ParameterType = typeof(bool),
				Position = 6,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "JavaBridge",
				ParameterType = typeof(bool),
				Position = 7,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "BedrockGateway",
				ParameterType = typeof(bool),
				Position = 8,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "BedrockGatewayPort",
				ParameterType = typeof(int),
				Position = 9,
				HasDefaultValue = true,
				DefaultValue = 19132
			}
		};
	}

	private JsonTypeInfo<PeLaunchResponse> Create_PeLaunchResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeLaunchResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeLaunchResponse> objectInfo = new JsonObjectInfoValues<PeLaunchResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeLaunchResponse((PeProxyInstanceOption)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeLaunchResponsePropInit(options),
				ConstructorParameterMetadataInitializer = PeLaunchResponseCtorParamInit,
				SerializeHandler = PeLaunchResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeLaunchResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<PeProxyInstanceOption> propertyInfo = new JsonPropertyInfoValues<PeProxyInstanceOption>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeLaunchResponse),
			Converter = null,
			Getter = (object obj) => ((PeLaunchResponse)obj).Instance,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Instance",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void PeLaunchResponseSerializeHandler(Utf8JsonWriter writer, PeLaunchResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_instance);
		PeProxyInstanceOptionSerializeHandler(writer, value.Instance);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeLaunchResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Instance",
				ParameterType = typeof(PeProxyInstanceOption),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeProxiesResponse> Create_PeProxiesResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeProxiesResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeProxiesResponse> objectInfo = new JsonObjectInfoValues<PeProxiesResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeProxiesResponse((PeProxyInstanceOption[])args[0], (PeProxyStatsOption)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeProxiesResponsePropInit(options),
				ConstructorParameterMetadataInitializer = PeProxiesResponseCtorParamInit,
				SerializeHandler = PeProxiesResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeProxiesResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<PeProxyInstanceOption[]> propertyInfo = new JsonPropertyInfoValues<PeProxyInstanceOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxiesResponse),
			Converter = null,
			Getter = (object obj) => ((PeProxiesResponse)obj).Proxies,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Proxies",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<PeProxyStatsOption> propertyInfo2 = new JsonPropertyInfoValues<PeProxyStatsOption>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxiesResponse),
			Converter = null,
			Getter = (object obj) => ((PeProxiesResponse)obj).Stats,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Stats",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void PeProxiesResponseSerializeHandler(Utf8JsonWriter writer, PeProxiesResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_proxies);
		PeProxyInstanceOptionArraySerializeHandler(writer, value.Proxies);
		writer.WritePropertyName(PropName_stats);
		PeProxyStatsOptionSerializeHandler(writer, value.Stats);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeProxiesResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Proxies",
				ParameterType = typeof(PeProxyInstanceOption[]),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Stats",
				ParameterType = typeof(PeProxyStatsOption),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeProxyInstanceOption> Create_PeProxyInstanceOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeProxyInstanceOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeProxyInstanceOption> objectInfo = new JsonObjectInfoValues<PeProxyInstanceOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeProxyInstanceOption((string)args[0], (string)args[1], (string)args[2], (string)args[3], (bool)args[4], (string)args[5], (int?)args[6], (bool)args[7], (bool)args[8], (string)args[9], (string)args[10]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeProxyInstanceOptionPropInit(options),
				ConstructorParameterMetadataInitializer = PeProxyInstanceOptionCtorParamInit,
				SerializeHandler = PeProxyInstanceOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeProxyInstanceOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[11];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).Mode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).ListenEndpoint,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ListenEndpoint",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).RemoteEndpoint,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RemoteEndpoint",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).HasClient,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HasClient",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).ClientAddress,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ClientAddress",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<int?> propertyInfo7 = new JsonPropertyInfoValues<int?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).ClientPort,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ClientPort",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<bool> propertyInfo8 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).MitmEnabled,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MitmEnabled",
			JsonPropertyName = null
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<bool> propertyInfo9 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).AllowLan,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AllowLan",
			JsonPropertyName = null
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		JsonPropertyInfoValues<string> propertyInfo10 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).StartedAt,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "StartedAt",
			JsonPropertyName = null
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		JsonPropertyInfoValues<string> propertyInfo11 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyInstanceOption)obj).CaptureFilePath,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "CaptureFilePath",
			JsonPropertyName = null
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		return array;
	}

	private void PeProxyInstanceOptionSerializeHandler(Utf8JsonWriter writer, PeProxyInstanceOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_id, value.Id);
		writer.WriteString(PropName_mode, value.Mode);
		writer.WriteString(PropName_listenEndpoint, value.ListenEndpoint);
		writer.WriteString(PropName_remoteEndpoint, value.RemoteEndpoint);
		writer.WriteBoolean(PropName_hasClient, value.HasClient);
		writer.WriteString(PropName_clientAddress, value.ClientAddress);
		writer.WritePropertyName(PropName_clientPort);
		JsonSerializer.Serialize(writer, value.ClientPort, NullableInt32);
		writer.WriteBoolean(PropName_mitmEnabled, value.MitmEnabled);
		writer.WriteBoolean(PropName_allowLan, value.AllowLan);
		writer.WriteString(PropName_startedAt, value.StartedAt);
		writer.WriteString(PropName_captureFilePath, value.CaptureFilePath);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeProxyInstanceOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[11]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Mode",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ListenEndpoint",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "RemoteEndpoint",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "HasClient",
				ParameterType = typeof(bool),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "ClientAddress",
				ParameterType = typeof(string),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ClientPort",
				ParameterType = typeof(int?),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "MitmEnabled",
				ParameterType = typeof(bool),
				Position = 7,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "AllowLan",
				ParameterType = typeof(bool),
				Position = 8,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "StartedAt",
				ParameterType = typeof(string),
				Position = 9,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "CaptureFilePath",
				ParameterType = typeof(string),
				Position = 10,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeProxyInstanceOption[]> Create_PeProxyInstanceOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeProxyInstanceOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<PeProxyInstanceOption[]> collectionInfo = new JsonCollectionInfoValues<PeProxyInstanceOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = PeProxyInstanceOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void PeProxyInstanceOptionArraySerializeHandler(Utf8JsonWriter writer, PeProxyInstanceOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			PeProxyInstanceOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<PeProxyStatsOption> Create_PeProxyStatsOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeProxyStatsOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeProxyStatsOption> objectInfo = new JsonObjectInfoValues<PeProxyStatsOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeProxyStatsOption((int)args[0], (int)args[1], (int)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeProxyStatsOptionPropInit(options),
				ConstructorParameterMetadataInitializer = PeProxyStatsOptionCtorParamInit,
				SerializeHandler = PeProxyStatsOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeProxyStatsOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyStatsOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyStatsOption)obj).Count,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Count",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<int> propertyInfo2 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyStatsOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyStatsOption)obj).MitmCount,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MitmCount",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<int> propertyInfo3 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeProxyStatsOption),
			Converter = null,
			Getter = (object obj) => ((PeProxyStatsOption)obj).ConnectedCount,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ConnectedCount",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void PeProxyStatsOptionSerializeHandler(Utf8JsonWriter writer, PeProxyStatsOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_count, value.Count);
		writer.WriteNumber(PropName_mitmCount, value.MitmCount);
		writer.WriteNumber(PropName_connectedCount, value.ConnectedCount);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeProxyStatsOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Count",
				ParameterType = typeof(int),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "MitmCount",
				ParameterType = typeof(int),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "ConnectedCount",
				ParameterType = typeof(int),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = 0
			}
		};
	}

	private JsonTypeInfo<PeRoleOption> Create_PeRoleOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeRoleOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeRoleOption> objectInfo = new JsonObjectInfoValues<PeRoleOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeRoleOption((string)args[0], (string)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeRoleOptionPropInit(options),
				ConstructorParameterMetadataInitializer = PeRoleOptionCtorParamInit,
				SerializeHandler = PeRoleOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeRoleOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeRoleOption),
			Converter = null,
			Getter = (object obj) => ((PeRoleOption)obj).RoleId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RoleId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeRoleOption),
			Converter = null,
			Getter = (object obj) => ((PeRoleOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void PeRoleOptionSerializeHandler(Utf8JsonWriter writer, PeRoleOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_roleId, value.RoleId);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeRoleOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "RoleId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeRoleOption[]> Create_PeRoleOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeRoleOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<PeRoleOption[]> collectionInfo = new JsonCollectionInfoValues<PeRoleOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = PeRoleOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void PeRoleOptionArraySerializeHandler(Utf8JsonWriter writer, PeRoleOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			PeRoleOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<PeRolesRequest> Create_PeRolesRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeRolesRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeRolesRequest> objectInfo = new JsonObjectInfoValues<PeRolesRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeRolesRequest((string)args[0], (string)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeRolesRequestPropInit(options),
				ConstructorParameterMetadataInitializer = PeRolesRequestCtorParamInit,
				SerializeHandler = PeRolesRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeRolesRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeRolesRequest),
			Converter = null,
			Getter = (object obj) => ((PeRolesRequest)obj).ServerId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ServerId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeRolesRequest),
			Converter = null,
			Getter = (object obj) => ((PeRolesRequest)obj).AccountId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AccountId",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		array[1].IsRequired = true;
		return array;
	}

	private void PeRolesRequestSerializeHandler(Utf8JsonWriter writer, PeRolesRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_serverId, value.ServerId);
		writer.WriteString(PropName_accountId, value.AccountId);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeRolesRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "ServerId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "AccountId",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeRolesResponse> Create_PeRolesResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeRolesResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeRolesResponse> objectInfo = new JsonObjectInfoValues<PeRolesResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeRolesResponse((PeRoleOption[])args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeRolesResponsePropInit(options),
				ConstructorParameterMetadataInitializer = PeRolesResponseCtorParamInit,
				SerializeHandler = PeRolesResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeRolesResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<PeRoleOption[]> propertyInfo = new JsonPropertyInfoValues<PeRoleOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeRolesResponse),
			Converter = null,
			Getter = (object obj) => ((PeRolesResponse)obj).Roles,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Roles",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void PeRolesResponseSerializeHandler(Utf8JsonWriter writer, PeRolesResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_roles);
		PeRoleOptionArraySerializeHandler(writer, value.Roles);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeRolesResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Roles",
				ParameterType = typeof(PeRoleOption[]),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeServerDetailOption> Create_PeServerDetailOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeServerDetailOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeServerDetailOption> objectInfo = new JsonObjectInfoValues<PeServerDetailOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeServerDetailOption((string)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4], (string[])args[5], (string)args[6]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeServerDetailOptionPropInit(options),
				ConstructorParameterMetadataInitializer = PeServerDetailOptionCtorParamInit,
				SerializeHandler = PeServerDetailOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeServerDetailOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailOption),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailOption)obj).EntityId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "EntityId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailOption),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailOption),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailOption)obj).Brief,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Brief",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailOption),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailOption)obj).OnlineCount,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "OnlineCount",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailOption),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailOption)obj).ImageUrl,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ImageUrl",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string[]> propertyInfo6 = new JsonPropertyInfoValues<string[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailOption),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailOption)obj).Versions,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Versions",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<string> propertyInfo7 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailOption),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailOption)obj).ServerAddress,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ServerAddress",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void PeServerDetailOptionSerializeHandler(Utf8JsonWriter writer, PeServerDetailOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_entityId, value.EntityId);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_brief, value.Brief);
		writer.WriteString(PropName_onlineCount, value.OnlineCount);
		writer.WriteString(PropName_imageUrl, value.ImageUrl);
		writer.WritePropertyName(PropName_versions);
		StringArraySerializeHandler(writer, value.Versions);
		writer.WriteString(PropName_serverAddress, value.ServerAddress);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeServerDetailOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[7]
		{
			new JsonParameterInfoValues
			{
				Name = "EntityId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Brief",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "OnlineCount",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ImageUrl",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Versions",
				ParameterType = typeof(string[]),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ServerAddress",
				ParameterType = typeof(string),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeServerDetailRequest> Create_PeServerDetailRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeServerDetailRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeServerDetailRequest> objectInfo = new JsonObjectInfoValues<PeServerDetailRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeServerDetailRequest((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeServerDetailRequestPropInit(options),
				ConstructorParameterMetadataInitializer = PeServerDetailRequestCtorParamInit,
				SerializeHandler = PeServerDetailRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeServerDetailRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailRequest),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailRequest)obj).ServerId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ServerId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		return array;
	}

	private void PeServerDetailRequestSerializeHandler(Utf8JsonWriter writer, PeServerDetailRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_serverId, value.ServerId);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeServerDetailRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "ServerId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeServerDetailResponse> Create_PeServerDetailResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeServerDetailResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeServerDetailResponse> objectInfo = new JsonObjectInfoValues<PeServerDetailResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeServerDetailResponse((PeServerDetailOption)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeServerDetailResponsePropInit(options),
				ConstructorParameterMetadataInitializer = PeServerDetailResponseCtorParamInit,
				SerializeHandler = PeServerDetailResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeServerDetailResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<PeServerDetailOption> propertyInfo = new JsonPropertyInfoValues<PeServerDetailOption>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerDetailResponse),
			Converter = null,
			Getter = (object obj) => ((PeServerDetailResponse)obj).Detail,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Detail",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void PeServerDetailResponseSerializeHandler(Utf8JsonWriter writer, PeServerDetailResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_detail);
		PeServerDetailOptionSerializeHandler(writer, value.Detail);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeServerDetailResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Detail",
				ParameterType = typeof(PeServerDetailOption),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeServerOption> Create_PeServerOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeServerOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeServerOption> objectInfo = new JsonObjectInfoValues<PeServerOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeServerOption((string)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeServerOptionPropInit(options),
				ConstructorParameterMetadataInitializer = PeServerOptionCtorParamInit,
				SerializeHandler = PeServerOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeServerOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[5];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerOption),
			Converter = null,
			Getter = (object obj) => ((PeServerOption)obj).EntityId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "EntityId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerOption),
			Converter = null,
			Getter = (object obj) => ((PeServerOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerOption),
			Converter = null,
			Getter = (object obj) => ((PeServerOption)obj).Brief,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Brief",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerOption),
			Converter = null,
			Getter = (object obj) => ((PeServerOption)obj).OnlineCount,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "OnlineCount",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServerOption),
			Converter = null,
			Getter = (object obj) => ((PeServerOption)obj).ImageUrl,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ImageUrl",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		return array;
	}

	private void PeServerOptionSerializeHandler(Utf8JsonWriter writer, PeServerOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_entityId, value.EntityId);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_brief, value.Brief);
		writer.WriteString(PropName_onlineCount, value.OnlineCount);
		writer.WriteString(PropName_imageUrl, value.ImageUrl);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeServerOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[5]
		{
			new JsonParameterInfoValues
			{
				Name = "EntityId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Brief",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "OnlineCount",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ImageUrl",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeServerOption[]> Create_PeServerOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeServerOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<PeServerOption[]> collectionInfo = new JsonCollectionInfoValues<PeServerOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = PeServerOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void PeServerOptionArraySerializeHandler(Utf8JsonWriter writer, PeServerOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			PeServerOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<PeServersRequest> Create_PeServersRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeServersRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeServersRequest> objectInfo = new JsonObjectInfoValues<PeServersRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeServersRequest((string)args[0], (string)args[1], (string)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeServersRequestPropInit(options),
				ConstructorParameterMetadataInitializer = PeServersRequestCtorParamInit,
				SerializeHandler = PeServersRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeServersRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServersRequest),
			Converter = null,
			Getter = (object obj) => ((PeServersRequest)obj).Mode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServersRequest),
			Converter = null,
			Getter = (object obj) => ((PeServersRequest)obj).Keyword,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Keyword",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServersRequest),
			Converter = null,
			Getter = (object obj) => ((PeServersRequest)obj).AccountId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AccountId",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void PeServersRequestSerializeHandler(Utf8JsonWriter writer, PeServersRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_mode, value.Mode);
		writer.WriteString(PropName_keyword, value.Keyword);
		writer.WriteString(PropName_accountId, value.AccountId);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeServersRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "Mode",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Keyword",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = true,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "AccountId",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = true,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeServersResponse> Create_PeServersResponse(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeServersResponse> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeServersResponse> objectInfo = new JsonObjectInfoValues<PeServersResponse>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeServersResponse((PeServerOption[])args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeServersResponsePropInit(options),
				ConstructorParameterMetadataInitializer = PeServersResponseCtorParamInit,
				SerializeHandler = PeServersResponseSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeServersResponsePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<PeServerOption[]> propertyInfo = new JsonPropertyInfoValues<PeServerOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeServersResponse),
			Converter = null,
			Getter = (object obj) => ((PeServersResponse)obj).Servers,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Servers",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void PeServersResponseSerializeHandler(Utf8JsonWriter writer, PeServersResponse? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WritePropertyName(PropName_servers);
		PeServerOptionArraySerializeHandler(writer, value.Servers);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeServersResponseCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Servers",
				ParameterType = typeof(PeServerOption[]),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<PeSettings> Create_PeSettings(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<PeSettings> jsonTypeInfo))
		{
			JsonObjectInfoValues<PeSettings> objectInfo = new JsonObjectInfoValues<PeSettings>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new PeSettings((bool)args[0], (bool)args[1], (string)args[2]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => PeSettingsPropInit(options),
				ConstructorParameterMetadataInitializer = PeSettingsCtorParamInit,
				SerializeHandler = PeSettingsSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] PeSettingsPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[3];
		JsonPropertyInfoValues<bool> propertyInfo = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeSettings),
			Converter = null,
			Getter = (object obj) => ((PeSettings)obj).MitmEnabled,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "MitmEnabled",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<bool> propertyInfo2 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeSettings),
			Converter = null,
			Getter = (object obj) => ((PeSettings)obj).AllowLan,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AllowLan",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(PeSettings),
			Converter = null,
			Getter = (object obj) => ((PeSettings)obj).RelayProtocol,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RelayProtocol",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		return array;
	}

	private void PeSettingsSerializeHandler(Utf8JsonWriter writer, PeSettings? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteBoolean(PropName_mitmEnabled, value.MitmEnabled);
		writer.WriteBoolean(PropName_allowLan, value.AllowLan);
		writer.WriteString(PropName_relayProtocol, value.RelayProtocol);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] PeSettingsCtorParamInit()
	{
		return new JsonParameterInfoValues[3]
		{
			new JsonParameterInfoValues
			{
				Name = "MitmEnabled",
				ParameterType = typeof(bool),
				Position = 0,
				HasDefaultValue = true,
				DefaultValue = true
			},
			new JsonParameterInfoValues
			{
				Name = "AllowLan",
				ParameterType = typeof(bool),
				Position = 1,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "RelayProtocol",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = true,
				DefaultValue = "844"
			}
		};
	}

	private JsonTypeInfo<ProxyInstanceOption> Create_ProxyInstanceOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ProxyInstanceOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<ProxyInstanceOption> objectInfo = new JsonObjectInfoValues<ProxyInstanceOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ProxyInstanceOption((string)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4], (int)args[5], (int?)args[6], (int?)args[7], (DateTimeOffset)args[8], (string)args[9]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ProxyInstanceOptionPropInit(options),
				ConstructorParameterMetadataInitializer = ProxyInstanceOptionCtorParamInit,
				SerializeHandler = ProxyInstanceOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ProxyInstanceOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[10];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Mode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Server,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Server",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Role,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Role",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Host,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Host",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<int> propertyInfo6 = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Port,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Port",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<int?> propertyInfo7 = new JsonPropertyInfoValues<int?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).InternalPort,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "InternalPort",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<int?> propertyInfo8 = new JsonPropertyInfoValues<int?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).ProcessId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ProcessId",
			JsonPropertyName = null
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<DateTimeOffset> propertyInfo9 = new JsonPropertyInfoValues<DateTimeOffset>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Started,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Started",
			JsonPropertyName = null
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		JsonPropertyInfoValues<string> propertyInfo10 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyInstanceOption),
			Converter = null,
			Getter = (object obj) => ((ProxyInstanceOption)obj).Status,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Status",
			JsonPropertyName = null
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		return array;
	}

	private void ProxyInstanceOptionSerializeHandler(Utf8JsonWriter writer, ProxyInstanceOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_mode, value.Mode);
		writer.WriteString(PropName_server, value.Server);
		writer.WriteString(PropName_role, value.Role);
		writer.WriteString(PropName_host, value.Host);
		writer.WriteNumber(PropName_port, value.Port);
		writer.WritePropertyName(PropName_internalPort);
		JsonSerializer.Serialize(writer, value.InternalPort, NullableInt32);
		writer.WritePropertyName(PropName_processId);
		JsonSerializer.Serialize(writer, value.ProcessId, NullableInt32);
		writer.WriteString(PropName_started, value.Started);
		writer.WriteString(PropName_status, value.Status);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ProxyInstanceOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[10]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Mode",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Server",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Role",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Host",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Port",
				ParameterType = typeof(int),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "InternalPort",
				ParameterType = typeof(int?),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ProcessId",
				ParameterType = typeof(int?),
				Position = 7,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Started",
				ParameterType = typeof(DateTimeOffset),
				Position = 8,
				HasDefaultValue = false,
				DefaultValue = default(DateTimeOffset)
			},
			new JsonParameterInfoValues
			{
				Name = "Status",
				ParameterType = typeof(string),
				Position = 9,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<ProxyInstanceOption[]> Create_ProxyInstanceOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ProxyInstanceOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<ProxyInstanceOption[]> collectionInfo = new JsonCollectionInfoValues<ProxyInstanceOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = ProxyInstanceOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ProxyInstanceOptionArraySerializeHandler(Utf8JsonWriter writer, ProxyInstanceOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			ProxyInstanceOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<ProxyModeRequest> Create_ProxyModeRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ProxyModeRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<ProxyModeRequest> objectInfo = new JsonObjectInfoValues<ProxyModeRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ProxyModeRequest((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ProxyModeRequestPropInit(options),
				ConstructorParameterMetadataInitializer = ProxyModeRequestCtorParamInit,
				SerializeHandler = ProxyModeRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ProxyModeRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyModeRequest),
			Converter = null,
			Getter = (object obj) => ((ProxyModeRequest)obj).Mode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		return array;
	}

	private void ProxyModeRequestSerializeHandler(Utf8JsonWriter writer, ProxyModeRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_mode, value.Mode);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ProxyModeRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Mode",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<ProxyOptionsRequest> Create_ProxyOptionsRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ProxyOptionsRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<ProxyOptionsRequest> objectInfo = new JsonObjectInfoValues<ProxyOptionsRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ProxyOptionsRequest((bool)args[0], (string)args[1], (string)args[2], (string)args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ProxyOptionsRequestPropInit(options),
				ConstructorParameterMetadataInitializer = ProxyOptionsRequestCtorParamInit,
				SerializeHandler = ProxyOptionsRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ProxyOptionsRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[4];
		JsonPropertyInfoValues<bool> propertyInfo = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyOptionsRequest),
			Converter = null,
			Getter = (object obj) => ((ProxyOptionsRequest)obj).AllowServerResourcePacks,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AllowServerResourcePacks",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		array[0].IsRequired = true;
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyOptionsRequest),
			Converter = null,
			Getter = (object obj) => ((ProxyOptionsRequest)obj).Version,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyOptionsRequest),
			Converter = null,
			Getter = (object obj) => ((ProxyOptionsRequest)obj).PresetKey,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "PresetKey",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ProxyOptionsRequest),
			Converter = null,
			Getter = (object obj) => ((ProxyOptionsRequest)obj).WindowTitle,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "WindowTitle",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		return array;
	}

	private void ProxyOptionsRequestSerializeHandler(Utf8JsonWriter writer, ProxyOptionsRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteBoolean(PropName_allowServerResourcePacks, value.AllowServerResourcePacks);
		writer.WriteString(PropName_version, value.Version);
		writer.WriteString(PropName_presetKey, value.PresetKey);
		writer.WriteString(PropName_windowTitle, value.WindowTitle);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ProxyOptionsRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "AllowServerResourcePacks",
				ParameterType = typeof(bool),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "Version",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = true,
				DefaultValue = "1.21.8"
			},
			new JsonParameterInfoValues
			{
				Name = "PresetKey",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new JsonParameterInfoValues
			{
				Name = "WindowTitle",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = true,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<RoleOption> Create_RoleOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<RoleOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<RoleOption> objectInfo = new JsonObjectInfoValues<RoleOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new RoleOption((string)args[0], (string)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => RoleOptionPropInit(options),
				ConstructorParameterMetadataInitializer = RoleOptionCtorParamInit,
				SerializeHandler = RoleOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] RoleOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoleOption),
			Converter = null,
			Getter = (object obj) => ((RoleOption)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(RoleOption),
			Converter = null,
			Getter = (object obj) => ((RoleOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void RoleOptionSerializeHandler(Utf8JsonWriter writer, RoleOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] RoleOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<RoleOption[]> Create_RoleOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<RoleOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<RoleOption[]> collectionInfo = new JsonCollectionInfoValues<RoleOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = RoleOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void RoleOptionArraySerializeHandler(Utf8JsonWriter writer, RoleOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			RoleOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<SelectedServer> Create_SelectedServer(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<SelectedServer> jsonTypeInfo))
		{
			JsonObjectInfoValues<SelectedServer> objectInfo = new JsonObjectInfoValues<SelectedServer>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new SelectedServer((string)args[0], (string)args[1], (string)args[2], (string[])args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => SelectedServerPropInit(options),
				ConstructorParameterMetadataInitializer = SelectedServerCtorParamInit,
				SerializeHandler = SelectedServerSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] SelectedServerPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[4];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SelectedServer),
			Converter = null,
			Getter = (object obj) => ((SelectedServer)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SelectedServer),
			Converter = null,
			Getter = (object obj) => ((SelectedServer)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SelectedServer),
			Converter = null,
			Getter = (object obj) => ((SelectedServer)obj).Summary,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Summary",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string[]> propertyInfo4 = new JsonPropertyInfoValues<string[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SelectedServer),
			Converter = null,
			Getter = (object obj) => ((SelectedServer)obj).Versions,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Versions",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		return array;
	}

	private void SelectedServerSerializeHandler(Utf8JsonWriter writer, SelectedServer? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_summary, value.Summary);
		writer.WritePropertyName(PropName_versions);
		StringArraySerializeHandler(writer, value.Versions);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] SelectedServerCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Summary",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Versions",
				ParameterType = typeof(string[]),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<SelectionRequest> Create_SelectionRequest(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<SelectionRequest> jsonTypeInfo))
		{
			JsonObjectInfoValues<SelectionRequest> objectInfo = new JsonObjectInfoValues<SelectionRequest>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new SelectionRequest((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => SelectionRequestPropInit(options),
				ConstructorParameterMetadataInitializer = SelectionRequestCtorParamInit,
				SerializeHandler = SelectionRequestSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
			jsonTypeInfo.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] SelectionRequestPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SelectionRequest),
			Converter = null,
			Getter = (object obj) => ((SelectionRequest)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void SelectionRequestSerializeHandler(Utf8JsonWriter writer, SelectionRequest? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] SelectionRequestCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<ServerOption> Create_ServerOption(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ServerOption> jsonTypeInfo))
		{
			JsonObjectInfoValues<ServerOption> objectInfo = new JsonObjectInfoValues<ServerOption>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new ServerOption((string)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => ServerOptionPropInit(options),
				ConstructorParameterMetadataInitializer = ServerOptionCtorParamInit,
				SerializeHandler = ServerOptionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] ServerOptionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[5];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ServerOption),
			Converter = null,
			Getter = (object obj) => ((ServerOption)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ServerOption),
			Converter = null,
			Getter = (object obj) => ((ServerOption)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ServerOption),
			Converter = null,
			Getter = (object obj) => ((ServerOption)obj).Summary,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Summary",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ServerOption),
			Converter = null,
			Getter = (object obj) => ((ServerOption)obj).OnlineCount,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "OnlineCount",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(ServerOption),
			Converter = null,
			Getter = (object obj) => ((ServerOption)obj).ImageUrl,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ImageUrl",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		return array;
	}

	private void ServerOptionSerializeHandler(Utf8JsonWriter writer, ServerOption? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_summary, value.Summary);
		writer.WriteString(PropName_onlineCount, value.OnlineCount);
		writer.WriteString(PropName_imageUrl, value.ImageUrl);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] ServerOptionCtorParamInit()
	{
		return new JsonParameterInfoValues[5]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Summary",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "OnlineCount",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ImageUrl",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = true,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<ServerOption[]> Create_ServerOptionArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<ServerOption[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<ServerOption[]> collectionInfo = new JsonCollectionInfoValues<ServerOption[]>
			{
				ObjectCreator = null,
				SerializeHandler = ServerOptionArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void ServerOptionArraySerializeHandler(Utf8JsonWriter writer, ServerOption[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			ServerOptionSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<Settings> Create_Settings(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Settings> jsonTypeInfo))
		{
			JsonObjectInfoValues<Settings> objectInfo = new JsonObjectInfoValues<Settings>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new Settings((int)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4], (bool)args[5], (string)args[6]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => SettingsPropInit(options),
				ConstructorParameterMetadataInitializer = SettingsCtorParamInit,
				SerializeHandler = SettingsSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] SettingsPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Mode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Email,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Email",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Password,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Password",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Sauth,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Sauth",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Target,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Target",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<bool> propertyInfo6 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).EnableProxy,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "EnableProxy",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<string> propertyInfo7 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).GameId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GameId",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void SettingsSerializeHandler(Utf8JsonWriter writer, Settings? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_mode, value.Mode);
		writer.WriteString(PropName_email, value.Email);
		writer.WriteString(PropName_password, value.Password);
		writer.WriteString(PropName_sauth, value.Sauth);
		writer.WriteString(PropName_target, value.Target);
		writer.WriteBoolean(PropName_enableProxy, value.EnableProxy);
		writer.WriteString(PropName_gameId, value.GameId);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] SettingsCtorParamInit()
	{
		return new JsonParameterInfoValues[7]
		{
			new JsonParameterInfoValues
			{
				Name = "Mode",
				ParameterType = typeof(int),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "Email",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Password",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Sauth",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Target",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new JsonParameterInfoValues
			{
				Name = "EnableProxy",
				ParameterType = typeof(bool),
				Position = 5,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "GameId",
				ParameterType = typeof(string),
				Position = 6,
				HasDefaultValue = true,
				DefaultValue = "4672720965640489723"
			}
		};
	}

	private JsonTypeInfo<StatusEvent> Create_StatusEvent(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<StatusEvent> jsonTypeInfo))
		{
			JsonObjectInfoValues<StatusEvent> objectInfo = new JsonObjectInfoValues<StatusEvent>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new StatusEvent((long)args[0], (DateTimeOffset)args[1], (string)args[2], (string)args[3]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => StatusEventPropInit(options),
				ConstructorParameterMetadataInitializer = StatusEventCtorParamInit,
				SerializeHandler = StatusEventSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] StatusEventPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[4];
		JsonPropertyInfoValues<long> propertyInfo = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StatusEvent),
			Converter = null,
			Getter = (object obj) => ((StatusEvent)obj).Sequence,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Sequence",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<DateTimeOffset> propertyInfo2 = new JsonPropertyInfoValues<DateTimeOffset>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StatusEvent),
			Converter = null,
			Getter = (object obj) => ((StatusEvent)obj).Time,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Time",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StatusEvent),
			Converter = null,
			Getter = (object obj) => ((StatusEvent)obj).Level,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Level",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StatusEvent),
			Converter = null,
			Getter = (object obj) => ((StatusEvent)obj).Message,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Message",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		return array;
	}

	private void StatusEventSerializeHandler(Utf8JsonWriter writer, StatusEvent? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_sequence, value.Sequence);
		writer.WriteString(PropName_time, value.Time);
		writer.WriteString(PropName_level, value.Level);
		writer.WriteString(PropName_message, value.Message);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] StatusEventCtorParamInit()
	{
		return new JsonParameterInfoValues[4]
		{
			new JsonParameterInfoValues
			{
				Name = "Sequence",
				ParameterType = typeof(long),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0L
			},
			new JsonParameterInfoValues
			{
				Name = "Time",
				ParameterType = typeof(DateTimeOffset),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = default(DateTimeOffset)
			},
			new JsonParameterInfoValues
			{
				Name = "Level",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Message",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<StatusEvent[]> Create_StatusEventArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<StatusEvent[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<StatusEvent[]> collectionInfo = new JsonCollectionInfoValues<StatusEvent[]>
			{
				ObjectCreator = null,
				SerializeHandler = StatusEventArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void StatusEventArraySerializeHandler(Utf8JsonWriter writer, StatusEvent[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			StatusEventSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<StoredAccount> Create_StoredAccount(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<StoredAccount> jsonTypeInfo))
		{
			JsonObjectInfoValues<StoredAccount> objectInfo = new JsonObjectInfoValues<StoredAccount>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new StoredAccount((string)args[0], (string)args[1], (string)args[2], (string)args[3], (AccountCredential)args[4], (Dictionary<string, string>)args[5]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => StoredAccountPropInit(options),
				ConstructorParameterMetadataInitializer = StoredAccountCtorParamInit,
				SerializeHandler = StoredAccountSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] StoredAccountPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Provider,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Provider",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Identifier,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Identifier",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<AccountCredential> propertyInfo5 = new JsonPropertyInfoValues<AccountCredential>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Login,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Login",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<Dictionary<string, string>> propertyInfo6 = new JsonPropertyInfoValues<Dictionary<string, string>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).RolePreferences,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RolePreferences",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void StoredAccountSerializeHandler(Utf8JsonWriter writer, StoredAccount? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_id, value.Id);
		writer.WriteString(PropName_name, value.Name);
		writer.WriteString(PropName_provider, value.Provider);
		writer.WriteString(PropName_identifier, value.Identifier);
		writer.WritePropertyName(PropName_login);
		AccountCredentialSerializeHandler(writer, value.Login);
		writer.WritePropertyName(PropName_rolePreferences);
		DictionaryStringStringSerializeHandler(writer, value.RolePreferences);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] StoredAccountCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Provider",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Identifier",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Login",
				ParameterType = typeof(AccountCredential),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "RolePreferences",
				ParameterType = typeof(Dictionary<string, string>),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<StoredAccount[]> Create_StoredAccountArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<StoredAccount[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<StoredAccount[]> collectionInfo = new JsonCollectionInfoValues<StoredAccount[]>
			{
				ObjectCreator = null,
				SerializeHandler = StoredAccountArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void StoredAccountArraySerializeHandler(Utf8JsonWriter writer, StoredAccount[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			StoredAccountSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<WebChallenge> Create_WebChallenge(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<WebChallenge> jsonTypeInfo))
		{
			JsonObjectInfoValues<WebChallenge> objectInfo = new JsonObjectInfoValues<WebChallenge>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new WebChallenge((string)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4], (string)args[5], (string)args[6]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => WebChallengePropInit(options),
				ConstructorParameterMetadataInitializer = WebChallengeCtorParamInit,
				SerializeHandler = WebChallengeSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] WebChallengePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebChallenge),
			Converter = null,
			Getter = (object obj) => ((WebChallenge)obj).Key,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Key",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebChallenge),
			Converter = null,
			Getter = (object obj) => ((WebChallenge)obj).Kind,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Kind",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebChallenge),
			Converter = null,
			Getter = (object obj) => ((WebChallenge)obj).Message,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Message",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebChallenge),
			Converter = null,
			Getter = (object obj) => ((WebChallenge)obj).ImageDataUrl,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ImageDataUrl",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebChallenge),
			Converter = null,
			Getter = (object obj) => ((WebChallenge)obj).Destination,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Destination",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebChallenge),
			Converter = null,
			Getter = (object obj) => ((WebChallenge)obj).Content,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Content",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<string> propertyInfo7 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebChallenge),
			Converter = null,
			Getter = (object obj) => ((WebChallenge)obj).VerificationUrl,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "VerificationUrl",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void WebChallengeSerializeHandler(Utf8JsonWriter writer, WebChallenge? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_key, value.Key);
		writer.WriteString(PropName_kind, value.Kind);
		writer.WriteString(PropName_message, value.Message);
		writer.WriteString(PropName_imageDataUrl, value.ImageDataUrl);
		writer.WriteString(PropName_destination, value.Destination);
		writer.WriteString(PropName_content, value.Content);
		writer.WriteString(PropName_verificationUrl, value.VerificationUrl);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] WebChallengeCtorParamInit()
	{
		return new JsonParameterInfoValues[7]
		{
			new JsonParameterInfoValues
			{
				Name = "Key",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Kind",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Message",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ImageDataUrl",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Destination",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Content",
				ParameterType = typeof(string),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "VerificationUrl",
				ParameterType = typeof(string),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<WebDiagnostic> Create_WebDiagnostic(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<WebDiagnostic> jsonTypeInfo))
		{
			JsonObjectInfoValues<WebDiagnostic> objectInfo = new JsonObjectInfoValues<WebDiagnostic>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new WebDiagnostic((long)args[0], (DateTimeOffset)args[1], (string)args[2], (string)args[3], (string)args[4], (string)args[5], (int?)args[6]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => WebDiagnosticPropInit(options),
				ConstructorParameterMetadataInitializer = WebDiagnosticCtorParamInit,
				SerializeHandler = WebDiagnosticSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] WebDiagnosticPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<long> propertyInfo = new JsonPropertyInfoValues<long>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebDiagnostic),
			Converter = null,
			Getter = (object obj) => ((WebDiagnostic)obj).Sequence,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Sequence",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<DateTimeOffset> propertyInfo2 = new JsonPropertyInfoValues<DateTimeOffset>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebDiagnostic),
			Converter = null,
			Getter = (object obj) => ((WebDiagnostic)obj).Time,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Time",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebDiagnostic),
			Converter = null,
			Getter = (object obj) => ((WebDiagnostic)obj).Code,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Code",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebDiagnostic),
			Converter = null,
			Getter = (object obj) => ((WebDiagnostic)obj).Stage,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Stage",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebDiagnostic),
			Converter = null,
			Getter = (object obj) => ((WebDiagnostic)obj).Message,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Message",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebDiagnostic),
			Converter = null,
			Getter = (object obj) => ((WebDiagnostic)obj).Category,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Category",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<int?> propertyInfo7 = new JsonPropertyInfoValues<int?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebDiagnostic),
			Converter = null,
			Getter = (object obj) => ((WebDiagnostic)obj).Protocol,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Protocol",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void WebDiagnosticSerializeHandler(Utf8JsonWriter writer, WebDiagnostic? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_sequence, value.Sequence);
		writer.WriteString(PropName_time, value.Time);
		writer.WriteString(PropName_code, value.Code);
		writer.WriteString(PropName_stage, value.Stage);
		writer.WriteString(PropName_message, value.Message);
		writer.WriteString(PropName_category, value.Category);
		writer.WritePropertyName(PropName_protocol);
		JsonSerializer.Serialize(writer, value.Protocol, NullableInt32);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] WebDiagnosticCtorParamInit()
	{
		return new JsonParameterInfoValues[7]
		{
			new JsonParameterInfoValues
			{
				Name = "Sequence",
				ParameterType = typeof(long),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0L
			},
			new JsonParameterInfoValues
			{
				Name = "Time",
				ParameterType = typeof(DateTimeOffset),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = default(DateTimeOffset)
			},
			new JsonParameterInfoValues
			{
				Name = "Code",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Stage",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Message",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Category",
				ParameterType = typeof(string),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Protocol",
				ParameterType = typeof(int?),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<WebDiagnostic[]> Create_WebDiagnosticArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<WebDiagnostic[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<WebDiagnostic[]> collectionInfo = new JsonCollectionInfoValues<WebDiagnostic[]>
			{
				ObjectCreator = null,
				SerializeHandler = WebDiagnosticArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void WebDiagnosticArraySerializeHandler(Utf8JsonWriter writer, WebDiagnostic[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			WebDiagnosticSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<WebState> Create_WebState(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<WebState> jsonTypeInfo))
		{
			JsonObjectInfoValues<WebState> objectInfo = new JsonObjectInfoValues<WebState>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new WebState((string)args[0], (string)args[1], (bool)args[2], (string)args[3], (bool)args[4], (string)args[5], (ServerOption[])args[6], (SelectedServer)args[7], (RoleOption[])args[8], (string)args[9], (bool)args[10], (string)args[11], (string)args[12], (string)args[13], (StatusEvent[])args[14], (LauncherOption[])args[15], (bool)args[16], (bool)args[17])
				{
					Accounts = (AccountOption[])args[18],
					ActiveAccountKey = (string)args[19],
					Challenge = (WebChallenge)args[20],
					Diagnostics = (WebDiagnostic[])args[21],
					AllowServerResourcePacks = (bool)args[22],
					ProxyMode = (string)args[23],
					ForwardingVersion = (string)args[24],
					ForwardingPresetKey = (string)args[25],
					ForwardingPresets = (ForwardingPresetOption[])args[26],
					ForwardingWindowTitle = (string)args[27],
					ForwardingConfigMessage = (string)args[28],
					ServerNotice = (string)args[29],
					ProxyInstances = (ProxyInstanceOption[])args[30],
					NativeMods = (NativeModOption[])args[31],
					NativeDependenciesReady = (bool)args[32],
					NativeDependenciesPath = (string)args[33],
					NativeDependenciesSource = (string)args[34],
					NativeDependenciesDetail = (string)args[35],
					NativeDependenciesClientVersion = (string)args[36],
					NativeDependenciesJavaPath = (string)args[37],
					HeartbeatStatus = (string)args[38],
					HeartbeatDetail = (string)args[39],
					LastHeartbeatUnix = (long?)args[40],
					HeartbeatForced = (bool)args[41],
					UpdateAvailable = (bool)args[42],
					UpdateMandatory = (bool)args[43],
					UpdateVersion = (string)args[44],
					UpdateNotes = (string)args[45],
					Announcement = (Announcement)args[46],
					NetworkLogging = (bool)args[47],
					CurrentVersion = (string)args[48],
					EditionMode = (string)args[49]
				},
				PropertyMetadataInitializer = (JsonSerializerContext _) => WebStatePropInit(options),
				ConstructorParameterMetadataInitializer = WebStateCtorParamInit,
				SerializeHandler = WebStateSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] WebStatePropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[50];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Mode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Busy,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Busy",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<bool> propertyInfo3 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Authenticated,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Authenticated",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).AccountLabel,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AccountLabel",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<bool> propertyInfo5 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).HasSavedLogin,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HasSavedLogin",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<string> propertyInfo6 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).SavedEmail,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SavedEmail",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<ServerOption[]> propertyInfo7 = new JsonPropertyInfoValues<ServerOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Servers,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Servers",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		JsonPropertyInfoValues<SelectedServer> propertyInfo8 = new JsonPropertyInfoValues<SelectedServer>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).SelectedServer,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SelectedServer",
			JsonPropertyName = null
		};
		array[7] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo8);
		JsonPropertyInfoValues<RoleOption[]> propertyInfo9 = new JsonPropertyInfoValues<RoleOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Roles,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Roles",
			JsonPropertyName = null
		};
		array[8] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo9);
		JsonPropertyInfoValues<string> propertyInfo10 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).SelectedRoleKey,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SelectedRoleKey",
			JsonPropertyName = null
		};
		array[9] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo10);
		JsonPropertyInfoValues<bool> propertyInfo11 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Running,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Running",
			JsonPropertyName = null
		};
		array[10] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo11);
		JsonPropertyInfoValues<string> propertyInfo12 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).LocalAddress,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LocalAddress",
			JsonPropertyName = null
		};
		array[11] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo12);
		JsonPropertyInfoValues<string> propertyInfo13 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Phase,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Phase",
			JsonPropertyName = null
		};
		array[12] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo13);
		JsonPropertyInfoValues<string> propertyInfo14 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Message,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Message",
			JsonPropertyName = null
		};
		array[13] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo14);
		JsonPropertyInfoValues<StatusEvent[]> propertyInfo15 = new JsonPropertyInfoValues<StatusEvent[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Events,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Events",
			JsonPropertyName = null
		};
		array[14] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo15);
		JsonPropertyInfoValues<LauncherOption[]> propertyInfo16 = new JsonPropertyInfoValues<LauncherOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Launchers,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Launchers",
			JsonPropertyName = null
		};
		array[15] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo16);
		JsonPropertyInfoValues<bool> propertyInfo17 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Armed,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Armed",
			JsonPropertyName = null
		};
		array[16] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo17);
		JsonPropertyInfoValues<bool> propertyInfo18 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ShuttingDown,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ShuttingDown",
			JsonPropertyName = null
		};
		array[17] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo18);
		JsonPropertyInfoValues<AccountOption[]> propertyInfo19 = new JsonPropertyInfoValues<AccountOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Accounts,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Accounts",
			JsonPropertyName = null
		};
		array[18] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo19);
		JsonPropertyInfoValues<string> propertyInfo20 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ActiveAccountKey,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ActiveAccountKey",
			JsonPropertyName = null
		};
		array[19] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo20);
		JsonPropertyInfoValues<WebChallenge> propertyInfo21 = new JsonPropertyInfoValues<WebChallenge>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Challenge,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Challenge",
			JsonPropertyName = null
		};
		array[20] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo21);
		JsonPropertyInfoValues<WebDiagnostic[]> propertyInfo22 = new JsonPropertyInfoValues<WebDiagnostic[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Diagnostics,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Diagnostics",
			JsonPropertyName = null
		};
		array[21] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo22);
		JsonPropertyInfoValues<bool> propertyInfo23 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).AllowServerResourcePacks,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "AllowServerResourcePacks",
			JsonPropertyName = null
		};
		array[22] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo23);
		JsonPropertyInfoValues<string> propertyInfo24 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ProxyMode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ProxyMode",
			JsonPropertyName = null
		};
		array[23] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo24);
		JsonPropertyInfoValues<string> propertyInfo25 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ForwardingVersion,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ForwardingVersion",
			JsonPropertyName = null
		};
		array[24] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo25);
		JsonPropertyInfoValues<string> propertyInfo26 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ForwardingPresetKey,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ForwardingPresetKey",
			JsonPropertyName = null
		};
		array[25] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo26);
		JsonPropertyInfoValues<ForwardingPresetOption[]> propertyInfo27 = new JsonPropertyInfoValues<ForwardingPresetOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ForwardingPresets,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ForwardingPresets",
			JsonPropertyName = null
		};
		array[26] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo27);
		JsonPropertyInfoValues<string> propertyInfo28 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ForwardingWindowTitle,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ForwardingWindowTitle",
			JsonPropertyName = null
		};
		array[27] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo28);
		JsonPropertyInfoValues<string> propertyInfo29 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ForwardingConfigMessage,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ForwardingConfigMessage",
			JsonPropertyName = null
		};
		array[28] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo29);
		JsonPropertyInfoValues<string> propertyInfo30 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ServerNotice,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ServerNotice",
			JsonPropertyName = null
		};
		array[29] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo30);
		JsonPropertyInfoValues<ProxyInstanceOption[]> propertyInfo31 = new JsonPropertyInfoValues<ProxyInstanceOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).ProxyInstances,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ProxyInstances",
			JsonPropertyName = null
		};
		array[30] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo31);
		JsonPropertyInfoValues<NativeModOption[]> propertyInfo32 = new JsonPropertyInfoValues<NativeModOption[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NativeMods,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NativeMods",
			JsonPropertyName = null
		};
		array[31] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo32);
		JsonPropertyInfoValues<bool> propertyInfo33 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NativeDependenciesReady,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NativeDependenciesReady",
			JsonPropertyName = null
		};
		array[32] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo33);
		JsonPropertyInfoValues<string> propertyInfo34 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NativeDependenciesPath,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NativeDependenciesPath",
			JsonPropertyName = null
		};
		array[33] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo34);
		JsonPropertyInfoValues<string> propertyInfo35 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NativeDependenciesSource,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NativeDependenciesSource",
			JsonPropertyName = null
		};
		array[34] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo35);
		JsonPropertyInfoValues<string> propertyInfo36 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NativeDependenciesDetail,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NativeDependenciesDetail",
			JsonPropertyName = null
		};
		array[35] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo36);
		JsonPropertyInfoValues<string> propertyInfo37 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NativeDependenciesClientVersion,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NativeDependenciesClientVersion",
			JsonPropertyName = null
		};
		array[36] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo37);
		JsonPropertyInfoValues<string> propertyInfo38 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NativeDependenciesJavaPath,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NativeDependenciesJavaPath",
			JsonPropertyName = null
		};
		array[37] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo38);
		JsonPropertyInfoValues<string> propertyInfo39 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).HeartbeatStatus,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HeartbeatStatus",
			JsonPropertyName = null
		};
		array[38] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo39);
		JsonPropertyInfoValues<string> propertyInfo40 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).HeartbeatDetail,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HeartbeatDetail",
			JsonPropertyName = null
		};
		array[39] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo40);
		JsonPropertyInfoValues<long?> propertyInfo41 = new JsonPropertyInfoValues<long?>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).LastHeartbeatUnix,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "LastHeartbeatUnix",
			JsonPropertyName = null
		};
		array[40] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo41);
		JsonPropertyInfoValues<bool> propertyInfo42 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).HeartbeatForced,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "HeartbeatForced",
			JsonPropertyName = null
		};
		array[41] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo42);
		JsonPropertyInfoValues<bool> propertyInfo43 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).UpdateAvailable,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UpdateAvailable",
			JsonPropertyName = null
		};
		array[42] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo43);
		JsonPropertyInfoValues<bool> propertyInfo44 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).UpdateMandatory,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UpdateMandatory",
			JsonPropertyName = null
		};
		array[43] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo44);
		JsonPropertyInfoValues<string> propertyInfo45 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).UpdateVersion,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UpdateVersion",
			JsonPropertyName = null
		};
		array[44] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo45);
		JsonPropertyInfoValues<string> propertyInfo46 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).UpdateNotes,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UpdateNotes",
			JsonPropertyName = null
		};
		array[45] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo46);
		JsonPropertyInfoValues<Announcement> propertyInfo47 = new JsonPropertyInfoValues<Announcement>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).Announcement,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Announcement",
			JsonPropertyName = null
		};
		array[46] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo47);
		JsonPropertyInfoValues<bool> propertyInfo48 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).NetworkLogging,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "NetworkLogging",
			JsonPropertyName = null
		};
		array[47] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo48);
		JsonPropertyInfoValues<string> propertyInfo49 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).CurrentVersion,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "CurrentVersion",
			JsonPropertyName = null
		};
		array[48] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo49);
		JsonPropertyInfoValues<string> propertyInfo50 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(WebState),
			Converter = null,
			Getter = (object obj) => ((WebState)obj).EditionMode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "EditionMode",
			JsonPropertyName = null
		};
		array[49] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo50);
		return array;
	}

	private void WebStateSerializeHandler(Utf8JsonWriter writer, WebState? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_mode, value.Mode);
		writer.WriteString(PropName_busy, value.Busy);
		writer.WriteBoolean(PropName_authenticated, value.Authenticated);
		writer.WriteString(PropName_accountLabel, value.AccountLabel);
		writer.WriteBoolean(PropName_hasSavedLogin, value.HasSavedLogin);
		writer.WriteString(PropName_savedEmail, value.SavedEmail);
		writer.WritePropertyName(PropName_servers);
		ServerOptionArraySerializeHandler(writer, value.Servers);
		writer.WritePropertyName(PropName_selectedServer);
		SelectedServerSerializeHandler(writer, value.SelectedServer);
		writer.WritePropertyName(PropName_roles);
		RoleOptionArraySerializeHandler(writer, value.Roles);
		writer.WriteString(PropName_selectedRoleKey, value.SelectedRoleKey);
		writer.WriteBoolean(PropName_running, value.Running);
		writer.WriteString(PropName_localAddress, value.LocalAddress);
		writer.WriteString(PropName_phase, value.Phase);
		writer.WriteString(PropName_message, value.Message);
		writer.WritePropertyName(PropName_events);
		StatusEventArraySerializeHandler(writer, value.Events);
		writer.WritePropertyName(PropName_launchers);
		LauncherOptionArraySerializeHandler(writer, value.Launchers);
		writer.WriteBoolean(PropName_armed, value.Armed);
		writer.WriteBoolean(PropName_shuttingDown, value.ShuttingDown);
		writer.WritePropertyName(PropName_accounts);
		AccountOptionArraySerializeHandler(writer, value.Accounts);
		writer.WriteString(PropName_activeAccountKey, value.ActiveAccountKey);
		writer.WritePropertyName(PropName_challenge);
		WebChallengeSerializeHandler(writer, value.Challenge);
		writer.WritePropertyName(PropName_diagnostics);
		WebDiagnosticArraySerializeHandler(writer, value.Diagnostics);
		writer.WriteBoolean(PropName_allowServerResourcePacks, value.AllowServerResourcePacks);
		writer.WriteString(PropName_proxyMode, value.ProxyMode);
		writer.WriteString(PropName_forwardingVersion, value.ForwardingVersion);
		writer.WriteString(PropName_forwardingPresetKey, value.ForwardingPresetKey);
		writer.WritePropertyName(PropName_forwardingPresets);
		ForwardingPresetOptionArraySerializeHandler(writer, value.ForwardingPresets);
		writer.WriteString(PropName_forwardingWindowTitle, value.ForwardingWindowTitle);
		writer.WriteString(PropName_forwardingConfigMessage, value.ForwardingConfigMessage);
		writer.WriteString(PropName_serverNotice, value.ServerNotice);
		writer.WritePropertyName(PropName_proxyInstances);
		ProxyInstanceOptionArraySerializeHandler(writer, value.ProxyInstances);
		writer.WritePropertyName(PropName_nativeMods);
		NativeModOptionArraySerializeHandler(writer, value.NativeMods);
		writer.WriteBoolean(PropName_nativeDependenciesReady, value.NativeDependenciesReady);
		writer.WriteString(PropName_nativeDependenciesPath, value.NativeDependenciesPath);
		writer.WriteString(PropName_nativeDependenciesSource, value.NativeDependenciesSource);
		writer.WriteString(PropName_nativeDependenciesDetail, value.NativeDependenciesDetail);
		writer.WriteString(PropName_nativeDependenciesClientVersion, value.NativeDependenciesClientVersion);
		writer.WriteString(PropName_nativeDependenciesJavaPath, value.NativeDependenciesJavaPath);
		writer.WriteString(PropName_heartbeatStatus, value.HeartbeatStatus);
		writer.WriteString(PropName_heartbeatDetail, value.HeartbeatDetail);
		writer.WritePropertyName(PropName_lastHeartbeatUnix);
		JsonSerializer.Serialize(writer, value.LastHeartbeatUnix, NullableInt64);
		writer.WriteBoolean(PropName_heartbeatForced, value.HeartbeatForced);
		writer.WriteBoolean(PropName_updateAvailable, value.UpdateAvailable);
		writer.WriteBoolean(PropName_updateMandatory, value.UpdateMandatory);
		writer.WriteString(PropName_updateVersion, value.UpdateVersion);
		writer.WriteString(PropName_updateNotes, value.UpdateNotes);
		writer.WritePropertyName(PropName_announcement);
		AnnouncementSerializeHandler(writer, value.Announcement);
		writer.WriteBoolean(PropName_networkLogging, value.NetworkLogging);
		writer.WriteString(PropName_currentVersion, value.CurrentVersion);
		writer.WriteString(PropName_editionMode, value.EditionMode);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] WebStateCtorParamInit()
	{
		return new JsonParameterInfoValues[50]
		{
			new JsonParameterInfoValues
			{
				Name = "Mode",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Busy",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Authenticated",
				ParameterType = typeof(bool),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "AccountLabel",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "HasSavedLogin",
				ParameterType = typeof(bool),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "SavedEmail",
				ParameterType = typeof(string),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Servers",
				ParameterType = typeof(ServerOption[]),
				Position = 6,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "SelectedServer",
				ParameterType = typeof(SelectedServer),
				Position = 7,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Roles",
				ParameterType = typeof(RoleOption[]),
				Position = 8,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "SelectedRoleKey",
				ParameterType = typeof(string),
				Position = 9,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Running",
				ParameterType = typeof(bool),
				Position = 10,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "LocalAddress",
				ParameterType = typeof(string),
				Position = 11,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Phase",
				ParameterType = typeof(string),
				Position = 12,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Message",
				ParameterType = typeof(string),
				Position = 13,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Events",
				ParameterType = typeof(StatusEvent[]),
				Position = 14,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Launchers",
				ParameterType = typeof(LauncherOption[]),
				Position = 15,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Armed",
				ParameterType = typeof(bool),
				Position = 16,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "ShuttingDown",
				ParameterType = typeof(bool),
				Position = 17,
				HasDefaultValue = false,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "Accounts",
				ParameterType = typeof(AccountOption[]),
				Position = 18
			},
			new JsonParameterInfoValues
			{
				Name = "ActiveAccountKey",
				ParameterType = typeof(string),
				Position = 19
			},
			new JsonParameterInfoValues
			{
				Name = "Challenge",
				ParameterType = typeof(WebChallenge),
				Position = 20
			},
			new JsonParameterInfoValues
			{
				Name = "Diagnostics",
				ParameterType = typeof(WebDiagnostic[]),
				Position = 21
			},
			new JsonParameterInfoValues
			{
				Name = "AllowServerResourcePacks",
				ParameterType = typeof(bool),
				Position = 22
			},
			new JsonParameterInfoValues
			{
				Name = "ProxyMode",
				ParameterType = typeof(string),
				Position = 23
			},
			new JsonParameterInfoValues
			{
				Name = "ForwardingVersion",
				ParameterType = typeof(string),
				Position = 24
			},
			new JsonParameterInfoValues
			{
				Name = "ForwardingPresetKey",
				ParameterType = typeof(string),
				Position = 25
			},
			new JsonParameterInfoValues
			{
				Name = "ForwardingPresets",
				ParameterType = typeof(ForwardingPresetOption[]),
				Position = 26
			},
			new JsonParameterInfoValues
			{
				Name = "ForwardingWindowTitle",
				ParameterType = typeof(string),
				Position = 27
			},
			new JsonParameterInfoValues
			{
				Name = "ForwardingConfigMessage",
				ParameterType = typeof(string),
				Position = 28
			},
			new JsonParameterInfoValues
			{
				Name = "ServerNotice",
				ParameterType = typeof(string),
				Position = 29
			},
			new JsonParameterInfoValues
			{
				Name = "ProxyInstances",
				ParameterType = typeof(ProxyInstanceOption[]),
				Position = 30
			},
			new JsonParameterInfoValues
			{
				Name = "NativeMods",
				ParameterType = typeof(NativeModOption[]),
				Position = 31
			},
			new JsonParameterInfoValues
			{
				Name = "NativeDependenciesReady",
				ParameterType = typeof(bool),
				Position = 32
			},
			new JsonParameterInfoValues
			{
				Name = "NativeDependenciesPath",
				ParameterType = typeof(string),
				Position = 33
			},
			new JsonParameterInfoValues
			{
				Name = "NativeDependenciesSource",
				ParameterType = typeof(string),
				Position = 34
			},
			new JsonParameterInfoValues
			{
				Name = "NativeDependenciesDetail",
				ParameterType = typeof(string),
				Position = 35
			},
			new JsonParameterInfoValues
			{
				Name = "NativeDependenciesClientVersion",
				ParameterType = typeof(string),
				Position = 36
			},
			new JsonParameterInfoValues
			{
				Name = "NativeDependenciesJavaPath",
				ParameterType = typeof(string),
				Position = 37
			},
			new JsonParameterInfoValues
			{
				Name = "HeartbeatStatus",
				ParameterType = typeof(string),
				Position = 38
			},
			new JsonParameterInfoValues
			{
				Name = "HeartbeatDetail",
				ParameterType = typeof(string),
				Position = 39
			},
			new JsonParameterInfoValues
			{
				Name = "LastHeartbeatUnix",
				ParameterType = typeof(long?),
				Position = 40
			},
			new JsonParameterInfoValues
			{
				Name = "HeartbeatForced",
				ParameterType = typeof(bool),
				Position = 41
			},
			new JsonParameterInfoValues
			{
				Name = "UpdateAvailable",
				ParameterType = typeof(bool),
				Position = 42
			},
			new JsonParameterInfoValues
			{
				Name = "UpdateMandatory",
				ParameterType = typeof(bool),
				Position = 43
			},
			new JsonParameterInfoValues
			{
				Name = "UpdateVersion",
				ParameterType = typeof(string),
				Position = 44
			},
			new JsonParameterInfoValues
			{
				Name = "UpdateNotes",
				ParameterType = typeof(string),
				Position = 45
			},
			new JsonParameterInfoValues
			{
				Name = "Announcement",
				ParameterType = typeof(Announcement),
				Position = 46
			},
			new JsonParameterInfoValues
			{
				Name = "NetworkLogging",
				ParameterType = typeof(bool),
				Position = 47
			},
			new JsonParameterInfoValues
			{
				Name = "CurrentVersion",
				ParameterType = typeof(string),
				Position = 48
			},
			new JsonParameterInfoValues
			{
				Name = "EditionMode",
				ParameterType = typeof(string),
				Position = 49
			}
		};
	}

	private JsonTypeInfo<Dictionary<string, string>> Create_DictionaryStringString(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<string, string>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<string, string>> collectionInfo = new JsonCollectionInfoValues<Dictionary<string, string>>
			{
				ObjectCreator = () => new Dictionary<string, string>(),
				SerializeHandler = DictionaryStringStringSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, string>, string, string>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void DictionaryStringStringSerializeHandler(Utf8JsonWriter writer, Dictionary<string, string>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		foreach (KeyValuePair<string, string> item in value)
		{
			writer.WriteString(item.Key, item.Value);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<DateTimeOffset> Create_DateTimeOffset(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<DateTimeOffset> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<DateTimeOffset>(options, JsonMetadataServices.DateTimeOffsetConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<JsonObject> Create_JsonObject(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<JsonObject> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<JsonObject>(options, JsonMetadataServices.JsonObjectConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<int> Create_Int32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<int> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<int>(options, JsonMetadataServices.Int32Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<int?> Create_NullableInt32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<int?> jsonTypeInfo))
		{
			JsonConverter nullableConverter = JsonMetadataServices.GetNullableConverter<int>(options);
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<int?>(options, nullableConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<long> Create_Int64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<long> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<long>(options, JsonMetadataServices.Int64Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<long?> Create_NullableInt64(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<long?> jsonTypeInfo))
		{
			JsonConverter nullableConverter = JsonMetadataServices.GetNullableConverter<long>(options);
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<long?>(options, nullableConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<string> Create_String(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<string> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<string>(options, JsonMetadataServices.StringConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<string[]> Create_StringArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<string[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<string[]> collectionInfo = new JsonCollectionInfoValues<string[]>
			{
				ObjectCreator = null,
				SerializeHandler = StringArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void StringArraySerializeHandler(Utf8JsonWriter writer, string[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			writer.WriteStringValue(value[i]);
		}
		writer.WriteEndArray();
	}

	public CakeJsonContext()
		: base(null)
	{
	}

	public CakeJsonContext(JsonSerializerOptions options)
		: base(options)
	{
	}

	private static bool TryGetTypeInfoForRuntimeCustomConverter<TJsonMetadataType>(JsonSerializerOptions options, out JsonTypeInfo<TJsonMetadataType> jsonTypeInfo)
	{
		JsonConverter runtimeConverterForType = GetRuntimeConverterForType(typeof(TJsonMetadataType), options);
		if (runtimeConverterForType != null)
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<TJsonMetadataType>(options, runtimeConverterForType);
			return true;
		}
		jsonTypeInfo = null;
		return false;
	}

	private static JsonConverter? GetRuntimeConverterForType(Type type, JsonSerializerOptions options)
	{
		for (int i = 0; i < options.Converters.Count; i++)
		{
			JsonConverter jsonConverter = options.Converters[i];
			if (jsonConverter != null && jsonConverter.CanConvert(type))
			{
				return ExpandConverter(type, jsonConverter, options, validateCanConvert: false);
			}
		}
		return null;
	}

	private static JsonConverter ExpandConverter(Type type, JsonConverter converter, JsonSerializerOptions options, bool validateCanConvert = true)
	{
		if (validateCanConvert && !converter.CanConvert(type))
		{
			throw new InvalidOperationException($"The converter '{converter.GetType()}' is not compatible with the type '{type}'.");
		}
		if (converter is JsonConverterFactory jsonConverterFactory)
		{
			converter = jsonConverterFactory.CreateConverter(type, options);
			if (converter == null || converter is JsonConverterFactory)
			{
				throw new InvalidOperationException($"The converter '{jsonConverterFactory.GetType()}' cannot return null or a JsonConverterFactory instance.");
			}
		}
		return converter;
	}

	public override JsonTypeInfo? GetTypeInfo(Type type)
	{
		base.Options.TryGetTypeInfo(type, out JsonTypeInfo typeInfo);
		return typeInfo;
	}

	JsonTypeInfo? IJsonTypeInfoResolver.GetTypeInfo(Type type, JsonSerializerOptions options)
	{
		if (type == typeof(bool))
		{
			return Create_Boolean(options);
		}
		if (type == typeof(AccountCredential))
		{
			return Create_AccountCredential(options);
		}
		if (type == typeof(AccountLoginRequest))
		{
			return Create_AccountLoginRequest(options);
		}
		if (type == typeof(AccountOption))
		{
			return Create_AccountOption(options);
		}
		if (type == typeof(AccountOption[]))
		{
			return Create_AccountOptionArray(options);
		}
		if (type == typeof(AccountRenameRequest))
		{
			return Create_AccountRenameRequest(options);
		}
		if (type == typeof(AccountVault))
		{
			return Create_AccountVault(options);
		}
		if (type == typeof(Announcement))
		{
			return Create_Announcement(options);
		}
		if (type == typeof(AuthBeginRequest))
		{
			return Create_AuthBeginRequest(options);
		}
		if (type == typeof(AuthContinueRequest))
		{
			return Create_AuthContinueRequest(options);
		}
		if (type == typeof(BootstrapRequest))
		{
			return Create_BootstrapRequest(options);
		}
		if (type == typeof(CreateRoleRequest))
		{
			return Create_CreateRoleRequest(options);
		}
		if (type == typeof(CsrfResponse))
		{
			return Create_CsrfResponse(options);
		}
		if (type == typeof(EditionModeRequest))
		{
			return Create_EditionModeRequest(options);
		}
		if (type == typeof(EmptyRequest))
		{
			return Create_EmptyRequest(options);
		}
		if (type == typeof(ErrorResponse))
		{
			return Create_ErrorResponse(options);
		}
		if (type == typeof(ForwardingPresetOption))
		{
			return Create_ForwardingPresetOption(options);
		}
		if (type == typeof(ForwardingPresetOption[]))
		{
			return Create_ForwardingPresetOptionArray(options);
		}
		if (type == typeof(LauncherOption))
		{
			return Create_LauncherOption(options);
		}
		if (type == typeof(LauncherOption[]))
		{
			return Create_LauncherOptionArray(options);
		}
		if (type == typeof(LegacyAccountVault))
		{
			return Create_LegacyAccountVault(options);
		}
		if (type == typeof(LegacyStoredAccount))
		{
			return Create_LegacyStoredAccount(options);
		}
		if (type == typeof(LegacyStoredAccount[]))
		{
			return Create_LegacyStoredAccountArray(options);
		}
		if (type == typeof(LoginRequest))
		{
			return Create_LoginRequest(options);
		}
		if (type == typeof(NativeModOption))
		{
			return Create_NativeModOption(options);
		}
		if (type == typeof(NativeModOption[]))
		{
			return Create_NativeModOptionArray(options);
		}
		if (type == typeof(NetworkLoggingRequest))
		{
			return Create_NetworkLoggingRequest(options);
		}
		if (type == typeof(PeCapturesResponse))
		{
			return Create_PeCapturesResponse(options);
		}
		if (type == typeof(PeCreateRoleRequest))
		{
			return Create_PeCreateRoleRequest(options);
		}
		if (type == typeof(PeLaunchRequest))
		{
			return Create_PeLaunchRequest(options);
		}
		if (type == typeof(PeLaunchResponse))
		{
			return Create_PeLaunchResponse(options);
		}
		if (type == typeof(PeProxiesResponse))
		{
			return Create_PeProxiesResponse(options);
		}
		if (type == typeof(PeProxyInstanceOption))
		{
			return Create_PeProxyInstanceOption(options);
		}
		if (type == typeof(PeProxyInstanceOption[]))
		{
			return Create_PeProxyInstanceOptionArray(options);
		}
		if (type == typeof(PeProxyStatsOption))
		{
			return Create_PeProxyStatsOption(options);
		}
		if (type == typeof(PeRoleOption))
		{
			return Create_PeRoleOption(options);
		}
		if (type == typeof(PeRoleOption[]))
		{
			return Create_PeRoleOptionArray(options);
		}
		if (type == typeof(PeRolesRequest))
		{
			return Create_PeRolesRequest(options);
		}
		if (type == typeof(PeRolesResponse))
		{
			return Create_PeRolesResponse(options);
		}
		if (type == typeof(PeServerDetailOption))
		{
			return Create_PeServerDetailOption(options);
		}
		if (type == typeof(PeServerDetailRequest))
		{
			return Create_PeServerDetailRequest(options);
		}
		if (type == typeof(PeServerDetailResponse))
		{
			return Create_PeServerDetailResponse(options);
		}
		if (type == typeof(PeServerOption))
		{
			return Create_PeServerOption(options);
		}
		if (type == typeof(PeServerOption[]))
		{
			return Create_PeServerOptionArray(options);
		}
		if (type == typeof(PeServersRequest))
		{
			return Create_PeServersRequest(options);
		}
		if (type == typeof(PeServersResponse))
		{
			return Create_PeServersResponse(options);
		}
		if (type == typeof(PeSettings))
		{
			return Create_PeSettings(options);
		}
		if (type == typeof(ProxyInstanceOption))
		{
			return Create_ProxyInstanceOption(options);
		}
		if (type == typeof(ProxyInstanceOption[]))
		{
			return Create_ProxyInstanceOptionArray(options);
		}
		if (type == typeof(ProxyModeRequest))
		{
			return Create_ProxyModeRequest(options);
		}
		if (type == typeof(ProxyOptionsRequest))
		{
			return Create_ProxyOptionsRequest(options);
		}
		if (type == typeof(RoleOption))
		{
			return Create_RoleOption(options);
		}
		if (type == typeof(RoleOption[]))
		{
			return Create_RoleOptionArray(options);
		}
		if (type == typeof(SelectedServer))
		{
			return Create_SelectedServer(options);
		}
		if (type == typeof(SelectionRequest))
		{
			return Create_SelectionRequest(options);
		}
		if (type == typeof(ServerOption))
		{
			return Create_ServerOption(options);
		}
		if (type == typeof(ServerOption[]))
		{
			return Create_ServerOptionArray(options);
		}
		if (type == typeof(Settings))
		{
			return Create_Settings(options);
		}
		if (type == typeof(StatusEvent))
		{
			return Create_StatusEvent(options);
		}
		if (type == typeof(StatusEvent[]))
		{
			return Create_StatusEventArray(options);
		}
		if (type == typeof(StoredAccount))
		{
			return Create_StoredAccount(options);
		}
		if (type == typeof(StoredAccount[]))
		{
			return Create_StoredAccountArray(options);
		}
		if (type == typeof(WebChallenge))
		{
			return Create_WebChallenge(options);
		}
		if (type == typeof(WebDiagnostic))
		{
			return Create_WebDiagnostic(options);
		}
		if (type == typeof(WebDiagnostic[]))
		{
			return Create_WebDiagnosticArray(options);
		}
		if (type == typeof(WebState))
		{
			return Create_WebState(options);
		}
		if (type == typeof(Dictionary<string, string>))
		{
			return Create_DictionaryStringString(options);
		}
		if (type == typeof(DateTimeOffset))
		{
			return Create_DateTimeOffset(options);
		}
		if (type == typeof(JsonObject))
		{
			return Create_JsonObject(options);
		}
		if (type == typeof(int))
		{
			return Create_Int32(options);
		}
		if (type == typeof(int?))
		{
			return Create_NullableInt32(options);
		}
		if (type == typeof(long))
		{
			return Create_Int64(options);
		}
		if (type == typeof(long?))
		{
			return Create_NullableInt64(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		if (type == typeof(string[]))
		{
			return Create_StringArray(options);
		}
		return null;
	}
}
