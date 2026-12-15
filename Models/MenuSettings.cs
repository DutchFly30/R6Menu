using SiegeThrowback.Modules;

namespace SiegeThrowback.Models;

public sealed class MenuSettings : ObservableObject
{
    public AimbotSettings Aimbot { get; set; } = new();
    public SilentAimSettings SilentAim { get; set; } = new();
    public EspSettings Esp { get; set; } = new();
    public TeamCheckSettings TeamCheck { get; set; } = new();
    public WallCheckSettings WallCheck { get; set; } = new();
    public TriggerbotSettings Triggerbot { get; set; } = new();
    public UtilityEspSettings UtilityEsp { get; set; } = new();
    public CameraSettings Camera { get; set; } = new();
    public GlowSettings Glow { get; set; } = new();
    public MiscSettings Misc { get; set; } = new();

    public void ResetToDefaults()
    {
        Aimbot.ResetToDefaults();
        SilentAim.ResetToDefaults();
        Esp.ResetToDefaults();
        TeamCheck.ResetToDefaults();
        WallCheck.ResetToDefaults();
        Triggerbot.ResetToDefaults();
        UtilityEsp.ResetToDefaults();
        Camera.ResetToDefaults();
        Glow.ResetToDefaults();
        Misc.ResetToDefaults();
    }
}
