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
        private readonly AppWindow _appWindow;
        private readonly IntPtr _hWnd;
        private readonly TrayIconService _trayIconService;
        private readonly MainWindowViewModel _viewModel;

        public MainWindow()
        {
            this.InitializeComponent();

            // Initialize window handle and AppWindow
            _hWnd = WindowNative.GetWindowHandle(this);
            _appWindow = GetAppWindow();
            _appWindow.Title = "Windows No-Reboot Guard";

            // Initialize services
            RebootProtectionService protectionService = new();
            protectionService.Initialize(_hWnd);

            StartupRegistryService startupService = new();
            UpdateManager updateManager = new();

            // Initialize ViewModel
            _viewModel = new MainWindowViewModel(protectionService, startupService, updateManager);
            _viewModel.RequestExit += OnViewModelRequestExit;
            _viewModel.RequestHideWindow += OnViewModelRequestHideWindow;
            _viewModel.RequestShowWindow += OnViewModelRequestShowWindow;

            // Set DataContext on the root Grid element (WinUI 3 doesn't have DataContext on Window)
            RootGrid.DataContext = _viewModel;

            // Setup window events
            _appWindow.Changed += AppWindow_Changed;
            _appWindow.Closing += AppWindow_Closing;

            // Parse command line arguments and pass to ViewModel
            string[] args = Environment.GetCommandLineArgs();
            bool launchMinimized = args.Any(arg => arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

            // Initialize ViewModel (loads settings and enables protection)
            _viewModel.Initialize(launchMinimized);

            // Handle initial window visibility based on ViewModel state
            if (_viewModel.ShouldStartHidden)
            {
                _appWindow.Hide();
            }
            else
            {
                _appWindow.Show();
            }

            // Initialize Tray Icon
            _trayIconService = new TrayIconService();
            _trayIconService.InitializeTrayIcon(this);
        }

        private AppWindow GetAppWindow()
        {
            WindowId windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(_hWnd);
            return AppWindow.GetFromWindowId(windowId);
        }

        private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
        {
            if (args.DidPresenterChange && _appWindow.Presenter is OverlappedPresenter presenter)
            {
                if (presenter.State == OverlappedPresenterState.Minimized)
                {
                    // Notify ViewModel that window was minimized
                    _viewModel.OnWindowMinimized();
                }
            }
        }

        private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            _viewModel.OnWindowClosing(out bool cancel);
            args.Cancel = cancel;
        }

        private void OnViewModelRequestExit(object? sender, EventArgs e)
        {
            _trayIconService?.RemoveTrayIcon();
            Application.Current.Exit();
        }

        private void OnViewModelRequestHideWindow(object? sender, EventArgs e)
        {
            _appWindow.Hide();
        }

        private void OnViewModelRequestShowWindow(object? sender, EventArgs e)
        {
            _appWindow.Show();
        }

        // Public method for TrayIconService to show the window
        public void ShowWindow()
        {
            _viewModel.ShowWindowRequested();
        }

        // Public method for TrayIconService to request exit through ViewModel
        public void RequestExit()
        {
            try
            {
                App.EventLog?.LogInformation("RequestExit called from TrayIconService");

                if (_viewModel.ExitCommand.CanExecute(null))
                {
                    _viewModel.ExitCommand.Execute(null);
                }
                else
                {
                    App.EventLog?.LogWarning("ExitCommand.CanExecute returned false");
                    // Force exit if command can't execute
                    _trayIconService?.RemoveTrayIcon();
                    Application.Current.Exit();
                }
            }
            catch (Exception ex)
            {
                App.EventLog?.LogError($"Error in RequestExit: {ex.Message}", ex);
                // Force exit even on error
                _trayIconService?.RemoveTrayIcon();
                Application.Current.Exit();
            }
        }
    }
}