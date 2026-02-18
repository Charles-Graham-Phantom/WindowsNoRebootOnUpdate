using System;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Threading.Tasks;

namespace WindowsNoRebootOnUpdate.Services;

public class StartupRegistryService
{
    private const string _PipeName = "WindowsNoRebootGuard_Pipe";

    public bool IsStartWithWindowsEnabled()
    {
        try
        {
            (bool startWithWindows, bool _) = GetStartupStatusFromService();
            return startWithWindows;
        }
        catch (Exception ex)
        {
            App.EventLog?.LogWarning($"Failed to get startup status from service: {ex.Message}");
            return false;
        }
    }

    public bool IsStartMinimizedEnabled()
    {
        try
        {
            (bool _, bool startMinimized) = GetStartupStatusFromService();
            return startMinimized;
        }
        catch (Exception ex)
        {
            App.EventLog?.LogWarning($"Failed to get minimized status from service: {ex.Message}");
            return true; // Default
        }
    }

    public void UpdateStartupSettings(bool startWithWindows, bool startMinimized)
    {
        string appPath = Environment.ProcessPath ?? "";

        try
        {
            App.EventLog?.LogInformation($"Sending startup settings to service: StartWithWindows={startWithWindows}, StartMinimized={startMinimized}");

            // Send command to service via named pipe (synchronously for immediate feedback)
            bool success = Task.Run(async () =>
                await SendStartupCommandAsync(appPath, startWithWindows, startMinimized)
            ).GetAwaiter().GetResult();

            if (success)
            {
                App.EventLog?.LogInformation("Startup settings updated successfully via service");
            }
            else
            {
                App.EventLog?.LogError("Failed to update startup settings via service");
                throw new InvalidOperationException("Service did not acknowledge startup settings update");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to update startup settings: {ex.Message}");
            App.EventLog?.LogError($"Failed to update startup settings: {ex.Message}", ex);
            throw;
        }
    }

    private async Task<bool> SendStartupCommandAsync(string appPath, bool startWithWindows, bool startMinimized)
    {
        try
        {
            using NamedPipeClientStream pipeClient = new(".", _PipeName, PipeDirection.InOut);

            App.EventLog?.LogInformation("Connecting to service named pipe...");
            await pipeClient.ConnectAsync(5000); // 5 second timeout
            App.EventLog?.LogInformation("Connected to service named pipe");

            // Format: SET_STARTUP|appPath|startWithWindows|startMinimized
            string message = $"SET_STARTUP|{appPath}|{startWithWindows}|{startMinimized}";
            byte[] buffer = Encoding.UTF8.GetBytes(message);

            await pipeClient.WriteAsync(buffer, 0, buffer.Length);
            await pipeClient.FlushAsync();

            App.EventLog?.LogInformation($"Sent command: {message}");

            // Read response
            byte[] responseBuffer = new byte[1024];
            int bytesRead = await pipeClient.ReadAsync(responseBuffer, 0, responseBuffer.Length);
            string response = Encoding.UTF8.GetString(responseBuffer, 0, bytesRead);

            App.EventLog?.LogInformation($"Received response: {response}");

            return response.StartsWith("OK");
        }
        catch (TimeoutException)
        {
            App.EventLog?.LogError("Timeout connecting to service. Is NoRebootWorker service running?");
            return false;
        }
        catch (Exception ex)
        {
            App.EventLog?.LogError($"Failed to communicate with service: {ex.Message}", ex);
            return false;
        }
    }

    private (bool startWithWindows, bool startMinimized) GetStartupStatusFromService()
    {
        try
        {
            using NamedPipeClientStream pipeClient = new(".", _PipeName, PipeDirection.InOut);

            pipeClient.Connect(5000);

            string message = "GET_STARTUP_STATUS";
            byte[] buffer = Encoding.UTF8.GetBytes(message);

            pipeClient.Write(buffer, 0, buffer.Length);
            pipeClient.Flush();

            App.EventLog?.LogInformation("Sent GET_STARTUP_STATUS command to service");

            // Read response
            byte[] responseBuffer = new byte[1024];
            int bytesRead = pipeClient.Read(responseBuffer, 0, responseBuffer.Length);
            string response = Encoding.UTF8.GetString(responseBuffer, 0, bytesRead);

            App.EventLog?.LogInformation($"Received startup status: {response}");

            string[] parts = response.Split('|');
            if (parts.Length >= 2)
            {
                return (bool.Parse(parts[0]), bool.Parse(parts[1]));
            }

            App.EventLog?.LogWarning("Invalid response format from service");
            return (false, true);
        }
        catch (TimeoutException)
        {
            App.EventLog?.LogError("Timeout getting startup status from service. Is NoRebootWorker service running?");
            return (false, true);
        }
        catch (Exception ex)
        {
            App.EventLog?.LogError($"Failed to get startup status from service: {ex.Message}", ex);
            return (false, true);
        }
    }
}