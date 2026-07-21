using System.Diagnostics;
using System.Windows;
using SolarLauncher.Interop;
using SolarLauncher.Models;
using SolarLauncher.Views;

namespace SolarLauncher.Services;

public sealed class OverlayCoordinator : IDisposable
{
    private readonly RobloxActivityWatcher _activityWatcher;
    private readonly DiscordPresenceService _discord;
    private CancellationTokenSource? _watchCancellation;
    private OverlayWindow? _window;
    private bool _hasSeenRoblox;

    public event EventHandler? RobloxExited;
    public event EventHandler<GameActivityChangedEventArgs>? ActivityChanged;

    public GameActivity CurrentActivity => _activityWatcher.Current;

    public OverlayCoordinator(RobloxActivityWatcher activityWatcher, DiscordPresenceService discord)
    {
        _activityWatcher = activityWatcher;
        _discord = discord;
        _activityWatcher.ActivityChanged += ActivityWatcher_ActivityChanged;
    }

    public void BeginWatching()
    {
        Stop();
        _watchCancellation = new CancellationTokenSource();
        _ = _activityWatcher.WatchAsync(_watchCancellation.Token);
        _ = WatchAsync(_watchCancellation.Token);
    }

    public void OpenDesigner(Window? owner = null)
    {
        var designer = new OverlayDesignerWindow();
        if (owner?.IsVisible == true)
            designer.Owner = owner;
        designer.ShowDialog();
    }

    private void ActivityWatcher_ActivityChanged(object? sender, GameActivityChangedEventArgs e)
    {
        _discord.Update(e.Activity, App.Settings.Current);
        ActivityChanged?.Invoke(this, e);
    }

    private async Task WatchAsync(CancellationToken token)
    {
        _hasSeenRoblox = false;
        var waitStarted = DateTime.UtcNow;

        while (!token.IsCancellationRequested)
        {
            var players = RobloxLocator.GetRunningPlayers();
            if (players.Length > 0)
            {
                _hasSeenRoblox = true;
                var player = players.FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero) ?? players[0];
                await Application.Current.Dispatcher.InvokeAsync(() => UpdateOverlay(player));
            }
            else
            {
                await Application.Current.Dispatcher.InvokeAsync(HideOverlay);
                if (_hasSeenRoblox)
                {
                    await Application.Current.Dispatcher.InvokeAsync(CloseOverlay);
                    _discord.Clear("Waiting for Roblox");
                    _activityWatcher.Reset();
                    RobloxExited?.Invoke(this, EventArgs.Empty);
                    return;
                }

                if (DateTime.UtcNow - waitStarted > TimeSpan.FromSeconds(90))
                    return;
            }

            try
            {
                await Task.Delay(250, token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            finally
            {
                foreach (var process in players)
                    process.Dispose();
            }
        }
    }

    private void UpdateOverlay(Process player)
    {
        if (!App.Settings.Current.OverlayEnabled)
        {
            HideOverlay();
            return;
        }

        var handle = player.MainWindowHandle;
        var foreground = NativeMethods.GetForegroundWindow();
        NativeMethods.GetWindowThreadProcessId(foreground, out var foregroundProcessId);
        var bounds = new NativeMethods.Rect();
        var shouldShow = handle != IntPtr.Zero &&
                         !NativeMethods.IsIconic(handle) &&
                         foregroundProcessId == player.Id &&
                         NativeMethods.GetWindowRect(handle, out bounds) &&
                         bounds.Right > bounds.Left && bounds.Bottom > bounds.Top;

        if (!shouldShow)
        {
            HideOverlay();
            return;
        }

        _window ??= new OverlayWindow();
        _window.Left = bounds.Left;
        _window.Top = bounds.Top;
        _window.Width = bounds.Right - bounds.Left;
        _window.Height = bounds.Bottom - bounds.Top;
        if (!_window.IsVisible)
            _window.Show();
        _window.ActivateMonitoring();
    }

    private void HideOverlay()
    {
        if (_window?.IsVisible == true)
        {
            _window.DeactivateMonitoring();
            _window.Hide();
        }
    }

    private void CloseOverlay()
    {
        if (_window is null)
            return;
        _window.AllowClose = true;
        _window.Close();
        _window = null;
    }

    public void Stop()
    {
        _watchCancellation?.Cancel();
        _watchCancellation?.Dispose();
        _watchCancellation = null;
        _discord.Clear("Waiting for Roblox");
        _activityWatcher.Reset();
        Application.Current?.Dispatcher.Invoke(CloseOverlay);
    }

    public void Dispose()
    {
        _activityWatcher.ActivityChanged -= ActivityWatcher_ActivityChanged;
        Stop();
    }
}
