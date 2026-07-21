using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SolarLauncher.Interop;
using SolarLauncher.Models;
using SolarLauncher.Services;

namespace SolarLauncher.Views;

public partial class SetupWindow : Window
{
    private int _step = 1;

    public SetupWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowEffects.ApplyBackdrop(this);
        Loaded += (_, _) => LoadRecommendation();
    }

    private void LoadRecommendation()
    {
        var profile = SystemProfileAdvisor.Read();
        SystemSummaryText.Text = $"Detected {profile.LogicalProcessors} logical processors · {profile.MemoryGb:0.#} GB RAM · Solar recommends {PerformanceProfile.Get(profile.Recommendation).Name}.";
        EcoChoice.IsChecked = profile.Recommendation == PerformanceTier.Eco;
        BalancedChoice.IsChecked = profile.Recommendation == PerformanceTier.Balanced;
        UltraChoice.IsChecked = profile.Recommendation == PerformanceTier.Ultra;
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_step < 4)
        {
            _step++;
            UpdateStep();
            return;
        }

        var settings = App.Settings.Current;
        settings.SelectedTier = EcoChoice.IsChecked == true
            ? PerformanceTier.Eco
            : UltraChoice.IsChecked == true ? PerformanceTier.Ultra : PerformanceTier.Balanced;
        settings.OverlayEnabled = OverlayEnabledCheck.IsChecked == true;
        settings.ShowFps = FpsCheck.IsChecked == true;
        settings.ShowPing = PingCheck.IsChecked == true;
        settings.ShowKeystrokes = KeysCheck.IsChecked == true;
        settings.CreateDesktopShortcut = DesktopCheck.IsChecked == true;
        settings.CreateStartMenuShortcut = StartMenuCheck.IsChecked == true;
        settings.HasCompletedSetup = true;
        settings.CompletedSetupRevision = App.CurrentSetupRevision;

        InstallRegistrationService.Register(settings.CreateDesktopShortcut, settings.CreateStartMenuShortcut);
        await App.Settings.SaveAsync();
        DialogResult = true;
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_step <= 1)
            return;
        _step--;
        UpdateStep();
    }

    private void UpdateStep()
    {
        WelcomePage.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        PerformancePage.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        OverlayPage.Visibility = _step == 3 ? Visibility.Visible : Visibility.Collapsed;
        FinishPage.Visibility = _step == 4 ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = _step == 1 ? Visibility.Hidden : Visibility.Visible;
        NextButton.Content = _step == 4 ? "Finish setup" : "Continue";

        var dots = new[] { StepDot1, StepDot2, StepDot3, StepDot4 };
        for (var i = 0; i < dots.Length; i++)
            dots[i].Background = i + 1 <= _step
                ? (Brush)FindResource("SolarGradient")
                : new SolidColorBrush(Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF));
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else
            DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
