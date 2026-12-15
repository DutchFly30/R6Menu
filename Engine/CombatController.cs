using System.Numerics;
using System.Runtime.InteropServices;
using SiegeThrowback.Models;
using SiegeThrowback.Modules;

namespace SiegeThrowback.Engine;

public sealed class CombatController
{
    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public nint dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const uint InputMouse = 0;
    private const uint MouseEventMove = 0x0001;
    private const uint MouseEventLeftDown = 0x0002;
    private const uint MouseEventLeftUp = 0x0004;

    private readonly Random _rng = new();
    private long _lastTriggerShotMs;
    private long _targetAcquiredMs;
    private ulong _lastTriggerTarget;
    private double _accumX;
    private double _accumY;

    public void Update(GameFrameSnapshot frame, MenuSettings settings, int screenW, int screenH)
    {
        if (!frame.IsGameAttached || !frame.CameraValid || screenW <= 0 || screenH <= 0)
            return;

        Vector2 screenCenter = new(screenW * 0.5f, screenH * 0.5f);

        // 1. Recoil Control (wanneer linkermuisknop ingedrukt is tijdens schieten)
        if (settings.Aimbot.RecoilCompensation && IsLeftMouseDown())
        {
            double rx = settings.Aimbot.RecoilStrengthX * 0.15;
            double ry = settings.Aimbot.RecoilStrengthY * 0.25;
            MoveMouseSubpixel(rx, ry);
        }

        // 2. Aimbot
        if (settings.Aimbot.Enabled && settings.Aimbot.AimKey.IsToggledOn)
        {
            var target = FindBestTarget(
                frame,
                screenCenter,
                (float)settings.Aimbot.Fov * 4.5f,
                (float)settings.Aimbot.MaxTargetDistance,
                settings.Aimbot.TeamSelection,
                settings.Aimbot.VisibilityCheck,
                settings.Aimbot.TargetPriority,
                settings.Aimbot.AimBone);

            if (target is { } t)
            {
                Vector2 delta = t.AimPoint - screenCenter;
                double smooth = Math.Max(1.0, settings.Aimbot.Smoothness);
                double moveX = (delta.X / smooth) * settings.Aimbot.HorizontalSensitivity;
                double moveY = (delta.Y / smooth) * settings.Aimbot.VerticalSensitivity;
                MoveMouseSubpixel(moveX, moveY);
            }
        }

        // 3. Silent Aim (snelle flick-and-return op activatie)
        if (settings.SilentAim.Enabled && settings.SilentAim.ActivationKey.IsToggledOn)
        {
            var target = FindBestTarget(
                frame,
                screenCenter,
                (float)settings.SilentAim.Fov * 4.5f,
                (float)settings.SilentAim.MaxDistance,
                settings.SilentAim.TeamFilter,
                settings.SilentAim.VisibilityFilter,
                settings.SilentAim.TargetPriority,
                settings.SilentAim.BoneSelection);

            if (target is { } t)
            {
                int dx = (int)Math.Round(t.AimPoint.X - screenCenter.X);
                int dy = (int)Math.Round(t.AimPoint.Y - screenCenter.Y);
                if (Math.Abs(dx) > 1 || Math.Abs(dy) > 1)
                {
                    SendMouseMove(dx, dy);
                    SendMouseClick();
                    SendMouseMove(-dx, -dy);
                }
            }
        }

        // 4. Triggerbot
        if (settings.Triggerbot.Enabled && settings.Triggerbot.ActivationKey.IsToggledOn)
        {
            ProcessTriggerbot(frame, settings.Triggerbot, screenCenter);
        }
        else
        {
            _lastTriggerTarget = 0;
        }
    }

    private void ProcessTriggerbot(GameFrameSnapshot frame, TriggerbotSettings cfg, Vector2 center)
    {
        EntityRenderSnapshot? crosshairTarget = null;
        foreach (var ent in frame.Entities)
        {
            if (!ent.IsOnScreen || ent.Health <= 0) continue;
            if (ent.DistanceMeters > cfg.MaxDistance) continue;
            if (!PassesTeamFilter(ent, cfg.TeamFilter)) continue;
            if (cfg.VisibilityFilter && !ent.IsVisible) continue;

            float boxTop = ent.ScreenHead.Y - 6f;
            float boxBottom = ent.ScreenFeet.Y + 4f;
            float height = Math.Max(12f, boxBottom - boxTop);
            float halfWidth = height * 0.28f;
            float midX = (ent.ScreenHead.X + ent.ScreenFeet.X) * 0.5f;

            if (center.X >= midX - halfWidth && center.X <= midX + halfWidth &&
                center.Y >= boxTop && center.Y <= boxBottom)
            {
                crosshairTarget = ent;
                break;
            }
        }

        long now = Environment.TickCount64;
        if (crosshairTarget is null)
        {
            _lastTriggerTarget = 0;
            return;
        }

        if (_lastTriggerTarget != crosshairTarget.PawnAddress)
        {
            _lastTriggerTarget = crosshairTarget.PawnAddress;
            _targetAcquiredMs = now;
            return;
        }

        int totalDelay = cfg.ReactionDelayMs + (cfg.RandomDelayMs > 0 ? _rng.Next(0, cfg.RandomDelayMs + 1) : 0);
        if (now - _targetAcquiredMs < totalDelay)
            return;

        int cooldown = cfg.TriggerMode switch
        {
            "Burst" => 110,
            "Automatic" => 75,
            _ => 240
        };

        if (now - _lastTriggerShotMs >= cooldown)
        {
            _lastTriggerShotMs = now;
            SendMouseClick();
        }
    }

    private static (EntityRenderSnapshot Entity, Vector2 AimPoint)? FindBestTarget(
        GameFrameSnapshot frame,
        Vector2 screenCenter,
        float fovRadiusPx,
        float maxDistMeters,
        string teamFilter,
        bool visibleOnly,
        string priority,
        string boneChoice)
    {
        EntityRenderSnapshot? bestEnt = null;
        Vector2 bestPoint = Vector2.Zero;
        float bestScore = float.MaxValue;

        foreach (var ent in frame.Entities)
        {
            if (!ent.IsOnScreen || ent.Health <= 0) continue;
            if (ent.DistanceMeters > maxDistMeters) continue;
            if (!PassesTeamFilter(ent, teamFilter)) continue;
            if (visibleOnly && !ent.IsVisible) continue;

            Vector2 aimPt = GetBoneScreenPoint(ent, boneChoice);
            float crosshairDist = Vector2.Distance(screenCenter, aimPt);
            if (crosshairDist > fovRadiusPx) continue;

            float score = priority switch
            {
                "Lowest Distance" => ent.DistanceMeters,
                "Lowest Health" => ent.Health,
                _ => crosshairDist
            };

            if (score < bestScore)
            {
                bestScore = score;
                bestEnt = ent;
                bestPoint = aimPt;
            }
        }

        return bestEnt is null ? null : (bestEnt, bestPoint);
    }

    private static Vector2 GetBoneScreenPoint(EntityRenderSnapshot ent, string boneChoice)
    {
        float t = boneChoice switch
        {
            "Neck" => 0.14f,
            "Chest" => 0.32f,
            "Pelvis" => 0.52f,
            _ => 0.04f // Head
        };
        return Vector2.Lerp(ent.ScreenHead, ent.ScreenFeet, t);
    }

    private static bool PassesTeamFilter(EntityRenderSnapshot ent, string filter) => filter switch
    {
        "Friendlies Only" => !ent.IsEnemy,
        "Everyone" => true,
        _ => ent.IsEnemy
    };

    private void MoveMouseSubpixel(double dx, double dy)
    {
        _accumX += dx;
        _accumY += dy;
        int moveX = (int)Math.Truncate(_accumX);
        int moveY = (int)Math.Truncate(_accumY);
        if (moveX != 0 || moveY != 0)
        {
            _accumX -= moveX;
            _accumY -= moveY;
            SendMouseMove(moveX, moveY);
        }
    }

    private static void SendMouseMove(int dx, int dy)
    {
        var input = new INPUT
        {
            type = InputMouse,
            mi = new MOUSEINPUT { dx = dx, dy = dy, dwFlags = MouseEventMove }
        };
        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
    }

    private static void SendMouseClick()
    {
        var inputs = new[]
        {
            new INPUT { type = InputMouse, mi = new MOUSEINPUT { dwFlags = MouseEventLeftDown } },
            new INPUT { type = InputMouse, mi = new MOUSEINPUT { dwFlags = MouseEventLeftUp } }
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private static bool IsLeftMouseDown() => (GetAsyncKeyState(0x01) & 0x8000) != 0;
}