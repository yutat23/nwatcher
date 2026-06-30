using NWatcher.Core.Configuration;
using NWatcher.Core.Monitoring;

namespace NWatcher.Core.Tests;

public class PingMonitorServiceTests
{
    [Fact]
    public async Task SubscriberException_IsReportedWithoutFaultingWorker()
    {
        var host = new ResolvedHostSettings("host", "Host", "127.0.0.1", 60, 1000, 1, true);
        var settings = new ResolvedMonitorSettings(60, 1000, 1, [host]);
        var errorSource = new TaskCompletionSource<HostMonitoringErrorEventArgs>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var service = new PingMonitorService(settings, new SuccessfulPingClient());
        service.HostStateChanged += (_, _) => throw new InvalidOperationException("observer failed");
        service.MonitoringError += (_, args) => errorSource.TrySetResult(args);

        service.Start();
        var error = await errorSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync();

        Assert.Equal("host", error.Host.EffectiveId);
        Assert.Equal("observer failed", error.Exception.Message);
        Assert.Single(service.GetSnapshots());
    }

    [Fact]
    public async Task StopAsync_IsSafeWhenCalledConcurrently()
    {
        var host = new ResolvedHostSettings("host", "Host", "127.0.0.1", 60, 1000, 1, true);
        var settings = new ResolvedMonitorSettings(60, 1000, 1, [host]);
        var service = new PingMonitorService(settings, new SuccessfulPingClient());
        service.Start();

        await Task.WhenAll(service.StopAsync(), service.StopAsync());

        await service.StopAsync();
    }

    private sealed class SuccessfulPingClient : IPingClient
    {
        public Task<PingProbeResult> PingAsync(
            string address,
            int timeoutMilliseconds,
            CancellationToken cancellationToken) =>
            Task.FromResult(PingProbeResult.Success(1));
    }
}
