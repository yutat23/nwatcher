namespace NWatcher.Core.Monitoring;

public sealed record PingProbeResult(bool IsSuccess, long? RoundtripTimeMs, string? ErrorMessage)
{
    public static PingProbeResult Success(long roundtripTimeMs) => new(true, roundtripTimeMs, null);

    public static PingProbeResult Failure(string errorMessage) => new(false, null, errorMessage);
}
