using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SiegeThrowback.Offsets;

namespace SiegeThrowback.Views;

public partial class HomeView : UserControl
{
    private readonly LegacyOffsetReference _reference = new();

    public HomeView()
    {
        InitializeComponent();
        var nsItems = new List<string> { "All" };
        nsItems.AddRange(_reference.Namespaces);
        NamespaceCombo.ItemsSource = nsItems;
        NamespaceCombo.SelectedIndex = 0;
        RefreshGrid();
    }

    private void FilterChanged(object sender, EventArgs e) => RefreshGrid();

    private void RefreshGrid()
    {
        if (OffsetsGrid is null) return;
        string? ns = NamespaceCombo.SelectedItem as string;
        OffsetsGrid.ItemsSource = _reference.FindByName(SearchBox.Text, ns);
    }

    private void ExportOffsets_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            FileName = "LegacyOffsetDatabase.json",
            Filter = "JSON Files (*.json)|*.json"
        };
        if (dlg.ShowDialog() == true)
        {
            _reference.SaveJson(dlg.FileName);
            MessageBox.Show("Legacy offset reference exported to JSON.", "SiegeThrowback", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
