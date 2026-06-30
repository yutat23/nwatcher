using NWatcher.Core.Monitoring;

namespace NWatcher.Core.Tests;

public class HostStateChangedEventArgsTests
{
    [Fact]
    public void TransitionedToHealthy_IsTrueOnlyForRecovery()
    {
        var observedAt = DateTimeOffset.UtcNow;
        var unhealthy = CreateSnapshot(HostHealthStatus.Unhealthy, observedAt);
        var healthy = CreateSnapshot(HostHealthStatus.Healthy, observedAt.AddSeconds(1));

        var recovery = new HostStateChangedEventArgs(unhealthy, healthy);
        var initialSuccess = new HostStateChangedEventArgs(null, healthy);

        Assert.True(recovery.TransitionedToHealthy);
        Assert.False(initialSuccess.TransitionedToHealthy);
    }

    private static HostMonitorSnapshot CreateSnapshot(HostHealthStatus status, DateTimeOffset observedAt) =>
        new("host", "Host", "127.0.0.1", status, 0, observedAt, 1, null, observedAt);
}
