using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace SolarLauncher.Setup;

public sealed class InstallerService
{
    public string InstallDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs", "Solar Launcher");

    public string InstalledExecutable => Path.Combine(InstallDirectory, "SolarLauncher.exe");

    public async Task InstallAsync(InstallOptions options, IProgress<SetupProgress> progress, CancellationToken token)
    {
        ValidateInstallDirectory();
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), $"SolarLauncherSetup-{Guid.NewGuid():N}");

        try
        {
            progress.Report(new(5, "Closing the previous Solar Launcher…"));
            await StopInstalledLauncherAsync(token);

            progress.Report(new(14, "Preparing installation files…"));
            Directory.CreateDirectory(temporaryDirectory);
            await ExtractPayloadAsync(temporaryDirectory, token);

            var payloadExecutable = Path.Combine(temporaryDirectory, "SolarLauncher.exe");
            if (!File.Exists(payloadExecutable))
                throw new InvalidOperationException("The setup payload does not contain SolarLauncher.exe.");

            progress.Report(new(42, "Installing Solar Launcher…"));
            Directory.CreateDirectory(InstallDirectory);
            var payloadFiles = Directory.EnumerateFiles(temporaryDirectory, "*", SearchOption.AllDirectories).ToArray();
            for (var index = 0; index < payloadFiles.Length; index++)
            {
                token.ThrowIfCancellationRequested();
                var relative = Path.GetRelativePath(temporaryDirectory, payloadFiles[index]);
                var destination = Path.Combine(InstallDirectory, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                await CopyFileAsync(payloadFiles[index], destination, token);
                progress.Report(new(42 + (int)(35d * (index + 1) / Math.Max(1, payloadFiles.Length)), $"Installing {Path.GetFileName(relative)}…"));
            }

            progress.Report(new(82, "Updating Windows shortcuts…"));
            RemoveSolarShortcuts();
            if (options.CreateStartMenuShortcut)
                CreateStartMenuShortcut();
            if (options.CreateDesktopShortcut)
                CreateDesktopShortcut();
            RegisterUninstaller();

            progress.Report(new(100, "Solar Launcher is ready."));
        }
        finally
        {
            TryDeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    public void LaunchInstalled(bool showPersonalizationWizard)
    {
        if (!File.Exists(InstalledExecutable))
            return;
        Process.Start(new ProcessStartInfo
        {
            FileName = InstalledExecutable,
            Arguments = showPersonalizationWizard ? "--setup" : string.Empty,
            WorkingDirectory = InstallDirectory,
            UseShellExecute = true
        });
    }

    private void ValidateInstallDirectory()
    {
        var resolvedInstall = Path.GetFullPath(InstallDirectory);
        var programs = Path.GetFullPath(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"));
        if (!resolvedInstall.StartsWith(programs + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The Solar Launcher installation path is outside Local AppData.");
    }

    private async Task StopInstalledLauncherAsync(CancellationToken token)
    {
        foreach (var process in Process.GetProcessesByName("SolarLauncher"))
        {
            using (process)
            {
                try
                {
                    var path = process.MainModule?.FileName;
                    if (!string.Equals(Path.GetFullPath(path ?? string.Empty), Path.GetFullPath(InstalledExecutable), StringComparison.OrdinalIgnoreCase))
                        continue;
                    process.Kill(true);
                    await process.WaitForExitAsync(token);
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or ArgumentException)
                {
                }
            }
        }
    }

    private static async Task ExtractPayloadAsync(string destination, CancellationToken token)
    {
        await using var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("SolarLauncherPayload.zip")
            ?? throw new InvalidOperationException("This setup executable was built without its Solar Launcher payload.");
        using var archive = new ZipArchive(payload, ZipArchiveMode.Read, false);
        foreach (var entry in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            var destinationPath = Path.GetFullPath(Path.Combine(destination, entry.FullName));
            if (!destinationPath.StartsWith(Path.GetFullPath(destination) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The setup payload contains an invalid path.");
            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destinationPath);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            await using var source = entry.Open();
            await using var output = File.Create(destinationPath);
            await source.CopyToAsync(output, token);
        }
    }

    private static async Task CopyFileAsync(string source, string destination, CancellationToken token)
    {
        await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await input.CopyToAsync(output, 1024 * 1024, token);
    }

    private void CreateStartMenuShortcut()
    {
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        if (string.IsNullOrWhiteSpace(programs))
            return;
        var folder = Path.Combine(programs, "Solar Launcher");
        Directory.CreateDirectory(folder);
        CreateShortcut(Path.Combine(folder, "Solar Launcher.lnk"));
    }

    private void CreateDesktopShortcut()
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!string.IsNullOrWhiteSpace(desktop))
            CreateShortcut(Path.Combine(desktop, "Solar Launcher.lnk"));
    }

    private void CreateShortcut(string path)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("Windows shortcut support is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(path);
        shortcut.TargetPath = InstalledExecutable;
        shortcut.WorkingDirectory = InstallDirectory;
        shortcut.Description = "Launch Roblox with Solar Launcher";
        shortcut.IconLocation = InstalledExecutable + ",0";
        shortcut.Save();
    }

    private static void RemoveSolarShortcuts()
    {
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(programs))
        {
            candidates.AddRange([
                Path.Combine(programs, "Solar Launcher"), Path.Combine(programs, "Solar Launcher.lnk"),
                Path.Combine(programs, "SolarLauncher.lnk"), Path.Combine(programs, "Solar Launcher v2.lnk"),
                Path.Combine(programs, "SolarLauncher-v2.lnk")]);
        }
        if (!string.IsNullOrWhiteSpace(desktop))
        {
            candidates.AddRange([
                Path.Combine(desktop, "Solar Launcher.lnk"), Path.Combine(desktop, "SolarLauncher.lnk"),
                Path.Combine(desktop, "Solar Launcher v2.lnk"), Path.Combine(desktop, "SolarLauncher-v2.lnk")]);
        }
        foreach (var path in candidates)
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
            else if (File.Exists(path)) File.Delete(path);
        }
    }

    private void RegisterUninstaller()
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SolarLauncher");
        key?.SetValue("DisplayName", "Solar Launcher");
        key?.SetValue("DisplayVersion", "1.1.0");
        key?.SetValue("Publisher", "Solar Launcher contributors");
        key?.SetValue("DisplayIcon", InstalledExecutable);
        key?.SetValue("InstallLocation", InstallDirectory);
        var uninstallScript = Path.Combine(InstallDirectory, "uninstall.ps1");
        key?.SetValue("UninstallString", $"powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{uninstallScript}\"");
        key?.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key?.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private static void TryDeleteTemporaryDirectory(string path)
    {
        try
        {
            var resolved = Path.GetFullPath(path);
            var temporaryRoot = Path.GetFullPath(Path.GetTempPath());
            if (resolved.StartsWith(temporaryRoot, StringComparison.OrdinalIgnoreCase) && Directory.Exists(resolved))
                Directory.Delete(resolved, true);
        }
        catch
        {
        }
    }
}

public sealed record InstallOptions(bool CreateStartMenuShortcut, bool CreateDesktopShortcut);
public sealed record SetupProgress(int Percentage, string Message);
