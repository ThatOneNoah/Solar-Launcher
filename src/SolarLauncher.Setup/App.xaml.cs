using System.Windows;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SolarLauncher.Setup;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new SetupWindow();
        MainWindow = window;
        if (e.Args.Length >= 3 && e.Args[0].Equals("--render-preview", StringComparison.OrdinalIgnoreCase))
        {
            window.SelectPreviewPage(e.Args[1]);
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = -20000;
            window.Top = -20000;
            window.ShowInTaskbar = false;
            window.ShowActivated = false;
            window.Show();
            await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
            var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(window);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(e.Args[2]))!);
            await using var stream = File.Create(e.Args[2]);
            encoder.Save(stream);
            window.Close();
            Shutdown();
            return;
        }
        window.Show();
    }
}
