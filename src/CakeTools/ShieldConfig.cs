namespace CakeTools;

internal sealed record ShieldConfig
{
	public string Host { get; init; } = "api.ctcake.gay";

	public string Path { get; init; } = "/index.php?route=/api/v1/heartbeat";

	public string Hwid { get; init; } = "";

	public string Kind { get; init; } = "proxy";

	public string Session { get; init; } = "";

	public string Secret { get; init; } = "7f0d9a2c8e1b4f63a5d7c9012e8f4a6b1d3c5e7f9a0b2c4d6e8f1a3c5b7d9e2f";

	public string Version { get; init; } = "0.0.0";

	public string? FailMessage { get; init; } = "服务器心跳异常，游戏正在退出。";

	public uint Options { get; init; } = 65539u;

	public uint HeartbeatEnabled { get; init; } = 1u;

	public int IntervalMs { get; init; } = 10000;

	public int HeartbeatIntervalMs
	{
		get
		{
			return IntervalMs;
		}
		init
		{
			IntervalMs = value;
		}
	}

	public int FailureLimit { get; init; } = 4;

	public int ListenPort { get; init; }

	public uint ForwardResourcePacks { get; init; }

	internal static ShieldConfig ForProxy(string hwid, string session, int listenPort, bool forwardResourcePacks, bool heartbeatEnabled)
	{
		return new ShieldConfig
		{
			Hwid = hwid,
			Session = session,
			Kind = "proxy",
			Version = UpdateInstaller.CurrentVersion,
			ListenPort = listenPort,
			ForwardResourcePacks = (forwardResourcePacks ? 1u : 0u),
			HeartbeatEnabled = (heartbeatEnabled ? 1u : 0u)
		};
	}

	internal static ShieldConfig ForHwid(string hwid, string session)
	{
		return new ShieldConfig
		{
			Hwid = hwid,
			Session = session,
			Kind = "hwid",
			Version = UpdateInstaller.CurrentVersion,
			ListenPort = 0,
			HeartbeatEnabled = 1u
		};
	}
}
