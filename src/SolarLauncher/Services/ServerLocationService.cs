using System.Net.Http;
using System.Text.Json;

namespace SolarLauncher.Services;

public sealed class ServerLocationService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(7) };
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);

    public async Task<string> LocateAsync(string address, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(address))
            return "Server location unavailable";
        if (_cache.TryGetValue(address, out var cached))
            return cached;

        try
        {
            var uri = $"https://ipwho.is/{Uri.EscapeDataString(address)}?fields=success,city,region,country";
            using var response = await Client.GetAsync(uri, token);
            if (!response.IsSuccessStatusCode)
                return "Server location unavailable";

            await using var stream = await response.Content.ReadAsStreamAsync(token);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: token);
            var root = document.RootElement;
            if (!root.TryGetProperty("success", out var success) || !success.GetBoolean())
                return "Server location unavailable";

            var parts = new[] { Read(root, "city"), Read(root, "region"), Read(root, "country") }
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase);
            var location = string.Join(", ", parts);
            if (string.IsNullOrWhiteSpace(location))
                location = "Server location unavailable";
            _cache[address] = location;
            return location;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            return "Server location unavailable";
        }
    }

    private static string Read(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) ? value.GetString() ?? string.Empty : string.Empty;
}
