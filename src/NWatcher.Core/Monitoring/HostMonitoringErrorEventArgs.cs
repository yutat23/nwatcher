using NWatcher.Core.Configuration;

namespace NWatcher.Core.Monitoring;

public sealed class HostMonitoringErrorEventArgs(ResolvedHostSettings host, Exception exception) : EventArgs
{
    public ResolvedHostSettings Host { get; } = host;

    public Exception Exception { get; } = exception;
}
