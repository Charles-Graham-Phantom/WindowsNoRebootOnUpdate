using System.Diagnostics;

namespace NoRebootWorker.Services;

public class EventLogger : IEventLogger
{
    private const string _EventSourceName = "NoRebootWatchdog";
    private const string _EventLogName = "WindowsNoRebootOnUpdate";
    private readonly string _LogPath;

    public EventLogger()
    {
        _LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "WindowsNoRebootOnUpdate",
            "ServiceLogs");

        EnsureLogDirectoryExists();
        EnsureEventSourceExists();
    }

    private void EnsureLogDirectoryExists()
    {
        try
        {
            if (!Directory.Exists(_LogPath))
            {
                Directory.CreateDirectory(_LogPath);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to create log directory: {ex.Message}");
        }
    }

    private void EnsureEventSourceExists()
    {
        try
        {
            if (!EventLog.SourceExists(_EventSourceName))
            {
                EventLog.CreateEventSource(_EventSourceName, _EventLogName);
                LogToFile("Custom Event Log source registered");
            }
        }
        catch (Exception ex)
        {
            LogToFile($"Could not register Event Source: {ex.Message}");
        }
    }

    public void LogInformation(string message)
    {
        LogEvent(message, EventLogEntryType.Information);
    }

    public void LogWarning(string message)
    {
        LogEvent(message, EventLogEntryType.Warning);
    }

    public void LogError(string message)
    {
        LogEvent(message, EventLogEntryType.Error);
    }

    private void LogEvent(string message, EventLogEntryType entryType)
    {
        LogToFile($"[{entryType}] {message}");

        try
        {
            EventLog.WriteEntry(_EventSourceName, message, entryType);
        }
        catch (Exception ex)
        {
            LogToFile($"Failed to write to Event Log: {ex.Message}");
        }
    }

    private void LogToFile(string message)
    {
        try
        {
            string logFile = Path.Combine(_LogPath, $"service_{DateTime.Now:yyyy-MM-dd}.log");
            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {message}{Environment.NewLine}";
            File.AppendAllText(logFile, logEntry);
        }
        catch
        {
            // Silent fail for file logging
        }
    }
}