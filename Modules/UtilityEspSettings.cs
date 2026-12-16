using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class UtilityEspSettings : ObservableObject
{
    private bool _enabled = true;
    private bool _grenadeIndicators = true;
    private bool _smokeIndicators = true;
    private bool _flashbangIndicators = true;
    private bool _explosiveGadgetIndicators = true;
    private bool _deployableGadgetIndicators = true;
    private double _utilityDistance = 75.0;
    private bool _utilityLabels = true;
    private bool _utilityVisibility = true;
    private bool _debugGadgetScanner;

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    public bool GrenadeIndicators { get => _grenadeIndicators; set => SetField(ref _grenadeIndicators, value); }
    public bool SmokeIndicators { get => _smokeIndicators; set => SetField(ref _smokeIndicators, value); }
    public bool FlashbangIndicators { get => _flashbangIndicators; set => SetField(ref _flashbangIndicators, value); }
    public bool ExplosiveGadgetIndicators { get => _explosiveGadgetIndicators; set => SetField(ref _explosiveGadgetIndicators, value); }
    public bool DeployableGadgetIndicators { get => _deployableGadgetIndicators; set => SetField(ref _deployableGadgetIndicators, value); }
    public double UtilityDistance { get => _utilityDistance; set => SetField(ref _utilityDistance, value); }
    public bool UtilityLabels { get => _utilityLabels; set => SetField(ref _utilityLabels, value); }
    public bool UtilityVisibility { get => _utilityVisibility; set => SetField(ref _utilityVisibility, value); }
    public bool DebugGadgetScanner { get => _debugGadgetScanner; set => SetField(ref _debugGadgetScanner, value); }

    private double _markerSize = 1.0;
    private bool _showConnectorLine = true;

    public double MarkerSize { get => _markerSize; set => SetField(ref _markerSize, value); }
    public bool ShowConnectorLine { get => _showConnectorLine; set => SetField(ref _showConnectorLine, value); }

    public ColorSettings GrenadeColor { get; set; } = new("Grenade Color", 255, 87, 34, 255);
    public ColorSettings SmokeColor { get; set; } = new("Smoke Color", 176, 190, 197, 230);
    public ColorSettings FlashbangColor { get; set; } = new("Flashbang Color", 255, 235, 59, 255);
    public ColorSettings ExplosiveGadgetColor { get; set; } = new("Explosive Gadget Color", 217, 38, 56, 255);
    public ColorSettings DeployableGadgetColor { get; set; } = new("Deployable Gadget Color", 56, 189, 248, 255);

    public void ResetToDefaults()
    {
        Enabled = true;
        GrenadeIndicators = true;
        SmokeIndicators = true;
        FlashbangIndicators = true;
        ExplosiveGadgetIndicators = true;
        DeployableGadgetIndicators = true;
        UtilityDistance = 75.0;
        UtilityLabels = true;
        UtilityVisibility = true;
        DebugGadgetScanner = false;

        GrenadeColor.SetRgba(255, 87, 34, 255);
        SmokeColor.SetRgba(176, 190, 197, 230);
        FlashbangColor.SetRgba(255, 235, 59, 255);
        ExplosiveGadgetColor.SetRgba(217, 38, 56, 255);
        DeployableGadgetColor.SetRgba(56, 189, 248, 255);
    }
}