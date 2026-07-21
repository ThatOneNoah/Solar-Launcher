using System.Diagnostics;
using Microsoft.Win32;

namespace SolarLauncher.Services;

public static class InstallRegistrationService
{
    public static InstallResult Register(bool desktopShortcut, bool startMenuShortcut)
    {
        try
        {
            var executable = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(executable))
                return new(false, "Solar could not resolve its executable path.");

            RemoveLegacyShortcuts();

            if (desktopShortcut)
            {
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, "Solar Launcher.lnk"), executable);
            }

            if (startMenuShortcut)
            {
                var startMenu = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "Solar Launcher");
                Directory.CreateDirectory(startMenu);
                CreateShortcut(Path.Combine(startMenu, "Solar Launcher.lnk"), executable);
            }

            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SolarLauncher");
            key?.SetValue("DisplayName", "Solar Launcher");
            var version = FileVersionInfo.GetVersionInfo(executable).ProductVersion?.Split('+')[0] ?? "1.1.0";
            key?.SetValue("DisplayVersion", version);
            key?.SetValue("Publisher", "Solar Launcher contributors");
            key?.SetValue("DisplayIcon", executable);
            key?.SetValue("InstallLocation", Path.GetDirectoryName(executable) ?? string.Empty);
            var uninstallScript = Path.Combine(Path.GetDirectoryName(executable) ?? string.Empty, "uninstall.ps1");
            if (File.Exists(uninstallScript))
                key?.SetValue("UninstallString", $"powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{uninstallScript}\"");
            key?.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key?.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            return new(true, "Solar Launcher was added to Windows and your selected shortcuts were created.");
        }
        catch (Exception ex)
        {
            return new(false, ex.Message);
        }
    }

    public static void RemoveLegacyShortcuts()
    {
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string[] startMenuLinks = string.IsNullOrWhiteSpace(programs) ? [] : new[]
        {
            Path.Combine(programs, "Solar Launcher"), Path.Combine(programs, "Solar Launcher.lnk"),
            Path.Combine(programs, "SolarLauncher.lnk"), Path.Combine(programs, "Solar Launcher v2.lnk"),
            Path.Combine(programs, "SolarLauncher-v2.lnk")
        };
        string[] desktopLinks = string.IsNullOrWhiteSpace(desktop) ? [] : new[]
        {
            Path.Combine(desktop, "Solar Launcher.lnk"), Path.Combine(desktop, "SolarLauncher.lnk"),
            Path.Combine(desktop, "Solar Launcher v2.lnk"), Path.Combine(desktop, "SolarLauncher-v2.lnk")
        };

        foreach (var path in startMenuLinks.Concat(desktopLinks))
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
            else if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static void CreateShortcut(string path, string executable)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("Windows shortcut support is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(path);
        shortcut.TargetPath = executable;
        shortcut.WorkingDirectory = Path.GetDirectoryName(executable);
        shortcut.Description = "Launch Roblox with Solar Launcher";
        shortcut.IconLocation = executable + ",0";
        shortcut.Save();
    }
}

public sealed record InstallResult(bool Success, string Message);
