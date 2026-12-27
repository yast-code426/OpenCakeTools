using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class MinecraftUpstreamLogin : IAsyncDisposable
{
	private readonly TcpClient socket;

	internal Stream Transport { get; }

	internal int CompressionThreshold { get; }

	private MinecraftUpstreamLogin(TcpClient socket, Stream transport, int compressionThreshold)
	{
		this.socket = socket;
		Transport = transport;
		CompressionThreshold = compressionThreshold;
	}

	internal static async Task<MinecraftUpstreamLogin> Connect(ProxyTarget target, string roleName, Guid roleUuid, Func<string, CancellationToken, Task<bool>> authenticate, CancellationToken ct, Action<string>? progress = null, int protocol = 772, TimeSpan? diagnosticTimeout = null)
	{
		Stopwatch started = Stopwatch.StartNew();
		string correlation = Guid.NewGuid().ToString("N");
		CancellationToken callerToken = ct;
		ArgumentNullException.ThrowIfNull(authenticate, "authenticate");
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
		deadline.CancelAfter(diagnosticTimeout ?? TimeSpan.FromSeconds(50.0));
		ct = deadline.Token;
		TcpClient socket = new TcpClient();
		byte[] secret = RandomNumberGenerator.GetBytes(16);
		string stage = "连接目标服务器";
		try
		{
			MinecraftWire.RequireLoginProtocol(protocol);
			if (string.IsNullOrWhiteSpace(roleName) || roleName.Length > 16 || roleName.Any(char.IsControl))
			{
				throw new AuthFailure("所选角色名称不符合 Minecraft 登录格式。");
			}
			if (roleUuid == Guid.Empty)
			{
				throw new AuthFailure("所选角色缺少已验证的游戏 UUID。");
			}
			await socket.ConnectAsync(target.Host, target.Port, ct);
			progress?.Invoke($"目标 TCP 已连接：protocol={protocol}。");
			NetworkStream transport = socket.GetStream();
			await MinecraftWire.WritePacket(transport, MinecraftWire.Handshake(protocol, target, 2), ct);
			await MinecraftWire.WritePacket(transport, MinecraftWire.LoginStart(protocol, roleName, roleUuid), ct);
			progress?.Invoke($"握手与登录起始已发送：protocol={protocol}。");
			stage = "接收服务器加密挑战";
			int compression = -1;
			int received = 0;
			while (true)
			{
				ct.ThrowIfCancellationRequested();
				if (received >= 2)
				{
					break;
				}
				byte[] array = MinecraftLoginRelay.Decode(await MinecraftWire.ReadPacket(transport, 2097151, ct), compression);
				int position = 0;
				int num = MinecraftWire.VarInt(array, ref position);
				progress?.Invoke($"挑战前登录消息：protocol={protocol}, opcode={num}。");
				switch (num)
				{
				case 3:
					compression = MinecraftLoginRelay.ReadCompression(array, protocol, compression);
					progress?.Invoke($"挑战前压缩已协商：protocol={protocol}, threshold={compression}。");
					break;
				case 0:
					throw new ConnectionFailure(new ConnectionDiagnostic("login.disconnect", stage, 2, protocol, "rejected", MinecraftWire.ReadLoginDisconnect(array, protocol), correlation, started.Elapsed));
				case 4:
					throw new AuthFailure("目标服务器在加密挑战前发送了登录插件请求，当前不支持此顺序（不会转发本机身份或猜测插件响应）。");
				default:
					throw new AuthFailure($"目标服务器登录阶段返回尚未适配的消息 {num}。");
				case 1:
				{
					MinecraftLoginChallenge challenge = MinecraftLoginChallenge.Parse(array, protocol);
					if (!challenge.ShouldAuthenticate)
					{
						throw new AuthFailure("目标服务器未要求账号认证，无法据此验证网易角色登录链。");
					}
					stage = "提交游戏会话认证";
					progress?.Invoke("已收到服务器加密挑战，正在进行会话认证…");
					if (!(await authenticate(challenge.ServerHash(secret), ct)))
					{
						throw new AuthFailure("网易认证服务拒绝本次服务器登录。");
					}
					stage = "发送加密响应";
					progress?.Invoke("会话认证已通过，正在等待服务器接受登录。");
					await MinecraftWire.WritePacket(transport, MinecraftLoginRelay.Encode(challenge.EncryptionResponse(secret, protocol), compression), ct);
					return new MinecraftUpstreamLogin(socket, new MinecraftEncryptedStream(transport, secret), compression);
				}
				}
				received++;
			}
			throw new FormatException("Too many pre-challenge packets.");
		}
		catch (Exception ex) when (((ex is IOException || ex is SocketException || ex is OperationCanceledException || ex is FormatException || ex is CryptographicException || ex is DecoderFallbackException || ex is AuthFailure) ? 1 : 0) != 0)
		{
			socket.Dispose();
			if (ex is ConnectionFailure)
			{
				throw;
			}
			throw new ConnectionFailure(ConnectionDiagnostic.Failure(ex, stage, 2, protocol, correlation, started.Elapsed, callerToken.IsCancellationRequested), ex);
		}
		catch
		{
			socket.Dispose();
			throw;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(secret);
		}
	}

	public async ValueTask DisposeAsync()
	{
		try
		{
			await Transport.DisposeAsync();
		}
		finally
		{
			socket.Dispose();
		}
	}
}
