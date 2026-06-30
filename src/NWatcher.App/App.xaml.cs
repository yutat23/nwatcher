using System.IO;
using System.Windows;
using NWatcher.App.Configuration;
using NWatcher.App.Diagnostics;
using NWatcher.App.Notifications;
using NWatcher.App.Tray;
using NWatcher.App.ViewModels;
using NWatcher.Core.Configuration;
using NWatcher.Core.Monitoring;

namespace NWatcher.App;

public partial class App : System.Windows.Application, IDisposable
{
    private PingMonitorService? _monitorService;
    private TrayIconController? _trayController;
    private StatusWindow? _statusWindow;
    private StatusWindowViewModel? _statusWindowViewModel;
    private ToastNotifier? _toastNotifier;
    private PersistentAlertPresenter? _persistentAlertPresenter;
    private NotificationCoordinator? _notificationCoordinator;
    private Dictionary<string, ResolvedNotificationSettings> _notificationSettingsByHostId =
        new Dictionary<string, ResolvedNotificationSettings>(StringComparer.OrdinalIgnoreCase);
    private AppLogger? _logger;
    private bool _isShuttingDown;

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
            onExit: RequestShutdown);

        _toastNotifier = new ToastNotifier();

        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NWatcher");
        var settingsPath = Path.Combine(dataDirectory, "nwatcher.settings.json");
        var settingsTemplatePath = Path.Combine(AppContext.BaseDirectory, "nwatcher.settings.json");
        Directory.CreateDirectory(dataDirectory);
        _logger = new AppLogger(Path.Combine(dataDirectory, "nwatcher.log"));

        try
        {
            var loader = new SettingsLoader();
            var settings = loader.LoadOrCreateResolved(settingsPath, settingsTemplatePath);
            _persistentAlertPresenter = new PersistentAlertPresenter(ShowStatusWindow);
            _notificationCoordinator = new NotificationCoordinator(_toastNotifier, _persistentAlertPresenter);
            _notificationSettingsByHostId = settings.Hosts.ToDictionary(
                host => host.EffectiveId,
                host => host.Notifications,
                StringComparer.OrdinalIgnoreCase);
            _monitorService = new PingMonitorService(settings, new SystemPingClient());
            _monitorService.HostStateChanged += OnHostStateChanged;
            _monitorService.MonitoringError += OnMonitoringError;
            _monitorService.Start();
            _logger.Info($"Monitoring started for {settings.Hosts.Count(host => host.Enabled)} host(s).");

            foreach (var host in settings.Hosts.Where(h => h.Enabled))
            {
                _statusWindowViewModel.AddIfMissing(host.EffectiveId, host.DisplayName, host.Address);
            }
        }
        catch (SettingsValidationException ex)
        {
            _statusWindowViewModel.SetGlobalError($"Invalid settings: {ex.Message}");
            _toastNotifier.NotifyError("NWatcher settings are invalid. Open status to review details.");
            _logger.Error("Settings validation failed.", ex);
            ShowStatusWindow();
        }
        catch (Exception ex)
        {
            _statusWindowViewModel.SetGlobalError($"Unexpected startup error: {ex.Message}");
            _toastNotifier.NotifyError("NWatcher failed to start monitoring. Open status to review details.");
            _logger.Error("Monitoring startup failed.", ex);
            ShowStatusWindow();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_monitorService is not null)
        {
            _monitorService.HostStateChanged -= OnHostStateChanged;
            _monitorService.MonitoringError -= OnMonitoringError;
        }

        Dispose();
        _logger?.Info("Application exited.");
        base.OnExit(e);
    }

    public void Dispose()
    {
        _trayController?.Dispose();
        _trayController = null;
        _persistentAlertPresenter?.Dispose();
        _persistentAlertPresenter = null;
        GC.SuppressFinalize(this);
    }

    private async void RequestShutdown()
    {
        if (_isShuttingDown)
        {
            return;
        }

        _isShuttingDown = true;
        try
        {
            if (_monitorService is not null)
            {
                _monitorService.HostStateChanged -= OnHostStateChanged;
                _monitorService.MonitoringError -= OnMonitoringError;
                await _monitorService.DisposeAsync();
            }
        }
        catch (Exception ex)
        {
            _logger?.Error("Monitoring shutdown failed.", ex);
        }
        finally
        {
            await Dispatcher.InvokeAsync(Shutdown);
        }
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
        if (_isShuttingDown || Dispatcher.HasShutdownStarted)
        {
            return;
        }

        _ = Dispatcher.InvokeAsync(() =>
        {
            if (_isShuttingDown)
            {
                return;
            }

            _statusWindowViewModel?.Upsert(e.Current);

            if (_notificationSettingsByHostId.TryGetValue(e.Current.EffectiveId, out var settings))
            {
                _notificationCoordinator?.HandleStateChanged(e, settings);
            }
        });
    }

    private void OnMonitoringError(object? sender, HostMonitoringErrorEventArgs e)
    {
        var message = $"Monitoring error for {e.Host.DisplayName}: {e.Exception.Message}";
        _logger?.Error(message, e.Exception);

        if (_isShuttingDown || Dispatcher.HasShutdownStarted)
        {
            return;
        }

        _ = Dispatcher.InvokeAsync(() => _statusWindowViewModel?.SetGlobalError(message));
    }
}
