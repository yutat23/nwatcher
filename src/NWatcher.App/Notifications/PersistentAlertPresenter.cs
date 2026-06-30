using NWatcher.App.ViewModels;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.Notifications;

public sealed class PersistentAlertPresenter : IPersistentAlertPresenter, IDisposable
{
    private readonly Dictionary<string, PersistentAlertItem> _alertByHostId =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly PersistentAlertWindowViewModel _viewModel = new();
    private readonly PersistentAlertWindow _window;

    public PersistentAlertPresenter(Action openStatus)
    {
        ArgumentNullException.ThrowIfNull(openStatus);

        _window = new PersistentAlertWindow
        {
            DataContext = _viewModel,
        };
        _window.AcknowledgeAllRequested += (_, _) => ClearAlerts();
        _window.OpenStatusRequested += (_, _) => openStatus();
    }

    public void ShowHostDown(HostMonitorSnapshot snapshot)
    {
        if (_alertByHostId.TryGetValue(snapshot.EffectiveId, out var item))
        {
            item.MarkDown(snapshot);
        }
        else
        {
            item = new PersistentAlertItem(snapshot);
            _alertByHostId.Add(snapshot.EffectiveId, item);
            _viewModel.Alerts.Add(item);
        }

        if (!_window.IsVisible)
        {
            _window.Show();
        }

        _window.WindowState = System.Windows.WindowState.Normal;
        _window.Activate();
    }

    public void MarkHostRecovered(HostMonitorSnapshot snapshot)
    {
        if (_alertByHostId.TryGetValue(snapshot.EffectiveId, out var item))
        {
            item.MarkRecovered(snapshot);
        }
    }

    public void Dispose()
    {
        _window.CloseForShutdown();
        GC.SuppressFinalize(this);
    }

    private void ClearAlerts()
    {
        _alertByHostId.Clear();
        _viewModel.Alerts.Clear();
    }
}
