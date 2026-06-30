namespace NWatcher.Core.Configuration;

public static class SettingsResolver
{
    public static ResolvedMonitorSettings Resolve(MonitorSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var defaults = settings.Defaults ?? throw new SettingsValidationException("defaults is required.");

        ValidatePositive(defaults.PingIntervalSeconds, "defaults.pingIntervalSeconds");
        ValidatePositive(defaults.TimeoutMilliseconds, "defaults.timeoutMilliseconds");
        ValidatePositive(defaults.FailureThreshold, "defaults.failureThreshold");

        var defaultNotifications = ResolveNotifications(
            defaults.Notifications,
            new ResolvedNotificationSettings(true, false, true));
        var defaultGatewayNotifications = ResolveNotifications(
            defaults.DefaultGatewayNotifications,
            new ResolvedNotificationSettings(true, true, true));

        if (settings.Hosts is null)
        {
            throw new SettingsValidationException("hosts is required.");
        }

        var resolvedHosts = new List<ResolvedHostSettings>(settings.Hosts.Count);
        var effectiveIdSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < settings.Hosts.Count; i++)
        {
            var host = settings.Hosts[i];
            var path = $"hosts[{i}]";

            if (host is null)
            {
                throw new SettingsValidationException($"{path} must not be null.");
            }

            if (string.IsNullOrWhiteSpace(host.Address))
            {
                throw new SettingsValidationException($"{path}.address is required.");
            }

            var address = host.Address.Trim();
            var effectiveId = string.IsNullOrWhiteSpace(host.Id) ? address : host.Id.Trim();
            var displayName = string.IsNullOrWhiteSpace(host.DisplayName) ? address : host.DisplayName.Trim();

            if (!effectiveIdSet.Add(effectiveId))
            {
                throw new SettingsValidationException($"Duplicate effective host id detected: {effectiveId}");
            }

            var pingIntervalSeconds = host.PingIntervalSeconds ?? defaults.PingIntervalSeconds;
            var timeoutMilliseconds = host.TimeoutMilliseconds ?? defaults.TimeoutMilliseconds;
            var failureThreshold = host.FailureThreshold ?? defaults.FailureThreshold;
            var notifications = ResolveNotifications(host.Notifications, defaultNotifications);

            ValidatePositive(pingIntervalSeconds, $"{path}.pingIntervalSeconds");
            ValidatePositive(timeoutMilliseconds, $"{path}.timeoutMilliseconds");
            ValidatePositive(failureThreshold, $"{path}.failureThreshold");

            resolvedHosts.Add(new ResolvedHostSettings(
                effectiveId,
                displayName,
                address,
                pingIntervalSeconds,
                timeoutMilliseconds,
                failureThreshold,
                host.Enabled)
            {
                Notifications = notifications,
            });
        }

        return new ResolvedMonitorSettings(
            defaults.PingIntervalSeconds,
            defaults.TimeoutMilliseconds,
            defaults.FailureThreshold,
            resolvedHosts)
        {
            DefaultNotifications = defaultNotifications,
            DefaultGatewayNotifications = defaultGatewayNotifications,
        };
    }

    private static ResolvedNotificationSettings ResolveNotifications(
        NotificationSettings? settings,
        ResolvedNotificationSettings fallback) =>
        settings is null
            ? fallback
            : new ResolvedNotificationSettings(
                settings.Toast ?? fallback.Toast,
                settings.AlertWindow ?? fallback.AlertWindow,
                settings.RecoveryToast ?? fallback.RecoveryToast);

    private static ResolvedNotificationSettings ResolveNotifications(
        HostNotificationSettings? settings,
        ResolvedNotificationSettings fallback) =>
        settings is null
            ? fallback
            : new ResolvedNotificationSettings(
                settings.Toast ?? fallback.Toast,
                settings.AlertWindow ?? fallback.AlertWindow,
                settings.RecoveryToast ?? fallback.RecoveryToast);

    private static void ValidatePositive(int value, string path)
    {
        if (value < 1)
        {
            throw new SettingsValidationException($"{path} must be greater than 0.");
        }
    }
}
