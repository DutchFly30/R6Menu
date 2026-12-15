using System.Windows;
using System.Windows.Controls;
using SiegeThrowback.Models;

namespace SiegeThrowback.Views.Controls;

public partial class ColorPickerControl : UserControl
{
    public ColorPickerControl()
    {
        InitializeComponent();
    }

    private ColorSettings? Model => DataContext as ColorSettings;

    private void PresetRed_Click(object sender, RoutedEventArgs e) => Model?.SetRgba(217, 38, 56, 255);
    private void PresetGreen_Click(object sender, RoutedEventArgs e) => Model?.SetRgba(46, 204, 113, 255);
    private void PresetBlue_Click(object sender, RoutedEventArgs e) => Model?.SetRgba(52, 152, 219, 255);
    private void PresetYellow_Click(object sender, RoutedEventArgs e) => Model?.SetRgba(241, 196, 15, 255);
    private void PresetWhite_Click(object sender, RoutedEventArgs e) => Model?.SetRgba(255, 255, 255, 255);
}
