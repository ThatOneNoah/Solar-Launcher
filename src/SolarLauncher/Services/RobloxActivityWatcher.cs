using System.Text.RegularExpressions;
using SolarLauncher.Models;

namespace SolarLauncher.Services;

public sealed partial class RobloxActivityWatcher
{
    private readonly RobloxWebService _roblox = new();
    private readonly ServerLocationService _locations = new();
    private GameActivity _activity = new();
    private long _hydratedPlaceId;

    public GameActivity Current => _activity;
    public event EventHandler<GameActivityChangedEventArgs>? ActivityChanged;

    public async Task WatchAsync(CancellationToken token)
    {
        var log = await WaitForPlayerLogAsync(token);
        if (log is null)
            return;

        try
        {
            await using var stream = new FileStream(log, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            using var reader = new StreamReader(stream);

            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(token);
                if (line is null)
                {
                    await Task.Delay(100, token);
                    continue;
                }
                ParseLine(line, token);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
    }

    public void Reset()
    {
        _activity = new GameActivity();
        _hydratedPlaceId = 0;
        Publish();
    }

    private void ParseLine(string line, CancellationToken token)
    {
        if (line.Contains("! Joining game", StringComparison.Ordinal))
        {
            var match = JoiningGameRegex().Match(line);
            if (match.Success && long.TryParse(match.Groups["place"].Value, out var placeId))
            {
                _activity = _activity with
                {
                    PlaceId = placeId,
                    JobId = match.Groups["job"].Value,
                    ServerAddress = match.Groups["ip"].Value,
                    ServerLocation = "Locating server…",
                    JoinedAt = DateTimeOffset.UtcNow
                };
                Publish();
                _ = HydrateAsync(placeId, token);
            }
            return;
        }

        if (line.Contains("UDMUX Address = ", StringComparison.Ordinal))
        {
            var match = UdmuxRegex().Match(line);
            if (match.Success)
            {
                var address = match.Groups["rcc"].Value;
                _activity = _activity with { ServerAddress = address, ServerLocation = "Locating server…" };
                Publish();
                _ = LocateAsync(address, token);
            }
            return;
        }

        if (line.Contains("Replicator created:", StringComparison.Ordinal))
        {
            var match = ReplicatorRegex().Match(line);
            var address = match.Success ? match.Groups["ip"].Value : _activity.ServerAddress;
            _activity = _activity with { IsInGame = true, ServerAddress = address };
            Publish();
            if (!string.IsNullOrWhiteSpace(address))
                _ = LocateAsync(address, token);
            if (_activity.PlaceId != 0)
                _ = HydrateAsync(_activity.PlaceId, token);
            return;
        }

        if (line.Contains("leaveUGCGameInternal", StringComparison.Ordinal) ||
            line.Contains("Time to disconnect replication data:", StringComparison.Ordinal))
        {
            _activity = _activity with { IsInGame = false };
            Publish();
        }
    }

    private async Task HydrateAsync(long placeId, CancellationToken token)
    {
        if (placeId == 0 || Interlocked.Exchange(ref _hydratedPlaceId, placeId) == placeId)
            return;

        var details = await _roblox.GetGameDetailsAsync(placeId, token);
        if (token.IsCancellationRequested || _activity.PlaceId != placeId)
            return;
        _activity = _activity with
        {
            UniverseId = details.UniverseId,
            GameName = details.Name,
            CreatorName = details.CreatorName,
            GameIconUrl = details.IconUrl
        };
        Publish();
    }

    private async Task LocateAsync(string address, CancellationToken token)
    {
        var location = await _locations.LocateAsync(address, token);
        if (token.IsCancellationRequested || !_activity.ServerAddress.Equals(address, StringComparison.Ordinal))
            return;
        _activity = _activity with { ServerLocation = location };
        Publish();
    }

    private void Publish() => ActivityChanged?.Invoke(this, new GameActivityChangedEventArgs(_activity));

    private static async Task<string?> WaitForPlayerLogAsync(CancellationToken token)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "logs");
        var started = DateTime.UtcNow;
        while (!token.IsCancellationRequested && DateTime.UtcNow - started < TimeSpan.FromSeconds(45))
        {
            try
            {
                if (Directory.Exists(root))
                {
                    var log = Directory.EnumerateFiles(root, "*Player*.log")
                        .Select(path => new FileInfo(path))
                        .Where(info => info.LastWriteTimeUtc >= started.AddSeconds(-20))
                        .OrderByDescending(info => info.LastWriteTimeUtc)
                        .FirstOrDefault();
                    if (log is not null)
                        return log.FullName;
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            await Task.Delay(250, token);
        }
        return null;
    }

    [GeneratedRegex("! Joining game '(?<job>[0-9a-f\\-]{36})' place (?<place>[0-9]+) at (?<ip>[0-9\\.]+)", RegexOptions.IgnoreCase)]
    private static partial Regex JoiningGameRegex();

    [GeneratedRegex("UDMUX Address = (?<udmux>[0-9\\.]+), Port = [0-9]+ \\| RCC Server Address = (?<rcc>[0-9\\.]+)", RegexOptions.IgnoreCase)]
    private static partial Regex UdmuxRegex();

    [GeneratedRegex("serverId: (?<ip>[0-9\\.]+)\\|[0-9]+", RegexOptions.IgnoreCase)]
    private static partial Regex ReplicatorRegex();
}
