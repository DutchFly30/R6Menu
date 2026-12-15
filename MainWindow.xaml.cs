using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SiegeThrowback.Core;
using SiegeThrowback.Views;

namespace SiegeThrowback;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private ApplicationManager AppMgr => ((App)Application.Current).AppManager;

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        StatusText.Text = AppMgr.StatusMessage;
        AppMgr.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ApplicationManager.StatusMessage))
            {
                StatusText.Text = AppMgr.StatusMessage;
            }
        };
        NavigateTo("Home");
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && IsLoaded)
        {
            NavigateTo(tag);
        }
    }

    private void NavigateTo(string category)
    {
        var settings = AppMgr.SettingsManager.CurrentSettings;

        UserControl view = category switch
        {
            "Home" => new HomeView { DataContext = AppMgr.SettingsManager },
            "Aimbot" => new AimbotView { DataContext = settings.Aimbot },
            "SilentAim" => new SilentAimView { DataContext = settings.SilentAim },
            "Esp" => new EspView { DataContext = settings },
            "Triggerbot" => new TriggerbotView { DataContext = settings.Triggerbot },
            "UtilityEsp" => new UtilityEspView { DataContext = settings.UtilityEsp },
            "Camera" => new CameraView { DataContext = settings.Camera },
            "Glow" => new GlowView { DataContext = settings.Glow },
            "Misc" => new MiscView { DataContext = settings.Misc },
            "Settings" => new SettingsView { DataContext = AppMgr.ConfigurationManager },
            _ => new HomeView { DataContext = AppMgr.SettingsManager }
        };

        MainContentHost.Content = view;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        AppMgr.HotkeyManager.ProcessKeyDown(key);
    }

    private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        AppMgr.HotkeyManager.ProcessKeyUp(key);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
