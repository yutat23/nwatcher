using NWatcher.Core.Configuration;

namespace NWatcher.Core.Tests;

public class SettingsResolverTests
{
    [Fact]
    public void Resolve_UsesAddressAsEffectiveId_WhenIdMissing()
    {
        var settings = new MonitorSettings
        {
            Defaults = new DefaultSettings { PingIntervalSeconds = 30, TimeoutMilliseconds = 1000, FailureThreshold = 3 },
            Hosts =
            [
                new HostSettings { Address = "8.8.8.8", Enabled = true }
            ]
        };

        var resolved = SettingsResolver.Resolve(settings);

        Assert.Single(resolved.Hosts);
        var host = resolved.Hosts[0];
        Assert.Equal("8.8.8.8", host.EffectiveId);
        Assert.Equal("8.8.8.8", host.DisplayName);
    }

    [Fact]
    public void Resolve_AppliesHostOverrides()
    {
        var settings = new MonitorSettings
        {
            Defaults = new DefaultSettings { PingIntervalSeconds = 30, TimeoutMilliseconds = 1000, FailureThreshold = 3 },
            Hosts =
            [
                new HostSettings
                {
                    Id = "dns",
                    DisplayName = "DNS",
                    Address = "8.8.8.8",
                    PingIntervalSeconds = 10,
                    TimeoutMilliseconds = 500,
                    FailureThreshold = 2,
                    Enabled = true,
                }
            ]
        };

        var resolved = SettingsResolver.Resolve(settings);

        var host = resolved.Hosts[0];
        Assert.Equal(10, host.PingIntervalSeconds);
        Assert.Equal(500, host.TimeoutMilliseconds);
        Assert.Equal(2, host.FailureThreshold);
    }

    [Fact]
    public void Resolve_ThrowsOnDuplicateEffectiveId()
    {
        var settings = new MonitorSettings
        {
            Defaults = new DefaultSettings { PingIntervalSeconds = 30, TimeoutMilliseconds = 1000, FailureThreshold = 3 },
            Hosts =
            [
                new HostSettings { Id = "dup", Address = "8.8.8.8" },
                new HostSettings { Id = "dup", Address = "1.1.1.1" },
            ]
        };

        Assert.Throws<SettingsValidationException>(() => SettingsResolver.Resolve(settings));
    }

    [Fact]
    public void Resolve_ThrowsOnInvalidFailureThreshold()
    {
        var settings = new MonitorSettings
        {
            Defaults = new DefaultSettings { PingIntervalSeconds = 30, TimeoutMilliseconds = 1000, FailureThreshold = 0 },
            Hosts =
            [
                new HostSettings { Address = "8.8.8.8" },
            ]
        };

        Assert.Throws<SettingsValidationException>(() => SettingsResolver.Resolve(settings));
    }

    [Fact]
    public void Resolve_ThrowsValidationErrorWhenHostsIsNull()
    {
        var settings = new MonitorSettings
        {
            Defaults = new DefaultSettings(),
            Hosts = null!,
        };

        var exception = Assert.Throws<SettingsValidationException>(() => SettingsResolver.Resolve(settings));

        Assert.Contains("hosts", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_ThrowsValidationErrorWhenHostEntryIsNull()
    {
        var settings = new MonitorSettings
        {
            Defaults = new DefaultSettings(),
            Hosts = [null!],
        };

        var exception = Assert.Throws<SettingsValidationException>(() => SettingsResolver.Resolve(settings));

        Assert.Contains("hosts[0]", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
