using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class ManagedGameAuthentication
{
	internal static readonly YggdrasilOptions Options = new YggdrasilOptions("fixture-launcher", "fixture-channel", "fixture-salt");

	internal static YggdrasilProfile Profile(PlatformSession session, GameAuthenticationProfile authentication)
	{
		if (!ulong.TryParse(authentication.GameId, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result == 0L || !uint.TryParse(session.UserId, NumberStyles.None, CultureInfo.InvariantCulture, out var result2))
		{
			throw new AuthFailure("游戏或平台账号 ID 无效。");
		}
		return new YggdrasilProfile(result, authentication.GameVersion, authentication.BootstrapMd5, authentication.DatFileMd5, authentication.ModsJson, result2, session.Token);
	}

	internal static MinecraftProxyIdentity Create(PlatformSession session, GameAuthenticationProfile authentication, PlatformAuth api, Action<string> progress)
	{
		GameTypeProfile.For(authentication.GameType).RequireManagedAuthentication();
		YggdrasilProfile profile = Profile(session, authentication);
		string gameId = authentication.GameId;
		return MinecraftProxyIdentity.FromSession(session, gameId, authentication.GameType, async delegate(GameRole _, string hash, CancellationToken ct)
		{
			if (session.AuthServers.Count == 0)
			{
				throw new AuthFailure("平台会话未提供认证节点。");
			}
			await api.StartGame(session, gameId, authentication.GameType, ct);
			List<string> outcomes = new List<string>();
			Exception lastCause = null;
			int index = 0;
			foreach (NativeAuthServer authServer in session.AuthServers)
			{
				ct.ThrowIfCancellationRequested();
				index++;
				progress("正在使用独立 C# 认证处理服务器挑战…");
				try
				{
					string text = await YggdrasilJoin.JoinAsync(authentication.Options, profile, hash, authServer.Address.ToString(), authServer.Port, ct);
					if (text == "OK")
					{
						progress("认证节点已接受请求，正在等待游戏服务器确认…");
						return true;
					}
					if (outcomes.Count < 16)
					{
						outcomes.Add($"node#{index}:" + SafeReason.Sanitize(text));
					}
				}
				catch (OperationCanceledException) when (ct.IsCancellationRequested)
				{
					throw;
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is SocketException || ex2 is OperationCanceledException || ex2 is FormatException || ex2 is CryptographicException || ex2 is AuthFailure) ? 1 : 0) != 0)
				{
					lastCause = ex2;
					string text2 = ((ex2 is SocketException ex3) ? ("socket:" + (int)ex3.SocketErrorCode) : ((ex2 is OperationCanceledException) ? "timeout" : ((ex2 is EndOfStreamException) ? "eof" : ((ex2 is CryptographicException) ? "crypto" : ((!(ex2 is FormatException) && !(ex2 is AuthFailure)) ? "io" : "malformed")))));
					string text3 = text2;
					if (outcomes.Count < 16)
					{
						outcomes.Add($"node#{index}:" + text3);
					}
				}
			}
			throw new AuthFailure("独立认证未通过：" + string.Join("; ", outcomes), lastCause);
		})with
		{
			ReleaseAuthentication = () => ValueTask.CompletedTask
		};
	}
}
