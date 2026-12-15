using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SiegeThrowback.Models;

namespace SiegeThrowback.Views.Controls;

public partial class HotkeySelectorControl : UserControl
{
    private bool _isListening;

    public HotkeySelectorControl()
    {
        InitializeComponent();
        ModeCombo.ItemsSource = Enum.GetValues<HotkeyActivationMode>();
    }

    private Hotkey? BoundHotkey => DataContext as Hotkey;

    private void BindButton_Click(object sender, RoutedEventArgs e)
    {
        _isListening = true;
        BindButton.Content = "[ Press Key / Mouse ]";
        Focus();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_isListening || BoundHotkey is null) return;

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (Application.Current is App app)
        {
            app.AppManager.HotkeyManager.AssignKey(BoundHotkey, key);
            CheckConflicts(app);
        }
        else
        {
            BoundHotkey.Key = key == Key.Escape ? Key.None : key;
        }

        _isListening = false;
        BindButton.Content = BoundHotkey.DisplayName;
        e.Handled = true;
    }

    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!_isListening || BoundHotkey is null) return;

        if (Application.Current is App app)
        {
            app.AppManager.HotkeyManager.AssignMouseButton(BoundHotkey, e.ChangedButton);
            CheckConflicts(app);
        }
        else
        {
            BoundHotkey.MouseButton = e.ChangedButton;
        }

        _isListening = false;
        BindButton.Content = BoundHotkey.DisplayName;
        e.Handled = true;
    }

    private void CheckConflicts(App app)
    {
        if (BoundHotkey is null) return;
        var conflicts = app.AppManager.HotkeyManager.FindConflicts(BoundHotkey);
        if (conflicts.Count > 0)
        {
            ConflictText.Text = $"Conflict with: {string.Join(", ", conflicts.Select(c => c.ActionName))}";
            ConflictText.Visibility = Visibility.Visible;
        }
        else
        {
            ConflictText.Visibility = Visibility.Collapsed;
        }
    }
}
