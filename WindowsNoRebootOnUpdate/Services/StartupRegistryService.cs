using Microsoft.Win32;

using System;
using System.Diagnostics;

namespace WindowsNoRebootOnUpdate.Services;

public class StartupRegistryService
{
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string SettingsPath = @"Software\WindowsNoRebootGuard\Settings";
#if DEBUG
    private const string AppName = "Windows No-Reboot Guard - debug"; // Friendly display name
#else
    private const string AppName = "Windows No-Reboot Guard"; // Friendly display name

#endif
    private const string AppKey = "WindowsNoRebootGuard"; // Legacy fallback key name

    public bool IsStartWithWindowsEnabled()
    {
        using (RegistryKey? runKey = Registry.CurrentUser.OpenSubKey(RunPath, false))
        {
            // Check both the new friendly name and old key for backwards compatibility
            return runKey?.GetValue(AppName) != null || runKey?.GetValue(AppKey) != null;
        }
    }

    public bool IsStartMinimizedEnabled()
    {
        using (RegistryKey? settingsKey = Registry.CurrentUser.OpenSubKey(SettingsPath, false))
        {
            object? minimizedVal = settingsKey?.GetValue("StartMinimized");
            return minimizedVal != null && (int)minimizedVal == 1;
        }
    }

    public void UpdateStartupSettings(bool startWithWindows, bool startMinimized)
    {
        string appPath = Environment.ProcessPath ?? "";

        try
        {
            // Manage the Windows Startup entry
            using (RegistryKey? runKey = Registry.CurrentUser.OpenSubKey(RunPath, true))
            {
                if (runKey != null)
                {
                    // Remove old key if it exists (migration)
                    if (runKey.GetValue(AppKey) != null)
                    {
                        runKey.DeleteValue(AppKey, false);
                    }

                    if (startWithWindows)
                    {
                        string command = startMinimized
                            ? $"\"{appPath}\" --minimized"
                            : $"\"{appPath}\"";

                        // Use the friendly name for the registry key
                        runKey.SetValue(AppName, command);
                    }
                    else
                    {
                        // Delete both old and new keys
                        runKey.DeleteValue(AppName, false);
                        runKey.DeleteValue(AppKey, false);
                    }
                }
            }

            // Persist the checkbox state for the UI independently
            using (RegistryKey? settingsKey = Registry.CurrentUser.CreateSubKey(SettingsPath))
            {
                settingsKey?.SetValue("StartMinimized", startMinimized ? 1 : 0);
            }

            App.EventLog?.LogInformation($"Startup settings updated: StartWithWindows={startWithWindows}, StartMinimized={startMinimized}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Registry error: {ex.Message}");
            App.EventLog?.LogError($"Failed to update startup settings: {ex.Message}", ex);
            throw;
        }
    }
}