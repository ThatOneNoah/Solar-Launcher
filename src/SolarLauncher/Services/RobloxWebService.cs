using System.Net.Http;
using System.Text.Json;

namespace SolarLauncher.Services;

public sealed class RobloxWebService
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    static RobloxWebService()
    {
        Client.DefaultRequestHeaders.UserAgent.ParseAdd("SolarLauncher/1.1");
    }

    public async Task<RobloxGameDetails> GetGameDetailsAsync(long placeId, CancellationToken token)
    {
        var universeId = await GetUniverseIdAsync(placeId, token);
        if (universeId == 0)
            return new(placeId, 0, "Roblox", string.Empty, string.Empty);

        var name = "Roblox";
        var creator = string.Empty;
        var gameUri = $"https://games.roblox.com/v1/games?universeIds={universeId}";
        using (var document = await GetJsonAsync(gameUri, token))
        {
            var first = document?.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();
            if (first is { ValueKind: JsonValueKind.Object })
            {
                if (first.Value.TryGetProperty("name", out var nameValue))
                    name = nameValue.GetString() ?? name;
                if (first.Value.TryGetProperty("creator", out var creatorValue) &&
                    creatorValue.TryGetProperty("name", out var creatorName))
                    creator = creatorName.GetString() ?? string.Empty;
            }
        }

        var iconUrl = string.Empty;
        var iconUri = $"https://thumbnails.roblox.com/v1/games/icons?universeIds={universeId}&returnPolicy=PlaceHolder&size=512x512&format=Png&isCircular=false";
        using (var document = await GetJsonAsync(iconUri, token))
        {
            var first = document?.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();
            if (first is { ValueKind: JsonValueKind.Object } && first.Value.TryGetProperty("imageUrl", out var image))
                iconUrl = image.GetString() ?? string.Empty;
        }

        return new(placeId, universeId, name, creator, iconUrl);
    }

    private static async Task<long> GetUniverseIdAsync(long placeId, CancellationToken token)
    {
        using var document = await GetJsonAsync($"https://apis.roblox.com/universes/v1/places/{placeId}/universe", token);
        if (document is not null && document.RootElement.TryGetProperty("universeId", out var value) && value.TryGetInt64(out var id))
            return id;
        return 0;
    }

    private static async Task<JsonDocument?> GetJsonAsync(string uri, CancellationToken token)
    {
        try
        {
            using var response = await Client.GetAsync(uri, token);
            if (!response.IsSuccessStatusCode)
                return null;
            await using var stream = await response.Content.ReadAsStreamAsync(token);
            return await JsonDocument.ParseAsync(stream, cancellationToken: token);
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException) when (!token.IsCancellationRequested)
        {
            return null;
        }
    }
}

public sealed record RobloxGameDetails(long PlaceId, long UniverseId, string Name, string CreatorName, string IconUrl);
