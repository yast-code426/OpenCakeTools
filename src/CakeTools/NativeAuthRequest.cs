namespace CakeTools;

internal sealed record NativeAuthRequest(ulong GameId, byte[] SessionMark, byte[] Verification, NativeAuthPacketKind Kind = NativeAuthPacketKind.WithVerification);
