using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using SolarLauncher.Interop;
using SolarLauncher.Services;

namespace SolarLauncher.Views;

public partial class OverlayWindow : Window
{
    private readonly GlobalInputService _input = new();
    private readonly FpsSampler _fps = new();
    private readonly PingSampler _ping = new(() => App.Overlay.CurrentActivity.ServerAddress);
    private bool _monitoring;
    private bool _applyingLayout;
    private double _metricsWidth = 148;
    private double _metricsHeight = 48;
    private double _keysWidth = 178;
    private double _keysHeight = 173;

    public bool AllowClose { get; set; }

    public OverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowEffects.MakeClickThrough(this);
        Closing += OverlayWindow_Closing;
        _input.Changed += Input_Changed;
        _fps.Sampled += (_, value) => Dispatcher.BeginInvoke(() => FpsValue.Text = $"\u2248 {value}");
        _ping.Sampled += (_, value) => Dispatcher.BeginInvoke(() => PingValue.Text = value?.ToString() ?? "--");
        Loaded += (_, _) => ApplySettings();
        SizeChanged += (_, _) => ApplySettings();
    }

    public void ActivateMonitoring()
    {
        ApplySettings();
        if (_monitoring)
            return;
        _monitoring = true;
        if (App.Settings.Current.ShowKeystrokes)
            _input.Start();
        if (App.Settings.Current.ShowFps)
            _fps.Start();
        if (App.Settings.Current.ShowPing)
            _ping.Start();
    }

    public void DeactivateMonitoring()
    {
        if (!_monitoring)
            return;
        _monitoring = false;
        _input.Stop();
        _fps.Stop();
        _ping.Stop();
        ApplyInput(InputSnapshot.Empty);
    }

    private void ApplySettings()
    {
        if (_applyingLayout)
            return;
        _applyingLayout = true;
        try
        {
        var settings = App.Settings.Current;
        MetricsWidget.Visibility = settings.ShowFps || settings.ShowPing ? Visibility.Visible : Visibility.Collapsed;
        FpsGroup.Visibility = settings.ShowFps ? Visibility.Visible : Visibility.Collapsed;
        PingGroup.Visibility = settings.ShowPing ? Visibility.Visible : Visibility.Collapsed;
        KeysWidget.Visibility = settings.ShowKeystrokes ? Visibility.Visible : Visibility.Collapsed;
        MouseRow.Visibility = settings.ShowMouseButtons ? Visibility.Visible : Visibility.Collapsed;
        MetricsWidget.RenderTransform = new ScaleTransform(settings.MetricsScale, settings.MetricsScale);
        KeysWidget.RenderTransform = new ScaleTransform(settings.KeysScale, settings.KeysScale);
        OverlayCanvas.UpdateLayout();

        if (MetricsWidget.Visibility == Visibility.Visible)
        {
            _metricsWidth = PositiveOr(MetricsWidget.ActualWidth, _metricsWidth);
            _metricsHeight = PositiveOr(MetricsWidget.ActualHeight, _metricsHeight);
        }
        if (KeysWidget.Visibility == Visibility.Visible)
        {
            _keysWidth = PositiveOr(KeysWidget.ActualWidth, _keysWidth);
            _keysHeight = PositiveOr(KeysWidget.ActualHeight, _keysHeight);
        }

        var metricsAnchor = OverlayLayoutMapper.ResolveMetrics(settings, _metricsWidth, _metricsHeight);
        var keysAnchor = OverlayLayoutMapper.ResolveKeys(settings, _keysWidth, _keysHeight);
        var metricsPosition = OverlayLayoutMapper.Place(metricsAnchor, OverlayCanvas.ActualWidth, OverlayCanvas.ActualHeight, _metricsWidth, _metricsHeight, settings.MetricsScale);
        var keysPosition = OverlayLayoutMapper.Place(keysAnchor, OverlayCanvas.ActualWidth, OverlayCanvas.ActualHeight, _keysWidth, _keysHeight, settings.KeysScale);
        Canvas.SetLeft(MetricsWidget, metricsPosition.Left);
        Canvas.SetTop(MetricsWidget, metricsPosition.Top);
        Canvas.SetLeft(KeysWidget, keysPosition.Left);
        Canvas.SetTop(KeysWidget, keysPosition.Top);
        }
        finally
        {
            _applyingLayout = false;
        }
    }

    private static double PositiveOr(double value, double fallback) => value > 0 ? value : fallback;

    private void Input_Changed(object? sender, InputSnapshot snapshot) => Dispatcher.BeginInvoke(() => ApplyInput(snapshot));

    private void ApplyInput(InputSnapshot state)
    {
        SetPressed(WKey, state.W);
        SetPressed(AKey, state.A);
        SetPressed(SKey, state.S);
        SetPressed(DKey, state.D);
        SetPressed(SpaceKey, state.Space);
        SetPressed(ShiftKey, state.Shift);
        SetPressed(LeftMouseKey, state.LeftMouse);
        SetPressed(RightMouseKey, state.RightMouse);
    }

    private static void SetPressed(System.Windows.Controls.Border border, bool pressed)
    {
        border.Background = new SolidColorBrush(pressed
            ? Color.FromArgb(0xE8, 0xFF, 0xA8, 0x4F)
            : Color.FromArgb(0xD9, 0x1A, 0x19, 0x24));
        border.BorderBrush = new SolidColorBrush(pressed
            ? Color.FromArgb(0xFF, 0xFF, 0xD3, 0x6A)
            : Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF));
        border.Effect = new DropShadowEffect
        {
            Color = pressed ? Color.FromRgb(0xFF, 0xA8, 0x4F) : Colors.Black,
            BlurRadius = pressed ? 20 : 16,
            ShadowDepth = pressed ? 0 : 3,
            Opacity = pressed ? 0.55 : 0.5
        };
    }

    private void OverlayWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        DeactivateMonitoring();
        _input.Dispose();
        _fps.Dispose();
        _ping.Dispose();
    }
}
