using System.Net.NetworkInformation;

namespace SolarLauncher.Services;

public sealed class PingSampler : IDisposable
{
    private readonly Func<string?> _targetProvider;
    private CancellationTokenSource? _cancellation;
    public event EventHandler<int?>? Sampled;

    public PingSampler(Func<string?>? targetProvider = null)
    {
        _targetProvider = targetProvider ?? (() => null);
    }

    public void Start()
    {
        if (_cancellation is not null)
            return;

        _cancellation = new CancellationTokenSource();
        _ = Task.Run(() => SampleLoopAsync(_cancellation.Token));
    }

    private async Task SampleLoopAsync(CancellationToken token)
    {
        using var ping = new Ping();
        while (!token.IsCancellationRequested)
        {
            int? latency = null;
            try
            {
                var target = _targetProvider();
                if (string.IsNullOrWhiteSpace(target))
                    target = "1.1.1.1";
                var reply = await ping.SendPingAsync(target, TimeSpan.FromSeconds(2), cancellationToken: token);
                if (reply.Status == IPStatus.Success)
                    latency = (int)reply.RoundtripTime;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // A blocked ICMP probe is represented as unavailable in the overlay.
            }

            Sampled?.Invoke(this, latency);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(2), token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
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
