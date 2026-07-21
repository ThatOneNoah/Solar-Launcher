using System.Text.Json.Serialization;

namespace SolarLauncher.Models;

public sealed class AppSettings
{
    public bool HasCompletedSetup { get; set; }
    public int CompletedSetupRevision { get; set; }
    public PerformanceTier SelectedTier { get; set; } = PerformanceTier.Balanced;
    public bool ApplyProfileBeforeLaunch { get; set; } = true;
    public bool OverlayEnabled { get; set; } = true;
    public bool ShowFps { get; set; } = true;
    public bool ShowPing { get; set; } = true;
    public bool ShowKeystrokes { get; set; } = true;
    public bool ShowMouseButtons { get; set; } = true;
    public bool CloseLauncherOnPlay { get; set; } = true;
    public bool CreateDesktopShortcut { get; set; } = true;
    public bool CreateStartMenuShortcut { get; set; } = true;
    public bool DiscordRichPresenceEnabled { get; set; } = true;
    public string DiscordApplicationId { get; set; } = string.Empty;
    public string DiscordSmallImageKey { get; set; } = "solar";
    public bool ShowServerLocation { get; set; } = true;
    public string OverlayHotkey { get; set; } = "Ctrl + Shift + O";
    public double OverlayScale { get; set; } = 1.0;
    public double MetricsScale { get; set; } = 1.0;
    public double KeysScale { get; set; } = 1.0;
    public double OverlayLeft { get; set; } = 28;
    public double OverlayTop { get; set; } = 28;
    public double MetricsLeft { get; set; } = 0;
    public double MetricsTop { get; set; } = 0;
    public double KeysLeft { get; set; } = 0;
    public double KeysTop { get; set; } = 76;
    public int OverlayLayoutVersion { get; set; }
    public double? MetricsAnchorX { get; set; }
    public double? MetricsAnchorY { get; set; }
    public double? KeysAnchorX { get; set; }
    public double? KeysAnchorY { get; set; }
    public string OverlayAccent { get; set; } = "#FFFFB950";
    public Dictionary<string, string> CustomFastFlags { get; set; } = new(StringComparer.Ordinal);
    public string? LastBackupPath { get; set; }

    [JsonIgnore]
    public string TierLabel => SelectedTier switch
    {
        PerformanceTier.Eco => "Low-end · Eco",
        PerformanceTier.Balanced => "Mid-range · Balanced",
        PerformanceTier.Ultra => "High-end · Ultra",
        _ => "Balanced"
    };
}

public enum PerformanceTier
{
    Eco,
    Balanced,
    Ultra
}
