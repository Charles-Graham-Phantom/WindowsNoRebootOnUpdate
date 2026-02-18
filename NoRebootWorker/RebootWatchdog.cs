using Microsoft.Win32;

using System.Diagnostics;
using System.Runtime.Versioning;

namespace NoRebootWorker;

[SupportedOSPlatform("windows")]
public class RebootWatchdog : BackgroundService
{
    // The "Folder" name in Event Viewer (Applications and Services Logs)
    private const string MyEventLogName = "WindowsNoRebootOnUpdate";

    // The "Source" name (The specific app identifier)
    private const string MyEventSourceName = "NoRebootWatchdog";

    // Registry paths for Windows Update policies
    private const string WindowsUpdatePolicyPath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU";
    private const string RebootPolicyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update";

    private readonly string[] _rebootProcesses = { "MusNotification", "MusNotificationUx", "RebootWait" };
    private readonly string _logPath;

    public RebootWatchdog()
    {
        // Use ProgramData for service logs (accessible by localSystem)
        _logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "WindowsNoRebootOnUpdate",
            "ServiceLogs");

        try
        {
            if (!Directory.Exists(_logPath))
            {
                Directory.CreateDirectory(_logPath);
            }
            LogToFile("Service instance created");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to create log directory: {ex.Message}");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogToFile("ExecuteAsync started");

        // Step 1: Register the Custom Log and Source with Windows
        EnsureCustomEventChannel();

        LogServiceEvent("NoReboot Service started.", EventLogEntryType.Information);

        // Step 2: Set registry policies to prevent auto-reboot (CRITICAL)
        EnforceRebootPrevention();

        while (!stoppingToken.IsCancellationRequested)
        {
            // Kill reboot notification processes
            foreach (string procName in _rebootProcesses)
            {
                foreach (Process process in Process.GetProcessesByName(procName))
                {
                    try
                    {
                        process.Kill();
                        LogServiceEvent($"Killed process: {procName}", EventLogEntryType.Information);
                    }
                    catch (Exception ex)
                    {
                        LogServiceEvent($"Failed to kill process {procName}: {ex.Message}", EventLogEntryType.Warning);
                    }
                }
            }

            // Disable the specific Update Orchestrator task
            RunSilentCommand("schtasks /change /tn \"\\Microsoft\\Windows\\UpdateOrchestrator\\Reboot\" /disable");

            // Re-enforce registry policies every iteration (in case Windows Update resets them)
            EnforceRebootPrevention();

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }

        LogServiceEvent("NoReboot Service stopped.", EventLogEntryType.Information);
        LogToFile("ExecuteAsync stopped");
    }

    private void EnforceRebootPrevention()
    {
        try
        {
            // Set Windows Update policy to prevent automatic reboot
            using (RegistryKey policyKey = Registry.LocalMachine.CreateSubKey(WindowsUpdatePolicyPath))
            {
                if (policyKey != null)
                {
                    // NoAutoRebootWithLoggedOnUsers = 1: Prevents automatic reboot when users are logged on
                    policyKey.SetValue("NoAutoRebootWithLoggedOnUsers", 1, RegistryValueKind.DWord);

                    // AUOptions = 3: Auto download and notify for install (no auto reboot)
                    policyKey.SetValue("AUOptions", 3, RegistryValueKind.DWord);
                }
            }

            // Additional protection in the Auto Update key
            using (RegistryKey rebootKey = Registry.LocalMachine.CreateSubKey(RebootPolicyPath))
            {
                rebootKey?.SetValue("AUOptions", 3, RegistryValueKind.DWord);
            }
        }
        catch (Exception ex)
        {
            LogServiceEvent($"CRITICAL: Failed to enforce registry policies: {ex.Message}", EventLogEntryType.Error);
        }
    }

    private void EnsureCustomEventChannel()
    {
        try
        {
            if (!EventLog.SourceExists(MyEventSourceName))
            {
                // This creates: Applications and Services Logs -> WindowsNoRebootOnUpdate
                EventLog.CreateEventSource(MyEventSourceName, MyEventLogName);
                LogToFile("Custom Event Log and Source registered successfully.");
            }
        }
        catch (Exception ex)
        {
            LogToFile($"CRITICAL: Could not register Event Source. Are you running as Admin? {ex.Message}");
        }
    }

    private void LogServiceEvent(string message, EventLogEntryType entryType)
    {
        // Still log to file as a backup
        LogToFile($"[{entryType}] {message}");

        try
        {
            // By using the Source Name we registered, Windows automatically 
            // routes this to our custom folder, NOT the Application log.
            EventLog.WriteEntry(MyEventSourceName, message, entryType);
        }
        catch (Exception ex)
        {
            LogToFile($"Failed to write to Event Log: {ex.Message}");
        }
    }

    private void RunSilentCommand(string command)
    {
        try
        {
            ProcessStartInfo psi = new("cmd.exe", "/c " + command)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            LogServiceEvent($"Failed to run command: {command} - {ex.Message}", EventLogEntryType.Warning);
        }
    }

    private void LogToFile(string message)
    {
        try
        {
            string logFile = Path.Combine(_logPath, $"service_{DateTime.Now:yyyy-MM-dd}.log");
            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {message}{Environment.NewLine}";
            File.AppendAllText(logFile, logEntry);
        }
        catch
        {
            // Silent fail for text logs
        }
    }
}
