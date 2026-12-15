using System.Numerics;

namespace SiegeThrowback.Engine;

public static class WorldToScreenProjector
{
    public static bool Project(
        Vector3 worldPos,
        in CameraViewData camera,
        double viewportWidth,
        double viewportHeight,
        out Vector2 screenPos,
        out float distanceMeters)
    {
        screenPos = Vector2.Zero;
        distanceMeters = 0f;

        if (!camera.IsValid || viewportWidth <= 1.0 || viewportHeight <= 1.0)
        {
            return false;
        }

        Vector3 delta = worldPos - camera.Translation;
        distanceMeters = delta.Length();

        Vector3 viewForward = camera.InvertForward ? -camera.Forward : camera.Forward;
        float viewX = Vector3.Dot(delta, camera.Right);
        float viewY = Vector3.Dot(delta, camera.Up);
        float viewZ = Vector3.Dot(delta, viewForward);

        if (viewZ < 0.05f)
        {
            return false;
        }

        float halfWidth = (float)(viewportWidth * 0.5);
        float halfHeight = (float)(viewportHeight * 0.5);

        float ndcX = viewX / (viewZ * camera.FovX);
        float ndcY = viewY / (viewZ * camera.FovY);

        float sx = halfWidth * (1.0f + ndcX);
        float sy = halfHeight * (1.0f - ndcY);

        if (!float.IsFinite(sx) || !float.IsFinite(sy))
        {
            return false;
        }

        if (sx < -120f || sx > viewportWidth + 120f || sy < -120f || sy > viewportHeight + 120f)
        {
            return false;
        }

        screenPos = new Vector2(sx, sy);
        return true;
    }
}