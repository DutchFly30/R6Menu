using System.Windows.Input;
using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class TriggerbotSettings : ObservableObject
{
    private bool _enabled;
    private int _reactionDelayMs = 45;
    private int _randomDelayMs = 20;
    private double _maxDistance = 100.0;
    private string _teamFilter = "Enemies Only";
    private bool _visibilityFilter = true;
    private string _triggerMode = "Single Shot";

    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }
    public Hotkey ActivationKey { get; set; } = new() { ActionName = "Triggerbot Activation", Key = Key.LeftAlt, Mode = HotkeyActivationMode.Hold };
    public int ReactionDelayMs { get => _reactionDelayMs; set => SetField(ref _reactionDelayMs, value); }
    public int RandomDelayMs { get => _randomDelayMs; set => SetField(ref _randomDelayMs, value); }
    public double MaxDistance { get => _maxDistance; set => SetField(ref _maxDistance, value); }
    public string TeamFilter { get => _teamFilter; set => SetField(ref _teamFilter, value); }
    public bool VisibilityFilter { get => _visibilityFilter; set => SetField(ref _visibilityFilter, value); }
    public string TriggerMode { get => _triggerMode; set => SetField(ref _triggerMode, value); }

    public void ResetToDefaults()
    {
        Enabled = false;
        ActivationKey.Key = Key.LeftAlt;
        ActivationKey.Mode = HotkeyActivationMode.Hold;
        ReactionDelayMs = 45;
        RandomDelayMs = 20;
        MaxDistance = 100.0;
        TeamFilter = "Enemies Only";
        VisibilityFilter = true;
        TriggerMode = "Single Shot";
    }
}
