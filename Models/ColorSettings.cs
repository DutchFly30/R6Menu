using System.Globalization;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace SiegeThrowback.Models;

public sealed class ColorSettings : ObservableObject
{
    private byte _r = 217;
    private byte _g = 38;
    private byte _b = 56;
    private byte _a = 255;
    private string _label = "Custom Color";

    public ColorSettings() { }

    public ColorSettings(string label, byte r, byte g, byte b, byte a = 255)
    {
        _label = label;
        _r = r;
        _g = g;
        _b = b;
        _a = a;
    }

    public string Label
    {
        get => _label;
        set => SetField(ref _label, value);
    }

    public byte R
    {
        get => _r;
        set { if (SetField(ref _r, value)) NotifyColorChanged(); }
    }

    public byte G
    {
        get => _g;
        set { if (SetField(ref _g, value)) NotifyColorChanged(); }
    }

    public byte B
    {
        get => _b;
        set { if (SetField(ref _b, value)) NotifyColorChanged(); }
    }

    public byte A
    {
        get => _a;
        set { if (SetField(ref _a, value)) NotifyColorChanged(); }
    }

    public string HexCode
    {
        get => $"#{A:X2}{R:X2}{G:X2}{B:X2}";
        set => TrySetHex(value);
    }

    [JsonIgnore]
    public Color MediaColor => Color.FromArgb(A, R, G, B);

    [JsonIgnore]
    public SolidColorBrush MediaBrush
    {
        get
        {
            var brush = new SolidColorBrush(MediaColor);
            brush.Freeze();
            return brush;
        }
    }

    public bool TrySetHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return false;
        string cleaned = hex.Trim().TrimStart('#');

        if (cleaned.Length == 6 &&
            byte.TryParse(cleaned[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) &&
            byte.TryParse(cleaned[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) &&
            byte.TryParse(cleaned[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
        {
            _r = r; _g = g; _b = b;
            NotifyColorChanged();
            return true;
        }

        if (cleaned.Length == 8 &&
            byte.TryParse(cleaned[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte a) &&
            byte.TryParse(cleaned[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r8) &&
            byte.TryParse(cleaned[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g8) &&
            byte.TryParse(cleaned[6..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b8))
        {
            _a = a; _r = r8; _g = g8; _b = b8;
            NotifyColorChanged();
            return true;
        }
        return false;
    }

    public void SetRgba(byte r, byte g, byte b, byte a = 255)
    {
        _r = r; _g = g; _b = b; _a = a;
        NotifyColorChanged();
    }

    private void NotifyColorChanged()
    {
        OnPropertyChanged(nameof(R));
        OnPropertyChanged(nameof(G));
        OnPropertyChanged(nameof(B));
        OnPropertyChanged(nameof(A));
        OnPropertyChanged(nameof(HexCode));
        OnPropertyChanged(nameof(MediaColor));
        OnPropertyChanged(nameof(MediaBrush));
    }
}
