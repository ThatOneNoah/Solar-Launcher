namespace SolarLauncher.Models;

public sealed record GameActivity
{
    public long PlaceId { get; init; }
    public long UniverseId { get; init; }
    public string JobId { get; init; } = string.Empty;
    public string ServerAddress { get; init; } = string.Empty;
    public string GameName { get; init; } = "Roblox";
    public string CreatorName { get; init; } = string.Empty;
    public string GameIconUrl { get; init; } = string.Empty;
    public string ServerLocation { get; init; } = "Locating server…";
    public DateTimeOffset JoinedAt { get; init; } = DateTimeOffset.UtcNow;
    public bool IsInGame { get; init; }
}

public sealed class GameActivityChangedEventArgs(GameActivity activity) : EventArgs
{
    public GameActivity Activity { get; } = activity;
}
