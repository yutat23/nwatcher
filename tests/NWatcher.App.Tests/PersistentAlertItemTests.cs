using NWatcher.App.ViewModels;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.Tests;

public class PersistentAlertItemTests
{
    [Fact]
    public void MarkRecovered_PreservesIncidentAndUpdatesStatus()
    {
        var detectedAt = DateTimeOffset.UtcNow;
        var failure = new HostMonitorSnapshot(
            "gateway", "Gateway", "192.168.2.1", HostHealthStatus.Unhealthy,
            3, null, null, "TimedOut", detectedAt);
        var recovery = failure with
        {
            Status = HostHealthStatus.Healthy,
            ConsecutiveFailures = 0,
            LastSuccessAt = detectedAt.AddSeconds(30),
            LastError = null,
            LastCheckedAt = detectedAt.AddSeconds(30),
        };
        var item = new PersistentAlertItem(failure);

        item.MarkRecovered(recovery);

        Assert.Equal("復旧済み", item.Status);
        Assert.NotEqual("-", item.RecoveredAt);
        Assert.Equal("-", item.LastError);
    }
}
