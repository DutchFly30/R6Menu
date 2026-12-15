using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class WallCheckSettings : ObservableObject
{
    private bool _enabled = true;
    private bool _visibilityIndicator = true;
    private string _visibilityStatusMode = "Ray / Spotted State";

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    public bool VisibilityIndicator { get => _visibilityIndicator; set => SetField(ref _visibilityIndicator, value); }
    public string VisibilityStatusMode { get => _visibilityStatusMode; set => SetField(ref _visibilityStatusMode, value); }

    public ColorSettings VisibleTargetColor { get; set; } = new("Visible Target", 46, 204, 113, 255);
    public ColorSettings OccludedTargetColor { get; set; } = new("Occluded Target", 217, 38, 56, 220);

    public void ResetToDefaults()
    {
        Enabled = true;
        VisibilityIndicator = true;
        VisibilityStatusMode = "Ray / Spotted State";
        VisibleTargetColor.SetRgba(46, 204, 113, 255);
        OccludedTargetColor.SetRgba(217, 38, 56, 220);
    }
}
