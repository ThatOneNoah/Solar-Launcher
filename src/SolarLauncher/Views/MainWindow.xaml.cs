using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolarLauncher.Interop;
using SolarLauncher.Models;
using SolarLauncher.Services;

namespace SolarLauncher.Views;

public partial class MainWindow : Window
{
    private readonly RobloxLaunchService _launcher = new(App.Roblox, App.FastFlags);
    private readonly GlobalHotkeyService _hotkey = new();
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly bool _isPreview = Environment.GetCommandLineArgs().Contains("--render-preview", StringComparer.OrdinalIgnoreCase);
    private bool _syncingControls;
    private bool _openingDesigner;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            WindowEffects.ApplyBackdrop(this);
            if (!_isPreview)
                RegisterHotkey(false);
        };
        Loaded += MainWindow_Loaded;
        App.Overlay.RobloxExited += Overlay_RobloxExited;
        App.Overlay.ActivityChanged += Overlay_ActivityChanged;
        App.Discord.StatusChanged += Discord_StatusChanged;
        _hotkey.Pressed += Hotkey_Pressed;
        _toastTimer.Tick += (_, _) =>
        {
            Toast.Visibility = Visibility.Collapsed;
            _toastTimer.Stop();
        };
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        SyncControlsFromSettings();
        ScanRoblox();
        RefreshProfileVisuals();
        UpdateSession(App.Overlay.CurrentActivity);
        DiscordStatusText.Text = App.Discord.Status;
        DiscordSessionText.Text = App.Discord.Status;
    }

    private void SyncControlsFromSettings()
    {
        _syncingControls = true;
        var settings = App.Settings.Current;
        OverlayEnabledToggle.IsChecked = settings.OverlayEnabled;
        FpsToggle.IsChecked = settings.ShowFps;
        PingToggle.IsChecked = settings.ShowPing;
        KeysToggle.IsChecked = settings.ShowKeystrokes;
        MouseToggle.IsChecked = settings.ShowMouseButtons;
        ApplyBeforeLaunchToggle.IsChecked = settings.ApplyProfileBeforeLaunch;
        HideOnPlayToggle.IsChecked = settings.CloseLauncherOnPlay;
        DiscordPresenceToggle.IsChecked = settings.DiscordRichPresenceEnabled;
        ServerLocationToggle.IsChecked = settings.ShowServerLocation;
        DiscordApplicationIdBox.Text = settings.DiscordApplicationId;
        DiscordAssetKeyBox.Text = settings.DiscordSmallImageKey;
        HotkeyBox.Text = settings.OverlayHotkey;
        CustomFlagsEditor.Text = FastFlagService.SerializeCustom(settings.CustomFastFlags);
        RefreshOverlaySummary();
        _syncingControls = false;
    }

    private void ScanRoblox()
    {
        var install = App.Roblox.GetInstallState();
        RobloxStatusText.Text = install.IsInstalled ? "Roblox ready" : "Roblox not found";
        RobloxVersionText.Text = install.IsInstalled ? $"Player {install.Version ?? "installed"}" : "Install the official player";
        RobloxStatusDot.Fill = install.IsInstalled
            ? (Brush)FindResource("SuccessBrush")
            : new SolidColorBrush(Color.FromRgb(0xE0, 0x72, 0x72));
        LaunchButton.IsEnabled = install.IsInstalled;
        FooterStatusText.Text = install.Status;
    }

    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        LaunchButton.IsEnabled = false;
        LaunchButton.Content = "Launching…";
        FooterStatusText.Text = "Preparing Roblox Player";
        var splash = new LaunchSplashWindow { Owner = this };
        splash.Show();

        try
        {
            var result = await _launcher.LaunchAsync(App.Settings.Current);
            await App.Settings.SaveAsync();
            if (!result.Success)
            {
                splash.Close();
                ShowToast(result.Message, false);
                ScanRoblox();
                return;
            }

            App.Overlay.BeginWatching();
            splash.SetStatus("Opening the official Roblox Player…");
            FooterStatusText.Text = result.Message;
            var detected = await WaitForRobloxAsync(result.ProcessId, TimeSpan.FromSeconds(25));
            if (detected)
            {
                splash.SetStatus("Roblox is ready");
                await Task.Delay(450);
            }
            splash.Close();

            ShowToast(detected
                ? "Roblox opened directly. Solar is monitoring the session."
                : "Roblox was started. Solar is still waiting for its game window.");
            if (App.Settings.Current.CloseLauncherOnPlay)
                Hide();
            else
                WindowState = WindowState.Minimized;
        }
        finally
        {
            if (splash.IsVisible)
                splash.Close();
            LaunchButton.Content = "Launch Roblox";
            LaunchButton.IsEnabled = App.Roblox.GetInstallState().IsInstalled;
        }
    }

    private static async Task<bool> WaitForRobloxAsync(int? processId, TimeSpan timeout)
    {
        var started = DateTime.UtcNow;
        while (DateTime.UtcNow - started < timeout)
        {
            var players = RobloxLocator.GetRunningPlayers();
            try
            {
                if (players.Any(process => process.MainWindowHandle != IntPtr.Zero || process.Id == processId))
                    return true;
            }
            finally
            {
                foreach (var process in players)
                    process.Dispose();
            }
            await Task.Delay(200);
        }
        return false;
    }

    private void Overlay_ActivityChanged(object? sender, GameActivityChangedEventArgs e) =>
        Dispatcher.InvokeAsync(() => UpdateSession(e.Activity));

    private void UpdateSession(GameActivity activity)
    {
        if (activity.PlaceId == 0)
        {
            GameNameText.Text = "No game running";
            GameCreatorText.Text = "Launch Roblox to see game details";
            ServerLocationText.Text = "Not connected";
            return;
        }

        GameNameText.Text = activity.GameName;
        GameCreatorText.Text = string.IsNullOrWhiteSpace(activity.CreatorName)
            ? (activity.IsInGame ? "Connected to Roblox" : "Joining game…")
            : $"By {activity.CreatorName}";
        ServerLocationText.Text = activity.ServerLocation;
    }

    private void Discord_StatusChanged(object? sender, EventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        DiscordStatusText.Text = App.Discord.Status;
        DiscordSessionText.Text = App.Discord.Status;
    });

    private void Overlay_RobloxExited(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            if (App.Settings.Current.CloseLauncherOnPlay)
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
            }
            FooterStatusText.Text = "Roblox closed · overlay stopped";
            UpdateSession(new GameActivity());
            ShowToast("The overlay and Discord activity closed with Roblox.");
        });
    }

    private async void SelectProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !Enum.TryParse<PerformanceTier>(button.Tag?.ToString(), out var tier))
            return;
        App.Settings.Current.SelectedTier = tier;
        await App.Settings.SaveAsync();
        RefreshProfileVisuals();
        ShowToast($"{PerformanceProfile.Get(tier).Name} selected. It will apply before your next launch.");
    }

    private void RefreshProfileVisuals()
    {
        if (!IsLoaded || _syncingControls)
            return;
        var profile = PerformanceProfile.Get(App.Settings.Current.SelectedTier);
        HeroProfileText.Text = profile.Name.ToUpperInvariant() + " PROFILE";
        ProfileStatText.Text = profile.Name;
        ProfileDescriptionText.Text = profile.Subtitle;
        var normal = new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
        var selected = (Brush)FindResource("SolarGoldBrush");
        EcoCard.BorderBrush = profile.Tier == PerformanceTier.Eco ? selected : normal;
        BalancedCard.BorderBrush = profile.Tier == PerformanceTier.Balanced ? selected : normal;
        UltraCard.BorderBrush = profile.Tier == PerformanceTier.Ultra ? selected : normal;
    }

    private async void OverlaySetting_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingControls)
            return;
        var settings = App.Settings.Current;
        settings.OverlayEnabled = OverlayEnabledToggle.IsChecked == true;
        settings.ShowFps = FpsToggle.IsChecked == true;
        settings.ShowPing = PingToggle.IsChecked == true;
        settings.ShowKeystrokes = KeysToggle.IsChecked == true;
        settings.ShowMouseButtons = MouseToggle.IsChecked == true;
        await App.Settings.SaveAsync();
        RefreshOverlaySummary();
    }

    private void RefreshOverlaySummary()
    {
        if (!IsInitialized)
            return;
        var settings = App.Settings.Current;
        var widgets = (settings.ShowFps || settings.ShowPing ? 1 : 0) + (settings.ShowKeystrokes ? 1 : 0);
        OverlayStatText.Text = settings.OverlayEnabled ? $"{widgets} widget{(widgets == 1 ? string.Empty : "s")}" : "Disabled";
    }

    private async void GeneralSetting_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingControls)
            return;
        App.Settings.Current.ApplyProfileBeforeLaunch = ApplyBeforeLaunchToggle.IsChecked == true;
        App.Settings.Current.CloseLauncherOnPlay = HideOnPlayToggle.IsChecked == true;
        await App.Settings.SaveAsync();
    }

    private async void DiscordSetting_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingControls)
            return;
        App.Settings.Current.DiscordRichPresenceEnabled = DiscordPresenceToggle.IsChecked == true;
        App.Settings.Current.ShowServerLocation = ServerLocationToggle.IsChecked == true;
        await App.Settings.SaveAsync();
        App.Discord.RefreshSettings(App.Settings.Current, App.Overlay.CurrentActivity);
    }

    private async void SaveDiscordSettings_Click(object sender, RoutedEventArgs e)
    {
        var id = DiscordApplicationIdBox.Text.Trim();
        if (id.Length > 0 && !long.TryParse(id, out _))
        {
            ShowToast("Discord Application ID must contain numbers only.", false);
            return;
        }
        App.Settings.Current.DiscordApplicationId = id;
        App.Settings.Current.DiscordSmallImageKey = string.IsNullOrWhiteSpace(DiscordAssetKeyBox.Text) ? "solar" : DiscordAssetKeyBox.Text.Trim();
        await App.Settings.SaveAsync();
        App.Discord.RefreshSettings(App.Settings.Current, App.Overlay.CurrentActivity);
        ShowToast(id.Length == 0 ? "Saved. Add an Application ID to enable Discord activity." : "Discord settings saved.", id.Length > 0);
    }

    private void OpenDiscordPortal_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("https://discord.com/developers/applications") { UseShellExecute = true });
    }

    private void HotkeyBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => HotkeyBox.Text = "Press shortcut…";

    private async void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (!GlobalHotkeyService.TryFormat(key, Keyboard.Modifiers, out var gesture))
            return;
        App.Settings.Current.OverlayHotkey = gesture;
        HotkeyBox.Text = gesture;
        Keyboard.ClearFocus();
        await App.Settings.SaveAsync();
        RegisterHotkey(true);
    }

    private void RegisterHotkey(bool showResult)
    {
        var registered = _hotkey.Register(this, App.Settings.Current.OverlayHotkey);
        if (showResult)
            ShowToast(registered ? $"Overlay shortcut set to {App.Settings.Current.OverlayHotkey}." : "That shortcut is already used by another app.", registered);
    }

    private void Hotkey_Pressed(object? sender, EventArgs e) => OpenDesigner();

    private void OpenDesigner()
    {
        if (_openingDesigner)
            return;
        _openingDesigner = true;
        try { App.Overlay.OpenDesigner(IsVisible ? this : null); }
        finally { _openingDesigner = false; }
    }

    private async void SaveCustomFlags_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var custom = FastFlagService.ParseCustomJson(CustomFlagsEditor.Text);
            App.Settings.Current.CustomFastFlags = custom;
            var result = await App.FastFlags.ApplyAsync(App.Settings.Current.SelectedTier, custom);
            if (!string.IsNullOrWhiteSpace(result.BackupPath))
                App.Settings.Current.LastBackupPath = result.BackupPath;
            await App.Settings.SaveAsync();
            if (!result.Success)
            {
                FlagValidationText.Text = result.Message;
                ShowToast(result.Message, false);
                return;
            }
            FlagValidationText.Text = result.UnsupportedKeys.Count == 0
                ? "All custom keys are on the published allowlist."
                : $"Saved · {result.UnsupportedKeys.Count} key(s) may be ignored by Roblox.";
            ShowToast("FastFlags validated, backed up, and applied.");
        }
        catch (JsonException ex)
        {
            FlagValidationText.Text = "Invalid JSON";
            ShowToast($"JSON error: {ex.Message}", false);
        }
    }

    private async void RestoreFlags_Click(object sender, RoutedEventArgs e)
    {
        var result = await App.FastFlags.RestoreAsync(App.Settings.Current.LastBackupPath);
        ShowToast(result.Message, result.Success);
    }

    private void RegisterApp_Click(object sender, RoutedEventArgs e)
    {
        var result = InstallRegistrationService.Register(App.Settings.Current.CreateDesktopShortcut, App.Settings.Current.CreateStartMenuShortcut);
        ShowToast(result.Message, result.Success);
    }

    private void OpenDesigner_Click(object sender, RoutedEventArgs e) => OpenDesigner();
    private void GoPerformance_Click(object sender, RoutedEventArgs e) => PerformanceNav.IsChecked = true;

    private void Scan_Click(object sender, RoutedEventArgs e)
    {
        ScanRoblox();
        var installed = App.Roblox.GetInstallState().IsInstalled;
        ShowToast(installed ? "Roblox Player found." : "Roblox Player was not found.", installed);
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || HomePage is null)
            return;
        HomePage.Visibility = sender == HomeNav ? Visibility.Visible : Visibility.Collapsed;
        PerformancePage.Visibility = sender == PerformanceNav ? Visibility.Visible : Visibility.Collapsed;
        OverlayPage.Visibility = sender == OverlayNav ? Visibility.Visible : Visibility.Collapsed;
        FlagsPage.Visibility = sender == FlagsNav ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = sender == SettingsNav ? Visibility.Visible : Visibility.Collapsed;
    }

    public void SelectPreviewPage(string page)
    {
        switch (page.ToLowerInvariant())
        {
            case "performance": PerformanceNav.IsChecked = true; break;
            case "overlay": OverlayNav.IsChecked = true; break;
            case "flags": FlagsNav.IsChecked = true; break;
            case "settings": SettingsNav.IsChecked = true; break;
            default: HomeNav.IsChecked = true; break;
        }
    }

    private void ShowToast(string message, bool success = true)
    {
        ToastText.Text = message;
        ToastIcon.Text = success ? "\uE73E" : "\uEA39";
        ToastIcon.Foreground = success ? (Brush)FindResource("SuccessBrush") : new SolidColorBrush(Color.FromRgb(0xE0, 0x72, 0x72));
        Toast.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) ToggleMaximize(); else DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();
    private void ToggleMaximize() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        App.Overlay.RobloxExited -= Overlay_RobloxExited;
        App.Overlay.ActivityChanged -= Overlay_ActivityChanged;
        App.Discord.StatusChanged -= Discord_StatusChanged;
        _hotkey.Dispose();
        App.Overlay.Stop();
        Application.Current.Shutdown();
    }
}
