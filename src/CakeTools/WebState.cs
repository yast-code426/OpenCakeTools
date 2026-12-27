using System;

namespace CakeTools;

internal sealed record WebState(string Mode, string? Busy, bool Authenticated, string? AccountLabel, bool HasSavedLogin, string? SavedEmail, ServerOption[] Servers, SelectedServer? SelectedServer, RoleOption[] Roles, string? SelectedRoleKey, bool Running, string? LocalAddress, string Phase, string Message, StatusEvent[] Events, LauncherOption[] Launchers, bool Armed, bool ShuttingDown)
{
	public AccountOption[] Accounts { get; init; } = Array.Empty<AccountOption>();

	public string? ActiveAccountKey { get; init; }

	public WebChallenge? Challenge { get; init; }

	public WebDiagnostic[] Diagnostics { get; init; } = Array.Empty<WebDiagnostic>();

	public bool AllowServerResourcePacks { get; init; } = true;

	public string ProxyMode { get; init; } = "full-detach";

	public string ForwardingVersion { get; init; } = "1.21.8";

	public string ForwardingPresetKey { get; init; } = "";

	public ForwardingPresetOption[] ForwardingPresets { get; init; } = Array.Empty<ForwardingPresetOption>();

	public string ForwardingWindowTitle { get; init; } = "";

	public string? ForwardingConfigMessage { get; init; }

	public string? ServerNotice { get; init; }

	public ProxyInstanceOption[] ProxyInstances { get; init; } = Array.Empty<ProxyInstanceOption>();

	public NativeModOption[] NativeMods { get; init; } = Array.Empty<NativeModOption>();

	public bool NativeDependenciesReady { get; init; }

	public string? NativeDependenciesPath { get; init; }

	public string? NativeDependenciesSource { get; init; }

	public string? NativeDependenciesDetail { get; init; }

	public string? NativeDependenciesClientVersion { get; init; }

	public string? NativeDependenciesJavaPath { get; init; }

	public string HeartbeatStatus { get; init; } = "off";

	public string? HeartbeatDetail { get; init; }

	public long? LastHeartbeatUnix { get; init; }

	public bool HeartbeatForced { get; init; }

	public bool UpdateAvailable { get; init; }

	public bool UpdateMandatory { get; init; }

	public string? UpdateVersion { get; init; }

	public string? UpdateNotes { get; init; }

	public Announcement? Announcement { get; init; }

	public bool NetworkLogging { get; init; }

	public string CurrentVersion { get; init; } = "0.0.0";

	public string EditionMode { get; init; } = "java";
}
