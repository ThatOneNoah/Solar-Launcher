using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SolarLauncher.Services;
using SolarLauncher.Views;

namespace SolarLauncher;

public partial class App : Application
{
    public const int CurrentSetupRevision = 1;
    public static SettingsService Settings { get; } = new();
    public static RobloxLocator Roblox { get; } = new();
    public static FastFlagService FastFlags { get; } = new(Roblox);
    public static RobloxActivityWatcher Activity { get; } = new();
    public static DiscordPresenceService Discord { get; } = new();
    public static OverlayCoordinator Overlay { get; } = new(Activity, Discord);

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var isPreview = e.Args.Length >= 3 && e.Args[0].Equals("--render-preview", StringComparison.OrdinalIgnoreCase);
        DispatcherUnhandledException += (_, args) =>
        {
            if (isPreview)
                File.WriteAllText(e.Args[2] + ".error.txt", args.Exception.ToString());
            else
                MessageBox.Show(args.Exception.Message, "Solar Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
            if (isPreview)
                Shutdown(-1);
        };

        await Settings.LoadAsync();

        if (isPreview)
        {
            await RenderPreviewAsync(e.Args[1], e.Args[2]);
            Shutdown();
            return;
        }

        var forceSetup = e.Args.Any(arg => arg.Equals("--setup", StringComparison.OrdinalIgnoreCase));
        if (forceSetup || !Settings.Current.HasCompletedSetup || Settings.Current.CompletedSetupRevision < CurrentSetupRevision)
        {
            var setup = new SetupWindow();
            MainWindow = setup;
            if (setup.ShowDialog() != true)
            {
                Shutdown();
                return;
            }
        }

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Overlay.Dispose();
        Discord.Dispose();
        base.OnExit(e);
    }

    private static async Task RenderPreviewAsync(string viewName, string outputPath)
    {
        var normalized = viewName.ToLowerInvariant();
        Window window = normalized switch
        {
            "main" => new MainWindow(),
            "designer" => new OverlayDesignerWindow(),
            "launch" => new LaunchSplashWindow(),
            "performance" or "overlay" or "flags" or "settings" => CreateMainPagePreview(normalized),
            _ => new SetupWindow()
        };
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -20000;
        window.Top = -20000;
        window.ShowInTaskbar = false;
        window.ShowActivated = false;
        window.Show();
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);

        var width = Math.Max(1, (int)Math.Ceiling(window.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(window.ActualHeight));
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        await using var stream = File.Create(outputPath);
        encoder.Save(stream);
        window.Close();
    }

    private static MainWindow CreateMainPagePreview(string page)
    {
        var window = new MainWindow();
        window.SelectPreviewPage(page);
        return window;
    }
}
