using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

using System;
using System.Threading.Tasks;
using System.Windows.Input;

using WindowsNoRebootOnUpdate.Commands;
using WindowsNoRebootOnUpdate.Services;

namespace WindowsNoRebootOnUpdate.ViewModels;

public partial class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly RebootProtectionService _ProtectionService;
    private readonly StartupRegistryService _StartupService;
    private readonly UpdateManager _UpdateManager;
    private bool _Disposed;

    private string _StatusText = "Status: Initializing...";
    private SolidColorBrush _StatusColor = new(Colors.Gray);
    private string _ToggleButtonText = "Enable Guard";
    private bool _IsProtectionActive;
    private bool _StartWithWindows;
    private bool _StartMinimized = true;
    private bool _StayAlive = true; // Changed from false
    private Visibility _UpdateButtonVisibility = Visibility.Collapsed;
    private bool _ShouldStartHidden;
    private Visibility _ActionButtonsVisibility = Visibility.Collapsed;

    public MainWindowViewModel(
        RebootProtectionService protectionService,
        StartupRegistryService startupService,
        UpdateManager updateManager)
    {
        _ProtectionService = protectionService ?? throw new ArgumentNullException(nameof(protectionService));
        _StartupService = startupService ?? throw new ArgumentNullException(nameof(startupService));
        _UpdateManager = updateManager ?? throw new ArgumentNullException(nameof(updateManager));

        // Initialize commands
        AllowRebootCommand = new RelayCommand(AllowReboot);
        DismissCommand = new RelayCommand(Dismiss);
        ExitCommand = new RelayCommand(OnExit);
        UpdateAppCommand = new AsyncRelayCommand(UpdateAppAsync);
    }

    // Properties
    public string StatusText
    {
        get => _StatusText;
        set => SetProperty(ref _StatusText, value);
    }

    public SolidColorBrush StatusColor
    {
        get => _StatusColor;
        set => SetProperty(ref _StatusColor, value);
    }

    public string ToggleButtonText
    {
        get => _ToggleButtonText;
        set => SetProperty(ref _ToggleButtonText, value);
    }

    public bool IsProtectionActive
    {
        get => _IsProtectionActive;
        private set => SetProperty(ref _IsProtectionActive, value);
    }

    public bool StartWithWindows
    {
        get => _StartWithWindows;
        set
        {
            if (SetProperty(ref _StartWithWindows, value))
            {
                UpdateStartupRegistry();
            }
        }
    }

    public bool StartMinimized
    {
        get => _StartMinimized;
        set
        {
            if (SetProperty(ref _StartMinimized, value))
            {
                UpdateStartupRegistry();
            }
        }
    }

    public bool StayAlive
    {
        get => _StayAlive;
        set => SetProperty(ref _StayAlive, value);
    }

    public Visibility UpdateButtonVisibility
    {
        get => _UpdateButtonVisibility;
        set => SetProperty(ref _UpdateButtonVisibility, value);
    }

    public bool ShouldStartHidden
    {
        get => _ShouldStartHidden;
        private set => SetProperty(ref _ShouldStartHidden, value);
    }

    public Visibility ActionButtonsVisibility
    {
        get => _ActionButtonsVisibility;
        set => SetProperty(ref _ActionButtonsVisibility, value);
    }

    // Commands
    public ICommand ToggleProtectionCommand { get; }

    public ICommand AllowRebootCommand { get; }
    public ICommand DismissCommand { get; }
    public ICommand ExitCommand { get; }
    public ICommand UpdateAppCommand { get; }

    // Events for communication with View
    public event EventHandler? RequestExit;

    public event EventHandler? RequestHideWindow;

    public event EventHandler? RequestShowWindow;

    // Initialization
    public void Initialize(bool launchMinimized)
    {
        LoadStartupSettings();

        // Determine if window should start hidden
        ShouldStartHidden = launchMinimized;

        EnableProtection();
        _ = CheckForUpdatesAsync(); // Fire and forget
    }

    private void LoadStartupSettings()
    {
        _StartWithWindows = _StartupService.IsStartWithWindowsEnabled();
        _StartMinimized = _StartupService.IsStartMinimizedEnabled();

        // Notify UI without triggering registry updates
        OnPropertyChanged(nameof(StartWithWindows));
        OnPropertyChanged(nameof(StartMinimized));
    }

    private void UpdateStartupRegistry()
    {
        try
        {
            _StartupService.UpdateStartupSettings(StartWithWindows, StartMinimized);
        }
        catch (Exception ex)
        {
            App.EventLog?.LogError($"Failed to update startup settings: {ex.Message}", ex);
        }
    }

    private void ToggleProtection()
    {
        if (IsProtectionActive)
        {
            DisableProtection();
        }
        else
        {
            EnableProtection();
        }
    }

    public void EnableProtection()
    {
        try
        {
            _ProtectionService.EnableProtection();

            StatusText = "Status: Protection ACTIVE";
            StatusColor = new SolidColorBrush(Colors.Green);
            ToggleButtonText = "Disable Guard";
            IsProtectionActive = true;
            ActionButtonsVisibility = Visibility.Collapsed; // Hide when active
        }
        catch (UnauthorizedAccessException)
        {
            StatusText = "ERROR: Requires Administrator";
            StatusColor = new SolidColorBrush(Colors.Red);
        }
        catch (Exception ex)
        {
            StatusText = $"ERROR: {ex.Message}";
            StatusColor = new SolidColorBrush(Colors.Red);
            App.EventLog?.LogError($"Failed to enable protection: {ex.Message}", ex);
        }
    }

    public void DisableProtection()
    {
        try
        {
            _ProtectionService.DisableProtection();

            StatusText = "Status: Protection DISABLED";
            StatusColor = new SolidColorBrush(Colors.Red);
            ToggleButtonText = "Enable Guard";
            IsProtectionActive = false;
            ActionButtonsVisibility = Visibility.Visible; // Show when disabled
        }
        catch (Exception ex)
        {
            StatusText = $"ERROR: {ex.Message}";
            StatusColor = new SolidColorBrush(Colors.Red);
            App.EventLog?.LogError($"Failed to disable protection: {ex.Message}", ex);
        }
    }

    private void AllowReboot()
    {
        try
        {
            _ProtectionService.InitiateReboot();
        }
        catch (Exception ex)
        {
            App.EventLog?.LogError($"Failed to initiate reboot: {ex.Message}", ex);
        }
    }

    private void Dismiss()
    {
        EnableProtection();
    }

    private void OnExit()
    {
        DisableProtection();
        RequestExit?.Invoke(this, EventArgs.Empty);
    }

    public void OnWindowClosing(out bool cancel)
    {
        if (StayAlive)
        {
            cancel = true;
            RequestHideWindow?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            cancel = false;
        }
    }

    public void OnWindowMinimized()
    {
        // Business logic: When window is minimized, hide it to tray
        RequestHideWindow?.Invoke(this, EventArgs.Empty);
    }

    public void ShowWindowRequested()
    {
        // Business logic: Show the window when requested
        RequestShowWindow?.Invoke(this, EventArgs.Empty);
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            if (await _UpdateManager.IsUpdateAvailableAsync())
            {
                StatusText = "App Update Available!";
                StatusColor = new SolidColorBrush(Colors.Orange);
                UpdateButtonVisibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            App.EventLog?.LogWarning($"Failed to check for updates: {ex.Message}");
        }
    }

    private async Task UpdateAppAsync()
    {
        try
        {
            StatusText = "Downloading update...";
            await _UpdateManager.StartUpdateAsync();
        }
        catch (Exception ex)
        {
            StatusText = "Update failed";
            App.EventLog?.LogError($"Failed to update app: {ex.Message}", ex);
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_Disposed)
        {
            return;
        }

        if (disposing)
        {
            App.EventLog?.LogInformation("Disposing MainWindowViewModel...");

            try
            {
                if (IsProtectionActive)
                {
                    DisableProtection();
                }
            }
            catch (Exception ex)
            {
                App.EventLog?.LogError($"Error disabling protection during dispose: {ex.Message}", ex);
            }
        }

        _Disposed = true;
    }
}