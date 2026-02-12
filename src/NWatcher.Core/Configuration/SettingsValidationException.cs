namespace NWatcher.Core.Configuration;

public sealed class SettingsValidationException(string message) : Exception(message);
