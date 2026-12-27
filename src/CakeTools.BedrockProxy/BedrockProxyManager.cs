using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using CakeTools.BedrockProtocol;

namespace CakeTools.BedrockProxy;

internal sealed class BedrockProxyManager : IAsyncDisposable
{
	private sealed class ProxyEntry
	{
		internal string Id { get; init; } = "";

		internal BedrockMitmRelay Relay { get; init; }

		internal JavaBedrockBridge? JavaBridge { get; init; }

		internal BedrockPacketCapture? Capture { get; init; }

		internal string ServerName { get; init; } = "";

		internal string ServerId { get; init; } = "";

		internal bool MitmEnabled { get; init; }

		internal bool AllowLan { get; init; }

		internal DateTimeOffset StartedAt { get; init; }

		internal string? JavaListenEndpoint { get; init; }
	}

	private readonly ConcurrentDictionary<string, ProxyEntry> proxies = new ConcurrentDictionary<string, ProxyEntry>();

	private readonly string captureDirectory;

	internal event Action<string>? OnLog;

	internal BedrockProxyManager(string? captureDir = null)
	{
		captureDirectory = captureDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "captures");
	}

	internal async Task<PeProxyInstance> CreateProxyAsync(IPEndPoint remote, PeProxyRequest request, CancellationToken ct)
	{
		string id = Guid.NewGuid().ToString("N").Substring(0, 12);
		BedrockMitmRelay relay = new BedrockMitmRelay(remote, request.MitmEnabled);
		relay.OnLog += delegate(string msg)
		{
			this.OnLog?.Invoke(msg);
		};
		BedrockPacketCapture capture = null;
		if (request.MitmEnabled)
		{
			capture = new BedrockPacketCapture(captureDirectory, id);
			capture.Start();
			relay.OnPacketCaptured += delegate(BedrockPacket packet, string direction)
			{
				capture.Record(packet, direction);
			};
		}
		await relay.StartAnyPortAsync(ct);
		ProxyEntry proxyEntry = new ProxyEntry
		{
			Id = id,
			Relay = relay,
			Capture = capture,
			ServerName = (request.ServerName ?? request.ServerId),
			ServerId = request.ServerId,
			MitmEnabled = request.MitmEnabled,
			AllowLan = request.AllowLan,
			StartedAt = DateTimeOffset.UtcNow
		};
		proxies[id] = proxyEntry;
		Log($"代理已创建: {id} -> {remote}");
		return ToInstance(proxyEntry);
	}

	internal async Task<PeProxyInstance> CreateProxyWithJavaBridgeAsync(IPEndPoint remote, PeProxyRequest request, CancellationToken ct, BedrockAuthData? authData = null)
	{
		string id = Guid.NewGuid().ToString("N").Substring(0, 12);
		JavaBedrockBridge bridge = new JavaBedrockBridge(remote, 0, request.MitmEnabled, authData);
		bridge.OnLog += delegate(string msg)
		{
			this.OnLog?.Invoke(msg);
		};
		await bridge.StartAsync(ct);
		BedrockPacketCapture capture = null;
		ProxyEntry proxyEntry = new ProxyEntry
		{
			Id = id,
			Relay = null,
			JavaBridge = bridge,
			Capture = capture,
			ServerName = (request.ServerName ?? request.ServerId),
			ServerId = request.ServerId,
			MitmEnabled = request.MitmEnabled,
			AllowLan = request.AllowLan,
			StartedAt = DateTimeOffset.UtcNow,
			JavaListenEndpoint = bridge.JavaEndpoint?.ToString()
		};
		proxies[id] = proxyEntry;
		Log($"Java-Bedrock 桥接已创建: {id} Java={bridge.JavaEndpoint} Bedrock={bridge.BedrockEndpoint} -> {remote}");
		return ToJavaBridgeInstance(proxyEntry);
	}

	internal async Task StopProxyAsync(string id)
	{
		if (proxies.TryRemove(id, out ProxyEntry entry))
		{
			if (entry.JavaBridge != null)
			{
				await entry.JavaBridge.DisposeAsync();
			}
			if (entry.Capture != null)
			{
				await entry.Capture.DisposeAsync();
			}
			if (entry.Relay != null)
			{
				await entry.Relay.DisposeAsync();
			}
			Log("代理已停止: " + id);
		}
	}

	internal async Task<int> StopAllAsync()
	{
		int count = 0;
		string[] array = proxies.Keys.ToArray();
		foreach (string id in array)
		{
			await StopProxyAsync(id);
			count++;
		}
		return count;
	}

	internal PeProxyInstance[] ListProxies()
	{
		return proxies.Values.Select(ToInstance).ToArray();
	}

	internal PeProxyStats GetStats()
	{
		return new PeProxyStats(proxies.Count, proxies.Values.Count((ProxyEntry p) => p.MitmEnabled), proxies.Values.Count((ProxyEntry p) => p.Relay.IsClientConnected));
	}

	internal string[] ListCaptures(int limit = 20)
	{
		if (!Directory.Exists(captureDirectory))
		{
			return Array.Empty<string>();
		}
		return (from f in (from f in Directory.GetFiles(captureDirectory, "*.jsonl")
				orderby File.GetCreationTimeUtc(f) descending
				select f).Take(limit).Select(Path.GetFileName)
			where f != null
			select f).Cast<string>().ToArray();
	}

	internal string? GetCapturePath(string fileName)
	{
		string text = Path.Combine(captureDirectory, fileName);
		if (!File.Exists(text))
		{
			return null;
		}
		return text;
	}

	private static PeProxyInstance ToInstance(ProxyEntry e)
	{
		if (e.JavaBridge == null)
		{
			return new PeProxyInstance(e.Id, e.MitmEnabled ? "MITM" : "透传", e.Relay.LocalEndpoint.ToString(), e.Relay.RemoteEndpoint.ToString(), e.Relay.IsClientConnected, e.Relay.ClientAddress?.Address.ToString(), e.Relay.ClientAddress?.Port, e.MitmEnabled, e.AllowLan, e.StartedAt, e.Capture?.FilePath);
		}
		return ToJavaBridgeInstance(e);
	}

	private static PeProxyInstance ToJavaBridgeInstance(ProxyEntry e)
	{
		return new PeProxyInstance(e.Id, "Java-Bedrock", e.JavaListenEndpoint ?? "?", e.JavaBridge?.BedrockEndpoint?.ToString() ?? "?", e.JavaBridge?.IsJavaClientConnected ?? false, null, null, e.MitmEnabled, e.AllowLan, e.StartedAt, e.Capture?.FilePath);
	}

	public async ValueTask DisposeAsync()
	{
		await StopAllAsync();
	}

	private void Log(string msg)
	{
		this.OnLog?.Invoke("[ProxyManager] " + msg);
	}
}
