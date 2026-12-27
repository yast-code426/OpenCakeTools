namespace CakeTools;

internal sealed record WebChallenge(string Key, string Kind, string Message, string? ImageDataUrl, string? Destination, string? Content, string? VerificationUrl);
