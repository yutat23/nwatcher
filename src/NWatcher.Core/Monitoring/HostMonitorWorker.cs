using NWatcher.Core.Configuration;

namespace NWatcher.Core.Monitoring;

public sealed class HostMonitorWorker(ResolvedHostSettings host, IPingClient pingClient, Action<HostMonitorSnapshot?, HostMonitorSnapshot> onUpdate)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var tracker = new HostStateTracker(host);
        HostMonitorSnapshot? previous = null;

        await ProbeOnceAsync();

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(host.PingIntervalSeconds));
        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            await ProbeOnceAsync();
        }

        async Task ProbeOnceAsync()
        {
            var now = DateTimeOffset.Now;
            var result = await pingClient.PingAsync(host.Address, host.TimeoutMilliseconds, cancellationToken);
            var current = tracker.ApplyProbe(result, now);
            onUpdate(previous, current);
            previous = current;
        }
    }
}
