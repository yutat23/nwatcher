using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.ViewModels;

public sealed class StatusWindowViewModel : INotifyPropertyChanged
{
    private readonly Dictionary<string, HostStatusItem> _hostById = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<HostStatusItem> Hosts { get; } = [];

    private string _globalError = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string GlobalError
    {
        get => _globalError;
        private set
        {
            if (_globalError == value)
            {
                return;
            }

            _globalError = value;
            OnPropertyChanged();
        }
    }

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

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
