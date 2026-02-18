using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

using System;
using System.Linq;

using WindowsNoRebootOnUpdate.Services;
using WindowsNoRebootOnUpdate.ViewModels;

using WinRT.Interop;

namespace WindowsNoRebootOnUpdate
{
    public sealed partial class MainWindow : Window
    {
        private readonly AppWindow _AppWindow;
        private readonly IntPtr _HWnd;
        private readonly TrayIconService _TrayIconService;
        private readonly MainWindowViewModel _ViewModel;
        private bool _IsClosing;

        public MainWindow()
        {
            this.InitializeComponent();

            _HWnd = WindowNative.GetWindowHandle(this);
            _AppWindow = GetAppWindow();
            _AppWindow.Title = "Windows No-Reboot Guard";

            // Initialize services
            RebootProtectionService protectionService = new();
            protectionService.Initialize(_HWnd);

            StartupRegistryService startupService = new();
            UpdateManager updateManager = new();

            // Initialize ViewModel
            _ViewModel = new MainWindowViewModel(protectionService, startupService, updateManager);

            // Subscribe to ViewModel events
            _ViewModel.RequestExit += OnViewModelRequestExit;
            _ViewModel.RequestHideWindow += OnViewModelRequestHideWindow;
            _ViewModel.RequestShowWindow += OnViewModelRequestShowWindow;

            RootGrid.DataContext = _ViewModel;

            // Setup window events
            _AppWindow.Changed += AppWindow_Changed;
            _AppWindow.Closing += AppWindow_Closing;

            // Parse command line arguments
            string[] args = Environment.GetCommandLineArgs();
            bool launchMinimized = args.Any(arg => arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

            _ViewModel.Initialize(launchMinimized);

            if (_ViewModel.ShouldStartHidden)
            {
                _AppWindow.Hide();
            }
            else
            {
                _AppWindow.Show();
            }

            _TrayIconService = new TrayIconService();
            _TrayIconService.InitializeTrayIcon(this);
        }

        private AppWindow GetAppWindow()
        {
            WindowId windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(_HWnd);
            return AppWindow.GetFromWindowId(windowId);
        }

        private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
        {
            if (args.DidPresenterChange && _AppWindow.Presenter is OverlappedPresenter presenter)
            {
                if (presenter.State == OverlappedPresenterState.Minimized)
                {
                    _ViewModel.OnWindowMinimized();
                }
            }
        }

        private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            if (_IsClosing)
            {
                return;
            }

            _ViewModel.OnWindowClosing(out bool cancel);

            if (!cancel)
            {
                _IsClosing = true;
                Cleanup();
            }

            args.Cancel = cancel;
        }

        private void OnViewModelRequestExit(object? sender, EventArgs e)
        {
            if (_IsClosing)
            {
                return;
            }

            _IsClosing = true;
            Cleanup();
            Application.Current.Exit();
        }

        private void OnViewModelRequestHideWindow(object? sender, EventArgs e)
        {
            _AppWindow.Hide();
        }

        private void OnViewModelRequestShowWindow(object? sender, EventArgs e)
        {
            _AppWindow.Show();
        }

        public void ShowWindow()
        {
            _ViewModel.ShowWindowRequested();
        }

        public void RequestExit()
        {
            try
            {
                App.EventLog?.LogInformation("RequestExit called from TrayIconService");

                if (_ViewModel.ExitCommand.CanExecute(null))
                {
                    _ViewModel.ExitCommand.Execute(null);
                }
                else
                {
                    App.EventLog?.LogWarning("ExitCommand.CanExecute returned false");
                    _IsClosing = true;
                    Cleanup();
                    Application.Current.Exit();
                }
            }
            catch (Exception ex)
            {
                App.EventLog?.LogError($"Error in RequestExit: {ex.Message}", ex);
                _IsClosing = true;
                Cleanup();
                Application.Current.Exit();
            }
        }

        private void Cleanup()
        {
            App.EventLog?.LogInformation("Cleaning up MainWindow resources...");

            try
            {
                // Unsubscribe from ViewModel events
                _ViewModel.RequestExit -= OnViewModelRequestExit;
                _ViewModel.RequestHideWindow -= OnViewModelRequestHideWindow;
                _ViewModel.RequestShowWindow -= OnViewModelRequestShowWindow;

                // Unsubscribe from AppWindow events
                _AppWindow.Changed -= AppWindow_Changed;
                _AppWindow.Closing -= AppWindow_Closing;

                // Dispose tray icon
                _TrayIconService?.Dispose();

                App.EventLog?.LogInformation("MainWindow cleanup completed");
            }
            catch (Exception ex)
            {
                App.EventLog?.LogError($"Error during cleanup: {ex.Message}", ex);
            }
        }
    }
}