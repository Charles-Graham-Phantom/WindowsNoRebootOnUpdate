using Microsoft.Win32;

using System.Runtime.InteropServices;
using System.Security.Principal;

namespace NoRebootWorker.Services;

public class UserRegistryManager
{
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string SettingsPath = @"Software\WindowsNoRebootGuard\Settings";
    private const string AppName = "Windows No-Reboot Guard";
    private const string AppKey = "WindowsNoRebootGuard"; // Legacy

    private readonly IEventLogger _logger;

    public UserRegistryManager(IEventLogger logger)
    {
        _logger = logger;
    }

    public void UpdateStartupSettings(string appPath, bool startWithWindows, bool startMinimized)
    {
        string? userSid = GetCurrentUserSid();

        if (userSid == null)
        {
            _logger.LogError("Failed to get current user SID");
            throw new InvalidOperationException("Cannot determine current user");
        }

        try
        {
            // Access the user's registry hive
            using RegistryKey? userRoot = Registry.Users.OpenSubKey(userSid, true);
            if (userRoot == null)
            {
                _logger.LogError($"Failed to open registry for user SID: {userSid}");
                throw new InvalidOperationException($"Cannot access user registry for SID: {userSid}");
            }

            // Manage the Windows Startup entry
            using (RegistryKey? runKey = userRoot.OpenSubKey(RunPath, true))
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

                        runKey.SetValue(AppName, command);
                        _logger.LogInformation($"Startup entry created: {AppName}");
                    }
                    else
                    {
                        // Delete both old and new keys
                        runKey.DeleteValue(AppName, false);
                        runKey.DeleteValue(AppKey, false);
                        _logger.LogInformation("Startup entries removed");
                    }
                }
            }

            // Persist the checkbox state for the UI independently
            using (RegistryKey? settingsKey = userRoot.CreateSubKey(SettingsPath))
            {
                settingsKey?.SetValue("StartMinimized", startMinimized ? 1 : 0);
                _logger.LogInformation($"StartMinimized setting saved: {startMinimized}");
            }

            _logger.LogInformation($"Startup settings updated for user {userSid}: StartWithWindows={startWithWindows}, StartMinimized={startMinimized}");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to update startup settings: {ex.Message}");
            throw;
        }
    }

    public bool IsStartWithWindowsEnabled()
    {
        string? userSid = GetCurrentUserSid();
        if (userSid == null)
        {
            return false;
        }

        try
        {
            using RegistryKey? userRoot = Registry.Users.OpenSubKey(userSid, false);
            using RegistryKey? runKey = userRoot?.OpenSubKey(RunPath, false);

            return runKey?.GetValue(AppName) != null || runKey?.GetValue(AppKey) != null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to check startup status: {ex.Message}");
            return false;
        }
    }

    public bool IsStartMinimizedEnabled()
    {
        string? userSid = GetCurrentUserSid();
        if (userSid == null)
        {
            return false;
        }

        try
        {
            using RegistryKey? userRoot = Registry.Users.OpenSubKey(userSid, false);
            using RegistryKey? settingsKey = userRoot?.OpenSubKey(SettingsPath, false);

            object? minimizedVal = settingsKey?.GetValue("StartMinimized");
            return minimizedVal != null && (int)minimizedVal == 1;
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to check minimized status: {ex.Message}");
            return false;
        }
    }

    private string? GetCurrentUserSid()
    {
        try
        {
            // Get the SID of the currently logged-in interactive user
            string? sessionUserName = GetSessionUserName();
            if (sessionUserName == null)
            {
                _logger.LogWarning("No interactive user found");
                return null;
            }

            // Convert username to SID
            NTAccount account = new(sessionUserName);
            SecurityIdentifier sid = (SecurityIdentifier)account.Translate(typeof(SecurityIdentifier));

            _logger.LogInformation($"Resolved user {sessionUserName} to SID: {sid.Value}");
            return sid.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to get user SID: {ex.Message}");
            return null;
        }
    }

    private string? GetSessionUserName()
    {
        try
        {
            // Get the active console session ID
            uint sessionId = WTSGetActiveConsoleSessionId();

            if (sessionId == 0xFFFFFFFF) // No active session
            {
                return null;
            }

            // Get the username for this session
            IntPtr buffer = IntPtr.Zero;
            uint bytesReturned = 0;

            if (WTSQuerySessionInformation(IntPtr.Zero, sessionId, WTS_INFO_CLASS.WTSUserName, out buffer, out bytesReturned))
            {
                string username = Marshal.PtrToStringAnsi(buffer) ?? "";
                WTSFreeMemory(buffer);

                if (!string.IsNullOrEmpty(username))
                {
                    // Get domain name
                    if (WTSQuerySessionInformation(IntPtr.Zero, sessionId, WTS_INFO_CLASS.WTSDomainName, out buffer, out bytesReturned))
                    {
                        string domain = Marshal.PtrToStringAnsi(buffer) ?? "";
                        WTSFreeMemory(buffer);

                        return string.IsNullOrEmpty(domain) ? username : $"{domain}\\{username}";
                    }

                    return username;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to get session username: {ex.Message}");
            return null;
        }
    }

    // P/Invoke declarations
    [DllImport("kernel32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSQuerySessionInformation(
        IntPtr hServer,
        uint sessionId,
        WTS_INFO_CLASS wtsInfoClass,
        out IntPtr ppBuffer,
        out uint pBytesReturned);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr pMemory);

    private enum WTS_INFO_CLASS
    {
        WTSUserName = 5,
        WTSDomainName = 7,
    }
}