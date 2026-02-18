using System.Diagnostics;

namespace NoRebootWorker.Services;

public class ScheduledTaskManager(IEventLogger logger)
{
    private const string _RebootTaskPath = @"\Microsoft\Windows\UpdateOrchestrator\Reboot";

    public void DisableRebootTask()
    {
        try
        {
            ProcessStartInfo psi = new("schtasks.exe", $"/change /tn \"{_RebootTaskPath}\" /disable")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using Process? process = Process.Start(psi);
            if (process != null)
            {
                process.WaitForExit(5000);
                if (process.ExitCode == 0)
                {
                    logger.LogInformation("Update Orchestrator Reboot task disabled");
                }
                else
                {
                    string error = process.StandardError.ReadToEnd();
                    logger.LogWarning($"Failed to disable reboot task. Exit code: {process.ExitCode}, Error: {error}");
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Exception disabling reboot task: {ex.Message}");
        }
    }
}