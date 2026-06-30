using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using NWatcher.Core.Monitoring;

namespace NWatcher.App.ViewModels;

public sealed class PersistentAlertItem : INotifyPropertyChanged
{
    private string _status = string.Empty;
    private string _detectedAt = string.Empty;
    private string _recoveredAt = string.Empty;
    private string _lastError = string.Empty;

    public PersistentAlertItem(HostMonitorSnapshot snapshot)
    {
        EffectiveId = snapshot.EffectiveId;
        DisplayName = snapshot.DisplayName;
        Address = snapshot.Address;
        MarkDown(snapshot);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string EffectiveId { get; }

    public string DisplayName { get; }

    public string Address { get; }

    public string Status
    {
        get => _status;
        private set => SetField(ref _status, value);
    }

    public string DetectedAt
    {
        get => _detectedAt;
        private set => SetField(ref _detectedAt, value);
    }

    public string RecoveredAt
    {
        get => _recoveredAt;
        private set => SetField(ref _recoveredAt, value);
    }

    public string LastError
    {
        get => _lastError;
        private set => SetField(ref _lastError, value);
    }

    public void MarkDown(HostMonitorSnapshot snapshot)
    {
        Status = "障害中";
        DetectedAt = FormatTimestamp(snapshot.LastCheckedAt);
        RecoveredAt = "-";
        LastError = snapshot.LastError ?? "疎通確認失敗";
    }

    public void MarkRecovered(HostMonitorSnapshot snapshot)
    {
        Status = "復旧済み";
        RecoveredAt = FormatTimestamp(snapshot.LastCheckedAt);
        LastError = "-";
    }

    private static string FormatTimestamp(DateTimeOffset timestamp) =>
        timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture);

    private void SetField(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (field == value)
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
