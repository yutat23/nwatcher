using System.Collections.Concurrent;
using NWatcher.Core.Configuration;

namespace NWatcher.Core.Monitoring;

public sealed class PingMonitorService(ResolvedMonitorSettings settings, IPingClient pingClient)
{
    private readonly ConcurrentDictionary<string, HostMonitorSnapshot> _snapshots = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Task> _runningTasks = [];
    private CancellationTokenSource? _cts;

    public event EventHandler<HostStateChangedEventArgs>? HostStateChanged;

    public IReadOnlyCollection<HostMonitorSnapshot> GetSnapshots() => _snapshots.Values.ToList();

    public void Start()
    {
        if (_cts is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();

        foreach (var host in settings.Hosts.Where(h => h.Enabled))
        {
            var worker = new HostMonitorWorker(host, pingClient, (previous, current) =>
            {
                _snapshots[current.EffectiveId] = current;
                HostStateChanged?.Invoke(this, new HostStateChangedEventArgs(previous, current));
            });

            _runningTasks.Add(Task.Run(async () =>
            {
                try
                {
                    await worker.RunAsync(_cts.Token);
                }
                catch (OperationCanceledException)
                {
                }
            }));
        }
    }

    public async Task StopAsync()
    {
        if (_cts is null)
        {
            return;
        }

        _cts.Cancel();
        await Task.WhenAll(_runningTasks);
        _runningTasks.Clear();
        _cts.Dispose();
        _cts = null;
    }
}
