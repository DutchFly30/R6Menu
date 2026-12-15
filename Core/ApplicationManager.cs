using SiegeThrowback.Engine;
using SiegeThrowback.Models;
using SiegeThrowback.Offsets;
using SiegeThrowback.Overlay;

namespace SiegeThrowback.Core;

public sealed class ApplicationManager : ObservableObject, IDisposable
{
    private string _statusMessage = "Ready — Offline UI & Configuration Environment";

    public SettingsManager SettingsManager { get; }
    public HotkeyManager HotkeyManager { get; }
    public ConfigurationManager ConfigurationManager { get; }
    public LegacyOffsetReference OffsetReference { get; }
    public ResolvedOffsetTable OffsetTable { get; }
    public GameEngine GameEngine { get; }
    public OverlayManager OverlayManager { get; }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    public ApplicationManager()
    {
        SettingsManager = new SettingsManager();
        HotkeyManager = new HotkeyManager();
        ConfigurationManager = new ConfigurationManager(SettingsManager);
        OffsetReference = new LegacyOffsetReference();
        OffsetTable = new ResolvedOffsetTable(OffsetReference.Database);
        GameEngine = new GameEngine(SettingsManager, OffsetTable);
        OverlayManager = new OverlayManager(SettingsManager, GameEngine);
    }

    public void Initialize()
    {
        RegisterDefaultHotkeys();
        ConfigurationManager.EnsureDefaultConfiguration();
        GameEngine.Start();
        OverlayManager.Start();
        Notify("SiegeThrowback initialized — Gadget/Utility ESP overlay active.");
    }

    public void RegisterDefaultHotkeys()
    {
        var s = SettingsManager.CurrentSettings;
        HotkeyManager.Clear();
        HotkeyManager.Register(s.Aimbot.AimKey);
        HotkeyManager.Register(s.SilentAim.ActivationKey);
        HotkeyManager.Register(s.Triggerbot.ActivationKey);
        HotkeyManager.Register(s.Misc.MenuHotkey);
    }

    public void Notify(string message)
    {
        StatusMessage = message;
    }

    public void Dispose()
    {
        OverlayManager.Dispose();
        GameEngine.Dispose();
    }
}