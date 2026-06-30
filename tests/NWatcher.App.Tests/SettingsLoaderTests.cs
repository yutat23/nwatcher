using System.Text.Json;
using NWatcher.App.Configuration;
using NWatcher.Core.Configuration;
using NWatcher.Core.Network;

namespace NWatcher.App.Tests;

public sealed class SettingsLoaderTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "NWatcher.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public void LoadOrCreateResolved_AddsGatewayWithoutPersistingIt()
    {
        var path = CreateSettings(
            autoAddDefaultGateway: true,
            hosts: []);
        var loader = new SettingsLoader(new StubGatewayProvider());
        var before = File.ReadAllText(path);

        var resolved = loader.LoadOrCreateResolved(path);
        var after = File.ReadAllText(path);

        var gateway = Assert.Single(resolved.Hosts);
        Assert.Equal("192.168.2.1", gateway.Address);
        Assert.Equal("auto-gateway", gateway.EffectiveId);
        Assert.True(gateway.Notifications.Toast);
        Assert.True(gateway.Notifications.AlertWindow);
        Assert.True(gateway.Notifications.RecoveryToast);
        Assert.Equal(before, after);
    }

    [Fact]
    public void LoadOrCreateResolved_GeneratesNonConflictingGatewayId()
    {
        var path = CreateSettings(
            autoAddDefaultGateway: true,
            hosts:
            [
                new HostSettings
                {
                    Id = "auto-gateway",
                    Address = "8.8.8.8",
                },
            ]);
        var loader = new SettingsLoader(new StubGatewayProvider());

        var resolved = loader.LoadOrCreateResolved(path);

        Assert.Contains(resolved.Hosts, host => host.EffectiveId == "auto-gateway-2");
    }

    [Fact]
    public void LoadOrCreateResolved_DoesNotDuplicateConfiguredGatewayAddress()
    {
        var path = CreateSettings(
            autoAddDefaultGateway: true,
            hosts:
            [
                new HostSettings
                {
                    Id = "router",
                    Address = "192.168.2.1",
                },
            ]);
        var loader = new SettingsLoader(new StubGatewayProvider());

        var resolved = loader.LoadOrCreateResolved(path);

        var host = Assert.Single(resolved.Hosts);
        Assert.Equal("router", host.EffectiveId);
    }

    [Fact]
    public void LoadOrCreateResolved_CreatesUserSettingsFromTemplate()
    {
        Directory.CreateDirectory(_directory);
        var templatePath = CreateSettings(
            autoAddDefaultGateway: false,
            hosts:
            [
                new HostSettings
                {
                    Id = "template-host",
                    Address = "1.1.1.1",
                },
                new HostSettings
                {
                    Id = "auto-gateway-old-interface",
                    DisplayName = "デフォルトゲートウェイ (Old Interface)",
                    Address = "192.168.1.1",
                },
            ]);
        var userPath = Path.Combine(_directory, "user", "settings.json");
        var loader = new SettingsLoader(new StubGatewayProvider());

        var resolved = loader.LoadOrCreateResolved(userPath, templatePath);

        Assert.True(File.Exists(userPath));
        Assert.Equal("template-host", Assert.Single(resolved.Hosts).EffectiveId);
        Assert.DoesNotContain("192.168.1.1", File.ReadAllText(userPath), StringComparison.Ordinal);
    }

    [Fact]
    public void LoadOrCreateResolved_WrapsMalformedJsonAsValidationError()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        File.WriteAllText(path, "{ invalid json");
        var loader = new SettingsLoader(new StubGatewayProvider());

        var exception = Assert.Throws<SettingsValidationException>(() => loader.LoadOrCreateResolved(path));

        Assert.IsType<JsonException>(exception.InnerException);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string CreateSettings(bool autoAddDefaultGateway, List<HostSettings> hosts)
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        var settings = new MonitorSettings
        {
            Defaults = new DefaultSettings
            {
                PingIntervalSeconds = 30,
                TimeoutMilliseconds = 1000,
                FailureThreshold = 3,
                AutoAddDefaultGateway = autoAddDefaultGateway,
            },
            Hosts = hosts,
        };
        SettingsLoader.SaveSettings(path, settings);
        return path;
    }

    private sealed class StubGatewayProvider : IDefaultGatewayProvider
    {
        public GatewayInfo GetDefaultGateway() =>
            new("192.168.2.1", "Ethernet", "interface-id", 16, 35);
    }
}
