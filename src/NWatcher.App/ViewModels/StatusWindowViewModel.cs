using System.Collections.ObjectModel;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.ViewModels;

public sealed class StatusWindowViewModel
{
    private readonly Dictionary<string, HostStatusItem> _hostById = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<HostStatusItem> Hosts { get; } = [];

    public string GlobalError { get; private set; } = string.Empty;

    public void AddIfMissing(string effectiveId, string displayName, string address)
    {
        if (_hostById.ContainsKey(effectiveId))
        {
            return;
        }

        var item = new HostStatusItem(effectiveId, displayName, address);
        _hostById[effectiveId] = item;
        Hosts.Add(item);
    }

    public void Upsert(HostMonitorSnapshot snapshot)
    {
        if (!_hostById.TryGetValue(snapshot.EffectiveId, out var item))
        {
            item = new HostStatusItem(snapshot.EffectiveId, snapshot.DisplayName, snapshot.Address);
            _hostById[snapshot.EffectiveId] = item;
            Hosts.Add(item);
        }

        item.Apply(snapshot);
    }

    public void SetGlobalError(string error)
    {
        GlobalError = error;
    }
}
