using System.Security.Cryptography;

namespace CakeTools.BedrockProtocol;

internal sealed record BedrockAuthData(ECDiffieHellman KeyPair, byte[] PublicKeyDer, string? SignedChainJson, string? DisplayName);
