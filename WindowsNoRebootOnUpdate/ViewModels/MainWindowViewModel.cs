using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

using System;
using System.Threading.Tasks;
using System.Windows.Input;

using WindowsNoRebootOnUpdate.Commands;
using WindowsNoRebootOnUpdate.Services;

namespace WindowsNoRebootOnUpdate.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private readonly RebootProtectionService _protectionService;
    private readonly StartupRegistryService _startupService;
    private readonly UpdateManager _updateManager;

    private string _statusText = "Status: Initializing...";
    private SolidColorBrush _statusColor = new(Colors.Gray);
    private string _toggleButtonText = "Enable Guard";
    private bool _isProtectionActive;
    private bool _startWithWindows;
    private bool _startMinimized = true;
    private bool _stayAlive = true; // Changed from false
    private bool _updateAvailable;
    private Visibility _updateButtonVisibility = Visibility.Collapsed;
    private bool _isAdministrator;
    private bool _shouldStartHidden;
    private Visibility _actionButtonsVisibility = Visibility.Collapsed;

    public MainWindowViewModel(
        RebootProtectionService protectionService,
        StartupRegistryService startupService,
        UpdateManager updateManager)
    {
        _protectionService = protectionService ?? throw new ArgumentNullException(nameof(protectionService));
        _startupService = startupService ?? throw new ArgumentNullException(nameof(startupService));
        _updateManager = updateManager ?? throw new ArgumentNullException(nameof(updateManager));

        // Initialize commands
        ToggleProtectionCommand = new RelayCommand(ToggleProtection, () => IsAdministrator);
        AllowRebootCommand = new RelayCommand(AllowReboot);
        DismissCommand = new RelayCommand(Dismiss);
        ExitCommand = new RelayCommand(OnExit);
        UpdateAppCommand = new AsyncRelayCommand(UpdateAppAsync);

        CheckAdministratorStatus();
    }

    // Properties
    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public SolidColorBrush StatusColor
    {
        get => _statusColor;
        set => SetProperty(ref _statusColor, value);
    }

    public string ToggleButtonText
    {
        get => _toggleButtonText;
        set => SetProperty(ref _toggleButtonText, value);
    }

    public bool IsProtectionActive
    {
        get => _isProtectionActive;
        private set => SetProperty(ref _isProtectionActive, value);
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            if (SetProperty(ref _startWithWindows, value))
            {
                UpdateStartupRegistry();
            }
        }
    }

    public bool StartMinimized
    {
        get => _startMinimized;
        set
        {
            if (SetProperty(ref _startMinimized, value))
            {
                UpdateStartupRegistry();
            }
        }
    }

    public bool StayAlive
    {
        get => _stayAlive;
        set => SetProperty(ref _stayAlive, value);
    }

    public bool IsAdministrator
    {
        get => _isAdministrator;
        private set
        {
            if (SetProperty(ref _isAdministrator, value))
            {
                ((RelayCommand)ToggleProtectionCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public Visibility UpdateButtonVisibility
    {
        get => _updateButtonVisibility;
        set => SetProperty(ref _updateButtonVisibility, value);
    }

    public bool ShouldStartHidden
    {
        get => _shouldStartHidden;
        private set => SetProperty(ref _shouldStartHidden, value);
    }

    public Visibility ActionButtonsVisibility
    {
        get => _actionButtonsVisibility;
        set => SetProperty(ref _actionButtonsVisibility, value);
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

    private void CheckAdministratorStatus()
    {
        IsAdministrator = _protectionService.IsRunningAsAdministrator();

        if (!IsAdministrator)
        {
            StatusText = "WARNING: Not running as Administrator";
            StatusColor = new SolidColorBrush(Colors.Orange);
        }
    }

    private void LoadStartupSettings()
    {
        _startWithWindows = _startupService.IsStartWithWindowsEnabled();
        _startMinimized = _startupService.IsStartMinimizedEnabled();

        // Notify UI without triggering registry updates
        OnPropertyChanged(nameof(StartWithWindows));
        OnPropertyChanged(nameof(StartMinimized));
    }

    private void UpdateStartupRegistry()
    {
        try
        {
            _startupService.UpdateStartupSettings(StartWithWindows, StartMinimized);
        }
        catch (Exception ex)
        {
            App.EventLog?.LogError($"Failed to update startup settings: {ex.Message}", ex);
        }
    }

    private void ToggleProtection()
    {
        if (!IsAdministrator)
        {
            StatusText = "ERROR: Must run as Administrator!";
            StatusColor = new SolidColorBrush(Colors.Red);
            return;
        }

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
            _protectionService.EnableProtection();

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
            _protectionService.DisableProtection();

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
            _protectionService.InitiateReboot();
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
            if (await _updateManager.IsUpdateAvailableAsync())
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
            await _updateManager.StartUpdateAsync();
        }
        catch (Exception ex)
        {
            StatusText = "Update failed";
            App.EventLog?.LogError($"Failed to update app: {ex.Message}", ex);
        }
    }
}