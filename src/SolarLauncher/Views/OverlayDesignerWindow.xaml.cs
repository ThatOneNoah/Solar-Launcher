using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolarLauncher.Interop;
using SolarLauncher.Services;

namespace SolarLauncher.Views;

public partial class OverlayDesignerWindow : Window
{
    private FrameworkElement? _dragging;
    private Point _dragStart;
    private double _startLeft;
    private double _startTop;
    private double _metricsWidth = 148;
    private double _metricsHeight = 48;
    private double _keysWidth = 178;
    private double _keysHeight = 173;

    public OverlayDesignerWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowEffects.ApplyBackdrop(this);
        Loaded += (_, _) => LoadSettings();
        PreviewCanvas.MouseMove += PreviewCanvas_MouseMove;
        PreviewCanvas.MouseLeftButtonUp += PreviewCanvas_MouseLeftButtonUp;
        PreviewCanvas.SizeChanged += (_, _) => PositionFromSettings();
    }

    private void LoadSettings()
    {
        // Capture the fully visible natural widget sizes before applying user visibility.
        PreviewCanvas.UpdateLayout();
        _metricsWidth = PositiveOr(MetricsWidget.ActualWidth, _metricsWidth);
        _metricsHeight = PositiveOr(MetricsWidget.ActualHeight, _metricsHeight);
        _keysWidth = PositiveOr(KeysWidget.ActualWidth, _keysWidth);
        _keysHeight = PositiveOr(KeysWidget.ActualHeight, _keysHeight);

        var settings = App.Settings.Current;
        FpsCheck.IsChecked = settings.ShowFps;
        PingCheck.IsChecked = settings.ShowPing;
        KeysCheck.IsChecked = settings.ShowKeystrokes;
        MouseCheck.IsChecked = settings.ShowMouseButtons;
        MetricsWidget.RenderTransform = new ScaleTransform(settings.MetricsScale, settings.MetricsScale);
        KeysWidget.RenderTransform = new ScaleTransform(settings.KeysScale, settings.KeysScale);
        ApplyVisibility();
        Dispatcher.BeginInvoke(PositionFromSettings, DispatcherPriority.Loaded);
    }

    private void PositionFromSettings()
    {
        if (PreviewCanvas.ActualWidth <= 0 || PreviewCanvas.ActualHeight <= 0)
            return;

        var settings = App.Settings.Current;
        var metricsAnchor = OverlayLayoutMapper.ResolveMetrics(settings, _metricsWidth, _metricsHeight);
        var keysAnchor = OverlayLayoutMapper.ResolveKeys(settings, _keysWidth, _keysHeight);
        PlaceWidget(MetricsWidget, metricsAnchor, _metricsWidth, _metricsHeight, settings.MetricsScale);
        PlaceWidget(KeysWidget, keysAnchor, _keysWidth, _keysHeight, settings.KeysScale);
    }

    private void PlaceWidget(FrameworkElement widget, OverlayAnchor anchor, double width, double height, double scale)
    {
        var position = OverlayLayoutMapper.Place(
            anchor, PreviewCanvas.ActualWidth, PreviewCanvas.ActualHeight, width, height, scale);
        Canvas.SetLeft(widget, position.Left);
        Canvas.SetTop(widget, position.Top);
    }

    private void Setting_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
            ApplyVisibility();
    }

    private void ApplyVisibility()
    {
        FpsPreview.Visibility = FpsCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PingPreview.Visibility = PingCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        MetricsWidget.Visibility = FpsCheck.IsChecked == true || PingCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        KeysWidget.Visibility = KeysCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        MousePreview.Visibility = MouseCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PreviewCanvas.UpdateLayout();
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
    }

    private void Widget_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is Thumb)
            return;
        _dragging = (FrameworkElement)sender;
        _dragStart = e.GetPosition(PreviewCanvas);
        _startLeft = Canvas.GetLeft(_dragging);
        _startTop = Canvas.GetTop(_dragging);
        _dragging.CaptureMouse();
        e.Handled = true;
    }

    private void PreviewCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragging is null || e.LeftButton != MouseButtonState.Pressed)
            return;
        var point = e.GetPosition(PreviewCanvas);
        var scale = (_dragging.RenderTransform as ScaleTransform)?.ScaleX ?? 1;
        var width = _dragging == MetricsWidget ? _metricsWidth : _keysWidth;
        var height = _dragging == MetricsWidget ? _metricsHeight : _keysHeight;
        var left = Math.Clamp(_startLeft + point.X - _dragStart.X, 0, Math.Max(0, PreviewCanvas.ActualWidth - width * scale));
        var top = Math.Clamp(_startTop + point.Y - _dragStart.Y, 0, Math.Max(0, PreviewCanvas.ActualHeight - height * scale));
        Canvas.SetLeft(_dragging, left);
        Canvas.SetTop(_dragging, top);
    }

    private void PreviewCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragging?.ReleaseMouseCapture();
        _dragging = null;
    }

    private void MetricsResize_DragDelta(object sender, DragDeltaEventArgs e) => ResizeWidget(MetricsWidget, _metricsWidth, _metricsHeight, e.HorizontalChange + e.VerticalChange);
    private void KeysResize_DragDelta(object sender, DragDeltaEventArgs e) => ResizeWidget(KeysWidget, _keysWidth, _keysHeight, e.HorizontalChange + e.VerticalChange);

    private void ResizeWidget(FrameworkElement widget, double width, double height, double delta)
    {
        var current = (widget.RenderTransform as ScaleTransform)?.ScaleX ?? 1;
        var next = Math.Clamp(current + delta / 220d, 0.65, 1.8);
        widget.RenderTransform = new ScaleTransform(next, next);
        Canvas.SetLeft(widget, Math.Clamp(Canvas.GetLeft(widget), 0, Math.Max(0, PreviewCanvas.ActualWidth - width * next)));
        Canvas.SetTop(widget, Math.Clamp(Canvas.GetTop(widget), 0, Math.Max(0, PreviewCanvas.ActualHeight - height * next)));
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var settings = App.Settings.Current;
        settings.ShowFps = FpsCheck.IsChecked == true;
        settings.ShowPing = PingCheck.IsChecked == true;
        settings.ShowKeystrokes = KeysCheck.IsChecked == true;
        settings.ShowMouseButtons = MouseCheck.IsChecked == true;
        settings.MetricsScale = (MetricsWidget.RenderTransform as ScaleTransform)?.ScaleX ?? 1;
        settings.KeysScale = (KeysWidget.RenderTransform as ScaleTransform)?.ScaleX ?? 1;

        var metricsAnchor = OverlayLayoutMapper.Normalize(
            Canvas.GetLeft(MetricsWidget), Canvas.GetTop(MetricsWidget),
            PreviewCanvas.ActualWidth, PreviewCanvas.ActualHeight,
            _metricsWidth, _metricsHeight, settings.MetricsScale);
        var keysAnchor = OverlayLayoutMapper.Normalize(
            Canvas.GetLeft(KeysWidget), Canvas.GetTop(KeysWidget),
            PreviewCanvas.ActualWidth, PreviewCanvas.ActualHeight,
            _keysWidth, _keysHeight, settings.KeysScale);

        settings.MetricsAnchorX = metricsAnchor.X;
        settings.MetricsAnchorY = metricsAnchor.Y;
        settings.KeysAnchorX = keysAnchor.X;
        settings.KeysAnchorY = keysAnchor.Y;
        settings.OverlayLayoutVersion = 2;
        await App.Settings.SaveAsync();
        DialogResult = true;
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        var metrics = OverlayLayoutMapper.Normalize(28, 28, PreviewCanvas.ActualWidth, PreviewCanvas.ActualHeight, _metricsWidth, _metricsHeight, 1);
        var keys = OverlayLayoutMapper.Normalize(28, 115, PreviewCanvas.ActualWidth, PreviewCanvas.ActualHeight, _keysWidth, _keysHeight, 1);
        PlaceWidget(MetricsWidget, metrics, _metricsWidth, _metricsHeight, 1);
        PlaceWidget(KeysWidget, keys, _keysWidth, _keysHeight, 1);
        MetricsWidget.RenderTransform = new ScaleTransform(1, 1);
        KeysWidget.RenderTransform = new ScaleTransform(1, 1);
        FpsCheck.IsChecked = PingCheck.IsChecked = KeysCheck.IsChecked = MouseCheck.IsChecked = true;
    }

    private static double PositiveOr(double value, double fallback) => value > 0 ? value : fallback;

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else
            DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
