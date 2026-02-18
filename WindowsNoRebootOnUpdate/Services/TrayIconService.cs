using H.NotifyIcon;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Input;

namespace WindowsNoRebootOnUpdate.Services;

internal partial class TrayIconService
{
    private TaskbarIcon? _taskbarIcon;
    private Icon? _icon;
    private MainWindow? _mainWindow;

    public void InitializeTrayIcon(MainWindow mainWindow)
    {
        _mainWindow = mainWindow;
        App.EventLog.LogInformation("Initializing tray icon...");

        _taskbarIcon = new TaskbarIcon
        {
            ToolTipText = "Windows No-Reboot Guard",

            LeftClickCommand = new DelegateCommand(() =>
            {
                App.EventLog.LogInformation("Tray icon left clicked");
            }),

            DoubleClickCommand = new DelegateCommand(() =>
            {
                App.EventLog.LogInformation("Tray icon double clicked");
                RestoreWindow();
            })
        };

        // Load icon from embedded resource
        try
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using Stream? stream = assembly.GetManifestResourceStream("WindowsNoRebootOnUpdate.Assets.favicon.ico");

            if (stream != null)
            {
                _icon = new Icon(stream);
                _taskbarIcon.UpdateIcon(_icon);
                App.EventLog.LogInformation("Tray icon loaded from embedded resource.");
            }
            else
            {
                // Fallback: try file path for local debugging
                string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "favicon.ico");
                if (File.Exists(iconPath))
                {
                    _icon = new Icon(iconPath);
                    _taskbarIcon.UpdateIcon(_icon);
                    App.EventLog.LogInformation($"Tray icon loaded from file: {iconPath}");
                }
                else
                {
                    App.EventLog.LogWarning("Icon not found in embedded resources or file path");
                }
            }
        }
        catch (Exception ex)
        {
            App.EventLog.LogError("Failed to load tray icon", ex);
        }

        // Create context menu
        CreateContextMenu();

        _taskbarIcon.ForceCreate();

        App.EventLog.LogInformation("Tray icon initialized successfully.");
    }

    private void CreateContextMenu()
    {
        if (_taskbarIcon == null)
        {
            return;
        }

        try
        {
            // Create MenuFlyout
            MenuFlyout contextMenu = new()
            {
                Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedLeft
            };

            // Show Window item
            MenuFlyoutItem showItem = new()
            {
                Text = "Show Window",
                Command = new DelegateCommand(() =>
                {
                    App.EventLog.LogInformation("Show Window menu item clicked");
                    RestoreWindow();
                })
            };
            contextMenu.Items.Add(showItem);

            // Separator
            contextMenu.Items.Add(new MenuFlyoutSeparator());

            // Exit item
            MenuFlyoutItem exitItem = new()
            {
                Text = "Exit",
                Command = new DelegateCommand(() =>
                {
                    App.EventLog.LogInformation("Exit menu item clicked");
                    ExitApplication();
                })
            };
            contextMenu.Items.Add(exitItem);

            _taskbarIcon.ContextFlyout = contextMenu;

            App.EventLog.LogInformation("Context menu created successfully");
        }
        catch (Exception ex)
        {
            App.EventLog.LogError("Failed to create context menu", ex);
        }
    }

    private void RestoreWindow()
    {
        if (_mainWindow == null)
        {
            App.EventLog.LogWarning("RestoreWindow called but _mainWindow is null");
            return;
        }

        try
        {
            App.EventLog.LogInformation("Attempting to restore window...");

            _mainWindow.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Normal, () =>
            {
                try
                {
                    App.EventLog.LogInformation("DispatcherQueue executing ShowWindow");
                    _mainWindow.ShowWindow();
                }
                catch (Exception ex)
                {
                    App.EventLog.LogError("Error in ShowWindow on UI thread", ex);
                }
            });
        }
        catch (Exception ex)
        {
            App.EventLog.LogError("Failed to restore window from tray icon", ex);
        }
    }

    private void ExitApplication()
    {
        if (_mainWindow == null)
        {
            App.EventLog.LogWarning("ExitApplication called but _mainWindow is null");
            return;
        }

        try
        {
            App.EventLog.LogInformation("Application exit requested from tray icon.");

            _mainWindow.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.High, () =>
            {
                try
                {
                    App.EventLog.LogInformation("DispatcherQueue executing RequestExit");
                    _mainWindow.RequestExit();
                }
                catch (Exception ex)
                {
                    App.EventLog.LogError("Error in RequestExit on UI thread", ex);
                    // Force exit as fallback
                    Application.Current.Exit();
                }
            });
        }
        catch (Exception ex)
        {
            App.EventLog.LogError("Failed to execute exit from tray icon", ex);
        }
    }

    public void RemoveTrayIcon()
    {
        App.EventLog.LogInformation("Removing tray icon...");
        _taskbarIcon?.Dispose();
        _taskbarIcon = null;
        _icon?.Dispose();
        _icon = null;

        _mainWindow = null;
    }

    // Simple ICommand implementation
    private class DelegateCommand : ICommand
    {
        private readonly Action _execute;

        public DelegateCommand(Action execute)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => _execute();
    }
}
