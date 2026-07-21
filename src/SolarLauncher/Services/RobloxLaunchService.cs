using System.Diagnostics;
using SolarLauncher.Models;

namespace SolarLauncher.Services;

public sealed class RobloxLaunchService(RobloxLocator locator, FastFlagService fastFlags)
{
    public async Task<LaunchResult> LaunchAsync(AppSettings settings)
    {
        var install = locator.GetInstallState();
        if (!install.IsInstalled)
            return new(false, "Roblox is not installed. Install the official Roblox Player, then choose Scan again.");

        if (settings.ApplyProfileBeforeLaunch)
        {
            var flagResult = await fastFlags.ApplyAsync(settings.SelectedTier, settings.CustomFastFlags);
            if (!flagResult.Success)
                return new(false, flagResult.Message);

            if (!string.IsNullOrWhiteSpace(flagResult.BackupPath))
                settings.LastBackupPath = flagResult.BackupPath;
        }

        try
        {
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = install.ExecutablePath!,
                Arguments = "roblox-player:1+launchmode:App",
                WorkingDirectory = Path.GetDirectoryName(install.ExecutablePath)!,
                UseShellExecute = false
            });
            return new(true, "Roblox Player is starting", process?.Id);
        }
        catch (Exception ex)
        {
            return new(false, $"Windows could not open Roblox: {ex.Message}");
        }
    }
}

public sealed record LaunchResult(bool Success, string Message, int? ProcessId = null);
