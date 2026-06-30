using System.Text.Json;
using System.IO;
using NWatcher.Core.Configuration;
using NWatcher.Core.Network;

namespace NWatcher.App.Configuration;

public sealed class SettingsLoader
{
    private readonly IDefaultGatewayProvider _defaultGatewayProvider;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public SettingsLoader(IDefaultGatewayProvider? defaultGatewayProvider = null)
    {
        _defaultGatewayProvider = defaultGatewayProvider ?? new SystemDefaultGatewayProvider();
    }

    public ResolvedMonitorSettings LoadOrCreateResolved(string path, string? templatePath = null)
    {
        MonitorSettings settings;

        if (!File.Exists(path))
        {
            settings = LoadTemplateOrCreateSample(templatePath);
            SaveSettings(path, settings);
        }
        else
        {
            using var stream = File.OpenRead(path);
            try
            {
                settings = JsonSerializer.Deserialize<MonitorSettings>(stream, JsonOptions)
                    ?? throw new SettingsValidationException("Settings file is empty or invalid JSON.");
            }
            catch (JsonException ex)
            {
                throw new SettingsValidationException("Settings file contains invalid JSON.", ex);
            }
        }

        var resolved = SettingsResolver.Resolve(settings);
        if (settings.Defaults?.AutoAddDefaultGateway != true)
        {
            return resolved;
        }

        var gateway = _defaultGatewayProvider.GetDefaultGateway();
        if (gateway is null || resolved.Hosts.Any(host =>
                host.Address.Equals(gateway.IpAddress, StringComparison.OrdinalIgnoreCase)))
        {
            return resolved;
        }

        var effectiveId = CreateUniqueGatewayId(resolved.Hosts);
        var gatewayHost = new ResolvedHostSettings(
            effectiveId,
            $"デフォルトゲートウェイ ({gateway.InterfaceName})",
            gateway.IpAddress,
            resolved.DefaultPingIntervalSeconds,
            resolved.DefaultTimeoutMilliseconds,
            resolved.DefaultFailureThreshold,
            true)
        {
            Notifications = resolved.DefaultGatewayNotifications,
        };

        return resolved with { Hosts = [.. resolved.Hosts, gatewayHost] };
    }

    public static void SaveSettings(string path, MonitorSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(settings);

        var json = JsonSerializer.Serialize(settings, JsonOptions);
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, path, true);
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private static MonitorSettings LoadTemplateOrCreateSample(string? templatePath)
    {
        if (string.IsNullOrWhiteSpace(templatePath) || !File.Exists(templatePath))
        {
            return CreateSampleSettings();
        }

        try
        {
            using var stream = File.OpenRead(templatePath);
            var settings = JsonSerializer.Deserialize<MonitorSettings>(stream, JsonOptions)
                ?? throw new SettingsValidationException("Settings template is empty or invalid JSON.");
            RemoveLegacyGeneratedGateways(settings);
            return settings;
        }
        catch (JsonException ex)
        {
            throw new SettingsValidationException("Settings template contains invalid JSON.", ex);
        }
    }

    private static void RemoveLegacyGeneratedGateways(MonitorSettings settings)
    {
        settings.Hosts?.RemoveAll(host =>
            host is not null &&
            host.Id?.StartsWith("auto-gateway", StringComparison.OrdinalIgnoreCase) == true &&
            host.DisplayName?.StartsWith("デフォルトゲートウェイ", StringComparison.Ordinal) == true);
    }

    private static string CreateUniqueGatewayId(IReadOnlyList<ResolvedHostSettings> hosts)
    {
        const string baseId = "auto-gateway";
        var ids = hosts.Select(host => host.EffectiveId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!ids.Contains(baseId))
        {
            return baseId;
        }

        var suffix = 2;
        while (ids.Contains($"{baseId}-{suffix}"))
        {
            suffix++;
        }

        return $"{baseId}-{suffix}";
    }

    private static MonitorSettings CreateSampleSettings() => new()
    {
        Defaults = new DefaultSettings
        {
            PingIntervalSeconds = 30,
            TimeoutMilliseconds = 1000,
            FailureThreshold = 3,
            AutoAddDefaultGateway = true,
            Notifications = new NotificationSettings
            {
                Toast = true,
                AlertWindow = false,
                RecoveryToast = true,
            },
            DefaultGatewayNotifications = new NotificationSettings
            {
                Toast = true,
                AlertWindow = true,
                RecoveryToast = true,
            },
        },
        Hosts =
        [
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
