using System.Windows.Media;
using SiegeThrowback.Core;
using SiegeThrowback.Engine;
using SiegeThrowback.Rendering;

namespace SiegeThrowback.Overlay;

public sealed class OverlayManager : IDisposable
{
    private readonly SettingsManager _settingsManager;
    private readonly GameEngine _gameEngine;
    private readonly PlayerEspRenderer _playerRenderer = new();
    private readonly GadgetEspRenderer _renderer = new();

    private OverlayWindow? _overlayWindow;
    private bool _isRunning;
    private int _boundsSyncCounter;

    public bool IsOverlayActive => _overlayWindow is { IsVisible: true };

    public OverlayManager(SettingsManager settingsManager, GameEngine gameEngine)
    {
        _settingsManager = settingsManager;
        _gameEngine = gameEngine;
    }

    public void Start()
    {
        if (_isRunning) return;
        _isRunning = true;

        _overlayWindow = new OverlayWindow();

        var s = _settingsManager.CurrentSettings;
        if (s.Esp.Enabled || s.UtilityEsp.Enabled || s.UtilityEsp.DebugGadgetScanner || s.Misc.CustomCrosshair)
        {
            _overlayWindow.Show();
            _overlayWindow.SyncBoundsToTargetWindow();
            _gameEngine.UpdateViewportSize(_overlayWindow.Width, _overlayWindow.Height);
            _overlayWindow.EnsureTopmost();
        }

        CompositionTarget.Rendering += OnCompositionTargetRendering;
    }

    public void Stop()
    {
        if (!_isRunning) return;
        _isRunning = false;

        CompositionTarget.Rendering -= OnCompositionTargetRendering;
        _overlayWindow?.Close();
        _overlayWindow = null;
    }

    private void OnCompositionTargetRendering(object? sender, EventArgs e)
    {
        if (_overlayWindow is null) return;

        var settings = _settingsManager.CurrentSettings;
        bool shouldShow = settings.Esp.Enabled || settings.UtilityEsp.Enabled || settings.UtilityEsp.DebugGadgetScanner || settings.Misc.CustomCrosshair;

        if (!shouldShow)
        {
            if (_overlayWindow.IsVisible)
            {
                _overlayWindow.Hide();
            }
            return;
        }

        if (!_overlayWindow.IsVisible)
        {
            _overlayWindow.Show();
            _overlayWindow.SyncBoundsToTargetWindow();
            _gameEngine.UpdateViewportSize(_overlayWindow.Width, _overlayWindow.Height);
            _overlayWindow.EnsureTopmost();
        }

        if (++_boundsSyncCounter >= 30)
        {
            _boundsSyncCounter = 0;
            _overlayWindow.SyncBoundsToTargetWindow();
            _gameEngine.UpdateViewportSize(_overlayWindow.Width, _overlayWindow.Height);
        }

        CameraData liveCamera = _gameEngine.GetLiveCameraForRender(_overlayWindow.Width, _overlayWindow.Height);
        _overlayWindow.RenderSnapshot(
            _playerRenderer,
            _gameEngine.CurrentPlayerFrame,
            _renderer,
            _gameEngine.CurrentSnapshot,
            settings,
            liveCamera);
    }

    public void Dispose() => Stop();
}