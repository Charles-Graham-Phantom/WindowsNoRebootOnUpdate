using System;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.IO;
using System.Runtime.Versioning;

namespace WindowsNoRebootOnUpdate.Services;

[SupportedOSPlatform("windows")]
[EventSource(Name = "WindowsNoRebootOnUpdate")]
public sealed class NoRebootEventSource : EventSource
{
    public static readonly NoRebootEventSource Log = new();

    [Event(1, Level = EventLevel.Informational)]
    public void Info(string message) => WriteEvent(1, message);

    [Event(2, Level = EventLevel.Warning)]
    public void Warn(string message) => WriteEvent(2, message);

    [Event(3, Level = EventLevel.Error)]
    public void Error(string message) => WriteEvent(3, message);
}

public class EventLogService
{
    // MUST match the Source Name registered by the Service
    private const string EventSourceName = "NoRebootWatchdog";

    private bool _eventLogAvailable;

    public EventLogService()
    {
        // UI apps usually run without Admin rights, so we just check if
        // the Service has already created the source for us.
        _eventLogAvailable = CheckEventLogAvailable();

        if (!_eventLogAvailable)
        {
            LogToFile("[WARN] Event log source not available. Service may not have started yet.");
        }
    }

    private bool CheckEventLogAvailable()
    {
        try
        {
            // If the service ran once as Admin, this will return true.
            return EventLog.SourceExists(EventSourceName);
        }
        catch
        {
            // Likely a permissions check failure
            return false;
        }
    }

    public void LogInformation(string message)
    {
#if DEBUG
        LogEvent(message, EventLogEntryType.Information);
#endif
    }

    public void LogWarning(string message) => LogEvent(message, EventLogEntryType.Warning);

    public void LogError(string message, Exception? exception = null)
    {
        string fullMessage = exception != null
            ? $"{message}{Environment.NewLine}Exception: {exception.Message}{Environment.NewLine}Stack Trace: {exception.StackTrace}"
            : message;

        LogEvent(fullMessage, EventLogEntryType.Error);
    }

    private void LogEvent(string message, EventLogEntryType entryType)
    {
        LogToFile($"[{entryType}] {message}");

        // Re-check availability if it was previously false (in case service started mid-session)
        if (!_eventLogAvailable)
        {
            _eventLogAvailable = CheckEventLogAvailable();
        }

        if (_eventLogAvailable)
        {
            try
            {
                // Because "NoRebootWatchdog" is linked to the "WindowsNoRebootOnUpdate" log,
                // this entry will appear in your custom folder.
                EventLog.WriteEntry(EventSourceName, message, entryType);
            }
            catch (Exception ex)
            {
                LogToFile($"[ERROR] Failed to write to Event Log: {ex.Message}");
            }
        }
    }

    private void LogToFile(string message)
    {
        try
        {
            string logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WindowsNoRebootOnUpdate",
                "logs");

            if (!Directory.Exists(logPath))
            {
                Directory.CreateDirectory(logPath);
            }

            string logFile = Path.Combine(logPath, $"ui_log_{DateTime.Now:yyyy-MM-dd}.txt");
            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}{Environment.NewLine}";

            File.AppendAllText(logFile, logEntry);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to write log: {message} - {ex.Message}");
        }
    }
}