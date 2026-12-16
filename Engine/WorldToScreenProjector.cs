using System.Numerics;

namespace SiegeThrowback.Engine;

public readonly record struct ProjectionStats(
    int TotalCandidates,
    int ProjectedOnScreen,
    int CulledOffScreen,
    int CulledBehindCamera);

public static class WorldToScreenProjector
{
    public const float NearPlaneMeters = 0.15f;

    /// <summary>
    /// Projecteert een 3D-wereldpositie naar 2D-schermcoördinaten op basis van een orthonormale camerabasis.
    /// </summary>
    public static bool TryProject(
        Vector3 worldPos,
        in CameraData camera,
        double viewportWidth,
        double viewportHeight,
        out Vector2 screenPos,
        out float depthMeters,
        out bool isInsideViewport,
        float offscreenMarginPx = 0f)
    {
        screenPos = Vector2.Zero;
        depthMeters = 0f;
        isInsideViewport = false;

        if (!camera.Valid ||
            camera.Up.Z <= 0.02f ||
            camera.FovX <= 0.01f ||
            camera.FovY <= 0.01f ||
            viewportWidth <= 1.0 ||
            viewportHeight <= 1.0)
        {
            return false;
        }

        Vector3 delta = worldPos - camera.Translation;
        Vector3 viewForward = camera.InvertForward ? -camera.Forward : camera.Forward;

        float viewX = Vector3.Dot(delta, camera.Right);
        float viewY = Vector3.Dot(delta, camera.Up);
        float viewZ = Vector3.Dot(delta, viewForward);
        depthMeters = viewZ;

        // Object bevindt zich achter of op de near-plane van de camera
        if (viewZ < NearPlaneMeters)
            return false;

        float ndcX = viewX / (viewZ * camera.FovX);
        float ndcY = viewY / (viewZ * camera.FovY);

        float sx = (float)(viewportWidth * 0.5) * (1.0f + ndcX);
        float sy = (float)(viewportHeight * 0.5) * (1.0f - ndcY);

        if (!float.IsFinite(sx) || !float.IsFinite(sy))
            return false;

        screenPos = new Vector2(sx, sy);
        isInsideViewport = sx >= -offscreenMarginPx &&
                           sx <= viewportWidth + offscreenMarginPx &&
                           sy >= -offscreenMarginPx &&
                           sy <= viewportHeight + offscreenMarginPx;

        return isInsideViewport;
    }
}