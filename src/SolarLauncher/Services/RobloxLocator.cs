using System.Diagnostics;

namespace SolarLauncher.Services;

public sealed class RobloxLocator
{
    public string RobloxRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox");

    public string? FindPlayerExecutable()
    {
        var versionsRoot = Path.Combine(RobloxRoot, "Versions");
        if (!Directory.Exists(versionsRoot))
            return null;

        try
        {
            return Directory.EnumerateDirectories(versionsRoot, "version-*")
                .Select(path => new
                {
                    Executable = Path.Combine(path, "RobloxPlayerBeta.exe"),
                    Updated = Directory.GetLastWriteTimeUtc(path)
                })
                .Where(item => File.Exists(item.Executable))
                .OrderByDescending(item => item.Updated)
                .Select(item => item.Executable)
                .FirstOrDefault();
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    public string? FindLatestVersionDirectory() => Path.GetDirectoryName(FindPlayerExecutable());

    public string? FindClientSettingsPath()
    {
        var version = FindLatestVersionDirectory();
        return version is null ? null : Path.Combine(version, "ClientSettings", "ClientAppSettings.json");
    }

    public RobloxInstallState GetInstallState()
    {
        var executable = FindPlayerExecutable();
        if (executable is null)
            return new(false, null, null, "Roblox was not found");

        var info = FileVersionInfo.GetVersionInfo(executable);
        return new(true, executable, info.FileVersion, "Ready to launch");
    }

    public static Process[] GetRunningPlayers() => Process.GetProcessesByName("RobloxPlayerBeta");
}

public sealed record RobloxInstallState(bool IsInstalled, string? ExecutablePath, string? Version, string Status);
