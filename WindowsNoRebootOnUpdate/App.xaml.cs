using Microsoft.UI.Xaml;

using WindowsNoRebootOnUpdate.Services;

namespace WindowsNoRebootOnUpdate;

public partial class App : Application
{
    private Window? m_window;
    public static EventLogService EventLog { get; private set; } = null!;

    public App()
    {
        // Initialize event logging FIRST
        EventLog = new EventLogService();
        EventLog.LogInformation("Application starting...");

        this.InitializeComponent();

        // Log unhandled exceptions
        this.UnhandledException += (sender, e) =>
        {
            EventLog.LogError($"Unhandled exception: {e.Message}", e.Exception);
            e.Handled = true;
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        EventLog.LogInformation("Application launched.");

        m_window = new MainWindow();
        m_window.Activate();
    }
}
