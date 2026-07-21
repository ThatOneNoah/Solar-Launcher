using System.Windows;
using System.Windows.Media;

namespace SolarLauncher.Setup;

public partial class SetupWindow : Window
{
    private readonly InstallerService _installer = new();
    private int _step;
    private bool _installing;

    public SetupWindow()
    {
        InitializeComponent();
        InstallPathBox.Text = _installer.InstallDirectory;
        Closing += (_, e) =>
        {
            if (_installing)
                e.Cancel = true;
        };
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 0)
        {
            SetStep(1);
            return;
        }
        if (_step == 1)
        {
            await InstallAsync();
            return;
        }
        if (_step == 3)
        {
            if (LaunchCheck.IsChecked == true)
                _installer.LaunchInstalled(true);
            Close();
        }
    }

    private async Task InstallAsync()
    {
        _installing = true;
        SetStep(2);
        NextButton.IsEnabled = false;
        BackButton.IsEnabled = false;
        CancelButton.IsEnabled = false;
        var progress = new Progress<SetupProgress>(update =>
        {
            InstallProgress.Value = update.Percentage;
            InstallStatusText.Text = update.Message;
        });
        try
        {
            await _installer.InstallAsync(new InstallOptions(
                StartMenuCheck.IsChecked == true,
                DesktopCheck.IsChecked == true), progress, CancellationToken.None);
            SetStep(3);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Solar Launcher Setup", MessageBoxButton.OK, MessageBoxImage.Error);
            SetStep(1);
        }
        finally
        {
            _installing = false;
            NextButton.IsEnabled = true;
            BackButton.IsEnabled = true;
            CancelButton.IsEnabled = true;
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 1)
            SetStep(0);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (!_installing)
            Close();
    }

    private void SetStep(int step)
    {
        _step = step;
        WelcomePage.Visibility = step == 0 ? Visibility.Visible : Visibility.Collapsed;
        OptionsPage.Visibility = step == 1 ? Visibility.Visible : Visibility.Collapsed;
        InstallingPage.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        FinishPage.Visibility = step == 3 ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = step == 1 ? Visibility.Visible : Visibility.Hidden;
        CancelButton.Visibility = step == 3 ? Visibility.Hidden : Visibility.Visible;
        NextButton.Visibility = step == 2 ? Visibility.Hidden : Visibility.Visible;
        NextButton.Content = step switch { 1 => "Install", 3 => "Finish", _ => "Next" };

        var active = (Brush)new SolidColorBrush(Color.FromRgb(0xD7, 0xAE, 0x54));
        var inactive = (Brush)new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x8E));
        StepWelcome.Foreground = step == 0 ? active : inactive;
        StepOptions.Foreground = step == 1 ? active : inactive;
        StepInstall.Foreground = step == 2 ? active : inactive;
        StepFinish.Foreground = step == 3 ? active : inactive;
    }

    public void SelectPreviewPage(string page)
    {
        SetStep(page.ToLowerInvariant() switch
        {
            "options" => 1,
            "installing" => 2,
            "finish" => 3,
            _ => 0
        });
        if (_step == 2)
        {
            InstallProgress.Value = 62;
            InstallStatusText.Text = "Installing SolarLauncher.exe…";
        }
    }
}
