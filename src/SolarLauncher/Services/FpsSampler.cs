using System.Diagnostics;
using SolarLauncher.Interop;

namespace SolarLauncher.Services;

public sealed class FpsSampler : IDisposable
{
    private CancellationTokenSource? _cancellation;
    public event EventHandler<int>? Sampled;

    public void Start()
    {
        if (_cancellation is not null)
            return;

        _cancellation = new CancellationTokenSource();
        _ = Task.Run(() => SampleLoop(_cancellation.Token));
    }

    private void SampleLoop(CancellationToken token)
    {
        var timer = Stopwatch.StartNew();
        var frames = 0;
        while (!token.IsCancellationRequested)
        {
            if (NativeMethods.DwmFlush() != 0)
            {
                Thread.Sleep(16);
            }
            frames++;
            if (timer.ElapsedMilliseconds < 1000)
                continue;

            Sampled?.Invoke(this, (int)Math.Round(frames * 1000d / timer.ElapsedMilliseconds));
            frames = 0;
            timer.Restart();
        }
    }

    public void Stop()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
    }

    public void Dispose() => Stop();
}
