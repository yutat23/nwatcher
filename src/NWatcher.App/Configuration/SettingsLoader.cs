using System.Text.Json;
using System.IO;
using NWatcher.Core.Configuration;

namespace NWatcher.App.Configuration;

public sealed class SettingsLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public ResolvedMonitorSettings LoadOrCreateResolved(string path)
    {
        if (!File.Exists(path))
        {
            var sample = CreateSampleSettings();
            var sampleJson = JsonSerializer.Serialize(sample, JsonOptions);
            File.WriteAllText(path, sampleJson);
            return SettingsResolver.Resolve(sample);
        }

        using var stream = File.OpenRead(path);
        var settings = JsonSerializer.Deserialize<MonitorSettings>(stream, JsonOptions)
            ?? throw new SettingsValidationException("Settings file is empty or invalid JSON.");

        return SettingsResolver.Resolve(settings);
    }

    private static MonitorSettings CreateSampleSettings() => new()
    {
        Defaults = new DefaultSettings
        {
            PingIntervalSeconds = 30,
            TimeoutMilliseconds = 1000,
            FailureThreshold = 3,
        },
        Hosts =
        [
            new HostSettings
            {
                Id = "gateway",
                DisplayName = "Local Gateway",
                Address = "192.168.1.1",
                Enabled = true,
            },
            new HostSettings
            {
                Id = "dns-google",
                DisplayName = "Google DNS",
                Address = "8.8.8.8",
                PingIntervalSeconds = 10,
                FailureThreshold = 2,
                Enabled = true,
            },
        ],
    };
}
