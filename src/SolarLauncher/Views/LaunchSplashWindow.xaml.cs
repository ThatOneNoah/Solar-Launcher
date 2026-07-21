using System.Windows;
using SolarLauncher.Interop;

namespace SolarLauncher.Views;

public partial class LaunchSplashWindow : Window
{
    public LaunchSplashWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowEffects.ApplyBackdrop(this);
    }

    public void SetStatus(string status) => StatusText.Text = status;
}
