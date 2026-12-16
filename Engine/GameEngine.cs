using SiegeThrowback.Core;
using SiegeThrowback.Engine;
using SiegeThrowback.Models;
using SiegeThrowback.Modules;
using SiegeThrowback.Offsets;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace SiegeThrowback.Engine;

public sealed class GameEngine : IDisposable
{
    private const string TargetProcessName = "RainbowSix";

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint uPeriod);

    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint uPeriod);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(nint hProcess, out uint lpExitCode);

    private readonly Dictionary<ulong, (string PlayerName, string OperatorName, int TeamId)> _entityMetaCache = new();

    private readonly SettingsManager _settingsManager;
    private readonly ResolvedOffsetTable _offsetTable;
    private readonly HotkeyManager _hotkeyManager;
    private readonly LegacyOffsetDatabase _offsetDatabase;
    private readonly ProcessMemory _memory = new();
    private readonly GlobalInputService _inputService = new();
    private readonly CombatController _combat = new();

    private readonly byte[] _camBuf = new byte[0x80];
    private readonly byte[] _renderCamBuf = new byte[0x40];
    private readonly byte[] _skelBuf = new byte[0x1100];
    private readonly ulong[] _entityPtrBuf = new ulong[128];
    private readonly ulong[] _gadgetPtrBuf = new ulong[512];
    private readonly Dictionary<ulong, GadgetCategory> _gadgetCatCache = new();
    private readonly Dictionary<ulong, ulong> _spottedCompCache = new();

    private ResolvedOffsets? _offsets;
    private CancellationTokenSource? _cts;
    private Task? _workerTask;
    private long _lastAttachAttemptMs;
    private long _lastScanAttemptMs;
    private bool _wasInMatch;

    // Glow backup state
    private static readonly uint[] GlowBackupOffsets = { 0x110, 0x114, 0x118, 0x11C, 0x130, 0x134, 0x138 };
    private ulong _glowAddr;
    private float[]? _glowBackup;
    private long _lastGlowWriteMs;

    // FOV backup state
    private ulong _fovAddr;
    private float _fovBackup;
    private ulong _cachedLiveFovBase;
    private float _fovScaleBackup;
    private float _lastResolvedFovDeg = 60f;
    private long _lastFovScanMs;

    // Local player & camera cache
    private long _lastLocalCheckMs;
    private long _lastCacheCleanupMs;
    private ulong _cachedLocalEnt;
    private ulong _cachedLocalPawn;

    private ulong _cachedCamObj;
    private uint _cachedCamOff;
    private float _aspectRatio = 1.7778f;
    private string _cachedCamLabel = "Niet gevonden";
    private bool _cachedCamIsManager;
    private uint _cachedFovXOff;
    private uint _cachedFovYOff;
    private bool _cachedFovIsRadians;
    private long _lastFovOffsetScanMs;
    private string _gadgetDebugSummary = "[GADGET DEBUG] Wachten op scan...";
    private static readonly uint[] GadgetManagerPoolOffsets = { 0x40, 0x38, 0x48, 0x50, 0x60, 0x70, 0x88 };
    private long _lastCamScanMs;
    private long _lastCamPtrVerifyMs;

    private double _viewportWidth = 1920.0;
    private double _viewportHeight = 1080.0;

    private volatile GameFrameSnapshot _currentPlayerFrame = new();
    private volatile RenderFrameSnapshot _currentSnapshot = RenderFrameSnapshot.Empty;

    public GameFrameSnapshot CurrentPlayerFrame => _currentPlayerFrame;
    public GameFrameSnapshot LatestSnapshot => _currentPlayerFrame;
    public RenderFrameSnapshot CurrentSnapshot => _currentSnapshot;
    public ResolvedOffsets? Offsets => _offsets;

    public bool SimulationPreviewEnabled { get; set; }

    public int ScreenWidth
    {
        get => (int)Math.Round(_viewportWidth);
        set => UpdateViewportSize(value, _viewportHeight);
    }

    public int ScreenHeight
    {
        get => (int)Math.Round(_viewportHeight);
        set => UpdateViewportSize(_viewportWidth, value);
    }

    public event Action<string>? StatusChanged;
    public event Action? MenuToggleRequested;
    public event Action<RenderFrameSnapshot>? FrameUpdated;

    public GameEngine(
        SettingsManager settingsManager,
        ResolvedOffsetTable offsetTable,
        HotkeyManager? hotkeyManager = null,
        LegacyOffsetDatabase? offsetDatabase = null)
    {
        _settingsManager = settingsManager;
        _offsetTable = offsetTable;
        _offsetDatabase = offsetDatabase ?? new LegacyOffsetDatabase();

        if (hotkeyManager is not null)
        {
            _hotkeyManager = hotkeyManager;
        }
        else
        {
            _hotkeyManager = new HotkeyManager();
            var s = _settingsManager.CurrentSettings;
            _hotkeyManager.Register(s.Aimbot.AimKey);
            _hotkeyManager.Register(s.SilentAim.ActivationKey);
            _hotkeyManager.Register(s.Triggerbot.ActivationKey);
            _hotkeyManager.Register(s.Misc.MenuHotkey);
        }

        _inputService.MenuToggleRequested += () => MenuToggleRequested?.Invoke();
    }

    public void UpdateViewportSize(double width, double height)
    {
        if (width > 1.0 && height > 1.0)
        {
            _viewportWidth = width;
            _viewportHeight = height;
            _aspectRatio = (float)(width / height);
        }
    }

    public void Start()
    {
        if (_workerTask is not null) return;
        timeBeginPeriod(1);
        _cts = new CancellationTokenSource();
        _workerTask = Task.Run(() => PollLoopAsync(_cts.Token));
    }

    public void Stop()
    {
        if (_cts is null) return;
        _cts.Cancel();
        try
        {
            _workerTask?.Wait(500);
        }
        catch
        {
            // Ignore cancellation exception
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            _workerTask = null;
            _memory.Detach();
            ResetCaches();
            timeEndPeriod(1);
        }
    }

    private void ResetCaches()
    {
        _gadgetCatCache.Clear();
        _spottedCompCache.Clear();
        _cachedLocalEnt = 0;
        _cachedLocalPawn = 0;
        Volatile.Write(ref _cachedCamObj, 0);
        Volatile.Write(ref _cachedCamOff, 0);
        _cachedCamLabel = "Niet gevonden";
        Volatile.Write(ref _cachedLiveFovBase, 0);
        _fovScaleBackup = 0;
        _glowAddr = 0;
        _glowBackup = null;
        _fovAddr = 0;
        _cachedCamIsManager = false;
        _cachedFovXOff = 0;
        _cachedFovYOff = 0;
        _cachedFovIsRadians = false;
        _lastFovOffsetScanMs = 0;
    }

    private ulong Root(uint offset) => offset == 0 ? 0 : _memory.Ptr(_memory.BaseAddress + offset);

    private ulong ResolveSkeleton(ulong pawn, ulong entity)
    {
        ulong mainComp = pawn != 0 ? _memory.Ptr(pawn + 0xD8) : 0;
        ulong skel = mainComp != 0 ? _memory.Ptr(mainComp + 0xD0) : 0;
        if (skel != 0) return skel;

        if (entity != 0)
        {
            ulong entSkel = _memory.Ptr(entity + 0x20);
            if (entSkel != 0) return entSkel;
        }

        return pawn != 0 ? _memory.Ptr(pawn + 0x20) : 0;
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(8));
        var fpsWatch = Stopwatch.StartNew();
        int frames = 0;
        double measuredFps = 0.0;

        while (!ct.IsCancellationRequested && await timer.WaitForNextTickAsync(ct))
        {
            frames++;
            if (fpsWatch.ElapsedMilliseconds >= 500)
            {
                measuredFps = frames * 1000.0 / fpsWatch.ElapsedMilliseconds;
                frames = 0;
                fpsWatch.Restart();
            }

            try
            {
                Tick(measuredFps);
            }
            catch
            {
                _currentPlayerFrame = new GameFrameSnapshot { IsGameAttached = _memory.IsAttached };
                PublishSnapshot(new RenderFrameSnapshot(Array.Empty<ProjectedGadget>(), _memory.IsAttached, measuredFps, DateTime.UtcNow));
            }
        }
    }

    private bool IsTargetProcessRunning() =>
        _memory.IsAttached && GetExitCodeProcess(_memory.Handle, out uint code) && code == 259;

    private void Tick(double tickFps)
    {
        MenuSettings settings = _settingsManager.CurrentSettings;
        _inputService.Poll(_hotkeyManager, settings.Misc.MenuHotkey);

        long now = Environment.TickCount64;
        if (!IsTargetProcessRunning())
        {
            if (_memory.IsAttached)
            {
                _memory.Detach();
                ResetCaches();
                _offsets = null;
                _wasInMatch = false;
                StatusChanged?.Invoke("RainbowSix.exe afgesloten — wachten op game...");
            }

            if (now - _lastAttachAttemptMs >= 1500)
            {
                _lastAttachAttemptMs = now;
                if (_memory.Attach(TargetProcessName))
                {
                    ResetCaches();
                    ResolveAndSyncOffsets();
                    _lastScanAttemptMs = now;
                    StatusChanged?.Invoke($"Gekoppeld aan RainbowSix.exe (PID {_memory.ProcessId}) — {_offsets?.SignaturesMatchedCount ?? 0} signatures gematcht.");
                }
            }

            if (!_memory.IsAttached)
            {
                _currentPlayerFrame = new GameFrameSnapshot { IsGameAttached = false };
                PublishSnapshot(new RenderFrameSnapshot(Array.Empty<ProjectedGadget>(), false, tickFps, DateTime.UtcNow));
                return;
            }
        }

        if (_offsets is null || (_offsets.SignaturesMatchedCount == 0 && now - _lastScanAttemptMs >= 3000))
        {
            _lastScanAttemptMs = now;
            ResolveAndSyncOffsets();
        }

        if (_offsets is null)
            return;

        ApplyGlow(settings, _offsets);
        ApplyFov(settings, _offsets);

        var (playerFrame, projectedGadgets) = ReadWorldFrame(settings, _offsets);
        _currentPlayerFrame = playerFrame;

        if (playerFrame.IsInMatch && !_wasInMatch)
        {
            _wasInMatch = true;
            Volatile.Write(ref _cachedCamObj, 0);
            _cachedLocalEnt = 0;
            _cachedLocalPawn = 0;
            _entityMetaCache.Clear();
        }
        else if (!playerFrame.IsInMatch && _wasInMatch)
        {
            _wasInMatch = false;
            Volatile.Write(ref _cachedCamObj, 0);
            _entityMetaCache.Clear();
        }

        _combat.Update(playerFrame, settings, ScreenWidth, ScreenHeight);
        PublishSnapshot(new RenderFrameSnapshot(projectedGadgets, playerFrame.IsGameAttached, tickFps, DateTime.UtcNow, _gadgetDebugSummary));
    }

    private void ResolveAndSyncOffsets()
    {
        var resolved = AobScanner.ResolveAll(_memory, _offsetDatabase);
        _offsets = resolved;

        _offsetTable.Override("game_manager", resolved.GameManager);
        _offsetTable.Override("fov_manager", resolved.FovManager);
        _offsetTable.Override("status_manager", resolved.StatusManager);
        _offsetTable.Override("network_manager", resolved.NetworkManager);
        _offsetTable.Override("round_manager", resolved.RoundManager);
        _offsetTable.Override("glow_manager", resolved.GlowManager);
        _offsetTable.Override("skin_manager", resolved.SkinManager);
        _offsetTable.Override("camrea_manager", resolved.CameraManager);
        _offsetTable.Override("game_profile", resolved.GameProfile);
        _offsetTable.Override("gadget_manager", resolved.GadgetManager);
    }

    private void PublishSnapshot(RenderFrameSnapshot snapshot)
    {
        _currentSnapshot = snapshot;
        FrameUpdated?.Invoke(snapshot);
    }

    // ---------- Glow & Chams ----------
    private void ApplyGlow(MenuSettings settings, ResolvedOffsets off)
    {
        ulong glowMgr = Root(off.GlowManager);
        ulong g = glowMgr == 0 ? 0 : _memory.Ptr(glowMgr + off.GlowBase);

        if (!settings.Glow.Enabled)
        {
            if (_glowBackup is not null && g == _glowAddr && g != 0)
            {
                for (int i = 0; i < GlowBackupOffsets.Length; i++)
                    _memory.Write(_glowAddr + GlowBackupOffsets[i], _glowBackup[i]);
            }
            _glowAddr = 0;
            _glowBackup = null;
            return;
        }

        if (g == 0) return;
        long now = Environment.TickCount64;
        if (g == _glowAddr && now - _lastGlowWriteMs < 100)
            return;

        if (g != _glowAddr)
        {
            var values = GlowBackupOffsets.Select(o => _memory.Float(g + o)).ToArray();
            if (values.Any(v => v is null)) return;
            _glowBackup = values.Select(v => v!.Value).ToArray();
            _glowAddr = g;
        }

        _lastGlowWriteMs = now;
        uint rOff = off.GlowRed != 0 ? off.GlowRed : 0x110u;
        uint gOff = off.GlowGreen != 0 ? off.GlowGreen : 0x114u;
        uint bOff = off.GlowBlue != 0 ? off.GlowBlue : 0x118u;
        uint dOff = off.GlowDistance != 0 ? off.GlowDistance : 0x130u;

        _memory.Write(g + rOff, settings.Glow.GlowRed);
        _memory.Write(g + gOff, settings.Glow.GlowGreen);
        _memory.Write(g + bOff, settings.Glow.GlowBlue);
        _memory.Write(g + 0x11Cu, settings.Glow.GlowAlpha);
        _memory.Write(g + 0x138u, settings.Glow.GlowAlpha);
        _memory.Write(g + dOff, 0.0f);
        _memory.Write(g + dOff + 0x4u, settings.Glow.GlowDistance);
    }

    // ---------- FOV ----------
    private ulong LiveFovBase(ResolvedOffsets off)
    {
        ulong cached = Volatile.Read(ref _cachedLiveFovBase);
        if (cached != 0 && _memory.Float(cached + 0x38) is >= 0.15f and <= 2.4f)
            return cached;

        long now = Environment.TickCount64;
        if (now - _lastFovScanMs < 500) return 0;
        _lastFovScanMs = now;

        Volatile.Write(ref _cachedLiveFovBase, 0);

        uint[] fovRvas = off.FovManager != 0 && off.FovManager != 0x51CB730u
            ? new[] { off.FovManager, 0x51CB730u }
            : new[] { 0x51CB730u };

        foreach (uint rva in fovRvas)
        {
            ulong fm = Root(rva);
            if (fm == 0) continue;

            ulong p1 = _memory.Ptr(fm + 0x28);
            ulong p2 = p1 != 0 ? _memory.Ptr(p1 + 0x0) : 0;
            if (p2 != 0 && _memory.Float(p2 + 0x38) is >= 0.15f and <= 2.4f)
            {
                Volatile.Write(ref _cachedLiveFovBase, p2);
                return p2;
            }

            ulong alt1 = _memory.Ptr(fm + 0x0);
            ulong alt2 = alt1 != 0 ? _memory.Ptr(alt1 + 0x28) : 0;
            if (alt2 != 0 && _memory.Float(alt2 + 0x38) is >= 0.15f and <= 2.4f)
            {
                Volatile.Write(ref _cachedLiveFovBase, alt2);
                return alt2;
            }
        }

        return 0;
    }

    private void ApplyFov(MenuSettings settings, ResolvedOffsets off)
    {
        float worldFov = (float)settings.Camera.CameraFov;
        if (worldFov is < 55f or > 150f) return;

        ulong sm = Root(off.SettingsManager);
        ulong sAddr = (sm != 0 && off.FovSetting != 0) ? sm + off.FovSetting : 0;
        if (sAddr != 0)
        {
            if (sAddr != _fovAddr && _memory.Float(sAddr) is { } old and >= 40f and <= 170f)
            {
                _fovBackup = old;
                _fovAddr = sAddr;
            }
            _memory.Write(sAddr, worldFov);
        }

        ulong live = LiveFovBase(off);
        if (live != 0)
        {
            bool isAds = (GetAsyncKeyState(0x02) & 0x8000) != 0;
            if (sAddr == 0 && !isAds && _memory.Float(live + 0x38) is { } curWorld and >= 0.4f and <= 2.4f)
            {
                if (_fovScaleBackup == 0) _fovScaleBackup = curWorld;
                float worldScale = Math.Clamp(worldFov / 90f, 0.65f, 1.75f);
                _memory.Write(live + 0x38, worldScale);
            }
        }
    }

    // ---------- Entity-lijsten & Local Player ----------
    private int ReadMaskedCount(ulong addr) => (_memory.Int(addr) ?? 0) & 0x3FF;

    private IEnumerable<(ulong list, int count)> GetAllEntityLists(ResolvedOffsets off)
    {
        ulong gm = Root(off.GameManager);
        if (gm == 0) yield break;

        var seen = new HashSet<ulong>();

        if (off.EntityList != 0)
        {
            ulong list = _memory.Ptr(gm + off.EntityList);
            uint countOff = off.EntityCount != 0 ? off.EntityCount : off.EntityList + 0x8;
            int count = ReadMaskedCount(gm + countOff);
            if (list != 0 && count is >= 1 and <= 128 && seen.Add(list))
                yield return (list, count);
        }

        foreach (uint fallbackOff in new uint[] { 0x1C8, 0xB8 })
        {
            if (fallbackOff == off.EntityList) continue;
            ulong list = _memory.Ptr(gm + fallbackOff);
            int count = ReadMaskedCount(gm + fallbackOff + 0x8);
            if (list != 0 && count is >= 1 and <= 128 && seen.Add(list))
                yield return (list, count);
        }
    }

    private ulong ResolvePawnFromEntity(ulong entity, ResolvedOffsets off)
    {
        if (off.EntityPawn != 0)
        {
            ulong p = _memory.Ptr(entity + off.EntityPawn);
            if (p != 0) return p;
        }
        if (off.EntityChain1 != 0)
        {
            ulong c1 = _memory.Ptr(entity + off.EntityChain1);
            ulong c2 = c1 == 0 ? 0 : _memory.Ptr(c1 + off.EntityChain2);
            ulong c3 = c2 == 0 ? 0 : _memory.Ptr(c2 + off.EntityChain3);
            if (c3 != 0) return c3;
        }
        return 0;
    }

    private void RefreshLocalPlayer(ResolvedOffsets off)
    {
        long now = Environment.TickCount64;
        if (now - _lastLocalCheckMs < 600 && _cachedLocalEnt != 0) return;
        _lastLocalCheckMs = now;

        ulong gp = Root(off.GameProfile);
        if (gp == 0) { _cachedLocalEnt = 0; _cachedLocalPawn = 0; return; }
        ulong p1 = _memory.Ptr(gp + 0x78);
        ulong p2 = p1 == 0 ? 0 : _memory.Ptr(p1 + 0x0);
        _cachedLocalEnt = p2 == 0 ? 0 : _memory.Ptr(p2 + 0x28);
        _cachedLocalPawn = _cachedLocalEnt != 0 ? ResolvePawnFromEntity(_cachedLocalEnt, off) : 0;
    }

    private ulong ResolveSpottedComponent(ulong pawn)
    {
        if (pawn == 0) return 0;

        long now = Environment.TickCount64;
        if (now - _lastCacheCleanupMs > 4000)
        {
            _lastCacheCleanupMs = now;
            if (_spottedCompCache.Count > 128) _spottedCompCache.Clear();
        }

        if (_spottedCompCache.TryGetValue(pawn, out ulong cached))
            return cached;

        ulong mainComp = _memory.Ptr(pawn + 0xD8);
        if (mainComp == 0)
        {
            _spottedCompCache[pawn] = 0;
            return 0;
        }

        for (uint off = 0; off <= 0x78; off += 0x8)
        {
            ulong comp = _memory.Ptr(mainComp + off);
            if (comp == 0) continue;
            byte? b1 = _memory.Byte(comp + 0x532);
            byte? b2 = _memory.Byte(comp + 0x534);
            if (b1 is 0 or 1 && b2 is 0 or 1)
            {
                _spottedCompCache[pawn] = comp;
                return comp;
            }
        }

        _spottedCompCache[pawn] = 0;
        return 0;
    }

    private bool CheckPawnVisible(ulong pawn, ulong entity, ResolvedOffsets off)
    {
        ulong comp = ResolveSpottedComponent(pawn);
        if (comp != 0)
        {
            byte? los = _memory.Byte(comp + 0x532);
            if (los is 0 or 1)
                return los.Value == 1;
        }

        if (off.SpottedChain1 != 0 && off.SpottedChain2 != 0)
        {
            ulong spPawn = pawn != 0 ? _memory.Ptr(pawn + off.SpottedChain1) : 0;
            if (spPawn != 0 && _memory.Byte(spPawn + off.SpottedChain2) is { } bPawn)
                return bPawn == 1;

            ulong spEnt = entity != 0 ? _memory.Ptr(entity + off.SpottedChain1) : 0;
            if (spEnt != 0 && _memory.Byte(spEnt + off.SpottedChain2) is { } bEnt)
                return bEnt == 1;
        }
        return true;
    }

    // ---------- 3D Camera ----------
    private static Vector3 ReadVec3FromBuf(byte[] buf, int off) =>
        new(BitConverter.ToSingle(buf, off), BitConverter.ToSingle(buf, off + 4), BitConverter.ToSingle(buf, off + 8));

    private static bool IsOrthonormalCamera(Vector3 r, Vector3 u, Vector3 f, Vector3 t)
    {
        if (float.IsNaN(r.X) || float.IsNaN(u.X) || float.IsNaN(f.X) || float.IsNaN(t.X)) return false;
        if (Math.Abs(r.Length() - 1f) > 0.08f) return false;
        if (Math.Abs(u.Length() - 1f) > 0.08f) return false;
        if (Math.Abs(f.Length() - 1f) > 0.08f) return false;
        if (u.Z <= 0.02f) return false;

        if (Math.Abs(Vector3.Dot(r, u)) > 0.08f) return false;
        if (Math.Abs(Vector3.Dot(r, f)) > 0.08f) return false;
        if (Math.Abs(Vector3.Dot(u, f)) > 0.08f) return false;

        return t.Length() > 0.05f && Math.Abs(t.X) < 5000f && Math.Abs(t.Y) < 5000f && Math.Abs(t.Z) < 1500f;
    }

    private float _hipfireScale38;

    private float ResolveLiveZoomScale(ulong liveFovBase, float vFovDeg, bool isAds)
    {
        if (liveFovBase == 0) return 1.0f;

        if (_memory.Float(liveFovBase + 0x38) is not { } curScale || curScale is < 0.15f or > 2.4f)
            return 1.0f;

        float expectedHip = _fovScaleBackup > 0.4f
            ? _fovScaleBackup
            : Math.Clamp(vFovDeg / 90f, 0.65f, 1.75f);

        // Kalibreer hipfire-baseline alleen wanneer we niet in ADS zijn en de waarde dicht bij verwacht ligt
        if (!isAds && MathF.Abs(curScale - expectedHip) <= 0.12f)
        {
            _hipfireScale38 = curScale;
            return 1.0f;
        }

        float hipBase = _hipfireScale38 > 0.4f ? _hipfireScale38 : expectedHip;
        if (curScale < hipBase - 0.02f)
        {
            // Werkt zowel voor Hold ADS als Toggle ADS en alle vizieren
            return Math.Clamp(curScale / hipBase, 0.20f, 1.0f);
        }

        return 1.0f;
    }

    private (float fx, float fy) GetStableFovTangents(ResolvedOffsets off)
    {
        float vFovDeg = 60f;
        ulong sm = Root(off.SettingsManager);
        if (sm != 0 && off.FovSetting != 0 && _memory.Float(sm + off.FovSetting) is { } deg and >= 50f and <= 160f)
            vFovDeg = deg;
        else if (_settingsManager.CurrentSettings.Camera.CameraFov is >= 50 and <= 160)
            vFovDeg = (float)_settingsManager.CurrentSettings.Camera.CameraFov;

        _lastResolvedFovDeg = vFovDeg;

        bool isAds = (GetAsyncKeyState(0x02) & 0x8000) != 0;
        float zoomScale = ResolveLiveZoomScale(LiveFovBase(off), vFovDeg, isAds);

        float tanHalfV = MathF.Tan(vFovDeg * 0.5f * (MathF.PI / 180f)) * zoomScale;
        float aspect = _aspectRatio is >= 1.1f and <= 3.6f ? _aspectRatio : 1.7778f;
        return (tanHalfV * aspect, tanHalfV);
    }

    private (float fx, float fy) GetFastRenderFovTangents()
    {
        float vFovDeg = _lastResolvedFovDeg is >= 50f and <= 160f
            ? _lastResolvedFovDeg
            : (_settingsManager.CurrentSettings.Camera.CameraFov is >= 50 and <= 160
                ? (float)_settingsManager.CurrentSettings.Camera.CameraFov
                : 60f);

        bool isAds = (GetAsyncKeyState(0x02) & 0x8000) != 0;
        float zoomScale = ResolveLiveZoomScale(Volatile.Read(ref _cachedLiveFovBase), vFovDeg, isAds);

        float tanHalfV = MathF.Tan(vFovDeg * 0.5f * (MathF.PI / 180f)) * zoomScale;
        float aspect = _aspectRatio is >= 1.1f and <= 3.6f ? _aspectRatio : 1.7778f;
        return (tanHalfV * aspect, tanHalfV);
    }

    private bool TryInterpretFovPair(float rawX, float rawY, float targetAspect, out float fx, out float fy)
    {
        fx = 0f;
        fy = 0f;

        float ax = MathF.Abs(rawX);
        float ay = MathF.Abs(rawY);
        bool isAds = (GetAsyncKeyState(0x02) & 0x8000) != 0;
        float minFy = isAds ? 0.14f : 0.52f; // Voorkomt false positives zoals (0.869, 0.484) tijdens hipfire

        if (ax is >= 0.25f and <= 3.6f && ay >= minFy && ay <= 2.2f)
        {
            if (MathF.Abs((ax / ay) - targetAspect) <= 0.015f)
            {
                fx = ax;
                fy = ay;
                return true;
            }
        }

        return false;
    }

    private (float fx, float fy, bool isLive) ReadCameraFovFromStruct(ulong camObj, ResolvedOffsets? resOff = null)
    {
        // Profile->0x78->0x0->0x130 heeft geen betrouwbare FOV-offsets op 0x3A0/0x3A4:
        // gebruik altijd de stabiele SettingsManager + FovManager berekening.
        if (_cachedCamIsManager)
        {
            float targetAspect = _aspectRatio is >= 1.1f and <= 3.6f ? _aspectRatio : 1.7778f;
            uint xOff = _offsetTable.Get("camera_fov_x", 0x370);
            uint yOff = _offsetTable.Get("camera_fov_y", 0x384);

            if (_memory.Float(camObj + xOff) is { } rx &&
                _memory.Float(camObj + yOff) is { } ry &&
                TryInterpretFovPair(rx, ry, targetAspect, out float fx, out float fy))
            {
                _cachedFovXOff = xOff;
                _cachedFovYOff = yOff;
                return (fx, fy, true);
            }
        }

        var (fbX, fbY) = resOff is not null ? GetStableFovTangents(resOff) : GetFastRenderFovTangents();
        return (fbX, fbY, false);
    }

    public CameraData GetLiveCameraForRender(double viewportWidth = 0, double viewportHeight = 0)
    {
        if (viewportWidth > 1.0 && viewportHeight > 1.0)
        {
            _viewportWidth = viewportWidth;
            _viewportHeight = viewportHeight;
            _aspectRatio = (float)(viewportWidth / viewportHeight);
        }

        ulong camObj = Volatile.Read(ref _cachedCamObj);
        uint camOff = Volatile.Read(ref _cachedCamOff);
        if (camObj == 0 || !_memory.IsAttached)
            return default;

        if (!_memory.ReadInto(camObj + camOff, _renderCamBuf, 0x40))
            return default;

        Vector3 r = ReadVec3FromBuf(_renderCamBuf, 0x00);
        Vector3 u = ReadVec3FromBuf(_renderCamBuf, 0x10);
        Vector3 f = ReadVec3FromBuf(_renderCamBuf, 0x20);
        Vector3 t = ReadVec3FromBuf(_renderCamBuf, 0x30);
        if (!IsOrthonormalCamera(r, u, f, t))
            return default;

        var (fx, fy, _) = ReadCameraFovFromStruct(camObj);
        return new CameraData
        {
            Right = r,
            Up = u,
            Forward = f,
            Translation = t,
            FovX = fx,
            FovY = fy,
            InvertForward = Vector3.Dot(Vector3.Cross(r, u), f) > 0f,
            Valid = true
        };
    }

    private ulong ResolveCameraManagerStruct(ResolvedOffsets resOff, out uint usedRva, out string chainPath)
    {
        usedRva = 0;
        chainPath = string.Empty;

        uint[] rvas = resOff.CameraManager != 0 && resOff.CameraManager != 0x51B8960u
            ? new[] { resOff.CameraManager, 0x51B8960u }
            : new[] { 0x51B8960u };

        uint chain1 = _offsetTable.Get("camera_engine_chain1", 0x40);
        uint chain2 = _offsetTable.Get("camera_engine_chain2", 0x00);

        foreach (uint rva in rvas)
        {
            ulong cm = Root(rva);
            if (cm == 0) continue;

            string prefix = rva == 0x51B8960u && resOff.CameraManager != 0x51B8960u
                ? "CamMgr(0x51B8960)"
                : "CamMgr";

            ulong p1 = _memory.Ptr(cm + chain1);
            if (p1 != 0)
            {
                ulong p2 = _memory.Ptr(p1 + chain2);
                if (p2 != 0)
                {
                    usedRva = rva;
                    chainPath = $"{prefix}->0x{chain1:X}->0x{chain2:X}";
                    return p2;
                }
            }

            ulong p0 = _memory.Ptr(cm + 0x0);
            if (p0 != 0)
            {
                ulong p0_40 = _memory.Ptr(p0 + 0x40);
                ulong p0_40_0 = p0_40 != 0 ? _memory.Ptr(p0_40 + 0x0) : 0;
                if (p0_40_0 != 0)
                {
                    usedRva = rva;
                    chainPath = $"{prefix}->0x0->0x40->0x0";
                    return p0_40_0;
                }
            }
        }

        return 0;
    }

    private bool TryReadCandidateAt(ulong obj, uint off, string pathLabel, bool isManagerCam, ResolvedOffsets resOff, out CameraData data)
    {
        data = default;
        if (obj == 0) return false;
        if (_memory.Vec3(obj + off) is not { } r ||
            _memory.Vec3(obj + off + 0x10) is not { } u ||
            _memory.Vec3(obj + off + 0x20) is not { } f ||
            _memory.Vec3(obj + off + 0x30) is not { } t ||
            !IsOrthonormalCamera(r, u, f, t))
            return false;

        Volatile.Write(ref _cachedFovXOff, 0);
        Volatile.Write(ref _cachedFovYOff, 0);
        var (fx, fy, isLive) = ReadCameraFovFromStruct(obj, resOff);
        string fovSrc = isLive ? $"0x{_cachedFovXOff:X}/0x{_cachedFovYOff:X}" : "FB";

        Volatile.Write(ref _cachedCamObj, obj);
        Volatile.Write(ref _cachedCamOff, off);
        _cachedCamIsManager = isManagerCam;
        _cachedCamLabel = $"Cam: {pathLabel}+0x{off:X} | FOV[{fovSrc}]: ({fx:F3}, {fy:F3})";

        data = new CameraData
        {
            Right = r,
            Up = u,
            Forward = f,
            Translation = t,
            FovX = fx,
            FovY = fy,
            InvertForward = Vector3.Dot(Vector3.Cross(r, u), f) > 0f,
            Valid = true
        };
        return true;
    }

    private bool TryReadCachedCamera(ResolvedOffsets resOff, out CameraData data)
    {
        data = default;
        ulong camObj = Volatile.Read(ref _cachedCamObj);
        uint camOff = Volatile.Read(ref _cachedCamOff);
        if (camObj == 0) return false;

        long now = Environment.TickCount64;
        if (now - _lastCamPtrVerifyMs >= 150)
        {
            _lastCamPtrVerifyMs = now;
            ulong liveCmStruct = ResolveCameraManagerStruct(resOff, out _, out _);

            if (_cachedCamIsManager)
            {
                if (liveCmStruct != 0 && liveCmStruct != camObj)
                {
                    Volatile.Write(ref _cachedCamObj, 0);
                    _cachedCamIsManager = false;
                    return false;
                }
            }
            else if (liveCmStruct != 0)
            {
                Volatile.Write(ref _cachedCamObj, 0);
                return false;
            }
        }

        if (!_memory.ReadInto(camObj + camOff, _camBuf, 0x40))
        {
            Volatile.Write(ref _cachedCamObj, 0);
            _cachedCamIsManager = false;
            return false;
        }

        Vector3 r = ReadVec3FromBuf(_camBuf, 0x00);
        Vector3 u = ReadVec3FromBuf(_camBuf, 0x10);
        Vector3 f = ReadVec3FromBuf(_camBuf, 0x20);
        Vector3 t = ReadVec3FromBuf(_camBuf, 0x30);
        if (!IsOrthonormalCamera(r, u, f, t))
        {
            Volatile.Write(ref _cachedCamObj, 0);
            _cachedCamIsManager = false;
            return false;
        }

        var (fx, fy, isLive) = ReadCameraFovFromStruct(camObj, resOff);
        string fovSrc = isLive ? $"0x{_cachedFovXOff:X}/0x{_cachedFovYOff:X}" : "FB";
        string basePath = _cachedCamLabel.Contains(" | FOV")
            ? _cachedCamLabel[.._cachedCamLabel.IndexOf(" | FOV", StringComparison.Ordinal)]
            : _cachedCamLabel;
        _cachedCamLabel = $"{basePath} | FOV[{fovSrc}]: ({fx:F3}, {fy:F3})";

        data = new CameraData
        {
            Right = r,
            Up = u,
            Forward = f,
            Translation = t,
            FovX = fx,
            FovY = fy,
            InvertForward = Vector3.Dot(Vector3.Cross(r, u), f) > 0f,
            Valid = true
        };
        return true;
    }

    private CameraData GetCamera(ResolvedOffsets resOff)
    {
        if (ScreenWidth > 0 && ScreenHeight > 0)
            _aspectRatio = (float)ScreenWidth / ScreenHeight;

        if (TryReadCachedCamera(resOff, out var cached))
            return cached;

        long now = Environment.TickCount64;
        if (now - _lastCamScanMs < 150) return default;
        _lastCamScanMs = now;

        ulong cmStruct = ResolveCameraManagerStruct(resOff, out _, out string cmLabel);
        if (cmStruct != 0 && ScanStructForCamera(cmStruct, cmLabel, isManagerCam: true, resOff, out var dx11Cam))
            return dx11Cam;

        ulong cm = Root(resOff.CameraManager != 0 ? resOff.CameraManager : 0x51B8960u);
        if (cm != 0)
        {
            ulong directCam = _memory.Ptr(cm + 0x40);
            if (directCam != 0 && ScanStructForCamera(directCam, "CamMgr->0x40", isManagerCam: false, resOff, out var directFound))
                return directFound;
        }

        ulong gpCamObj = ResolveProfileCamObj(resOff);
        if (gpCamObj != 0 && ScanStructForCamera(gpCamObj, "Profile->0x78->0x0->0x130", isManagerCam: false, resOff, out var gpCam))
            return gpCam;

        _cachedCamLabel = "Cam: Geen actieve match-camera";
        return default;
    }

    private bool ScanStructForCamera(ulong obj, string pathLabel, bool isManagerCam, ResolvedOffsets resOff, out CameraData found)
    {
        found = default;
        uint primaryOff = _offsetTable.Get("camera_view_right", 0x1C0);
        uint[] knownCamOffsets = { primaryOff, 0x1C0, 0x1D0, 0x200, 0x7C0, 0xD0, 0x1A0, 0x210, 0x140, 0x180 };

        foreach (uint off in knownCamOffsets.Distinct())
        {
            if (TryReadCandidateAt(obj, off, pathLabel, isManagerCam, resOff, out found))
                return true;
        }

        return false;
    }

    private ulong ResolveProfileCamObj(ResolvedOffsets resOff)
    {
        ulong gp = Root(resOff.GameProfile);
        if (gp == 0) return 0;
        ulong p1 = _memory.Ptr(gp + 0x78);
        ulong p2 = p1 == 0 ? 0 : _memory.Ptr(p1 + 0x0);
        return p2 == 0 ? 0 : _memory.Ptr(p2 + 0x130);
    }

    public static bool WorldToScreen(Vector3 world, in CameraData cam, int screenW, int screenH, out Vector2 screen) =>
        WorldToScreenProjector.TryProject(world, cam, screenW, screenH, out screen, out _, out _, offscreenMarginPx: 150f);
    {
        screen = Vector2.Zero;
        if (!cam.Valid || cam.Up.Z <= 0.02f || cam.FovX <= 0.01f || cam.FovY <= 0.01f || screenW <= 0 || screenH <= 0)
            return false;

        Vector3 temp = world - cam.Translation;
        Vector3 fwd = cam.InvertForward ? -cam.Forward : cam.Forward;
        float x = Vector3.Dot(temp, cam.Right);
        float y = Vector3.Dot(temp, cam.Up);
        float z = Vector3.Dot(temp, fwd);

        if (z < 0.1f) return false;

        float sx = (screenW * 0.5f) * (1f + x / cam.FovX / z);
        float sy = (screenH * 0.5f) * (1f - y / cam.FovY / z);

        if (float.IsNaN(sx) || float.IsNaN(sy) || float.IsInfinity(sx) || float.IsInfinity(sy))
            return false;

        screen = new Vector2(sx, sy);
        return true;
    }

    public static bool WorldToScreen(CameraData cam, Vector3 worldPos, int screenW, int screenH, out Vector2 screenPos) =>
        WorldToScreenProjector.TryProject(worldPos, cam, screenW, screenH, out screenPos, out _, out _, offscreenMarginPx: 0f);
    {
        if (!WorldToScreen(worldPos, cam, screenW, screenH, out screenPos))
            return false;
        return screenPos.X >= -150f && screenPos.X <= screenW + 150f &&
               screenPos.Y >= -150f && screenPos.Y <= screenH + 150f;
    }

    // ---------- World Frame & Entities ----------
    private static bool IsValidPos(Vector3 v) =>
        v != Vector3.Zero &&
        !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z) &&
        !float.IsInfinity(v.X) && !float.IsInfinity(v.Y) && !float.IsInfinity(v.Z) &&
        v.LengthSquared() > 0.0025f &&
        Math.Abs(v.X) < 3500f && Math.Abs(v.Y) < 3500f && Math.Abs(v.Z) < 1000f;

    private (GameFrameSnapshot PlayerFrame, List<ProjectedGadget> ProjectedGadgets) ReadWorldFrame(
        MenuSettings settings,
        ResolvedOffsets off)
    {
        CameraData cam = GetCamera(off);
        RefreshLocalPlayer(off);

        int localTeam = -1;
        if (_cachedLocalEnt != 0)
        {
            ulong localRep = _memory.Ptr(_cachedLocalEnt + 0xA8);
            if (localRep != 0)
                localTeam = _memory.Int(localRep + 0x19E) ?? -1;
        }

        var entities = new List<EntityRenderSnapshot>(24);
        var seenPawns = new HashSet<ulong>();
        int realSkeletons = 0;

        foreach (var (entList, count) in GetAllEntityLists(off))
        {
            int n = _memory.ReadPtrArray(entList, _entityPtrBuf, count);
            for (int i = 0; i < n; i++)
            {
                ulong e = _entityPtrBuf[i];
                if (e == 0 || e == _cachedLocalEnt || e == _cachedLocalPawn) continue;

                ulong p1 = ResolvePawnFromEntity(e, off);
                ulong obj = off.EntityObject != 0 ? _memory.Ptr(e + off.EntityObject) : 0;
                ulong pawn = p1 != 0 ? p1 : (obj != 0 ? obj : e);
                bool isBot = p1 == 0 && obj == 0;

                if (pawn == 0 || pawn == _cachedLocalEnt || pawn == _cachedLocalPawn || !seenPawns.Add(pawn))
                    continue;

                ulong skel = ResolveSkeleton(pawn, e);
                Vector3? posHint = null;
                if (_memory.Vec3(pawn + 0x50) is { } pPos && IsValidPos(pPos))
                    posHint = pPos;
                else if (skel != 0 && _memory.Vec3(skel + 0xFD0) is { } sPos && IsValidPos(sPos))
                    posHint = sPos;

                if (posHint is null) continue;

                float hp = 100f;
                ulong healthComp = _memory.Ptr(pawn + 0x28);
                if (healthComp != 0 && _memory.Int(healthComp + 0x148) is { } rawHp)
                {
                    if (rawHp <= 0 || rawHp > 250) continue;
                    hp = rawHp;
                }

                float dist = 0f;
                if (cam.Valid)
                {
                    dist = Vector3.Distance(cam.Translation, posHint.Value);
                    if (dist < 0.25f || dist > settings.Esp.MaxEspDistance) continue;
                }

                int teamId = -1;
                string playerName = isBot ? $"Terrorist #{i + 1}" : $"Player #{i + 1}";
                string operatorName = isBot ? "AI" : "OP";

                ulong rep = _memory.Ptr(e + 0xA8);
                if (rep != 0)
                {
                    teamId = _memory.Int(rep + 0x19E) ?? -1;

                    ulong namePtr = _memory.Ptr(rep + 0x1C8);
                    if (namePtr != 0)
                    {
                        string parsedName = ReadAsciiString(namePtr, 32);
                        if (!string.IsNullOrWhiteSpace(parsedName))
                            playerName = parsedName;
                    }

                    byte ctu = _memory.Byte(rep + 0x1A6) ?? 0;
                    byte opIdx = _memory.Byte(rep + 0x1A7) ?? 0;
                    if (ctu > 0)
                        operatorName = MapOperatorName(ctu, opIdx);
                }

                bool isEnemy = isBot || localTeam == -1 || teamId == -1 || teamId != localTeam;
                bool visible = !settings.WallCheck.Enabled || CheckPawnVisible(pawn, e, off);

                Vector3 feet = posHint.Value;
                Vector3 head = feet + new Vector3(0f, 0f, 1.48f);
                Vector3 neck = feet + new Vector3(0f, 0f, 1.38f);
                Vector3 chest = feet + new Vector3(0f, 0f, 1.12f);
                Vector3 spine = feet + new Vector3(0f, 0f, 1.04f);
                Vector3 pelvis = feet + new Vector3(0f, 0f, 0.90f);
                Vector3? weaponGrip = null;
                Vector3? eyeFront = null;

                bool hasRealSkel = false;

                if (skel != 0 && _memory.ReadInto(skel, _skelBuf, _skelBuf.Length))
                {
                    Vector3? ReadSkelBone(int boneOff)
                    {
                        if (boneOff < 0 || boneOff + 12 > _skelBuf.Length) return null;
                        Vector3 v = ReadVec3FromBuf(_skelBuf, boneOff);
                        return IsValidPos(v) && Vector3.DistanceSquared(v, feet) <= 6.25f ? v : null;
                    }

                    Vector3? bHead = ReadSkelBone(0xF40) ?? ReadSkelBone(0x660) ?? ReadSkelBone(0x6A0);
                    Vector3? bPelvis = ReadSkelBone(0xFA0) ?? ReadSkelBone(0x6D0);
                    Vector3? bFeet = ReadSkelBone(0xFD0) ?? ReadSkelBone(0x6C0) ?? ReadSkelBone(0x700);
                    if (bFeet is { } fPos)
                        feet = fPos;

                    if (bHead is { } h)
                    {
                        head = h;
                        pelvis = (bPelvis is { } p && Vector3.Distance(h, p) is >= 0.20f and <= 1.35f)
                            ? p
                            : Vector3.Lerp(head, feet, 0.42f);
                        neck = ReadSkelBone(0xFC0) ?? ReadSkelBone(0x6B0) ?? Vector3.Lerp(head, pelvis, 0.16f);
                        chest = ReadSkelBone(0xF80) ?? Vector3.Lerp(head, pelvis, 0.55f);
                        spine = ReadSkelBone(0xF60) ?? Vector3.Lerp(chest, pelvis, 0.50f);
                        eyeFront = ReadSkelBone(0x670);
                        weaponGrip = ReadSkelBone(0x6A0);
                        hasRealSkel = true;
                        realSkeletons++;
                    }
                }

                Vector3 bodyForward = Vector3.Zero;
                bool hasValidWeaponHold = false;

                if (weaponGrip is { } wg)
                {
                    float gripDist = Vector3.Distance(wg, chest);
                    if (gripDist is >= 0.08f and <= 0.85f)
                        hasValidWeaponHold = true;

                    Vector3 fwdHoriz = new Vector3(wg.X - chest.X, wg.Y - chest.Y, 0f);
                    if (fwdHoriz.LengthSquared() > 0.002f)
                        bodyForward = Vector3.Normalize(fwdHoriz);
                }

                if (bodyForward == Vector3.Zero && eyeFront is { } ef)
                {
                    Vector3 eyeHoriz = new Vector3(ef.X - head.X, ef.Y - head.Y, 0f);
                    if (eyeHoriz.LengthSquared() > 0.001f)
                        bodyForward = Vector3.Normalize(eyeHoriz);
                }

                Vector3 bodyRight;
                if (bodyForward != Vector3.Zero)
                {
                    bodyRight = new Vector3(-bodyForward.Y, bodyForward.X, 0f);
                }
                else
                {
                    bodyRight = cam.Valid ? Vector3.Normalize(new Vector3(cam.Right.X, cam.Right.Y, 0f)) : Vector3.UnitX;
                    if (float.IsNaN(bodyRight.X)) bodyRight = Vector3.UnitX;
                    bodyForward = new Vector3(bodyRight.Y, -bodyRight.X, 0f);
                }

                float standHeight = head.Z - feet.Z;
                float pelvisHeight = pelvis.Z - feet.Z;
                float heightRatio = Math.Clamp(standHeight / 1.52f, 0.45f, 1.15f);

                Vector3 lSh = chest - bodyRight * 0.18f;
                Vector3 rSh = chest + bodyRight * 0.18f;

                Vector3 lHa, rHa, lEl, rEl;
                if (hasValidWeaponHold && weaponGrip is { } grip)
                {
                    lHa = grip + bodyForward * 0.09f;
                    rHa = grip - bodyForward * 0.06f;
                    lEl = Vector3.Lerp(lSh, lHa, 0.52f) - bodyRight * 0.07f - new Vector3(0, 0, 0.12f * heightRatio);
                    rEl = Vector3.Lerp(rSh, rHa, 0.52f) + bodyRight * 0.07f - new Vector3(0, 0, 0.12f * heightRatio);
                }
                else
                {
                    lEl = lSh - bodyRight * 0.05f - new Vector3(0, 0, 0.24f * heightRatio);
                    rEl = rSh + bodyRight * 0.05f - new Vector3(0, 0, 0.24f * heightRatio);
                    lHa = lEl + bodyForward * 0.16f - new Vector3(0, 0, 0.10f * heightRatio);
                    rHa = rEl + bodyForward * 0.16f - new Vector3(0, 0, 0.10f * heightRatio);
                }

                Vector3 lHip, rHip, lKn, rKn, lFt, rFt;
                if (standHeight < 0.68f)
                {
                    lHip = pelvis - bodyRight * 0.12f;
                    rHip = pelvis + bodyRight * 0.12f;
                    lKn = lHip - bodyForward * 0.42f;
                    rKn = rHip - bodyForward * 0.42f;
                    lFt = lKn - bodyForward * 0.42f;
                    rFt = rKn - bodyForward * 0.42f;
                }
                else
                {
                    float headCrouch = Math.Clamp((1.38f - standHeight) / 0.42f, 0f, 1f);
                    float pelvisCrouch = Math.Clamp((0.82f - pelvisHeight) / 0.26f, 0f, 1f);
                    float crouchFactor = Math.Max(headCrouch, pelvisCrouch);

                    float hipHalfW = 0.11f + 0.04f * crouchFactor;
                    float kneeOutW = 0.11f + 0.13f * crouchFactor;
                    float kneeFwd = 0.03f + 0.34f * crouchFactor;
                    float footBack = 0.12f * crouchFactor;

                    lHip = pelvis - bodyRight * hipHalfW;
                    rHip = pelvis + bodyRight * hipHalfW;
                    lFt = feet - bodyRight * (hipHalfW + 0.02f) - bodyForward * footBack;
                    rFt = feet + bodyRight * (hipHalfW + 0.02f) - bodyForward * footBack;

                    lKn = Vector3.Lerp(lHip, lFt, 0.50f) - bodyRight * (kneeOutW - hipHalfW) + bodyForward * kneeFwd;
                    rKn = Vector3.Lerp(rHip, rFt, 0.50f) + bodyRight * (kneeOutW - hipHalfW) + bodyForward * kneeFwd;
                }

                var boneSegments3D = new List<(Vector3 A, Vector3 B)>(16)
                {
                    (head, neck),
                    (neck, chest),
                    (chest, spine),
                    (spine, pelvis),
                    (chest, lSh),
                    (lSh, lEl),
                    (lEl, lHa),
                    (chest, rSh),
                    (rSh, rEl),
                    (rEl, rHa),
                    (pelvis, lHip),
                    (lHip, lKn),
                    (lKn, lFt),
                    (pelvis, rHip),
                    (rHip, rKn),
                    (rKn, rFt)
                };

                Vector3 headTop = head + new Vector3(0f, 0f, 0.15f);
                Vector3[] world3DCorners = Build3DBoxCorners(feet, headTop.Z, 0.36f);

                bool feetVis = WorldToScreen(feet, cam, ScreenWidth, ScreenHeight, out Vector2 sFeet);
                bool headVis = WorldToScreen(headTop, cam, ScreenWidth, ScreenHeight, out Vector2 sHead);
                bool onScreen = feetVis && headVis &&
                                sFeet.X >= -100 && sFeet.X <= ScreenWidth + 100 &&
                                sFeet.Y >= -100 && sFeet.Y <= ScreenHeight + 100;

                var snap = new EntityRenderSnapshot
                {
                    EntityAddress = e,
                    PawnAddress = pawn,
                    FeetPosition = feet,
                    HeadPosition = head,
                    HeadTopPosition = headTop,
                    NeckPosition = neck,
                    ChestPosition = chest,
                    PelvisPosition = pelvis,
                    ScreenFeet = sFeet,
                    ScreenHead = sHead,
                    IsOnScreen = onScreen,
                    Health = hp,
                    IsEnemy = isEnemy,
                    IsBot = isBot,
                    IsVisible = visible,
                    DistanceMeters = dist,
                    PlayerName = playerName,
                    OperatorName = operatorName,
                    HasRealSkeleton = hasRealSkel,
                    World3DBoxCorners = world3DCorners
                };

                snap.WorldSkeletonSegments.AddRange(boneSegments3D);

                if (onScreen)
                {
                    foreach (var (a, b) in boneSegments3D)
                    {
                        if (WorldToScreen(a, cam, ScreenWidth, ScreenHeight, out var sa) &&
                            WorldToScreen(b, cam, ScreenWidth, ScreenHeight, out var sb))
                        {
                            snap.ScreenSkeletonLines.Add((sa, sb));
                        }
                    }

                    if (settings.Esp.Boxes3D)
                        snap.Screen3DBoxCorners = Project3DBox(world3DCorners, cam);
                }

                entities.Add(snap);
            }
        }

        bool scanGadgets = (settings.UtilityEsp.Enabled || settings.UtilityEsp.DebugGadgetScanner) && cam.Valid;
        var (legacyGadgets, projectedGadgets) = scanGadgets
            ? ReadWorldGadgets(cam, settings.UtilityEsp, off, seenPawns, localTeam)
            : (new List<GadgetRenderSnapshot>(), new List<ProjectedGadget>());

        var playerFrame = new GameFrameSnapshot
        {
            IsGameAttached = true,
            IsInMatch = entities.Count > 0,
            CameraValid = cam.Valid,
            CameraSource = _cachedCamLabel,
            BoneScanStatus = string.Empty,
            Camera = cam,
            EntityCount = entities.Count,
            SkeletonsCount = realSkeletons,
            Entities = entities,
            Gadgets = legacyGadgets
        };

        return (playerFrame, projectedGadgets);
    }

    private static Vector3[] Build3DBoxCorners(Vector3 feet, float topZ, float halfExtent)
    {
        float z0 = feet.Z;
        float z1 = topZ;
        return
        [
            new(feet.X - halfExtent, feet.Y - halfExtent, z0),
            new(feet.X + halfExtent, feet.Y - halfExtent, z0),
            new(feet.X + halfExtent, feet.Y + halfExtent, z0),
            new(feet.X - halfExtent, feet.Y + halfExtent, z0),
            new(feet.X - halfExtent, feet.Y - halfExtent, z1),
            new(feet.X + halfExtent, feet.Y - halfExtent, z1),
            new(feet.X + halfExtent, feet.Y + halfExtent, z1),
            new(feet.X - halfExtent, feet.Y + halfExtent, z1)
        ];
    }

    private Vector2[] Project3DBox(Vector3[] worldCorners, in CameraData cam)
    {
        var projected = new Vector2[8];
        for (int i = 0; i < 8; i++)
        {
            if (!WorldToScreen(worldCorners[i], cam, ScreenWidth, ScreenHeight, out projected[i]))
                return Array.Empty<Vector2>();
        }
        return projected;
    }

    private long _lastGadgetReadMs;
    private List<GadgetRenderSnapshot> _cachedLegacyGadgets = new();
    private List<ProjectedGadget> _cachedProjectedGadgets = new();

    private (List<GadgetRenderSnapshot> LegacyGadgets, List<ProjectedGadget> ProjectedGadgets) ReadWorldGadgets(
        in CameraData cam,
        UtilityEspSettings utilitySettings,
        ResolvedOffsets off,
        HashSet<ulong> playerPawns,
        int localTeam)
    {
        long now = Environment.TickCount64;
        if (now - _lastGadgetReadMs < 16)
            return (_cachedLegacyGadgets, _cachedProjectedGadgets);
        _lastGadgetReadMs = now;

        var legacyList = new List<GadgetRenderSnapshot>();
        var projectedList = new List<ProjectedGadget>();
        var seen = new HashSet<ulong>(playerPawns);
        if (_cachedLocalEnt != 0) seen.Add(_cachedLocalEnt);
        if (_cachedLocalPawn != 0) seen.Add(_cachedLocalPawn);

        var candidateLists = new List<(ulong ListPtr, int Count, string PoolName, bool IsGadgetMgrPool)>();
        var addedListPtrs = new HashSet<ulong>();

        void TryAddPool(ulong listPtr, int count, string poolName, bool isGadgetMgrPool)
        {
            if (ProcessMemory.IsValidPointer(listPtr) && count is >= 1 and <= 512 && addedListPtrs.Add(listPtr))
            {
                candidateLists.Add((listPtr, count, poolName, isGadgetMgrPool));
            }
        }

        void TryProbeContainerSlot(ulong container, uint listOff, string poolName, bool isGadgetMgrPool)
        {
            ulong listPtr = _memory.Ptr(container + listOff);
            if (!ProcessMemory.IsValidPointer(listPtr)) return;

            ulong secondQword = _memory.Read<ulong>(container + listOff + 0x8);

            // 1. C++ vector layout: [beginPtr, endPtr]
            if (ProcessMemory.IsValidPointer(secondQword) && secondQword > listPtr && (secondQword - listPtr) % 8 == 0)
            {
                long vecCount = (long)((secondQword - listPtr) / 8);
                if (vecCount is >= 1 and <= 512)
                {
                    TryAddPool(listPtr, (int)vecCount, $"{poolName}[vec]", isGadgetMgrPool);
                    return;
                }
            }

            // 2. Standaard R6 array layout: [listPtr, maskedCount]
            int count = (int)(secondQword & 0x3FF);
            if (count is >= 1 and <= 512)
            {
                TryAddPool(listPtr, count, poolName, isGadgetMgrPool);
            }
        }

        // 1. GadgetManager pools (AOB-RVA + omliggende .data pointers rond 0x51CB788)
        uint[] gmRvas = new[] { off.GadgetManager, 0x51CB788u, 0x51CB780u, 0x51CB790u, 0x51B8968u, 0x51B8970u }
            .Where(r => r != 0)
            .Distinct()
            .ToArray();

        uint[] subPtrOffsets = { 0x0, 0x8, 0x10, 0x18, 0x20, 0x28, 0x30, 0x38, 0x40, 0x48, 0x50, 0x60, 0x68, 0x70, 0x78, 0x80, 0xB8, 0x1C8 };
        ulong primaryGmPtr = 0;

        foreach (uint gmRva in gmRvas)
        {
            ulong gadgetMgr = Root(gmRva);
            if (gadgetMgr == 0) continue;
            if (primaryGmPtr == 0) primaryGmPtr = gadgetMgr;

            string gmPrefix = gmRva == 0x51CB788u ? "GM" : $"GM(0x{gmRva:X})";

            for (uint listOff = 0x0; listOff <= 0x2F8; listOff += 0x8)
            {
                TryProbeContainerSlot(gadgetMgr, listOff, $"{gmPrefix}+0x{listOff:X}", isGadgetMgrPool: true);
            }

            foreach (uint subOff in subPtrOffsets)
            {
                ulong inner = _memory.Ptr(gadgetMgr + subOff);
                if (inner == 0 || inner == gadgetMgr) continue;

                for (uint listOff = 0x0; listOff <= 0x90; listOff += 0x8)
                {
                    TryProbeContainerSlot(inner, listOff, $"{gmPrefix}->0x{subOff:X}+0x{listOff:X}", isGadgetMgrPool: true);
                }
            }
        }

        // 2. NetworkManager -> 0xF0 (drones, throwables, C4, claymores, gadgets)
        ulong nm = Root(off.NetworkManager != 0 ? off.NetworkManager : 0x51B8958u);
        if (nm != 0)
        {
            for (uint nmOff = 0x0; nmOff <= 0x180; nmOff += 0x8)
                TryProbeContainerSlot(nm, nmOff, $"NM+0x{nmOff:X}", isGadgetMgrPool: true);

            ulong p1 = _memory.Ptr(nm + 0xF0);
            if (p1 != 0)
            {
                for (uint sub = 0x0; sub <= 0x80; sub += 0x8)
                {
                    TryProbeContainerSlot(p1, sub, $"NM->0xF0+0x{sub:X}", isGadgetMgrPool: true);

                    ulong p2 = _memory.Ptr(p1 + sub);
                    if (p2 != 0 && p2 != p1)
                    {
                        for (uint innerOff = 0x0; innerOff <= 0x60; innerOff += 0x8)
                            TryProbeContainerSlot(p2, innerOff, $"NM->0xF0->0x{sub:X}+0x{innerOff:X}", isGadgetMgrPool: true);
                    }
                }
            }
        }

        // 3. GameManager: scan naast 0x1C8 ook alle andere lijsten (map-camera's / wereld-gadgets)
        ulong gameMgr = Root(off.GameManager != 0 ? off.GameManager : 0x51CB748u);
        if (gameMgr != 0)
        {
            for (uint gmListOff = 0x0; gmListOff <= 0x3F8; gmListOff += 0x8)
            {
                if (gmListOff == 0x1C8 || gmListOff == off.EntityList) continue;
                TryProbeContainerSlot(gameMgr, gmListOff, $"GameMgr+0x{gmListOff:X}", isGadgetMgrPool: false);
            }
        }

    // 3. Alleen gerichte pools (geen blinde GameMgr+0x0..0x3F8 dump van 473 interne engine-pointers)
    foreach (var (entList, entCount) in GetAllEntityLists(off))
    {
        TryAddPool(entList, entCount, "GameMgr", isGadgetMgrPool: false);
    }

    float maxDist = (float)utilitySettings.UtilityDistance;
        uint chain1 = off.GadgetTransformChain1 != 0 ? off.GadgetTransformChain1 : 0x20u;
        uint worldPosOff = off.GadgetWorldPos != 0 ? off.GadgetWorldPos : 0x50u;
        uint hashOff = off.GadgetTypeHash != 0 ? off.GadgetTypeHash : 0x88u;
        uint stateOff = _offsetTable.Get("gadget_state_flags", 0x94);
        uint fuseOff = _offsetTable.Get("gadget_fuse_remaining", 0xA8);
        uint teamOff = _offsetTable.Get("gadget_team_id", 0xB4);

        int rawCount = 0;
        int posCount = 0;
        int espCount = 0;
        var activePoolTags = new List<string>();

        foreach (var (gList, count, poolName, isGadgetMgrPool) in candidateLists)
        {
            int n = _memory.ReadPtrArray(gList, _gadgetPtrBuf, count);
            int poolValidCount = 0;

            for (int i = 0; i < n; i++)
            {
                ulong obj = _gadgetPtrBuf[i];
                if (!ProcessMemory.IsValidPointer(obj) || !seen.Add(obj)) continue;

                ulong maybePawn = ResolvePawnFromEntity(obj, off);
                if (maybePawn != 0 && playerPawns.Contains(maybePawn)) continue;

                rawCount++;

                uint typeHash = (uint)(_memory.Int(obj + hashOff) ?? 0);
                uint raw8C = (uint)(_memory.Int(obj + 0x8Cu) ?? 0);
                uint raw94 = (uint)(_memory.Int(obj + stateOff) ?? 0);

            var classified = ClassifyGadgetFull(obj, typeHash, isGadgetMgrPool, utilitySettings.DebugGadgetScanner);
            if (classified is null) continue;
            var (cat, utilCat, label, isKnownGadget) = classified.Value;

            if (!TryResolveGadgetPosition(obj, chain1, worldPosOff, out Vector3 pos, out string posChain))
                continue;

            // Onbekende kandidaten alleen tonen als ze een echte component-keten (pos=p...) of niet-nul typeHash hebben
            if (!isKnownGadget && typeHash == 0 && !posChain.StartsWith("pos=p", StringComparison.Ordinal))
                continue;

            if (!utilitySettings.DebugGadgetScanner)
                {
                    bool allowed = cat switch
                    {
                        GadgetCategory.Grenade => utilitySettings.GrenadeIndicators,
                        GadgetCategory.Smoke => utilitySettings.SmokeIndicators,
                        GadgetCategory.Flashbang => utilitySettings.FlashbangIndicators,
                        GadgetCategory.Explosive => utilitySettings.ExplosiveGadgetIndicators,
                        _ => utilitySettings.DeployableGadgetIndicators
                    };
                    if (!allowed) continue;
                }

                if (!TryResolveGadgetPosition(obj, chain1, worldPosOff, out Vector3 pos, out string posChain))
                    continue;

                posCount++;

                float dist = Vector3.Distance(cam.Translation, pos);
                if (dist < 0.25f || dist > maxDist) continue;

                byte stateFlags = (byte)(raw94 & 0xFF);
                bool isArmed = (stateFlags & 0x01) != 0;
                bool isExpired = (stateFlags & 0x02) != 0;
                if (!utilitySettings.DebugGadgetScanner && isExpired) continue;

                bool isGadgetVisible = !utilitySettings.UtilityVisibility || (stateFlags & 0x04) != 0;
                float fuseRemaining = _memory.Float(obj + fuseOff) is { } fVal and > 0f and < 30f ? fVal : 0f;

                int gadgetTeam = _memory.Byte(obj + teamOff) ?? -1;
                bool isEnemyGadget = localTeam == -1 || gadgetTeam == -1 || gadgetTeam != localTeam;

                bool vis = WorldToScreen(pos, cam, ScreenWidth, ScreenHeight, out Vector2 sp);
                if (vis) espCount++;
                poolValidCount++;

                legacyList.Add(new GadgetRenderSnapshot
                {
                    Position = pos,
                    ScreenPosition = sp,
                    IsOnScreen = vis,
                    DistanceMeters = dist,
                    Category = cat,
                    Label = label
                });

                if (vis)
                {
                    projectedList.Add(new ProjectedGadget(
                        EntityAddress: (nuint)obj,
                        DisplayName: label,
                        Category: utilCat,
                        WorldPosition: pos,
                        ScreenPosition: sp,
                        DistanceMeters: dist,
                        IsEnemy: isEnemyGadget,
                        IsVisible: isGadgetVisible,
                        IsArmed: isArmed,
                        RemainingFuseSeconds: fuseRemaining,
                        SourcePoolTag: $"{poolName}#{i}",
                        PositionChain: posChain,
                        TypeHash: typeHash,
                        RawOffset8C: raw8C,
                        RawOffset94: raw94,
                        TeamId: gadgetTeam,
                        IsFromGadgetPool: isGadgetMgrPool,
                        IsKnownGadget: isKnownGadget));
                }
            }

            if (poolValidCount > 0)
                activePoolTags.Add($"{poolName}({poolValidCount})");
        }

        string poolListText = activePoolTags.Count > 0 ? string.Join(" ", activePoolTags) : "geen";
        _gadgetDebugSummary = $"[GADGET DEBUG] GM=0x{primaryGmPtr:X} pools={candidateLists.Count} active={poolListText} | raw={rawCount} pos={posCount} esp={espCount}";

        _cachedLegacyGadgets = legacyList;
        _cachedProjectedGadgets = projectedList;
        return (legacyList, projectedList);
    }

private static readonly uint[] GadgetCompOffsets = { 0x20u, 0x30u, 0x18u, 0x28u, 0x38u, 0x40u, 0x48u, 0x50u, 0x68u, 0xD8u };
private static readonly uint[] GadgetPosOffsets = { 0x50u, 0x40u, 0x60u, 0x70u, 0x80u, 0x90u, 0xA0u, 0x100u, 0x110u, 0x120u, 0x130u, 0x140u };

private bool TryResolveGadgetPosition(ulong obj, uint chain1, uint worldPosOff, out Vector3 position, out string chainLabel)
{
    // 1 enkele bulk-read van de entity-header (0x160 bytes) i.p.v. tientallen losse RPM-calls
    if (!_memory.ReadInto(obj, _gadgetStructBuf, _gadgetStructBuf.Length))
    {
        position = Vector3.Zero;
        chainLabel = "pos=none";
        return false;
    }

    // Controleer eerst transform-component pointer (meest betrouwbaar voor echte gadgets/drones)
    uint firstComp = chain1 != 0 ? chain1 : 0x20u;
    ulong primaryComp = firstComp + 8 <= (uint)_gadgetStructBuf.Length
        ? BitConverter.ToUInt64(_gadgetStructBuf, (int)firstComp)
        : 0;

    if (ProcessMemory.IsValidPointer(primaryComp) && _memory.ReadInto(primaryComp, _camBuf, 0x80))
    {
        uint[] fastCompPos = { worldPosOff, 0x50u, 0x40u, 0x60u, 0x70u };
        foreach (uint pOff in fastCompPos.Distinct())
        {
            if (pOff + 12 <= 0x80u)
            {
                Vector3 v = ReadVec3FromBuf(_camBuf, (int)pOff);
                if (IsValidPos(v))
                {
                    position = v;
                    chainLabel = $"pos=p{firstComp:X}+{pOff:X}";
                    return true;
                }
            }
        }
    }

    // Fallback: directe positie in al ingelezen _gadgetStructBuf (0 extra syscalls)
    uint[] fastDirectPos = { worldPosOff, 0x50u, 0x40u, 0x60u, 0x70u, 0x80u, 0x100u, 0x110u, 0x120u, 0x130u, 0x140u };
    foreach (uint pOff in fastDirectPos.Distinct())
    {
        if (pOff + 12 <= (uint)_gadgetStructBuf.Length)
        {
            Vector3 vDirect = ReadVec3FromBuf(_gadgetStructBuf, (int)pOff);
            if (IsValidPos(vDirect))
            {
                position = vDirect;
                chainLabel = $"pos=ent+{pOff:X}";
                return true;
            }
        }
    }

    position = Vector3.Zero;
    chainLabel = "pos=none";
    return false;
}

private (GadgetCategory Cat, UtilityCategory UtilCat, string Label, bool IsKnown)? ClassifyGadgetFull(
        ulong obj,
        uint uHash,
        bool isFromGadgetPool,
        bool includeUnknownCandidates)
    {
        if (uHash != 0)
        {
            var info = GadgetClassificationCatalog.Resolve(uHash);
            if (!info.DisplayName.StartsWith("Utility 0x", StringComparison.Ordinal))
            {
                GadgetCategory mapped = info.Category switch
                {
                    UtilityCategory.Grenade => GadgetCategory.Grenade,
                    UtilityCategory.Smoke => GadgetCategory.Smoke,
                    UtilityCategory.Flashbang => GadgetCategory.Flashbang,
                    UtilityCategory.ExplosiveGadget => GadgetCategory.Explosive,
                    _ => GadgetCategory.DeployableCam
                };
                return (mapped, info.Category, info.DisplayName.ToUpperInvariant(), true);
            }
        }

        foreach (uint nameOff in new uint[] { 0x10, 0x18, 0x30, 0xA8 })
        {
            ulong strPtr = _memory.Ptr(obj + nameOff);
            if (strPtr == 0) continue;
            string s = ReadAsciiString(strPtr, 32);
            if (string.IsNullOrWhiteSpace(s)) continue;

            if (s.Contains("Frag", StringComparison.OrdinalIgnoreCase) || s.Contains("Grenade", StringComparison.OrdinalIgnoreCase))
                return (GadgetCategory.Grenade, UtilityCategory.Grenade, "FRAG", true);
            if (s.Contains("Smoke", StringComparison.OrdinalIgnoreCase) || s.Contains("Gas", StringComparison.OrdinalIgnoreCase))
                return (GadgetCategory.Smoke, UtilityCategory.Smoke, "SMOKE", true);
            if (s.Contains("Flash", StringComparison.OrdinalIgnoreCase) || s.Contains("Stun", StringComparison.OrdinalIgnoreCase) || s.Contains("Candela", StringComparison.OrdinalIgnoreCase))
                return (GadgetCategory.Flashbang, UtilityCategory.Flashbang, "FLASH", true);
            if (s.Contains("C4", StringComparison.OrdinalIgnoreCase) || s.Contains("Nitro", StringComparison.OrdinalIgnoreCase) ||
                s.Contains("Breach", StringComparison.OrdinalIgnoreCase) || s.Contains("Claymore", StringComparison.OrdinalIgnoreCase) ||
                s.Contains("Kapkan", StringComparison.OrdinalIgnoreCase) || s.Contains("Cluster", StringComparison.OrdinalIgnoreCase))
                return (GadgetCategory.Explosive, UtilityCategory.ExplosiveGadget, "EXPLOSIVE", true);
            if (s.Contains("Drone", StringComparison.OrdinalIgnoreCase))
                return (GadgetCategory.DeployableCam, UtilityCategory.DeployableGadget, "DRONE", true);
            if (s.Contains("Cam", StringComparison.OrdinalIgnoreCase) || s.Contains("Valk", StringComparison.OrdinalIgnoreCase))
                return (GadgetCategory.DeployableCam, UtilityCategory.DeployableGadget, "CAMERA", true);
        }

        if (isFromGadgetPool || includeUnknownCandidates)
        {
            string tag = isFromGadgetPool ? $"GADGET 0x{uHash:X}" : $"OBJ 0x{uHash:X}";
            return (GadgetCategory.DeployableCam, UtilityCategory.DeployableGadget, tag, false);
        }

        return null;
    }

    private GadgetCategory ClassifyGadget(ulong obj)
    {
        foreach (uint nameOff in new uint[] { 0x10, 0x18, 0x30 })
        {
            ulong strPtr = _memory.Ptr(obj + nameOff);
            if (strPtr == 0) continue;
            string s = _memory.ReadAsciiString(strPtr, 24);
            if (s.Contains("Frag", StringComparison.OrdinalIgnoreCase) || s.Contains("Grenade", StringComparison.OrdinalIgnoreCase))
                return GadgetCategory.Grenade;
            if (s.Contains("Smoke", StringComparison.OrdinalIgnoreCase))
                return GadgetCategory.Smoke;
            if (s.Contains("Flash", StringComparison.OrdinalIgnoreCase) || s.Contains("Stun", StringComparison.OrdinalIgnoreCase))
                return GadgetCategory.Flashbang;
            if (s.Contains("C4", StringComparison.OrdinalIgnoreCase) || s.Contains("Nitro", StringComparison.OrdinalIgnoreCase) || s.Contains("Breach", StringComparison.OrdinalIgnoreCase))
                return GadgetCategory.Explosive;
        }
        return GadgetCategory.DeployableCam;
    }

    private string ReadAsciiString(ulong address, int maxLength)
    {
        byte[]? bytes = _memory.ReadBytes(address, maxLength);
        if (bytes is null)
            return string.Empty;

        int end = 0;
        while (end < bytes.Length && bytes[end] >= 0x20 && bytes[end] <= 0x7E)
            end++;

        return end > 0 ? Encoding.ASCII.GetString(bytes, 0, end) : string.Empty;
    }

    private static string MapOperatorName(byte ctu, byte op) => (ctu, op) switch
    {
        (1, 1) => "SMOKE",
        (1, 2) => "MUTE",
        (1, 3) => "SLEDGE",
        (1, 4) => "THATCHER",
        (2, 1) => "CASTLE",
        (2, 2) => "ASH",
        (2, 3) => "PULSE",
        (2, 4) => "THERMITE",
        (3, 1) => "DOC",
        (3, 2) => "ROOK",
        (3, 3) => "TWITCH",
        (3, 4) => "MONTAGNE",
        (4, 1) => "GLAZ",
        (4, 2) => "FUZE",
        (4, 3) => "KAPKAN",
        (4, 4) => "TACHANKA",
        (5, 1) => "BLITZ",
        (5, 2) => "IQ",
        (5, 3) => "JAGER",
        (5, 4) => "BANDIT",
        (6, 1) => "BUCK",
        (6, 2) => "FROST",
        (7, 1) => "BLACKBEARD",
        (7, 2) => "VALKYRIE",
        (8, 1) => "CAPITAO",
        (8, 2) => "CAVEIRA",
        (9, 1) => "HIBANA",
        (9, 2) => "ECHO",
        (10, 1) => "JACKAL",
        (10, 2) => "MIRA",
        (11, 1) => "YING",
        (11, 2) => "LESION",
        (12, 1) => "ZOFIA",
        (12, 2) => "ELA",
        (13, 1) => "DOKKAEBI",
        (13, 2) => "VIGIL",
        (14, 1) => "LION",
        (14, 2) => "FINKA",
        (15, 1) => "MAESTRO",
        (15, 2) => "ALIBI",
        (16, 1) => "MAVERICK",
        (16, 2) => "CLASH",
        (17, 1) => "NOMAD",
        (17, 2) => "KAID",
        (18, 1) => "GRIDLOCK",
        (18, 2) => "MOZZIE",
        (19, 1) => "NOKK",
        (19, 2) => "WARDEN",
        (20, 1) => "AMARU",
        (20, 2) => "GOYO",
        _ => ctu > 0 ? $"OP {ctu}-{op}" : "OPERATOR"
    };

    public void Dispose()
    {
        Stop();
        _memory.Dispose();
    }
}