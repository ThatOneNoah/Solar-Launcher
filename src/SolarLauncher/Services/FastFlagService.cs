using System.Text.Json;
using SolarLauncher.Models;

namespace SolarLauncher.Services;

public sealed class FastFlagService(RobloxLocator locator)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static IReadOnlySet<string> PublishedAllowlist { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "DFIntCSGLevelOfDetailSwitchingDistance",
        "DFIntCSGLevelOfDetailSwitchingDistanceL12",
        "DFIntCSGLevelOfDetailSwitchingDistanceL23",
        "DFIntCSGLevelOfDetailSwitchingDistanceL34",
        "FFlagHandleAltEnterFullscreenManually",
        "DFFlagTextureQualityOverrideEnabled",
        "DFIntTextureQualityOverride",
        "FIntDebugForceMSAASamples",
        "DFFlagDisableDPIScale",
        "FFlagDebugGraphicsPreferD3D11",
        "FFlagDebugSkyGray",
        "DFFlagDebugPauseVoxelizer",
        "DFIntDebugFRMQualityLevelOverride",
        "FIntFRMMaxGrassDistance",
        "FIntFRMMinGrassDistance",
        "FFlagDebugGraphicsPreferVulkan",
        "FFlagDebugGraphicsPreferOpenGL",
        "FIntGrassMovementReducedMotionFactor"
    };

    private static readonly HashSet<string> ManagedProfileKeys = PerformanceProfile.All
        .SelectMany(profile => profile.Flags.Keys)
        .ToHashSet(StringComparer.Ordinal);

    public async Task<FastFlagResult> ApplyAsync(PerformanceTier tier, IReadOnlyDictionary<string, string>? custom = null)
    {
        var target = locator.FindClientSettingsPath();
        if (target is null)
            return FastFlagResult.Failed("Install Roblox before applying a profile.");

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            var current = await ReadCurrentAsync(target);
            var backupPath = await BackupAsync(target);

            foreach (var key in ManagedProfileKeys)
                current.Remove(key);

            foreach (var item in PerformanceProfile.Get(tier).Flags)
                current[item.Key] = item.Value;

            if (custom is not null)
            {
                foreach (var item in custom)
                    current[item.Key] = item.Value;
            }

            await WriteAsync(target, current);
            var unsupported = current.Keys.Where(key => !PublishedAllowlist.Contains(key)).OrderBy(key => key).ToArray();
            return new(true, $"{PerformanceProfile.Get(tier).Name} profile applied", target, backupPath, unsupported);
        }
        catch (Exception ex)
        {
            return FastFlagResult.Failed(ex.Message);
        }
    }

    public async Task<FastFlagResult> RestoreAsync(string? backupPath)
    {
        var target = locator.FindClientSettingsPath();
        if (target is null || string.IsNullOrWhiteSpace(backupPath) || !File.Exists(backupPath))
            return FastFlagResult.Failed("No usable backup was found for this Roblox install.");

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await using var input = File.OpenRead(backupPath);
            await using var output = File.Create(target);
            await input.CopyToAsync(output);
            return new(true, "Previous FastFlags restored", target, backupPath, []);
        }
        catch (Exception ex)
        {
            return FastFlagResult.Failed(ex.Message);
        }
    }

    public static Dictionary<string, string> ParseCustomJson(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new JsonException("FastFlags must be a JSON object.");

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (string.IsNullOrWhiteSpace(property.Name) || property.Name.Length > 128)
                throw new JsonException("A FastFlag name is empty or too long.");

            result[property.Name] = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                JsonValueKind.True => "True",
                JsonValueKind.False => "False",
                JsonValueKind.Number => property.Value.GetRawText(),
                _ => throw new JsonException($"{property.Name} must be a string, number, or boolean.")
            };
        }

        return result;
    }

    public static string SerializeCustom(IReadOnlyDictionary<string, string> values) =>
        JsonSerializer.Serialize(values, JsonOptions);

    private static async Task<Dictionary<string, string>> ReadCurrentAsync(string path)
    {
        if (!File.Exists(path))
            return new(StringComparer.Ordinal);

        try
        {
            var json = await File.ReadAllTextAsync(path);
            return ParseCustomJson(json);
        }
        catch (JsonException)
        {
            return new(StringComparer.Ordinal);
        }
    }

    private static async Task<string?> BackupAsync(string target)
    {
        if (!File.Exists(target))
            return null;

        var backupDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SolarLauncher", "Backups");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, $"ClientAppSettings-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        await using var input = File.OpenRead(target);
        await using var output = File.Create(backupPath);
        await input.CopyToAsync(output);
        return backupPath;
    }

    private static async Task WriteAsync(string target, Dictionary<string, string> values)
    {
        var temp = target + ".solar.tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(values, JsonOptions));
        File.Move(temp, target, true);
    }
}

public sealed record FastFlagResult(
    bool Success,
    string Message,
    string? TargetPath,
    string? BackupPath,
    IReadOnlyList<string> UnsupportedKeys)
{
    public static FastFlagResult Failed(string message) => new(false, message, null, null, []);
}
