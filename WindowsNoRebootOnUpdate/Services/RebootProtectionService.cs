using Microsoft.Win32;

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace WindowsNoRebootOnUpdate.Services;

public class RebootProtectionService
{
    private const string WindowsUpdatePolicyPath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU";
    private const string RebootPolicyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update";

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

    public bool IsRunningAsAdministrator()
    {
        WindowsIdentity identity = WindowsIdentity.GetCurrent();
        WindowsPrincipal principal = new(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public void EnableProtection()
    {
        if (_windowHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Window handle not initialized. Call Initialize() first.");
        }

        // Win32 API block (useful for interactive scenarios)
        ShutdownBlockReasonCreate(_windowHandle, "Guard is active to prevent update reboots.");

        // Set Windows Update registry policies to prevent automatic reboot
        SetRebootPrevention(true);

        App.EventLog?.LogInformation("Reboot protection enabled via registry policies.");
    }

    public void DisableProtection()
    {
        if (_windowHandle != IntPtr.Zero)
        {
            ShutdownBlockReasonDestroy(_windowHandle);
        }

        // Remove registry policies
        SetRebootPrevention(false);

        App.EventLog?.LogInformation("Reboot protection disabled.");
    }

    /// <summary>
    /// Sets Windows Update registry policies to prevent or allow automatic reboots.
    /// </summary>
    private void SetRebootPrevention(bool enable)
    {
        try
        {
            if (enable)
            {
                // Create/Open the Windows Update policy key (requires admin)
                using (RegistryKey? policyKey = Registry.LocalMachine.CreateSubKey(WindowsUpdatePolicyPath))
                {
                    if (policyKey != null)
                    {
                        // NoAutoRebootWithLoggedOnUsers = 1: Prevents automatic reboot when users are logged on
                        policyKey.SetValue("NoAutoRebootWithLoggedOnUsers", 1, RegistryValueKind.DWord);

                        // AUOptions = 3: Auto download and notify for install (no auto reboot)
                        policyKey.SetValue("AUOptions", 3, RegistryValueKind.DWord);
                    }
                }

                // Additional protection: Set the reboot delay to maximum
                using (RegistryKey? rebootKey = Registry.LocalMachine.CreateSubKey(RebootPolicyPath))
                {
                    rebootKey?.SetValue("AUOptions", 3, RegistryValueKind.DWord);
                }

                App.EventLog?.LogInformation("Registry policies set: NoAutoRebootWithLoggedOnUsers=1, AUOptions=3");
            }
            else
            {
                // Remove the policies to restore default Windows Update behavior
                using (RegistryKey? policyKey = Registry.LocalMachine.OpenSubKey(WindowsUpdatePolicyPath, true))
                {
                    if (policyKey != null)
                    {
                        policyKey.DeleteValue("NoAutoRebootWithLoggedOnUsers", false);
                        policyKey.DeleteValue("AUOptions", false);
                    }
                }

                using (RegistryKey? rebootKey = Registry.LocalMachine.OpenSubKey(RebootPolicyPath, true))
                {
                    rebootKey?.DeleteValue("AUOptions", false);
                }

                App.EventLog?.LogInformation("Registry policies removed - default Windows Update behavior restored.");
            }

            // Notify Windows Update service to reload policies
            NotifyWindowsUpdateService();
        }
        catch (UnauthorizedAccessException)
        {
            App.EventLog?.LogError("CRITICAL: Access denied to registry. App must run as Administrator!");
            throw;
        }
        catch (Exception ex)
        {
            App.EventLog?.LogError($"Failed to set registry policies: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Notifies the Windows Update service to reload its configuration.
    /// </summary>
    private void NotifyWindowsUpdateService()
    {
        try
        {
            ProcessStartInfo psi = new()
            {
                FileName = "net",
                Arguments = "stop wuauserv",
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            Process.Start(psi)?.WaitForExit(5000);

            psi.Arguments = "start wuauserv";
            Process.Start(psi)?.WaitForExit(5000);

            App.EventLog?.LogInformation("Windows Update service restarted to apply new policies.");
        }
        catch (Exception ex)
        {
            App.EventLog?.LogWarning($"Failed to restart Windows Update service: {ex.Message}");
        }
    }

    public void InitiateReboot()
    {
        DisableProtection();
        Process.Start("shutdown", "/r /t 0");
    }
}