using System.IO.Pipes;
using System.Text;

namespace NoRebootWorker.Services;

public class PipeCommandListener : IAsyncDisposable
{
    private const string PipeName = "WindowsNoRebootGuard_Pipe";
    private readonly RegistryPolicyManager _PolicyManager;
    private readonly UserRegistryManager _UserRegistryManager;
    private readonly IEventLogger _Logger;
    private NamedPipeServerStream? _CurrentPipeServer;

    public PipeCommandListener(
        RegistryPolicyManager policyManager,
        UserRegistryManager userRegistryManager,
        IEventLogger logger)
    {
        _PolicyManager = policyManager;
        _UserRegistryManager = userRegistryManager;
        _Logger = logger;
    }

    public async Task ListenAsync(CancellationToken cancellationToken)
    {
        _Logger.LogInformation("Named pipe listener started");

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using NamedPipeServerStream pipeServer = new(
                    PipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                _CurrentPipeServer = pipeServer;

                _Logger.LogInformation("Waiting for client connection on named pipe...");
                await pipeServer.WaitForConnectionAsync(cancellationToken);
                _Logger.LogInformation("Client connected to named pipe");

                await HandleClientConnectionAsync(pipeServer, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _Logger.LogInformation("Pipe listener cancelled");
                break;
            }
            catch (Exception ex)
            {
                _Logger.LogWarning($"Pipe server error: {ex.Message}");
                await Task.Delay(1000, cancellationToken);
            }
            finally
            {
                _CurrentPipeServer = null;
            }
        }

        _Logger.LogInformation("Named pipe listener stopped");
    }

    private async Task HandleClientConnectionAsync(NamedPipeServerStream pipeServer, CancellationToken cancellationToken)
    {
        try
        {
            byte[] buffer = new byte[2048];
            int bytesRead = await pipeServer.ReadAsync(buffer, cancellationToken);
            string message = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

            _Logger.LogInformation($"Received message: {message}");

            string response = ProcessCommand(message);

            byte[] responseBytes = Encoding.UTF8.GetBytes(response);
            await pipeServer.WriteAsync(responseBytes, cancellationToken);
            await pipeServer.FlushAsync(cancellationToken);

            _Logger.LogInformation($"Sent response: {response}");
        }
        catch (Exception ex)
        {
            _Logger.LogError($"Error handling client connection: {ex.Message}");
        }
    }

    private string ProcessCommand(string message)
    {
        try
        {
            string[] parts = message.Split('|');
            string command = parts[0].ToUpperInvariant();

            return command switch
            {
                "ENABLE" => EnableProtection(),
                "DISABLE" => DisableProtection(),
                "STATUS" => GetStatus(),
                "SET_STARTUP" => SetStartup(parts),
                "GET_STARTUP_STATUS" => GetStartupStatus(),
                _ => "UNKNOWN_COMMAND"
            };
        }
        catch (Exception ex)
        {
            _Logger.LogError($"Error executing command: {ex.Message}");
            return $"ERROR:{ex.Message}";
        }
    }

    private string EnableProtection()
    {
        _PolicyManager.EnableRebootPrevention();
        _PolicyManager.RestartWindowsUpdateService();
        return "OK";
    }

    private string DisableProtection()
    {
        _PolicyManager.DisableRebootPrevention();
        _PolicyManager.RestartWindowsUpdateService();
        return "OK";
    }

    private string GetStatus()
    {
        return _PolicyManager.IsProtectionEnabled() ? "ENABLED" : "DISABLED";
    }

    private string SetStartup(string[] parts)
    {
        if (parts.Length < 4)
        {
            return "ERROR:Invalid_Arguments";
        }

        string appPath = parts[1];
        bool startWithWindows = bool.Parse(parts[2]);
        bool startMinimized = bool.Parse(parts[3]);

        _UserRegistryManager.UpdateStartupSettings(appPath, startWithWindows, startMinimized);
        return "OK";
    }

    private string GetStartupStatus()
    {
        bool startWithWindows = _UserRegistryManager.IsStartWithWindowsEnabled();
        bool startMinimized = _UserRegistryManager.IsStartMinimizedEnabled();

        return $"{startWithWindows}|{startMinimized}";
    }

    public async ValueTask DisposeAsync()
    {
        if (_CurrentPipeServer != null)
        {
            await _CurrentPipeServer.DisposeAsync();
            _CurrentPipeServer = null;
        }

        GC.SuppressFinalize(this);
    }
}