namespace NWatcher.Core.Monitoring;

public sealed record HostMonitorSnapshot(
    string EffectiveId,
    string DisplayName,
    string Address,
    HostHealthStatus Status,
    int ConsecutiveFailures,
    DateTimeOffset? LastSuccessAt,
    long? LastLatencyMs,
    string? LastError,
    DateTimeOffset LastCheckedAt);
