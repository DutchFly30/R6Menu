using System.Diagnostics;
using System.Numerics;

namespace SiegeThrowback.Engine;

public sealed class GadgetSimulationProvider
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public CameraViewData GetSimulatedCamera(double viewportWidth, double viewportHeight)
    {
        float aspect = viewportHeight > 0 ? (float)(viewportWidth / viewportHeight) : 16f / 9f;
        float fovY = MathF.Tan(74f * (MathF.PI / 180f) * 0.5f);
        float fovX = fovY * aspect;

        float t = (float)_clock.Elapsed.TotalSeconds;
        float yaw = MathF.Sin(t * 0.35f) * 0.14f;

        Vector3 forward = Vector3.Normalize(new Vector3(MathF.Sin(yaw), -0.08f, MathF.Cos(yaw)));
        Vector3 worldUp = Vector3.UnitY;
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, worldUp));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

        return new CameraViewData(
            Right: right,
            Up: up,
            Forward: forward,
            Translation: new Vector3(0f, 1.65f, 0f),
            FovX: fovX,
            FovY: fovY,
            InvertForward: false);
    }

    public IReadOnlyList<GadgetWorldEntity> GetSimulatedGadgets()
    {
        float t = (float)_clock.Elapsed.TotalSeconds;
        float fragFuse = 4.0f - (t % 4.0f);
        float flashFuse = 2.5f - (t % 2.5f);
        float droneX = MathF.Sin(t * 1.1f) * 5.5f;
        float droneZ = 14.0f + MathF.Cos(t * 0.8f) * 3.0f;

        return new List<GadgetWorldEntity>
        {
            new(0x10001, 0x1001, "Frag Grenade", UtilityCategory.Grenade,
                new Vector3(-2.4f + MathF.Sin(t * 1.5f) * 0.8f, 0.45f, 11.5f),
                TeamId: 0, IsEnemy: true, IsSpotted: true, IsArmed: true, RemainingFuseSeconds: fragFuse),

            new(0x10002, 0x1002, "Impact Grenade", UtilityCategory.Grenade,
                new Vector3(3.6f, 1.2f, 18.0f),
                TeamId: 1, IsEnemy: false, IsSpotted: true, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x10003, 0x2001, "Smoke Grenade", UtilityCategory.Smoke,
                new Vector3(1.1f, 0.15f, 16.5f),
                TeamId: 0, IsEnemy: true, IsSpotted: true, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x10004, 0x2002, "Micro-Smoke Bolt", UtilityCategory.Smoke,
                new Vector3(-4.8f, 1.4f, 24.0f),
                TeamId: 0, IsEnemy: true, IsSpotted: false, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x10005, 0x3001, "Stun Grenade", UtilityCategory.Flashbang,
                new Vector3(2.2f, 0.35f, 12.8f),
                TeamId: 0, IsEnemy: true, IsSpotted: true, IsArmed: true, RemainingFuseSeconds: flashFuse),

            new(0x10006, 0x4001, "Nitro Cell (C4)", UtilityCategory.ExplosiveGadget,
                new Vector3(-1.3f, 2.55f, 15.0f),
                TeamId: 1, IsEnemy: true, IsSpotted: false, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x10007, 0x4003, "Entry Denial (EDD)", UtilityCategory.ExplosiveGadget,
                new Vector3(4.3f, 0.85f, 21.5f),
                TeamId: 1, IsEnemy: true, IsSpotted: false, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x10008, 0x4002, "Claymore", UtilityCategory.ExplosiveGadget,
                new Vector3(-3.2f, 0.2f, 9.5f),
                TeamId: 0, IsEnemy: false, IsSpotted: true, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x10009, 0x5001, "Recon Drone", UtilityCategory.DeployableGadget,
                new Vector3(droneX, 0.18f, droneZ),
                TeamId: 0, IsEnemy: true, IsSpotted: true, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x1000A, 0x5006, "Active Defense (ADS)", UtilityCategory.DeployableGadget,
                new Vector3(5.2f, 1.75f, 27.0f),
                TeamId: 1, IsEnemy: true, IsSpotted: false, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x1000B, 0x5003, "Black Eye Cam", UtilityCategory.DeployableGadget,
                new Vector3(-6.1f, 2.85f, 34.0f),
                TeamId: 1, IsEnemy: true, IsSpotted: true, IsArmed: true, RemainingFuseSeconds: 0f),

            new(0x1000C, 0x5008, "Signal Disruptor", UtilityCategory.DeployableGadget,
                new Vector3(0.4f, 0.25f, 58.0f),
                TeamId: 1, IsEnemy: true, IsSpotted: false, IsArmed: true, RemainingFuseSeconds: 0f)
        };
    }
}