using System;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class MinecraftProxyIdentitySelfTest
{
	internal static async Task Run()
	{
		PlatformSession session = new PlatformSession("123456", "test-token", "1", "sdk", new Uri("https://example.invalid"), new Uri("https://example.invalid"), Array.Empty<NativeAuthServer>(), DateTimeOffset.UnixEpoch);
		GameRole role = (session.SelectedRole = new GameRole("role-a", "L1VTa2", "42", 2, session.UserId, 0L, 0L));
		GameRole observed = null;
		MinecraftProxyIdentity identity = MinecraftProxyIdentity.FromSession(session, "42", delegate(GameRole selected, string hash, CancellationToken ct)
		{
			ct.ThrowIfCancellationRequested();
			if (hash != "-abcd")
			{
				throw new Exception("Challenge was changed.");
			}
			observed = selected;
			return Task.FromResult(result: false);
		});
		session.SelectedRole = role with
		{
			EntityId = "role-b",
			Name = "OtherRole"
		};
		if (await identity.Authenticate("-abcd", CancellationToken.None))
		{
			throw new Exception("Identity factory synthesized authentication success.");
		}
		if (observed != role || identity.RoleName != role.Name)
		{
			throw new Exception("In-flight identity changed with role selection.");
		}
		if (new NativeUidCipher().DecodeRoleProfileCandidate(identity.RoleUuid) != 123456)
		{
			throw new Exception("Profile did not bind platform account.");
		}
		GameRole[] array = new GameRole[3]
		{
			role with
			{
				GameId = "43"
			},
			role with
			{
				UserId = "999"
			},
			role with
			{
				GameType = 1
			}
		};
		foreach (GameRole selectedRole in array)
		{
			session.SelectedRole = selectedRole;
			try
			{
				MinecraftProxyIdentity.FromSession(session, "42", (GameRole _, string _, CancellationToken _) => Task.FromResult(result: true));
			}
			catch (AuthFailure)
			{
				continue;
			}
			throw new Exception("Foreign role accepted by identity factory.");
		}
	}
}
