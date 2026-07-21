using DiscordRPC;
using SolarLauncher.Models;

namespace SolarLauncher.Services;

public sealed class DiscordPresenceService : IDisposable
{
    private DiscordRpcClient? _client;
    private string _applicationId = string.Empty;

    public string Status { get; private set; } = "Add a Discord Application ID to connect";
    public event EventHandler? StatusChanged;

    public void Update(GameActivity activity, AppSettings settings)
    {
        if (!settings.DiscordRichPresenceEnabled)
        {
            Clear("Discord activity is off");
            return;
        }

        if (!long.TryParse(settings.DiscordApplicationId, out _))
        {
            Clear("Add a Discord Application ID to connect");
            return;
        }

        try
        {
            EnsureClient(settings.DiscordApplicationId);
            if (!activity.IsInGame)
            {
                _client?.ClearPresence();
                SetStatus("Waiting for a Roblox game");
                return;
            }

            var assets = new Assets
            {
                LargeImageKey = string.IsNullOrWhiteSpace(activity.GameIconUrl) ? settings.DiscordSmallImageKey : activity.GameIconUrl,
                LargeImageText = activity.GameName
            };
            if (!string.IsNullOrWhiteSpace(settings.DiscordSmallImageKey))
            {
                assets.SmallImageKey = settings.DiscordSmallImageKey;
                assets.SmallImageText = "Solar Launcher";
            }

            _client?.SetPresence(new RichPresence
            {
                Details = activity.GameName,
                State = settings.ShowServerLocation ? activity.ServerLocation : "Playing Roblox",
                Timestamps = new Timestamps { Start = activity.JoinedAt.UtcDateTime },
                Assets = assets,
                Buttons = activity.PlaceId > 0
                    ? [new Button { Label = "View game", Url = $"https://www.roblox.com/games/{activity.PlaceId}" }]
                    : null
            });
            SetStatus("Sharing the current Roblox game");
        }
        catch (Exception)
        {
            DisposeClient();
            SetStatus("Discord desktop could not be reached");
        }
    }

    public void RefreshSettings(AppSettings settings, GameActivity activity) => Update(activity, settings);

    public void Clear(string status = "Waiting for Roblox")
    {
        try { _client?.ClearPresence(); } catch { }
        SetStatus(status);
    }

    private void EnsureClient(string applicationId)
    {
        if (_client is not null && _applicationId == applicationId)
            return;
        DisposeClient();
        _applicationId = applicationId;
        _client = new DiscordRpcClient(applicationId);
        _client.Initialize();
    }

    private void SetStatus(string status)
    {
        if (Status == status)
            return;
        Status = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void DisposeClient()
    {
        try { _client?.Dispose(); } catch { }
        _client = null;
        _applicationId = string.Empty;
    }

    public void Dispose() => DisposeClient();
}
