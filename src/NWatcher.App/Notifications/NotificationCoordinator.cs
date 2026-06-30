using NWatcher.Core.Configuration;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.Notifications;

public sealed class NotificationCoordinator(
    IToastNotifier toastNotifier,
    IPersistentAlertPresenter persistentAlertPresenter)
{
    public void HandleStateChanged(
        HostStateChangedEventArgs stateChanged,
        ResolvedNotificationSettings settings)
    {
        if (stateChanged.TransitionedToUnhealthy)
        {
            if (settings.Toast)
            {
                toastNotifier.NotifyHostDown(stateChanged.Current);
            }

            if (settings.AlertWindow)
            {
                persistentAlertPresenter.ShowHostDown(stateChanged.Current);
            }
        }
        else if (stateChanged.TransitionedToHealthy)
        {
            if (settings.RecoveryToast)
            {
                toastNotifier.NotifyHostRecovered(stateChanged.Current);
            }

            if (settings.AlertWindow)
            {
                persistentAlertPresenter.MarkHostRecovered(stateChanged.Current);
            }
        }
    }
}
