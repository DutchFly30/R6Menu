using SiegeThrowback.Models;

namespace SiegeThrowback.Core;

public sealed class SettingsManager : ObservableObject
{
    private Configuration _activeConfiguration = new();

    public Configuration ActiveConfiguration
    {
        get => _activeConfiguration;
        set
        {
            if (SetField(ref _activeConfiguration, value))
            {
                OnPropertyChanged(nameof(CurrentSettings));
            }
        }
    }

    public MenuSettings CurrentSettings => ActiveConfiguration.Settings;

    public void ResetCurrentToDefaults()
    {
        CurrentSettings.ResetToDefaults();
        ActiveConfiguration.UpdatedAtUtc = DateTime.UtcNow;
    }
}
