using Microsoft.Toolkit.Uwp.Notifications;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.Notifications;

public sealed class ToastNotifier : IToastNotifier
{
    public void NotifyHostDown(HostMonitorSnapshot snapshot)
    {
        var title = "NWatcher: ネットワークに異常が発生しました";
        var message = $"{snapshot.DisplayName} ({snapshot.Address}) 疎通確認失敗";
        ShowToast(title, message);
    }

    public void NotifyError(string message)
    {
        ShowToast("NWatcher Startup Error", message);
    }

    private static void ShowToast(string title, string message)
    {
        try
        {
            new ToastContentBuilder()
                .AddText(title)
                .AddText(message)
                .Show();
        }
        catch
        {
            // Best effort: notification failures must not break monitoring.
        }
    }
}
