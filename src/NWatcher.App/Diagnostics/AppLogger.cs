using System.IO;

namespace NWatcher.App.Diagnostics;

public sealed class AppLogger(string path)
{
    private readonly object _sync = new();

    public void Info(string message) => Write("INFO", message);

    public void Error(string message, Exception? exception = null)
    {
        var detail = exception is null ? message : $"{message}{Environment.NewLine}{exception}";
        Write("ERROR", detail);
    }

    private void Write(string level, string message)
    {
        try
        {
            var line = $"{DateTimeOffset.UtcNow:O} [{level}] {message}{Environment.NewLine}";
            lock (_sync)
            {
                File.AppendAllText(path, line);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
