using System.Text.Json;
using SolarLauncher.Models;

namespace SolarLauncher.Services;

public sealed class SettingsService
{
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string SettingsDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SolarLauncher");

    public AppSettings Current { get; private set; } = new();
    public string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    public async Task LoadAsync()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return;

            await using var stream = File.OpenRead(SettingsPath);
            Current = await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            Current = new AppSettings();
        }
    }

    public async Task SaveAsync()
    {
        await _saveLock.WaitAsync();
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            var tempPath = SettingsPath + ".tmp";
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, Current, JsonOptions);
            }

            File.Move(tempPath, SettingsPath, true);
        }
        finally
        {
            _saveLock.Release();
        }
    }

    public void Reset() => Current = new AppSettings();
}
