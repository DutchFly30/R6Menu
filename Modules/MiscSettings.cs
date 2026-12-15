using System.Windows.Input;
using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class MiscSettings : ObservableObject
{
    private bool _customCrosshair = true;
    private double _crosshairSize = 10.0;
    private double _crosshairThickness = 2.0;
    private bool _streamerMode;
    private bool _fpsDisplay = true;
    private bool _notifications = true;
    private double _interfaceScaling = 1.0;

    public bool CustomCrosshair { get => _customCrosshair; set => SetField(ref _customCrosshair, value); }
    public ColorSettings CrosshairColor { get; set; } = new("Crosshair Color", 217, 38, 56, 255);
    public double CrosshairSize { get => _crosshairSize; set => SetField(ref _crosshairSize, value); }
    public double CrosshairThickness { get => _crosshairThickness; set => SetField(ref _crosshairThickness, value); }
    public Hotkey MenuHotkey { get; set; } = new() { ActionName = "Toggle Menu", Key = Key.Insert, Mode = HotkeyActivationMode.Toggle };
    public bool StreamerMode { get => _streamerMode; set => SetField(ref _streamerMode, value); }
    public bool FpsDisplay { get => _fpsDisplay; set => SetField(ref _fpsDisplay, value); }
    public bool Notifications { get => _notifications; set => SetField(ref _notifications, value); }
    public double InterfaceScaling { get => _interfaceScaling; set => SetField(ref _interfaceScaling, value); }

    public void ResetToDefaults()
    {
        CustomCrosshair = true;
        CrosshairColor.SetRgba(217, 38, 56, 255);
        CrosshairSize = 10.0;
        CrosshairThickness = 2.0;
        MenuHotkey.Key = Key.Insert;
        MenuHotkey.Mode = HotkeyActivationMode.Toggle;
        StreamerMode = false;
        FpsDisplay = true;
        Notifications = true;
        InterfaceScaling = 1.0;
    }
}
