using NWatcher.Core.Configuration;

namespace NWatcher.Core.Monitoring;

public sealed class HostMonitorWorker(
    ResolvedHostSettings host,
    IPingClient pingClient,
    Action<HostMonitorSnapshot?, HostMonitorSnapshot> onUpdate,
    TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var tracker = new HostStateTracker(host);
        HostMonitorSnapshot? previous = null;

        await ProbeOnceAsync();

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(host.PingIntervalSeconds), _timeProvider);
        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            await ProbeOnceAsync();
        }

        async Task ProbeOnceAsync()
        {
            var now = _timeProvider.GetUtcNow();
            var result = await pingClient.PingAsync(host.Address, host.TimeoutMilliseconds, cancellationToken);
            var current = tracker.ApplyProbe(result, now);
            onUpdate(previous, current);
            previous = current;
        }
    }
}
