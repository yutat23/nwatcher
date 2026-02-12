namespace NWatcher.Core.Monitoring;

public interface IPingClient
{
    Task<PingProbeResult> PingAsync(string address, int timeoutMilliseconds, CancellationToken cancellationToken);
}
