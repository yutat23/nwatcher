using System.Collections.ObjectModel;

namespace NWatcher.App.ViewModels;

public sealed class PersistentAlertWindowViewModel
{
    public ObservableCollection<PersistentAlertItem> Alerts { get; } = [];
}
