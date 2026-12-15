using System.IO;
using System.Windows;
using System.Windows.Threading;
using SiegeThrowback.Core;

namespace SiegeThrowback;

public partial class App : Application
{
    private bool _isShowingErrorDialog;

    public ApplicationManager AppManager { get; } = new();

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppManager.Initialize();

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();

        AppManager.GameEngine.MenuToggleRequested += () =>
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (mainWindow.IsVisible)
                {
                    mainWindow.Hide();
                }
                else
                {
                    mainWindow.Show();
                    mainWindow.Activate();
                }
            });
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppManager.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        string logPath = WriteCrashLog(e.Exception, "DispatcherUnhandledException");

        if (_isShowingErrorDialog) return;
        _isShowingErrorDialog = true;
        try
        {
            MessageBox.Show(
                $"Er is een fout opgetreden:\n\n{e.Exception.GetBaseException().Message}\n\nLogbestand: {logPath}",
                "SiegeThrowback - Fout",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            _isShowingErrorDialog = false;
        }
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            WriteCrashLog(ex, "AppDomainUnhandledException");
        }
    }

    private static string WriteCrashLog(Exception ex, string source)
    {
        string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
        string entry = $"[{DateTime.UtcNow:O}] ({source}) {ex}\n----------------------------------------\n";
        try
        {
            File.AppendAllText(logPath, entry);
        }
        catch
        {
            // Ignore secondary IO error
        }
        return logPath;
    }
}