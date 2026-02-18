using System;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace WindowsNoRebootOnUpdate.Services;

public class RebootProtectionService
{
    private const string _PipeName = "WindowsNoRebootGuard_Pipe";

    // Win32 API imports
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool ShutdownBlockReasonCreate(IntPtr hWnd, string pwszReason);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ShutdownBlockReasonDestroy(IntPtr hWnd);

    private IntPtr _windowHandle;

    public void Initialize(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
    }

    public void EnableProtection()
    {
        if (_windowHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Window handle not initialized. Call Initialize() first.");
        }

        // Win32 API block (useful for interactive scenarios)
        ShutdownBlockReasonCreate(_windowHandle, "Guard is active to prevent update reboots.");

        // Send command to service to set registry policies
        _ = Task.Run(async () =>
        {
            bool success = await SendCommandToServiceAsync("ENABLE");
            if (success)
            {
                App.EventLog?.LogInformation("Service enabled reboot protection");
            }
            else
            {
                App.EventLog?.LogWarning("Failed to communicate with service");
            }
        });
    }

    public void DisableProtection()
    {
        if (_windowHandle != IntPtr.Zero)
        {
            ShutdownBlockReasonDestroy(_windowHandle);
        }

        // Send command to service to remove registry policies
        _ = Task.Run(async () =>
        {
            bool success = await SendCommandToServiceAsync("DISABLE");
            if (success)
            {
                App.EventLog?.LogInformation("Service disabled reboot protection");
            }
        });
    }

    private async Task<bool> SendCommandToServiceAsync(string command)
    {
        try
        {
            using NamedPipeClientStream pipeClient = new(".", _PipeName, PipeDirection.InOut);

            await pipeClient.ConnectAsync(5000); // 5 second timeout

            byte[] buffer = Encoding.UTF8.GetBytes(command);
            await pipeClient.WriteAsync(buffer, 0, buffer.Length);
            await pipeClient.FlushAsync();

            // Read response
            byte[] responseBuffer = new byte[1024];
            int bytesRead = await pipeClient.ReadAsync(responseBuffer, 0, responseBuffer.Length);
            string response = Encoding.UTF8.GetString(responseBuffer, 0, bytesRead);

            return response.StartsWith("OK");
        }
        catch (Exception ex)
        {
            App.EventLog?.LogError($"Failed to communicate with service: {ex.Message}", ex);
            return false;
        }
    }

    public void InitiateReboot()
    {
        DisableProtection();
        Process.Start("shutdown", "/r /t 0");
    }
}