using NWatcher.Core.Monitoring;

namespace NWatcher.App.Notifications;

public interface IPersistentAlertPresenter
{
    void ShowHostDown(HostMonitorSnapshot snapshot);

    void MarkHostRecovered(HostMonitorSnapshot snapshot);
}
