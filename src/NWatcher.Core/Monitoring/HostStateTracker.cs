using NWatcher.Core.Configuration;

namespace NWatcher.Core.Monitoring;

public sealed class HostStateTracker(ResolvedHostSettings host)
{
    private int _consecutiveFailures;
    private DateTimeOffset? _lastSuccessAt;
    private long? _lastLatencyMs;
    private HostHealthStatus _status = HostHealthStatus.Unknown;

    public HostMonitorSnapshot ApplyProbe(PingProbeResult result, DateTimeOffset observedAt)
    {
        if (result.IsSuccess)
        {
            _consecutiveFailures = 0;
            _status = HostHealthStatus.Healthy;
            _lastSuccessAt = observedAt;
            _lastLatencyMs = result.RoundtripTimeMs;
        }
        else
        {
            _consecutiveFailures++;
            _status = _consecutiveFailures >= host.FailureThreshold
                ? HostHealthStatus.Unhealthy
                : HostHealthStatus.Healthy;
        }

        return new HostMonitorSnapshot(
            host.EffectiveId,
            host.DisplayName,
            host.Address,
            _status,
            _consecutiveFailures,
            _lastSuccessAt,
            _lastLatencyMs,
            result.IsSuccess ? null : result.ErrorMessage,
            observedAt);
    }
}
