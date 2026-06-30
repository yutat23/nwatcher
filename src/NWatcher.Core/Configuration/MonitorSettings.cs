using System.Text.Json.Serialization;

namespace NWatcher.Core.Configuration;

public sealed class MonitorSettings
{
    [JsonPropertyName("defaults")]
    public DefaultSettings? Defaults { get; set; }

    [JsonPropertyName("hosts")]
    public List<HostSettings> Hosts { get; set; } = [];
}

public sealed class DefaultSettings
{
    [JsonPropertyName("pingIntervalSeconds")]
    public int PingIntervalSeconds { get; set; } = 30;

    [JsonPropertyName("timeoutMilliseconds")]
    public int TimeoutMilliseconds { get; set; } = 1000;

    [JsonPropertyName("failureThreshold")]
    public int FailureThreshold { get; set; } = 3;

    [JsonPropertyName("autoAddDefaultGateway")]
    public bool AutoAddDefaultGateway { get; set; } = false;

    [JsonPropertyName("notifications")]
    public NotificationSettings Notifications { get; set; } = new();

    [JsonPropertyName("defaultGatewayNotifications")]
    public NotificationSettings DefaultGatewayNotifications { get; set; } = new()
    {
        AlertWindow = true,
    };
}

public sealed class NotificationSettings
{
    [JsonPropertyName("toast")]
    public bool? Toast { get; set; }

    [JsonPropertyName("alertWindow")]
    public bool? AlertWindow { get; set; }

    [JsonPropertyName("recoveryToast")]
    public bool? RecoveryToast { get; set; }
}

public sealed class HostNotificationSettings
{
    [JsonPropertyName("toast")]
    public bool? Toast { get; set; }

    [JsonPropertyName("alertWindow")]
    public bool? AlertWindow { get; set; }

    [JsonPropertyName("recoveryToast")]
    public bool? RecoveryToast { get; set; }
}

public sealed class HostSettings
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("pingIntervalSeconds")]
    public int? PingIntervalSeconds { get; set; }

    [JsonPropertyName("timeoutMilliseconds")]
    public int? TimeoutMilliseconds { get; set; }

    [JsonPropertyName("failureThreshold")]
    public int? FailureThreshold { get; set; }

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("notifications")]
    public HostNotificationSettings? Notifications { get; set; }
}

public sealed record ResolvedNotificationSettings(
    bool Toast,
    bool AlertWindow,
    bool RecoveryToast);

public sealed record ResolvedMonitorSettings(
    int DefaultPingIntervalSeconds,
    int DefaultTimeoutMilliseconds,
    int DefaultFailureThreshold,
    IReadOnlyList<ResolvedHostSettings> Hosts)
{
    public ResolvedNotificationSettings DefaultNotifications { get; init; } = new(true, false, true);

    public ResolvedNotificationSettings DefaultGatewayNotifications { get; init; } = new(true, true, true);
}

public sealed record ResolvedHostSettings(
    string EffectiveId,
    string DisplayName,
    string Address,
    int PingIntervalSeconds,
    int TimeoutMilliseconds,
    int FailureThreshold,
    bool Enabled)
{
    public ResolvedNotificationSettings Notifications { get; init; } = new(true, false, true);
}
