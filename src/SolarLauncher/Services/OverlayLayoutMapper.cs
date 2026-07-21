using SolarLauncher.Models;

namespace SolarLauncher.Services;

public static class OverlayLayoutMapper
{
    // The original editor stored raw positions from its default 1120 x 700 preview.
    // These dimensions let existing layouts migrate without losing the user's intent.
    private const double LegacyPreviewWidth = 717;
    private const double LegacyPreviewHeight = 595;

    public static OverlayAnchor ResolveMetrics(AppSettings settings, double widgetWidth, double widgetHeight)
    {
        if (settings.MetricsAnchorX is double x && settings.MetricsAnchorY is double y)
            return Clamp(new OverlayAnchor(x, y));

        return Normalize(
            settings.MetricsLeft + 28,
            settings.MetricsTop + 28,
            LegacyPreviewWidth,
            LegacyPreviewHeight,
            widgetWidth,
            widgetHeight,
            settings.MetricsScale);
    }

    public static OverlayAnchor ResolveKeys(AppSettings settings, double widgetWidth, double widgetHeight)
    {
        if (settings.KeysAnchorX is double x && settings.KeysAnchorY is double y)
            return Clamp(new OverlayAnchor(x, y));

        // The legacy save equation offset KeysTop by 39 pixels. Using that exact
        // inverse preserves what was visible when Save layout was clicked.
        return Normalize(
            settings.KeysLeft + 28,
            settings.KeysTop + 39,
            LegacyPreviewWidth,
            LegacyPreviewHeight,
            widgetWidth,
            widgetHeight,
            settings.KeysScale);
    }

    public static OverlayAnchor Normalize(
        double left,
        double top,
        double containerWidth,
        double containerHeight,
        double widgetWidth,
        double widgetHeight,
        double scale)
    {
        var availableWidth = Math.Max(1, containerWidth - widgetWidth * scale);
        var availableHeight = Math.Max(1, containerHeight - widgetHeight * scale);
        return Clamp(new OverlayAnchor(left / availableWidth, top / availableHeight));
    }

    public static OverlayPosition Place(
        OverlayAnchor anchor,
        double containerWidth,
        double containerHeight,
        double widgetWidth,
        double widgetHeight,
        double scale)
    {
        anchor = Clamp(anchor);
        var availableWidth = Math.Max(0, containerWidth - widgetWidth * scale);
        var availableHeight = Math.Max(0, containerHeight - widgetHeight * scale);
        return new OverlayPosition(anchor.X * availableWidth, anchor.Y * availableHeight);
    }

    private static OverlayAnchor Clamp(OverlayAnchor anchor) =>
        new(Math.Clamp(anchor.X, 0, 1), Math.Clamp(anchor.Y, 0, 1));
}

public readonly record struct OverlayAnchor(double X, double Y);
public readonly record struct OverlayPosition(double Left, double Top);
