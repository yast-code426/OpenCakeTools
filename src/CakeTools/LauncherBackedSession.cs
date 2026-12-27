using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class LauncherBackedSession : ILauncherNativeSession, IAsyncDisposable
{
	private readonly LauncherBridgeClient bridge;

	private readonly LauncherStartupContext context;

	private LauncherNativeHostProcess? host;

	private readonly string hostJar;

	private readonly SemaphoreSlim nativeGate = new SemaphoreSlim(1, 1);

	private string? latestToken;

	private readonly LauncherModChannel channel;

	private readonly string argumentFile;

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private Task? updates;

	private bool failed;

	internal LauncherRoleIdentity Identity => context.Identity;

	internal ProxyTarget Target => context.Target;

	private LauncherBackedSession(LauncherBridgeClient bridge, LauncherStartupContext context, LauncherModChannel channel, string argumentFile, string hostJar)
	{
		this.bridge = bridge;
		this.context = context;
		this.channel = channel;
		this.argumentFile = argumentFile;
		this.hostJar = hostJar;
	}

	internal static async Task<LauncherBackedSession> Create(int launcherPid, string sessionId, string hostJar, CancellationToken cancellationToken)
	{
		LauncherBridgeClient bridge = new LauncherBridgeClient(launcherPid);
		using JsonDocument response = await bridge.Request(new
		{
			command = "context",
			sessionId = sessionId
		}, cancellationToken);
		LauncherStartupContext context = LauncherStartupContext.Parse(response.RootElement);
		if (context.Identity.SessionId != sessionId)
		{
			throw new AuthFailure("启动器会话标识不一致。");
		}
		if (!File.Exists(hostJar))
		{
			throw new AuthFailure("缺少轻量 native 认证宿主组件。");
		}
		string arguments = Path.Combine(Path.GetTempPath(), "cake-native-" + Guid.NewGuid().ToString("N") + ".args");
		LauncherModChannel channel = null;
		LauncherBackedSession pending = null;
		try
		{
			context.BuildHost(hostJar, arguments);
			channel = await LauncherModChannel.Connect(context.LauncherPort, context.ProcessGameId, cancellationToken);
			LauncherBackedSession session = new LauncherBackedSession(bridge, context, channel, arguments, hostJar);
			pending = session;
			session.updates = session.ReceiveUpdates();
			await session.GetIdentity(cancellationToken);
			return session;
		}
		catch
		{
			if (pending == null)
			{
				if (channel != null)
				{
					await channel.DisposeAsync();
				}
				File.Delete(arguments);
				throw;
			}
			await pending.DisposeAsync();
			throw;
		}
	}

	public async Task<LauncherRoleIdentity> GetIdentity(CancellationToken cancellationToken)
	{
		if (failed || stop.IsCancellationRequested)
		{
			throw new AuthFailure("启动器认证会话已失效，请重新启动代理会话。");
		}
		using JsonDocument jsonDocument = await bridge.Request(new
		{
			command = "identity",
			sessionId = context.Identity.SessionId
		}, cancellationToken);
		if (jsonDocument.RootElement.GetProperty("accountId").GetString() != context.Identity.AccountId || jsonDocument.RootElement.GetProperty("sessionId").GetString() != context.Identity.SessionId)
		{
			throw new AuthFailure("启动器账号或会话已改变。");
		}
		return context.Identity;
	}

	public async Task<bool> Join(LauncherRoleIdentity identity, string serverHash, CancellationToken cancellationToken)
	{
		using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, stop.Token);
		CancellationToken token = linked.Token;
		await nativeGate.WaitAsync(token);
		try
		{
			if (identity != await GetIdentity(token))
			{
				throw new AuthFailure("认证角色与当前会话不一致。");
			}
			if (!context.Compatibility.NativeJoin)
			{
				throw new AuthFailure($"GameType {context.GameType} 尚未有完整的启动器 native 生命周期。");
			}
			if (context.Compatibility.ScheduledInitialization)
			{
				throw new AuthFailure($"GameType {context.GameType} 需要游戏自身完成 scheduled native 初始化，当前独立宿主不会抢跑该流程。");
			}
			if (host != null)
			{
				await host.DisposeAsync();
			}
			host = await LauncherNativeHostProcess.Start(context.BuildHost(hostJar, argumentFile), token);
			using JsonDocument initialized = await host.Invoke(new
			{
				command = "initialize",
				arguments = context.GameArguments
			}, token);
			RequireSuccess(initialized);
			if (latestToken != null)
			{
				using JsonDocument result = await host.Invoke(new
				{
					command = "updateToken",
					token = latestToken
				}, token);
				RequireSuccess(result);
			}
			using JsonDocument jsonDocument = await host.Invoke(new
			{
				command = "join",
				serverHash = serverHash
			}, token);
			RequireSuccess(jsonDocument);
			return jsonDocument.RootElement.GetProperty("nativeCode").GetInt32() == 0;
		}
		catch
		{
			if (host != null)
			{
				await host.DisposeAsync();
				host = null;
			}
			throw;
		}
		finally
		{
			nativeGate.Release();
		}
	}

	private async Task ReceiveUpdates()
	{
		_ = 1;
		try
		{
			while (!stop.IsCancellationRequested)
			{
				(ushort, byte[]) tuple = await channel.Receive(stop.Token);
				if (tuple.Item1 == 5121)
				{
					string token = LauncherModChannel.ReadString(tuple.Item2);
					await nativeGate.WaitAsync(stop.Token);
					try
					{
						latestToken = token;
					}
					finally
					{
						nativeGate.Release();
					}
				}
			}
		}
		catch (OperationCanceledException) when (stop.IsCancellationRequested)
		{
		}
		catch
		{
			failed = true;
		}
	}

	private static void RequireSuccess(JsonDocument result)
	{
		if (!result.RootElement.TryGetProperty("ok", out var value) || !value.GetBoolean())
		{
			throw new AuthFailure("官方 native 认证调用失败。");
		}
	}

	public async ValueTask ReleaseAuthentication()
	{
		await nativeGate.WaitAsync();
		try
		{
			if (host != null)
			{
				await host.DisposeAsync();
				host = null;
			}
		}
		finally
		{
			nativeGate.Release();
		}
	}

	public async ValueTask DisposeAsync()
	{
		stop.Cancel();
		await channel.DisposeAsync();
		if (updates != null)
		{
			await updates;
		}
		await ReleaseAuthentication();
		File.Delete(argumentFile);
		stop.Dispose();
	}
}
