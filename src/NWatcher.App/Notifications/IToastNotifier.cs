using NWatcher.Core.Monitoring;

namespace NWatcher.App.Notifications;

public interface IToastNotifier
{
    void NotifyHostDown(HostMonitorSnapshot snapshot);

    void NotifyHostRecovered(HostMonitorSnapshot snapshot);

    void NotifyError(string message);
}
