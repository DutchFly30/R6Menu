using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class TeamCheckSettings : ObservableObject
{
    private bool _enabled = true;
    private bool _friendlyFilter = false;
    private bool _enemyFilter = true;
    private string _teamIdentificationMode = "Game Team ID";

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    public bool FriendlyFilter { get => _friendlyFilter; set => SetField(ref _friendlyFilter, value); }
    public bool EnemyFilter { get => _enemyFilter; set => SetField(ref _enemyFilter, value); }
    public string TeamIdentificationMode { get => _teamIdentificationMode; set => SetField(ref _teamIdentificationMode, value); }

    public ColorSettings TeamColor { get; set; } = new("Team Color", 66, 135, 245, 255);
    public ColorSettings EnemyColor { get; set; } = new("Enemy Color", 217, 38, 56, 255);
    public ColorSettings FriendlyColor { get; set; } = new("Friendly Color", 46, 204, 113, 255);

    public void ResetToDefaults()
    {
        Enabled = true;
        FriendlyFilter = false;
        EnemyFilter = true;
        TeamIdentificationMode = "Game Team ID";
        TeamColor.SetRgba(66, 135, 245, 255);
        EnemyColor.SetRgba(217, 38, 56, 255);
        FriendlyColor.SetRgba(46, 204, 113, 255);
    }
}
