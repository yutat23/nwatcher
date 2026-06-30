using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.ViewModels;

public sealed class HostStatusItem : INotifyPropertyChanged
{
    public string EffectiveId { get; private set; }
    public string DisplayName { get; private set; }
    public string Address { get; private set; }
    public string Status { get; private set; }
    public int ConsecutiveFailures { get; private set; }
    public string LastSuccessAt { get; private set; }
    public string LastLatencyMs { get; private set; }
    public string LastError { get; private set; }
    public string LastCheckedAt { get; private set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public HostStatusItem(string effectiveId, string displayName, string address)
    {
        EffectiveId = effectiveId;
        DisplayName = displayName;
        Address = address;
        Status = HostHealthStatus.Unknown.ToString();
        LastSuccessAt = "-";
        LastLatencyMs = "-";
        LastError = "-";
        LastCheckedAt = "-";
    }

    public void Apply(HostMonitorSnapshot snapshot)
    {
        EffectiveId = snapshot.EffectiveId;
        DisplayName = snapshot.DisplayName;
        Address = snapshot.Address;
        Status = snapshot.Status.ToString();
        ConsecutiveFailures = snapshot.ConsecutiveFailures;
        LastSuccessAt = snapshot.LastSuccessAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture) ?? "-";
        LastLatencyMs = snapshot.LastLatencyMs?.ToString(CultureInfo.CurrentCulture) ?? "-";
        LastError = snapshot.LastError ?? "-";
        LastCheckedAt = snapshot.LastCheckedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture);

        NotifyAll();
    }

    private void NotifyAll()
    {
        OnPropertyChanged(nameof(EffectiveId));
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(Address));
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(ConsecutiveFailures));
        OnPropertyChanged(nameof(LastSuccessAt));
        OnPropertyChanged(nameof(LastLatencyMs));
        OnPropertyChanged(nameof(LastError));
        OnPropertyChanged(nameof(LastCheckedAt));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
