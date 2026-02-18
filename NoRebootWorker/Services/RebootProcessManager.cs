using System.Diagnostics;

namespace NoRebootWorker.Services;

public class RebootProcessManager(IEventLogger logger)
{
    private readonly string[] _TargetProcesses = { "MusNotification", "MusNotificationUx", "RebootWait" };

    public void KillRebootProcesses()
    {
        foreach (string processName in _TargetProcesses)
        {
            foreach (Process process in Process.GetProcessesByName(processName))
            {
                try
                {
                    process.Kill();
                    logger.LogInformation($"Killed reboot process: {processName} (PID: {process.Id})");
                }
                catch (Exception ex)
                {
                    logger.LogWarning($"Failed to kill process {processName}: {ex.Message}");
                }
            }
        }
    }
}