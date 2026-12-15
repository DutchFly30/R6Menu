using System.Windows.Input;
using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class AimbotSettings : ObservableObject
{
    private bool _enabled;
    private double _fov = 45.0;
    private double _smoothness = 6.5;
    private string _aimBone = "Head";
    private bool _headBoneEnabled = true;
    private bool _neckBoneEnabled = true;
    private bool _chestBoneEnabled = false;
    private bool _closestTargetSelection = true;
    private string _targetPriority = "Closest to Crosshair";
    private string _teamSelection = "Enemies Only";
    private bool _visibilityCheck = true;
    private double _maxTargetDistance = 150.0;
    private bool _drawFovCircle = true;
    private bool _aimPrediction = false;
    private double _predictionScale = 1.0;
    private bool _recoilCompensation = false;
    private double _recoilStrengthX = 0.0;
    private double _recoilStrengthY = 0.0;
    private double _horizontalSensitivity = 1.0;
    private double _verticalSensitivity = 1.0;

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    public double Fov { get => _fov; set => SetField(ref _fov, value); }
    public double Smoothness { get => _smoothness; set => SetField(ref _smoothness, value); }
    public Hotkey AimKey { get; set; } = new() { ActionName = "Aimbot Activation", MouseButton = MouseButton.Right, Mode = HotkeyActivationMode.Hold };
    public string AimBone { get => _aimBone; set => SetField(ref _aimBone, value); }
    public bool HeadBoneEnabled { get => _headBoneEnabled; set => SetField(ref _headBoneEnabled, value); }
    public bool NeckBoneEnabled { get => _neckBoneEnabled; set => SetField(ref _neckBoneEnabled, value); }
    public bool ChestBoneEnabled { get => _chestBoneEnabled; set => SetField(ref _chestBoneEnabled, value); }
    public bool ClosestTargetSelection { get => _closestTargetSelection; set => SetField(ref _closestTargetSelection, value); }
    public string TargetPriority { get => _targetPriority; set => SetField(ref _targetPriority, value); }
    public string TeamSelection { get => _teamSelection; set => SetField(ref _teamSelection, value); }
    public bool VisibilityCheck { get => _visibilityCheck; set => SetField(ref _visibilityCheck, value); }
    public double MaxTargetDistance { get => _maxTargetDistance; set => SetField(ref _maxTargetDistance, value); }
    public bool DrawFovCircle { get => _drawFovCircle; set => SetField(ref _drawFovCircle, value); }
    public ColorSettings FovCircleColor { get; set; } = new("FOV Circle", 217, 38, 56, 200);
    public bool AimPrediction { get => _aimPrediction; set => SetField(ref _aimPrediction, value); }
    public double PredictionScale { get => _predictionScale; set => SetField(ref _predictionScale, value); }
    public bool RecoilCompensation { get => _recoilCompensation; set => SetField(ref _recoilCompensation, value); }
    public double RecoilStrengthX { get => _recoilStrengthX; set => SetField(ref _recoilStrengthX, value); }
    public double RecoilStrengthY { get => _recoilStrengthY; set => SetField(ref _recoilStrengthY, value); }
    public double HorizontalSensitivity { get => _horizontalSensitivity; set => SetField(ref _horizontalSensitivity, value); }
    public double VerticalSensitivity { get => _verticalSensitivity; set => SetField(ref _verticalSensitivity, value); }

    public void ResetToDefaults()
    {
        Enabled = false;
        Fov = 45.0;
        Smoothness = 6.5;
        AimKey.MouseButton = MouseButton.Right;
        AimKey.Mode = HotkeyActivationMode.Hold;
        AimBone = "Head";
        HeadBoneEnabled = true;
        NeckBoneEnabled = true;
        ChestBoneEnabled = false;
        ClosestTargetSelection = true;
        TargetPriority = "Closest to Crosshair";
        TeamSelection = "Enemies Only";
        VisibilityCheck = true;
        MaxTargetDistance = 150.0;
        DrawFovCircle = true;
        FovCircleColor.SetRgba(217, 38, 56, 200);
        AimPrediction = false;
        PredictionScale = 1.0;
        RecoilCompensation = false;
        RecoilStrengthX = 0.0;
        RecoilStrengthY = 0.0;
        HorizontalSensitivity = 1.0;
        VerticalSensitivity = 1.0;
    }
}
