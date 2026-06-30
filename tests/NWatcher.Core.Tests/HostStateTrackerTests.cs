using NWatcher.Core.Configuration;
using NWatcher.Core.Monitoring;

namespace NWatcher.Core.Tests;

public class HostStateTrackerTests
{
    [Fact]
    public void ApplyProbe_BecomesUnhealthyOnlyAfterThresholdReached()
    {
        var host = new ResolvedHostSettings("id-1", "host", "8.8.8.8", 30, 1000, 3, true);
        var tracker = new HostStateTracker(host);

        var first = tracker.ApplyProbe(PingProbeResult.Failure("timeout"), DateTimeOffset.Now);
        var second = tracker.ApplyProbe(PingProbeResult.Failure("timeout"), DateTimeOffset.Now.AddSeconds(30));
        var third = tracker.ApplyProbe(PingProbeResult.Failure("timeout"), DateTimeOffset.Now.AddSeconds(60));

        Assert.Equal(HostHealthStatus.Unknown, first.Status);
        Assert.Equal(HostHealthStatus.Unknown, second.Status);
        Assert.Equal(HostHealthStatus.Unhealthy, third.Status);
        Assert.Equal(3, third.ConsecutiveFailures);
    }

    [Fact]
    public void ApplyProbe_PreservesHealthyStatusUntilFailureThresholdReached()
    {
        var host = new ResolvedHostSettings("id-1", "host", "8.8.8.8", 30, 1000, 2, true);
        var tracker = new HostStateTracker(host);

        tracker.ApplyProbe(PingProbeResult.Success(12), DateTimeOffset.UtcNow);
        var transientFailure = tracker.ApplyProbe(PingProbeResult.Failure("timeout"), DateTimeOffset.UtcNow.AddSeconds(30));

        Assert.Equal(HostHealthStatus.Healthy, transientFailure.Status);
        Assert.Equal(1, transientFailure.ConsecutiveFailures);
    }

    [Fact]
    public void ApplyProbe_ResetsFailureCountOnSuccess()
    {
        var host = new ResolvedHostSettings("id-1", "host", "8.8.8.8", 30, 1000, 2, true);
        var tracker = new HostStateTracker(host);

        tracker.ApplyProbe(PingProbeResult.Failure("timeout"), DateTimeOffset.Now);
        var recovered = tracker.ApplyProbe(PingProbeResult.Success(12), DateTimeOffset.Now.AddSeconds(30));

        Assert.Equal(HostHealthStatus.Healthy, recovered.Status);
        Assert.Equal(0, recovered.ConsecutiveFailures);
        Assert.Equal(12, recovered.LastLatencyMs);
        Assert.NotNull(recovered.LastSuccessAt);
    }
}
