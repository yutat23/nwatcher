using System.Text.Json;
using System.IO;
using NWatcher.Core.Configuration;
using NWatcher.Core.Network;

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
        MonitorSettings settings;

        if (!File.Exists(path))
        {
            settings = CreateSampleSettings();
            var sampleJson = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(path, sampleJson);
        }
        else
        {
            using var stream = File.OpenRead(path);
            settings = JsonSerializer.Deserialize<MonitorSettings>(stream, JsonOptions)
                ?? throw new SettingsValidationException("Settings file is empty or invalid JSON.");
        }

        // デフォルトゲートウェイの自動追加処理
        if (settings.Defaults?.AutoAddDefaultGateway == true)
        {
            var gateways = NetworkGatewayHelper.GetAllGatewayAddresses();
            var hasChanges = false;

            foreach (var gateway in gateways)
            {
                // 既存のHostsに同じIPアドレスが存在するか確認
                var exists = settings.Hosts.Any(h => 
                    !string.IsNullOrWhiteSpace(h.Address) && 
                    h.Address.Trim().Equals(gateway.IpAddress, StringComparison.OrdinalIgnoreCase));

                if (!exists)
                {
                    // ゲートウェイを追加
                    // IDは一意になるように、インターフェース名を含める
                    var gatewayId = gateways.Count > 1 
                        ? $"auto-gateway-{gateway.InterfaceName.Replace(" ", "-").ToLowerInvariant()}"
                        : "auto-gateway";
                    
                    var displayName = gateways.Count > 1
                        ? $"デフォルトゲートウェイ ({gateway.InterfaceName})"
                        : "デフォルトゲートウェイ";

                    settings.Hosts.Add(new HostSettings
                    {
                        Id = gatewayId,
                        DisplayName = displayName,
                        Address = gateway.IpAddress,
                        Enabled = true,
                    });

                    hasChanges = true;
                }
            }

            // 変更があった場合、設定ファイルに保存
            if (hasChanges)
            {
                SaveSettings(path, settings);
            }
        }

        return SettingsResolver.Resolve(settings);
    }

    public void SaveSettings(string path, MonitorSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(path, json);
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
