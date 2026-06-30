namespace NWatcher.Core.Monitoring;

public sealed class HostStateChangedEventArgs(HostMonitorSnapshot? previous, HostMonitorSnapshot current) : EventArgs
{
    public HostMonitorSnapshot? Previous { get; } = previous;

    public HostMonitorSnapshot Current { get; } = current;

    public bool TransitionedToUnhealthy =>
        Current.Status == HostHealthStatus.Unhealthy && Previous?.Status != HostHealthStatus.Unhealthy;

    public bool TransitionedToHealthy =>
        Current.Status == HostHealthStatus.Healthy && Previous?.Status == HostHealthStatus.Unhealthy;
}
