using H.NotifyIcon;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using System;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace WindowsNoRebootOnUpdate.Services;

internal partial class TrayIconService : IDisposable
{
    private TaskbarIcon? _TaskbarIcon;
    private Icon? _Icon;
    private MainWindow? _MainWindow;
    private bool _Disposed;

    public void InitializeTrayIcon(MainWindow mainWindow)
    {
        _MainWindow = mainWindow;
        App.EventLog.LogInformation("Initializing tray icon...");

        _TaskbarIcon = new TaskbarIcon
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
                _Icon = new Icon(stream);
                _TaskbarIcon.UpdateIcon(_Icon);
                App.EventLog.LogInformation("Tray icon loaded from embedded resource.");
            }
            else
            {
                // Fallback: try file path for local debugging
                string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "favicon.ico");
                if (File.Exists(iconPath))
                {
                    _Icon = new Icon(iconPath);
                    _TaskbarIcon.UpdateIcon(_Icon);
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

        CreateContextMenu();
        _TaskbarIcon.ForceCreate();

        App.EventLog.LogInformation("Tray icon initialized successfully.");
    }

    private void CreateContextMenu()
    {
        if (_TaskbarIcon == null)
        {
            return;
        }

        try
        {
            MenuFlyout contextMenu = new()
            {
                Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedLeft
            };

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

            contextMenu.Items.Add(new MenuFlyoutSeparator());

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

            _TaskbarIcon.ContextFlyout = contextMenu;

            App.EventLog.LogInformation("Context menu created successfully");
        }
        catch (Exception ex)
        {
            App.EventLog.LogError("Failed to create context menu", ex);
        }
    }

    private void RestoreWindow()
    {
        if (_MainWindow == null)
        {
            App.EventLog.LogWarning("RestoreWindow called but _MainWindow is null");
            return;
        }

        try
        {
            App.EventLog.LogInformation("Attempting to restore window...");

            _MainWindow.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Normal, () =>
            {
                try
                {
                    App.EventLog.LogInformation("DispatcherQueue executing ShowWindow");
                    _MainWindow.ShowWindow();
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
        if (_MainWindow == null)
        {
            App.EventLog.LogWarning("ExitApplication called but _MainWindow is null");
            return;
        }

        try
        {
            App.EventLog.LogInformation("Application exit requested from tray icon.");

            _MainWindow.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.High, () =>
            {
                try
                {
                    App.EventLog.LogInformation("DispatcherQueue executing RequestExit");
                    _MainWindow.RequestExit();
                }
                catch (Exception ex)
                {
                    App.EventLog.LogError("Error in RequestExit on UI thread", ex);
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
        Dispose();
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
            App.EventLog?.LogInformation("Disposing TrayIconService...");
            _TaskbarIcon?.Dispose();
            _TaskbarIcon = null;
            _Icon?.Dispose();
            _Icon = null;

            _MainWindow = null;
        }

        _Disposed = true;
    }

    ~TrayIconService()
    {
        Dispose(false);
    }
}