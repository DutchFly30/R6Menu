using System.Windows.Input;
using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class SilentAimSettings : ObservableObject
{
    private bool _enabled;
    private double _fov = 25.0;
    private string _targetSelection = "Closest to Crosshair";
    private string _boneSelection = "Head";
    private string _teamFilter = "Enemies Only";
    private bool _visibilityFilter = true;
    private string _targetPriority = "Lowest Distance";
    private double _maxDistance = 120.0;

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    public Hotkey ActivationKey { get; set; } = new() { ActionName = "Silent Aim Activation", MouseButton = MouseButton.XButton1, Mode = HotkeyActivationMode.Hold };
    public double Fov { get => _fov; set => SetField(ref _fov, value); }
    public string TargetSelection { get => _targetSelection; set => SetField(ref _targetSelection, value); }
    public string BoneSelection { get => _boneSelection; set => SetField(ref _boneSelection, value); }
    public string TeamFilter { get => _teamFilter; set => SetField(ref _teamFilter, value); }
    public bool VisibilityFilter { get => _visibilityFilter; set => SetField(ref _visibilityFilter, value); }
    public string TargetPriority { get => _targetPriority; set => SetField(ref _targetPriority, value); }
    public double MaxDistance { get => _maxDistance; set => SetField(ref _maxDistance, value); }

    public void ResetToDefaults()
    {
        Enabled = false;
        ActivationKey.MouseButton = MouseButton.XButton1;
        ActivationKey.Mode = HotkeyActivationMode.Hold;
        Fov = 25.0;
        TargetSelection = "Closest to Crosshair";
        BoneSelection = "Head";
        TeamFilter = "Enemies Only";
        VisibilityFilter = true;
        TargetPriority = "Lowest Distance";
        MaxDistance = 120.0;
    }
}
