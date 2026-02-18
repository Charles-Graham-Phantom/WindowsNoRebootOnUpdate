using Microsoft.Win32;

using System.Diagnostics;

namespace NoRebootWorker.Services;

public class RegistryPolicyManager(IEventLogger logger)
{
    private const string _WindowsUpdatePolicyPath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU";
    private const string _RebootPolicyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update";

    public void EnableRebootPrevention()
    {
        try
        {
            using (RegistryKey? policyKey = Registry.LocalMachine.CreateSubKey(_WindowsUpdatePolicyPath))
            {
                if (policyKey != null)
                {
                    policyKey.SetValue("NoAutoRebootWithLoggedOnUsers", 1, RegistryValueKind.DWord);
                    policyKey.SetValue("AUOptions", 3, RegistryValueKind.DWord);
                }
            }

            using (RegistryKey? rebootKey = Registry.LocalMachine.CreateSubKey(_RebootPolicyPath))
            {
                rebootKey?.SetValue("AUOptions", 3, RegistryValueKind.DWord);
            }

            logger.LogInformation("Registry policies enabled: NoAutoRebootWithLoggedOnUsers=1, AUOptions=3");
        }
        catch (Exception ex)
        {
            logger.LogError($"CRITICAL: Failed to enable registry policies: {ex.Message}");
            throw;
        }
    }

    public void DisableRebootPrevention()
    {
        try
        {
            using (RegistryKey? policyKey = Registry.LocalMachine.OpenSubKey(_WindowsUpdatePolicyPath, true))
            {
                if (policyKey != null)
                {
                    policyKey.DeleteValue("NoAutoRebootWithLoggedOnUsers", false);
                    policyKey.DeleteValue("AUOptions", false);
                }
            }

            using (RegistryKey? rebootKey = Registry.LocalMachine.OpenSubKey(_RebootPolicyPath, true))
            {
                rebootKey?.DeleteValue("AUOptions", false);
            }

            logger.LogInformation("Registry policies disabled - default Windows Update behavior restored");
        }
        catch (Exception ex)
        {
            logger.LogError($"Failed to disable registry policies: {ex.Message}");
            throw;
        }
    }

    public bool IsProtectionEnabled()
    {
        try
        {
            using (RegistryKey? policyKey = Registry.LocalMachine.OpenSubKey(_WindowsUpdatePolicyPath, false))
            {
                if (policyKey != null)
                {
                    object? value = policyKey.GetValue("NoAutoRebootWithLoggedOnUsers");
                    return value != null && (int)value == 1;
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Failed to check protection status: {ex.Message}");
        }
        return false;
    }

    public void RestartWindowsUpdateService()
    {
        try
        {
            RunServiceCommand("net stop wuauserv");
            Thread.Sleep(1000);
            RunServiceCommand("net start wuauserv");
            logger.LogInformation("Windows Update service restarted to apply new policies");
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Failed to restart Windows Update service: {ex.Message}");
        }
    }

    private void RunServiceCommand(string command)
    {
        ProcessStartInfo psi = new("cmd.exe", "/c " + command)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        Process.Start(psi)?.WaitForExit(5000);
    }
}