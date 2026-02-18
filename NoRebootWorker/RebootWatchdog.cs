using NoRebootWorker.Services;

using System.Runtime.Versioning;

namespace NoRebootWorker;

[SupportedOSPlatform("windows")]
public class RebootWatchdog : BackgroundService
{
    private readonly IEventLogger _Logger;
    private readonly RegistryPolicyManager _PolicyManager;
    private readonly UserRegistryManager _UserRegistryManager;
    private readonly RebootProcessManager _ProcessManager;
    private readonly ScheduledTaskManager _TaskManager;
    private readonly PipeCommandListener _PipeListener;

    public RebootWatchdog()
    {
        _Logger = new EventLogger();
        _PolicyManager = new RegistryPolicyManager(_Logger);
        _UserRegistryManager = new UserRegistryManager(_Logger);
        _ProcessManager = new RebootProcessManager(_Logger);
        _TaskManager = new ScheduledTaskManager(_Logger);
        _PipeListener = new PipeCommandListener(_PolicyManager, _UserRegistryManager, _Logger);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _Logger.LogInformation("RebootWatchdog service starting...");

        try
        {
            // Enable protection by default on service start
            _PolicyManager.EnableRebootPrevention();
            _PolicyManager.RestartWindowsUpdateService();

            // Start the named pipe listener in the background
            _ = Task.Run(() => _PipeListener.ListenAsync(stoppingToken), stoppingToken);

            // Main monitoring loop
            await RunMonitoringLoopAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            _Logger.LogError($"Fatal error in RebootWatchdog: {ex.Message}");
            throw;
        }
        finally
        {
            _Logger.LogInformation("RebootWatchdog service stopped");
        }
    }

    private async Task RunMonitoringLoopAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Kill any reboot-related processes
                _ProcessManager.KillRebootProcesses();

                // Disable the scheduled reboot task
                _TaskManager.DisableRebootTask();

                // Re-enforce registry policies
                _PolicyManager.EnableRebootPrevention();

                // Wait before next iteration
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _Logger.LogError($"Error in monitoring loop: {ex.Message}");
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
    }
}