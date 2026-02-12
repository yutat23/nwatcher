using System.Net.NetworkInformation;

namespace NWatcher.Core.Monitoring;

public sealed class SystemPingClient : IPingClient
{
    public async Task<PingProbeResult> PingAsync(string address, int timeoutMilliseconds, CancellationToken cancellationToken)
    {
        using var ping = new Ping();

        try
        {
            var reply = await ping.SendPingAsync(address, TimeSpan.FromMilliseconds(timeoutMilliseconds), buffer: null, options: null, cancellationToken);
            if (reply.Status == IPStatus.Success)
            {
                return PingProbeResult.Success(reply.RoundtripTime);
            }

            return PingProbeResult.Failure(reply.Status.ToString());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return PingProbeResult.Failure(ex.Message);
        }
    }
}
