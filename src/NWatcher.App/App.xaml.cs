using System.IO;
using System.Windows;
using NWatcher.App.Configuration;
using NWatcher.App.Notifications;
using NWatcher.App.Tray;
using NWatcher.App.ViewModels;
using NWatcher.Core.Configuration;
using NWatcher.Core.Monitoring;

namespace NWatcher.App;

public partial class App : System.Windows.Application
{
    private PingMonitorService? _monitorService;
    private TrayIconController? _trayController;
    private StatusWindow? _statusWindow;
    private StatusWindowViewModel? _statusWindowViewModel;
    private IToastNotifier? _toastNotifier;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _statusWindowViewModel = new StatusWindowViewModel();
        _statusWindow = new StatusWindow
        {
            DataContext = _statusWindowViewModel,
        };

        _trayController = new TrayIconController(
            onOpenStatus: ShowStatusWindow,
            onExit: Shutdown);

        _toastNotifier = new ToastNotifier();

        var settingsPath = Path.Combine(AppContext.BaseDirectory, "nwatcher.settings.json");
        try
        {
            var loader = new SettingsLoader();
            var settings = loader.LoadOrCreateResolved(settingsPath);
            _monitorService = new PingMonitorService(settings, new SystemPingClient());
            _monitorService.HostStateChanged += OnHostStateChanged;
            _monitorService.Start();

            foreach (var host in settings.Hosts.Where(h => h.Enabled))
            {
                _statusWindowViewModel.AddIfMissing(host.EffectiveId, host.DisplayName, host.Address);
            }
        }
        catch (SettingsValidationException ex)
        {
            _statusWindowViewModel.SetGlobalError($"Invalid settings: {ex.Message}");
            _toastNotifier.NotifyError("NWatcher settings are invalid. Open status to review details.");
        }
        catch (Exception ex)
        {
            _statusWindowViewModel.SetGlobalError($"Unexpected startup error: {ex.Message}");
            _toastNotifier.NotifyError("NWatcher failed to start monitoring. Open status to review details.");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_monitorService is not null)
        {
            _monitorService.StopAsync().GetAwaiter().GetResult();
        }

        _trayController?.Dispose();

        base.OnExit(e);
    }

    private void ShowStatusWindow()
    {
        if (_statusWindow is null)
        {
            return;
        }

        if (!_statusWindow.IsVisible)
        {
            _statusWindow.Show();
        }

        _statusWindow.WindowState = WindowState.Normal;
        _statusWindow.Activate();
    }

    private void OnHostStateChanged(object? sender, HostStateChangedEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            _statusWindowViewModel?.Upsert(e.Current);

            if (e.TransitionedToUnhealthy)
            {
                _toastNotifier?.NotifyHostDown(e.Current);
            }
        });
    }
}
