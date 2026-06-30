using NWatcher.App.Notifications;
using NWatcher.Core.Configuration;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.Tests;

public class NotificationCoordinatorTests
{
    [Fact]
    public void HandleStateChanged_UsesConfiguredChannelsForFailure()
    {
        var toast = new RecordingToastNotifier();
        var alert = new RecordingAlertPresenter();
        var coordinator = new NotificationCoordinator(toast, alert);
        var current = CreateSnapshot(HostHealthStatus.Unhealthy);
        var stateChanged = new HostStateChangedEventArgs(null, current);
        var settings = new ResolvedNotificationSettings(false, true, true);

        coordinator.HandleStateChanged(stateChanged, settings);

        Assert.Equal(0, toast.DownCount);
        Assert.Equal(1, alert.DownCount);
    }

    [Fact]
    public void HandleStateChanged_KeepsRecoveryChannelsIndependent()
    {
        var toast = new RecordingToastNotifier();
        var alert = new RecordingAlertPresenter();
        var coordinator = new NotificationCoordinator(toast, alert);
        var previous = CreateSnapshot(HostHealthStatus.Unhealthy);
        var current = CreateSnapshot(HostHealthStatus.Healthy);
        var stateChanged = new HostStateChangedEventArgs(previous, current);
        var settings = new ResolvedNotificationSettings(true, true, false);

        coordinator.HandleStateChanged(stateChanged, settings);

        Assert.Equal(0, toast.RecoveredCount);
        Assert.Equal(1, alert.RecoveredCount);
    }

    private static HostMonitorSnapshot CreateSnapshot(HostHealthStatus status)
    {
        var now = DateTimeOffset.UtcNow;
        return new HostMonitorSnapshot("host", "Host", "127.0.0.1", status, 0, now, 1, null, now);
    }

    private sealed class RecordingToastNotifier : IToastNotifier
    {
        public int DownCount { get; private set; }

        public int RecoveredCount { get; private set; }

        public void NotifyHostDown(HostMonitorSnapshot snapshot) => DownCount++;

        public void NotifyHostRecovered(HostMonitorSnapshot snapshot) => RecoveredCount++;

        public void NotifyError(string message)
        {
        }
    }

    private sealed class RecordingAlertPresenter : IPersistentAlertPresenter
    {
        public int DownCount { get; private set; }

        public int RecoveredCount { get; private set; }

        public void ShowHostDown(HostMonitorSnapshot snapshot) => DownCount++;

        public void MarkHostRecovered(HostMonitorSnapshot snapshot) => RecoveredCount++;
    }
}
