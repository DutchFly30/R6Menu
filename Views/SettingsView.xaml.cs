using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SiegeThrowback.Core;

namespace SiegeThrowback.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        Loaded += (_, _) => SyncList();
    }

    private ApplicationManager? AppMgr => (Application.Current as App)?.AppManager;

    private void SyncList()
    {
        if (AppMgr is null) return;
        AppMgr.ConfigurationManager.RefreshProfileList();
        ProfilesList.ItemsSource = AppMgr.ConfigurationManager.AvailableProfiles;
        ProfilesList.SelectedItem = AppMgr.ConfigurationManager.SelectedProfileName;
        ProfileNameBox.Text = AppMgr.ConfigurationManager.SelectedProfileName;
    }

    private void ProfilesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProfilesList.SelectedItem is string name)
        {
            ProfileNameBox.Text = name;
        }
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null) return;
        AppMgr.ConfigurationManager.CreateConfiguration(ProfileNameBox.Text);
        AppMgr.RegisterDefaultHotkeys();
        SyncList();
        AppMgr.Notify($"Created and loaded profile '{ProfileNameBox.Text}'.");
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null) return;
        AppMgr.ConfigurationManager.SaveConfiguration();
        SyncList();
        AppMgr.Notify($"Saved configuration '{AppMgr.SettingsManager.ActiveConfiguration.ProfileName}'.");
    }

    private void Load_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null || ProfilesList.SelectedItem is not string selected) return;
        if (AppMgr.ConfigurationManager.LoadConfiguration(selected))
        {
            AppMgr.RegisterDefaultHotkeys();
            SyncList();
            AppMgr.Notify($"Loaded configuration '{selected}'.");
        }
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null || ProfilesList.SelectedItem is not string selected) return;
        if (AppMgr.ConfigurationManager.RenameConfiguration(selected, ProfileNameBox.Text))
        {
            SyncList();
            AppMgr.Notify($"Renamed '{selected}' to '{ProfileNameBox.Text}'.");
        }
    }

    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null || ProfilesList.SelectedItem is not string selected) return;
        string targetName = string.IsNullOrWhiteSpace(ProfileNameBox.Text) || ProfileNameBox.Text == selected
            ? $"{selected}_Copy"
            : ProfileNameBox.Text;

        if (AppMgr.ConfigurationManager.DuplicateConfiguration(selected, targetName))
        {
            SyncList();
            AppMgr.Notify($"Duplicated '{selected}' to '{targetName}'.");
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null || ProfilesList.SelectedItem is not string selected) return;
        if (AppMgr.ConfigurationManager.DeleteConfiguration(selected))
        {
            AppMgr.RegisterDefaultHotkeys();
            SyncList();
            AppMgr.Notify($"Deleted profile '{selected}'.");
        }
        else
        {
            MessageBox.Show("The 'Default' profile cannot be deleted.", "SiegeThrowback", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null) return;
        AppMgr.SettingsManager.ResetCurrentToDefaults();
        AppMgr.ConfigurationManager.SaveConfiguration();
        AppMgr.Notify("Reset active profile to defaults.");
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null) return;
        var dlg = new OpenFileDialog { Filter = "JSON Files (*.json)|*.json" };
        if (dlg.ShowDialog() == true && AppMgr.ConfigurationManager.ImportFromJsonFile(dlg.FileName))
        {
            AppMgr.RegisterDefaultHotkeys();
            SyncList();
            AppMgr.Notify("Imported JSON configuration.");
        }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        if (AppMgr is null) return;
        var dlg = new SaveFileDialog
        {
            FileName = $"{AppMgr.SettingsManager.ActiveConfiguration.ProfileName}.json",
            Filter = "JSON Files (*.json)|*.json"
        };
        if (dlg.ShowDialog() == true)
        {
            AppMgr.ConfigurationManager.ExportToJsonFile(dlg.FileName);
            AppMgr.Notify("Exported JSON configuration.");
        }
    }
}
