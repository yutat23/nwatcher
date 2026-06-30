using System.Collections.Concurrent;
using NWatcher.Core.Configuration;

namespace NWatcher.Core.Monitoring;

public sealed class PingMonitorService(
    ResolvedMonitorSettings settings,
    IPingClient pingClient,
    TimeProvider? timeProvider = null) : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, HostMonitorSnapshot> _snapshots = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Task> _runningTasks = [];
    private readonly object _lifecycleSync = new();
    private CancellationTokenSource? _cts;
    private Task? _stopTask;

    public event EventHandler<HostStateChangedEventArgs>? HostStateChanged;

    public event EventHandler<HostMonitoringErrorEventArgs>? MonitoringError;

    public IReadOnlyCollection<HostMonitorSnapshot> GetSnapshots() => _snapshots.Values.ToList();

    public void Start()
    {
        lock (_lifecycleSync)
        {
            if (_cts is not null || _stopTask is { IsCompleted: false })
            {
                return;
            }

            _cts = new CancellationTokenSource();
            var cancellationToken = _cts.Token;

            foreach (var host in settings.Hosts.Where(h => h.Enabled))
            {
                var worker = new HostMonitorWorker(host, pingClient, (previous, current) =>
                {
                    _snapshots[current.EffectiveId] = current;
                    try
                    {
                        HostStateChanged?.Invoke(this, new HostStateChangedEventArgs(previous, current));
                    }
                    catch (Exception ex)
                    {
                        RaiseMonitoringError(host, ex);
                    }
                }, timeProvider);

                _runningTasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await worker.RunAsync(cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                    }
                    catch (Exception ex)
                    {
                        RaiseMonitoringError(host, ex);
                    }
                }));
            }
        }
    }

    public Task StopAsync()
    {
        lock (_lifecycleSync)
        {
            if (_cts is null)
            {
                return _stopTask ?? Task.CompletedTask;
            }

            var cancellationTokenSource = _cts;
            var runningTasks = _runningTasks.ToArray();
            _cts = null;
            _runningTasks.Clear();
            _stopTask = StopCoreAsync(cancellationTokenSource, runningTasks);
            return _stopTask;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        GC.SuppressFinalize(this);
    }

    private static async Task StopCoreAsync(
        CancellationTokenSource cancellationTokenSource,
        IReadOnlyCollection<Task> runningTasks)
    {
        cancellationTokenSource.Cancel();
        try
        {
            await Task.WhenAll(runningTasks);
        }
        finally
        {
            cancellationTokenSource.Dispose();
        }
    }

    private void RaiseMonitoringError(ResolvedHostSettings host, Exception exception)
    {
        try
        {
            MonitoringError?.Invoke(this, new HostMonitoringErrorEventArgs(host, exception));
        }
        catch
        {
            // Error observers must not terminate monitoring workers.
        }
    }
}
