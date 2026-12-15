using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class EspSettings : ObservableObject
{
    private bool _enabled = true;
    private bool _boxes2D = true;
    private bool _boxes3D;
    private bool _cornerBoxes;
    private bool _skeleton = true;
    private bool _playerNames = true;
    private bool _operatorNames = true;
    private bool _healthBar = true;
    private bool _healthText = false;
    private bool _distance = true;
    private bool _snaplines = false;
    private bool _headIndicators = true;
    private bool _useVisibilityColors = true;
    private bool _useTeamColors = true;
    private double _boxThickness = 1.5;
    private double _skeletonThickness = 1.2;
    private double _maxEspDistance = 200.0;
    private double _espFontSize = 12.0;

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    public bool Boxes2D { get => _boxes2D; set => SetField(ref _boxes2D, value); }
    public bool Boxes3D { get => _boxes3D; set => SetField(ref _boxes3D, value); }
    public bool CornerBoxes { get => _cornerBoxes; set => SetField(ref _cornerBoxes, value); }
    public bool Skeleton { get => _skeleton; set => SetField(ref _skeleton, value); }
    public bool PlayerNames { get => _playerNames; set => SetField(ref _playerNames, value); }
    public bool OperatorNames { get => _operatorNames; set => SetField(ref _operatorNames, value); }
    public bool HealthBar { get => _healthBar; set => SetField(ref _healthBar, value); }
    public bool HealthText { get => _healthText; set => SetField(ref _healthText, value); }
    public bool Distance { get => _distance; set => SetField(ref _distance, value); }
    public bool Snaplines { get => _snaplines; set => SetField(ref _snaplines, value); }
    public bool HeadIndicators { get => _headIndicators; set => SetField(ref _headIndicators, value); }
    public bool UseVisibilityColors { get => _useVisibilityColors; set => SetField(ref _useVisibilityColors, value); }
    public bool UseTeamColors { get => _useTeamColors; set => SetField(ref _useTeamColors, value); }
    public double BoxThickness { get => _boxThickness; set => SetField(ref _boxThickness, value); }
    public double SkeletonThickness { get => _skeletonThickness; set => SetField(ref _skeletonThickness, value); }
    public double MaxEspDistance { get => _maxEspDistance; set => SetField(ref _maxEspDistance, value); }
    public double EspFontSize { get => _espFontSize; set => SetField(ref _espFontSize, value); }

    public ColorSettings BoxColor { get; set; } = new("2D/3D Box Color", 217, 38, 56, 255);
    public ColorSettings CornerBoxColor { get; set; } = new("Corner Box Color", 255, 80, 95, 255);
    public ColorSettings SkeletonColor { get; set; } = new("Skeleton Color", 242, 244, 248, 230);
    public ColorSettings PlayerNameColor { get; set; } = new("Player Name Color", 255, 255, 255, 255);
    public ColorSettings OperatorNameColor { get; set; } = new("Operator Name Color", 255, 195, 77, 255);
    public ColorSettings HealthBarColor { get; set; } = new("Health Bar Color", 46, 204, 113, 255);
    public ColorSettings HealthTextColor { get; set; } = new("Health Text Color", 230, 235, 240, 255);
    public ColorSettings DistanceColor { get; set; } = new("Distance Color", 160, 175, 195, 255);
    public ColorSettings SnaplineColor { get; set; } = new("Snapline Color", 217, 38, 56, 180);
    public ColorSettings HeadIndicatorColor { get; set; } = new("Head Indicator Color", 255, 65, 85, 255);

    public void ResetToDefaults()
    {
        Enabled = true;
        Boxes2D = true;
        Boxes3D = false;
        CornerBoxes = false;
        Skeleton = true;
        PlayerNames = true;
        OperatorNames = true;
        HealthBar = true;
        HealthText = false;
        Distance = true;
        Snaplines = false;
        HeadIndicators = true;
        UseVisibilityColors = true;
        UseTeamColors = true;
        BoxThickness = 1.5;
        SkeletonThickness = 1.2;
        MaxEspDistance = 200.0;
        EspFontSize = 12.0;

        BoxColor.SetRgba(217, 38, 56, 255);
        CornerBoxColor.SetRgba(255, 80, 95, 255);
        SkeletonColor.SetRgba(242, 244, 248, 230);
        PlayerNameColor.SetRgba(255, 255, 255, 255);
        OperatorNameColor.SetRgba(255, 195, 77, 255);
        HealthBarColor.SetRgba(46, 204, 113, 255);
        HealthTextColor.SetRgba(230, 235, 240, 255);
        DistanceColor.SetRgba(160, 175, 195, 255);
        SnaplineColor.SetRgba(217, 38, 56, 180);
        HeadIndicatorColor.SetRgba(255, 65, 85, 255);
    }
}
