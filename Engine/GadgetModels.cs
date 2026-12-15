using System.Numerics;

namespace SiegeThrowback.Engine;

public readonly record struct CameraViewData(
    Vector3 Right,
    Vector3 Up,
    Vector3 Forward,
    Vector3 Translation,
    float FovX,
    float FovY,
    bool InvertForward = true)
{
    public bool IsValid =>
        FovX > 0.01f &&
        FovY > 0.01f &&
        Right.LengthSquared() > 0.1f &&
        Up.LengthSquared() > 0.1f &&
        Forward.LengthSquared() > 0.1f;
}

public sealed record GadgetWorldEntity(
    nuint EntityAddress,
    uint TypeHash,
    string DisplayName,
    UtilityCategory Category,
    Vector3 WorldPosition,
    byte TeamId,
    bool IsEnemy,
    bool IsSpotted,
    bool IsArmed,
    float RemainingFuseSeconds);

public sealed record ProjectedGadget(
    nuint EntityAddress,
    string DisplayName,
    UtilityCategory Category,
    Vector3 WorldPosition,
    Vector2 ScreenPosition,
    float DistanceMeters,
    bool IsEnemy,
    bool IsVisible,
    bool IsArmed,
    float RemainingFuseSeconds,
    string SourcePoolTag = "",
    string PositionChain = "",
    uint TypeHash = 0,
    uint RawOffset8C = 0,
    uint RawOffset94 = 0,
    int TeamId = -1,
    bool IsFromGadgetPool = false,
    bool IsKnownGadget = false);

public sealed class RenderFrameSnapshot
{
    public static readonly RenderFrameSnapshot Empty = new(
        Array.Empty<ProjectedGadget>(),
        isLiveProcessAttached: false,
        engineTickFps: 0.0,
        timestampUtc: DateTime.UtcNow);

    public IReadOnlyList<ProjectedGadget> Gadgets { get; }
    public bool IsLiveProcessAttached { get; }
    public double EngineTickFps { get; }
    public DateTime TimestampUtc { get; }
    public string GadgetDebugSummary { get; }

    public RenderFrameSnapshot(
        IReadOnlyList<ProjectedGadget> gadgets,
        bool isLiveProcessAttached,
        double engineTickFps,
        DateTime timestampUtc,
        string gadgetDebugSummary = "")
    {
        Gadgets = gadgets;
        IsLiveProcessAttached = isLiveProcessAttached;
        EngineTickFps = engineTickFps;
        TimestampUtc = timestampUtc;
        GadgetDebugSummary = gadgetDebugSummary;
    }
}