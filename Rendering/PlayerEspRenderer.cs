using System.Globalization;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using SiegeThrowback.Engine;
using SiegeThrowback.Models;
using SiegeThrowback.Modules;

namespace SiegeThrowback.Rendering;

public sealed class PlayerEspRenderer
{
    private static readonly Typeface HudTypeface = new(
        new FontFamily("Segoe UI"),
        FontStyles.Normal,
        FontWeights.SemiBold,
        FontStretches.Normal);

    private static readonly Dictionary<uint, SolidColorBrush> BrushCache = new();
    private static readonly Dictionary<(uint ColorKey, int ThicknessKey), Pen> PenCache = new();

    private static readonly Brush ShadowBrush = GetCachedBrush(Color.FromArgb(220, 8, 10, 14));
    private static readonly Brush HealthBgBrush = GetCachedBrush(Color.FromArgb(180, 12, 14, 18));

    public void Render(
        DrawingContext dc,
        GameFrameSnapshot frame,
        MenuSettings settings,
        double viewportWidth,
        double viewportHeight,
        double pixelsPerDip,
        CameraData? liveCamera = null)
    {
        double scale = Math.Clamp(settings.Misc.InterfaceScaling, 0.75, 2.0);
        CameraData cam = liveCamera is { Valid: true } lc ? lc : frame.Camera;

        int screenW = (int)Math.Round(viewportWidth);
        int screenH = (int)Math.Round(viewportHeight);
        int projectedPlayers = 0;
        int culledPlayers = 0;

        if (settings.Misc.CustomCrosshair)
        {
            DrawCrosshair(dc, settings.Misc, viewportWidth, viewportHeight, scale);
        }

        var esp = settings.Esp;
        if (esp.Enabled)
        {
            double fontSize = Math.Clamp(esp.EspFontSize, 9.0, 22.0) * scale;
            Point screenBottomCenter = new(viewportWidth * 0.5, viewportHeight);

            Pen outlinePen = GetCachedPen(Color.FromArgb(215, 8, 10, 14), (esp.BoxThickness + 1.4) * scale);
            Pen skelPen = GetCachedPen(esp.SkeletonColor.MediaColor, esp.SkeletonThickness * scale);
            Pen skelOutline = GetCachedPen(Color.FromArgb(175, 8, 10, 14), (esp.SkeletonThickness + 1.1) * scale);
            Pen snapPen = GetCachedPen(esp.SnaplineColor.MediaColor, 1.2 * scale);

            foreach (var ent in frame.Entities)
            {
                if (ent.Health <= 0f) continue;

                if (settings.TeamCheck.Enabled)
                {
                    if (ent.IsEnemy && !settings.TeamCheck.EnemyFilter) continue;
                    if (!ent.IsEnemy && !settings.TeamCheck.FriendlyFilter) continue;
                }

                Vector2 screenFeet = ent.ScreenFeet;
                Vector2 screenHeadTop = ent.ScreenHead;
                Vector2 screenHeadCenter = ent.ScreenHead;
                bool hasHeadCenter = false;
                float distanceMeters = ent.DistanceMeters;
                bool isOnScreen = ent.IsOnScreen;

                if (cam.Valid && screenW > 0 && screenH > 0 && ent.FeetPosition != Vector3.Zero)
                {
                    distanceMeters = Vector3.Distance(cam.Translation, ent.FeetPosition);
                    if (distanceMeters < 0.25f || distanceMeters > esp.MaxEspDistance)
                    {
                        culledPlayers++;
                        continue;
                    }

                    Vector3 headTopWorld = ent.HeadTopPosition != Vector3.Zero
                        ? ent.HeadTopPosition
                        : ent.HeadPosition + new Vector3(0f, 0f, 0.15f);

                    bool feetVis = WorldToScreenProjector.TryProject(ent.FeetPosition, cam, screenW, screenH, out Vector2 liveFeet, out _, out _, 150f);
                    bool topVis = WorldToScreenProjector.TryProject(headTopWorld, cam, screenW, screenH, out Vector2 liveTop, out _, out _, 150f);

                    if (!feetVis && !topVis)
                    {
                        culledPlayers++;
                        continue;
                    }

                    if (!feetVis) liveFeet = new Vector2(liveTop.X, screenH + 20f);
                    if (!topVis) liveTop = new Vector2(liveFeet.X, -20f);

                    isOnScreen = (liveFeet.X >= -180f && liveFeet.X <= screenW + 180f) ||
                                 (liveTop.X >= -180f && liveTop.X <= screenW + 180f);

                    if (!isOnScreen)
                    {
                        culledPlayers++;
                        continue;
                    }

                    screenFeet = liveFeet;
                    screenHeadTop = liveTop;

                    Vector3 headCenterWorld = ent.HeadPosition != Vector3.Zero
                        ? ent.HeadPosition
                        : headTopWorld - new Vector3(0f, 0f, 0.12f);

                    if (WorldToScreenProjector.TryProject(headCenterWorld, cam, screenW, screenH, out Vector2 liveHeadCenter, out _, out _, 150f))
                    {
                        screenHeadCenter = liveHeadCenter;
                        hasHeadCenter = true;
                    }
                    else
                    {
                        screenHeadCenter = liveTop;
                    }
                }
                else
                {
                    if (!isOnScreen || distanceMeters > esp.MaxEspDistance)
                    {
                        culledPlayers++;
                        continue;
                    }
                }

                projectedPlayers++;

                Color baseColor = ResolveEntityColor(ent, esp, settings.TeamCheck, settings.WallCheck);
                Pen boxPen = GetCachedPen(baseColor, esp.BoxThickness * scale);

                float topY = screenHeadTop.Y;
                float bottomY = screenFeet.Y;
                float height = Math.Max(4f, bottomY - topY);
                float centerX = (screenHeadTop.X + screenFeet.X) * 0.5f;

                // Leid breedte af uit daadwerkelijke 3D-schouder-/lichaamsbreedte (0.72m totaal -> ±0.36m)
                float width = height * 0.48f;
                if (cam.Valid && ent.PelvisPosition != Vector3.Zero)
                {
                    Vector3 leftEdgeWorld = ent.PelvisPosition - cam.Right * 0.36f;
                    Vector3 rightEdgeWorld = ent.PelvisPosition + cam.Right * 0.36f;
                    if (WorldToScreenProjector.TryProject(leftEdgeWorld, cam, screenW, screenH, out var sLeft, out _, out _, 400f) &&
                        WorldToScreenProjector.TryProject(rightEdgeWorld, cam, screenW, screenH, out var sRight, out _, out _, 400f))
                    {
                        float projectedW = MathF.Abs(sRight.X - sLeft.X);
                        if (projectedW >= 3f && projectedW <= screenW)
                            width = projectedW;
                    }
                }

                Rect box = new(centerX - width * 0.5f, topY, width, height);

                if (esp.Snaplines)
                {
                    dc.DrawLine(snapPen, screenBottomCenter, new Point(centerX, bottomY));
                }

                if (esp.Boxes2D && !esp.CornerBoxes)
                {
                    dc.DrawRectangle(null, outlinePen, box);
                    dc.DrawRectangle(null, boxPen, box);
                }

                if (esp.CornerBoxes)
                {
                    Pen cornerPen = GetCachedPen(
                        esp.UseTeamColors || esp.UseVisibilityColors ? baseColor : esp.CornerBoxColor.MediaColor,
                        esp.BoxThickness * scale);
                    DrawCornerBox(dc, box, outlinePen, cornerPen);
                }

                if (esp.Boxes3D)
                {
                    if (cam.Valid && ent.World3DBoxCorners.Length == 8)
                    {
                        DrawLive3DBox(dc, ent.World3DBoxCorners, cam, screenW, screenH, outlinePen, boxPen);
                    }
                    else if (ent.Screen3DBoxCorners.Length == 8)
                    {
                        Draw3DBox(dc, ent.Screen3DBoxCorners, boxPen);
                    }
                }

                if (esp.Skeleton)
                {
                    if (cam.Valid && ent.WorldSkeletonSegments.Count > 0)
                    {
                        foreach (var (a, b) in ent.WorldSkeletonSegments)
                        {
                            if (WorldToScreenProjector.TryProject(a, cam, screenW, screenH, out var sa, out _, out _, 150f) &&
                                WorldToScreenProjector.TryProject(b, cam, screenW, screenH, out var sb, out _, out _, 150f))
                            {
                                var pA = new Point(sa.X, sa.Y);
                                var pB = new Point(sb.X, sb.Y);
                                dc.DrawLine(skelOutline, pA, pB);
                                dc.DrawLine(skelPen, pA, pB);
                            }
                        }
                    }
                    else if (ent.ScreenSkeletonLines.Count > 0)
                    {
                        foreach (var (start, end) in ent.ScreenSkeletonLines)
                        {
                            dc.DrawLine(skelPen, new Point(start.X, start.Y), new Point(end.X, end.Y));
                        }
                    }
                }

                if (esp.HeadIndicators)
                {
                    DrawHeadHitboxIndicator(
                        dc,
                        ent,
                        cam,
                        screenW,
                        screenH,
                        screenHeadCenter,
                        hasHeadCenter,
                        height,
                        esp.HeadIndicatorColor.MediaColor,
                        scale);
                }

                if (esp.HealthBar)
                {
                    DrawHealthBar(dc, box, ent.Health, GetCachedBrush(esp.HealthBarColor.MediaColor), scale);
                }

                double labelY = box.Top - 3.0;
                if (esp.OperatorNames && !string.IsNullOrWhiteSpace(ent.OperatorName))
                {
                    labelY -= DrawCenteredLabel(dc, ent.OperatorName, centerX, labelY, fontSize * 0.9, GetCachedBrush(esp.OperatorNameColor.MediaColor), pixelsPerDip, above: true);
                }

                if (esp.PlayerNames && !string.IsNullOrWhiteSpace(ent.PlayerName))
                {
                    DrawCenteredLabel(dc, ent.PlayerName, centerX, labelY, fontSize, GetCachedBrush(esp.PlayerNameColor.MediaColor), pixelsPerDip, above: true);
                }

                double bottomLabelY = box.Bottom + 3.0;
                if (esp.HealthText)
                {
                    bottomLabelY += DrawCenteredLabel(dc, $"{Math.Round(ent.Health)} HP", centerX, bottomLabelY, fontSize * 0.88, GetCachedBrush(esp.HealthTextColor.MediaColor), pixelsPerDip, above: false);
                }

                if (esp.Distance)
                {
                    DrawCenteredLabel(dc, $"{distanceMeters:0.0}m", centerX, bottomLabelY, fontSize * 0.88, GetCachedBrush(esp.DistanceColor.MediaColor), pixelsPerDip, above: false);
                }
            }
        }

        if (frame.IsGameAttached && !string.IsNullOrWhiteSpace(frame.CameraSource))
        {
            double vFovDeg = cam.Valid ? Math.Atan(cam.FovY) * 2.0 * (180.0 / Math.PI) : 0.0;
            double aspect = screenH > 0 ? (double)screenW / screenH : 0.0;
            string diagText = $"{frame.CameraSource} | Res: {screenW}x{screenH} ({aspect:F2}) | vFOV: {vFovDeg:F1}° | Players: {projectedPlayers}/{frame.Entities.Count} (culled {culledPlayers})";

            var camHud = CreateHudText(
                diagText,
                11.5 * scale,
                cam.Valid ? GetCachedBrush(Color.FromRgb(110, 231, 183)) : GetCachedBrush(Color.FromRgb(251, 191, 36)),
                pixelsPerDip);
            Rect camPill = new(16.0, 14.0, camHud.Width + 14.0, camHud.Height + 6.0);
            dc.DrawRoundedRectangle(GetCachedBrush(Color.FromArgb(180, 12, 14, 20)), null, camPill, 4.0, 4.0);
            dc.DrawText(camHud, new Point(camPill.Left + 7.0, camPill.Top + 3.0));
        }
    }

    private static FormattedText CreateHudText(string text, double size, Brush brush, double pixelsPerDip) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, HudTypeface, size, brush, pixelsPerDip);

    private static void DrawHeadHitboxIndicator(
        DrawingContext dc,
        EntityRenderSnapshot ent,
        in CameraData cam,
        int screenW,
        int screenH,
        Vector2 screenHeadCenter,
        bool hasHeadCenter,
        float boxHeight,
        Color indicatorColor,
        double scale)
    {
        double headRadius = Math.Clamp(boxHeight * 0.085, 2.5, 16.0);

        if (cam.Valid && hasHeadCenter && ent.HeadPosition != Vector3.Zero)
        {
            Vector3 headEdgeWorld = ent.HeadPosition + cam.Right * 0.105f;
            if (WorldToScreenProjector.TryProject(headEdgeWorld, cam, screenW, screenH, out Vector2 screenEdge, out _, out _, 150f))
            {
                float projectedRadius = Vector2.Distance(screenHeadCenter, screenEdge);
                if (projectedRadius >= 1.5f && projectedRadius <= 48f)
                {
                    headRadius = projectedRadius;
                }
            }
        }

        Point center = new(screenHeadCenter.X, screenHeadCenter.Y);
        var tintBrush = GetCachedBrush(Color.FromArgb(38, indicatorColor.R, indicatorColor.G, indicatorColor.B));
        var ringOutlinePen = GetCachedPen(Color.FromArgb(220, 8, 10, 14), 2.4 * scale);
        var ringPen = GetCachedPen(indicatorColor, 1.35 * scale);

        dc.DrawEllipse(tintBrush, ringOutlinePen, center, headRadius, headRadius);
        dc.DrawEllipse(null, ringPen, center, headRadius, headRadius);

        double dotRadius = Math.Clamp(1.4 * scale, 1.1, 2.4);
        var dotBrush = GetCachedBrush(Color.FromArgb(245, indicatorColor.R, indicatorColor.G, indicatorColor.B));
        dc.DrawEllipse(dotBrush, null, center, dotRadius, dotRadius);
    }

    private static Color ResolveEntityColor(EntityRenderSnapshot ent, EspSettings esp, TeamCheckSettings team, WallCheckSettings wall)
    {
        if (esp.UseVisibilityColors && wall.Enabled)
        {
            return ent.IsVisible ? wall.VisibleTargetColor.MediaColor : wall.OccludedTargetColor.MediaColor;
        }

        if (esp.UseTeamColors && team.Enabled)
        {
            return ent.IsEnemy ? team.EnemyColor.MediaColor : team.FriendlyColor.MediaColor;
        }

        return esp.BoxColor.MediaColor;
    }

    private static void DrawCornerBox(DrawingContext dc, Rect r, Pen outlinePen, Pen pen)
    {
        double cw = r.Width * 0.26;
        double ch = r.Height * 0.20;

        Point tl = r.TopLeft, tr = r.TopRight, bl = r.BottomLeft, br = r.BottomRight;
        dc.DrawLine(outlinePen, tl, new Point(tl.X + cw, tl.Y));
        dc.DrawLine(pen, tl, new Point(tl.X + cw, tl.Y));
        dc.DrawLine(outlinePen, tl, new Point(tl.X, tl.Y + ch));
        dc.DrawLine(pen, tl, new Point(tl.X, tl.Y + ch));

        dc.DrawLine(outlinePen, tr, new Point(tr.X - cw, tr.Y));
        dc.DrawLine(pen, tr, new Point(tr.X - cw, tr.Y));
        dc.DrawLine(outlinePen, tr, new Point(tr.X, tr.Y + ch));
        dc.DrawLine(pen, tr, new Point(tr.X, tr.Y + ch));

        dc.DrawLine(outlinePen, bl, new Point(bl.X + cw, bl.Y));
        dc.DrawLine(pen, bl, new Point(bl.X + cw, bl.Y));
        dc.DrawLine(outlinePen, bl, new Point(bl.X, bl.Y - ch));
        dc.DrawLine(pen, bl, new Point(bl.X, bl.Y - ch));

        dc.DrawLine(outlinePen, br, new Point(br.X - cw, br.Y));
        dc.DrawLine(pen, br, new Point(br.X - cw, br.Y));
        dc.DrawLine(outlinePen, br, new Point(br.X, br.Y - ch));
        dc.DrawLine(pen, br, new Point(br.X, br.Y - ch));
    }

    private static void DrawLive3DBox(DrawingContext dc, Vector3[] worldCorners, in CameraData cam, int screenW, int screenH, Pen outlinePen, Pen pen)
    {
        Span<Vector2> c = stackalloc Vector2[8];
        for (int i = 0; i < 8; i++)
        {
            if (!WorldToScreenProjector.TryProject(worldCorners[i], cam, screenW, screenH, out c[i], out _, out _, 150f))
                return;
        }

        int[,] edges =
        {
            {0,1}, {1,2}, {2,3}, {3,0},
            {4,5}, {5,6}, {6,7}, {7,4},
            {0,4}, {1,5}, {2,6}, {3,7}
        };

        for (int i = 0; i < 12; i++)
        {
            Vector2 a = c[edges[i, 0]];
            Vector2 b = c[edges[i, 1]];
            var pA = new Point(a.X, a.Y);
            var pB = new Point(b.X, b.Y);
            dc.DrawLine(outlinePen, pA, pB);
            dc.DrawLine(pen, pA, pB);
        }
    }

    private static void Draw3DBox(DrawingContext dc, Vector2[] c, Pen pen)
    {
        int[,] edges =
        {
            {0,1}, {1,2}, {2,3}, {3,0},
            {4,5}, {5,6}, {6,7}, {7,4},
            {0,4}, {1,5}, {2,6}, {3,7}
        };

        for (int i = 0; i < 12; i++)
        {
            Vector2 a = c[edges[i, 0]];
            Vector2 b = c[edges[i, 1]];
            dc.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }
    }

    private static void DrawHealthBar(DrawingContext dc, Rect box, float health, Brush barBrush, double scale)
    {
        double barWidth = 3.2 * scale;
        double x = box.Left - barWidth - 3.5;
        double pct = Math.Clamp(health / 100.0, 0.0, 1.0);
        double fillHeight = box.Height * pct;

        dc.DrawRectangle(HealthBgBrush, null, new Rect(x - 1, box.Top - 1, barWidth + 2, box.Height + 2));
        if (fillHeight > 0.5)
        {
            dc.DrawRectangle(barBrush, null, new Rect(x, box.Bottom - fillHeight, barWidth, fillHeight));
        }
    }

    private static double DrawCenteredLabel(DrawingContext dc, string text, double centerX, double y, double size, Brush brush, double pixelsPerDip, bool above)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, HudTypeface, size, ShadowBrush, pixelsPerDip);
        double drawX = centerX - formatted.Width * 0.5;
        double drawY = above ? y - formatted.Height : y;

        dc.DrawText(formatted, new Point(drawX + 1.0, drawY + 1.0));
        formatted.SetForegroundBrush(brush);
        dc.DrawText(formatted, new Point(drawX, drawY));
        return formatted.Height + 1.0;
    }

    private static void DrawCrosshair(DrawingContext dc, MiscSettings misc, double w, double h, double scale)
    {
        double cx = w * 0.5;
        double cy = h * 0.5;
        double len = misc.CrosshairSize * scale;
        double gap = 3.0 * scale;
        Pen pen = GetCachedPen(misc.CrosshairColor.MediaColor, misc.CrosshairThickness * scale);

        dc.DrawLine(pen, new Point(cx - len, cy), new Point(cx - gap, cy));
        dc.DrawLine(pen, new Point(cx + gap, cy), new Point(cx + len, cy));
        dc.DrawLine(pen, new Point(cx, cy - len), new Point(cx, cy - gap));
        dc.DrawLine(pen, new Point(cx, cy + gap), new Point(cx, cy + len));
    }

    private static SolidColorBrush GetCachedBrush(Color color)
    {
        uint key = ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        if (!BrushCache.TryGetValue(key, out var brush))
        {
            brush = new SolidColorBrush(color);
            brush.Freeze();
            BrushCache[key] = brush;
        }
        return brush;
    }

    private static Pen GetCachedPen(Color color, double thickness)
    {
        uint colorKey = ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        int thicknessKey = (int)Math.Round(thickness * 10.0);
        var key = (colorKey, thicknessKey);
        if (!PenCache.TryGetValue(key, out var pen))
        {
            pen = new Pen(GetCachedBrush(color), thickness) { LineJoin = PenLineJoin.Round };
            pen.Freeze();
            PenCache[key] = pen;
        }
        return pen;
    }
}