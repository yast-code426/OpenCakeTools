namespace CakeTools;

internal sealed record PeServerDetail(string EntityId, string Name, string Brief, string OnlineCount, string? ImageUrl, string[] Versions, int? GameType, string? ServerAddress);
