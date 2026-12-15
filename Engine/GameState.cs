using System.Numerics;

namespace SiegeThrowback.Engine;

public struct CameraData
{
    public Vector3 Right, Up, Forward, Translation;
    public float FovX, FovY;
    public bool InvertForward;
    public bool Valid;
}

public sealed class EntityRenderSnapshot
{
    public ulong EntityAddress { get; init; }
    public ulong PawnAddress { get; init; }
    public Vector3 FeetPosition { get; init; }
    public Vector3 HeadPosition { get; init; }
    public Vector3 HeadTopPosition { get; init; }
    public Vector3 NeckPosition { get; init; }
    public Vector3 ChestPosition { get; init; }
    public Vector3 PelvisPosition { get; init; }

    public Vector2 ScreenFeet { get; set; }
    public Vector2 ScreenHead { get; set; }
    public bool IsOnScreen { get; set; }

    public float Health { get; init; } = 100f;
    public bool IsEnemy { get; init; } = true;
    public bool IsBot { get; init; }
    public bool IsVisible { get; init; } = true;
    public float DistanceMeters { get; init; }
    public string PlayerName { get; init; } = "Enemy";
    public string OperatorName { get; init; } = "OPERATOR";

    public bool HasRealSkeleton { get; init; }
    public List<(Vector3 A, Vector3 B)> WorldSkeletonSegments { get; } = new();
    public Vector3[] World3DBoxCorners { get; set; } = Array.Empty<Vector3>();
    public List<(Vector2 Start, Vector2 End)> ScreenSkeletonLines { get; } = new();
    public List<(Vector2 ScreenPos, string Label)> DebugBonePoints { get; } = new();
    public Vector2[] Screen3DBoxCorners { get; set; } = Array.Empty<Vector2>();
}

public enum GadgetCategory
{
    Grenade,
    Smoke,
    Flashbang,
    Explosive,
    DeployableCam
}

public sealed class GadgetRenderSnapshot
{
    public Vector3 Position { get; init; }
    public Vector2 ScreenPosition { get; set; }
    public bool IsOnScreen { get; set; }
    public float DistanceMeters { get; init; }
    public string Label { get; init; } = "GADGET";
    public GadgetCategory Category { get; init; } = GadgetCategory.DeployableCam;
}

public sealed class GameFrameSnapshot
{
    public bool IsGameAttached { get; init; }
    public bool IsInMatch { get; init; }
    public bool CameraValid { get; init; }
    public string CameraSource { get; init; } = "Niet gevonden";
    public string BoneScanStatus { get; init; } = string.Empty;
    public CameraData Camera { get; init; }
    public int EntityCount { get; init; }
    public int SkeletonsCount { get; init; }
    public IReadOnlyList<EntityRenderSnapshot> Entities { get; init; } = Array.Empty<EntityRenderSnapshot>();
    public IReadOnlyList<GadgetRenderSnapshot> Gadgets { get; init; } = Array.Empty<GadgetRenderSnapshot>();
}