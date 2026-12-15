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

    private static readonly Brush ShadowBrush = CreateFrozenBrush(Color.FromArgb(220, 8, 10, 14));
    private static readonly Brush HealthBgBrush = CreateFrozenBrush(Color.FromArgb(180, 12, 14, 18));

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

        if (settings.Misc.CustomCrosshair)
        {
            DrawCrosshair(dc, settings.Misc, viewportWidth, viewportHeight, scale);
        }

        var esp = settings.Esp;
        if (!esp.Enabled) return;

        CameraData cam = liveCamera is { Valid: true } lc ? lc : frame.Camera;
        int screenW = (int)Math.Round(viewportWidth);
        int screenH = (int)Math.Round(viewportHeight);

        double fontSize = Math.Clamp(esp.EspFontSize, 9.0, 22.0) * scale;
        Point screenBottomCenter = new(viewportWidth * 0.5, viewportHeight);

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

            // Live 3D -> 2D herprojectie met de meest recente render-camera zodat ESP niet meesleept bij muisbewegingen
            if (cam.Valid && screenW > 0 && screenH > 0 && ent.FeetPosition != Vector3.Zero)
            {
                distanceMeters = Vector3.Distance(cam.Translation, ent.FeetPosition);
                if (distanceMeters < 0.25f || distanceMeters > esp.MaxEspDistance) continue;

                Vector3 headTopWorld = ent.HeadTopPosition != Vector3.Zero
                    ? ent.HeadTopPosition
                    : ent.HeadPosition + new Vector3(0f, 0f, 0.15f);

                bool feetVis = GameEngine.WorldToScreen(ent.FeetPosition, cam, screenW, screenH, out Vector2 liveFeet);
                bool topVis = GameEngine.WorldToScreen(headTopWorld, cam, screenW, screenH, out Vector2 liveTop);

                isOnScreen = feetVis && topVis &&
                             liveFeet.X >= -140f && liveFeet.X <= screenW + 140f &&
                             liveFeet.Y >= -140f && liveFeet.Y <= screenH + 140f;

                if (!isOnScreen) continue;

                screenFeet = liveFeet;
                screenHeadTop = liveTop;

                Vector3 headCenterWorld = ent.HeadPosition != Vector3.Zero
                    ? ent.HeadPosition
                    : headTopWorld - new Vector3(0f, 0f, 0.12f);

                if (GameEngine.WorldToScreen(headCenterWorld, cam, screenW, screenH, out Vector2 liveHeadCenter))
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
                if (!isOnScreen || distanceMeters > esp.MaxEspDistance) continue;
            }

            Color baseColor = ResolveEntityColor(ent, esp, settings.TeamCheck, settings.WallCheck);
            var boxPen = CreateFrozenPen(baseColor, esp.BoxThickness * scale);
            var outlinePen = CreateFrozenPen(Color.FromArgb(215, 8, 10, 14), (esp.BoxThickness + 1.4) * scale);

            float topY = screenHeadTop.Y - 3f;
            float bottomY = screenFeet.Y + 3f;
            float height = Math.Max(16f, bottomY - topY);
            float width = height * 0.50f;
            float centerX = (screenHeadTop.X + screenFeet.X) * 0.5f;
            Rect box = new(centerX - width * 0.5f, topY, width, height);

            if (esp.Snaplines)
            {
                var snapPen = CreateFrozenPen(esp.SnaplineColor.MediaColor, 1.2 * scale);
                dc.DrawLine(snapPen, screenBottomCenter, new Point(centerX, bottomY));
            }

            if (esp.Boxes2D)
            {
                dc.DrawRectangle(null, outlinePen, box);
                dc.DrawRectangle(null, boxPen, box);
            }

            if (esp.CornerBoxes)
            {
                var cornerPen = CreateFrozenPen(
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
                var skelPen = CreateFrozenPen(esp.SkeletonColor.MediaColor, esp.SkeletonThickness * scale);
                var skelOutline = CreateFrozenPen(Color.FromArgb(175, 8, 10, 14), (esp.SkeletonThickness + 1.1) * scale);

                if (cam.Valid && ent.WorldSkeletonSegments.Count > 0)
                {
                    foreach (var (a, b) in ent.WorldSkeletonSegments)
                    {
                        if (GameEngine.WorldToScreen(a, cam, screenW, screenH, out var sa) &&
                            GameEngine.WorldToScreen(b, cam, screenW, screenH, out var sb))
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
                DrawHealthBar(dc, box, ent.Health, esp.HealthBarColor.MediaBrush, scale);
            }

            double labelY = box.Top - 3.0;
            if (esp.OperatorNames && !string.IsNullOrWhiteSpace(ent.OperatorName))
            {
                labelY -= DrawCenteredLabel(dc, ent.OperatorName, centerX, labelY, fontSize * 0.9, esp.OperatorNameColor.MediaBrush, pixelsPerDip, above: true);
            }

            if (esp.PlayerNames && !string.IsNullOrWhiteSpace(ent.PlayerName))
            {
                DrawCenteredLabel(dc, ent.PlayerName, centerX, labelY, fontSize, esp.PlayerNameColor.MediaBrush, pixelsPerDip, above: true);
            }

            double bottomLabelY = box.Bottom + 3.0;
            if (esp.HealthText)
            {
                bottomLabelY += DrawCenteredLabel(dc, $"{Math.Round(ent.Health)} HP", centerX, bottomLabelY, fontSize * 0.88, esp.HealthTextColor.MediaBrush, pixelsPerDip, above: false);
            }

            if (esp.Distance)
            {
                DrawCenteredLabel(dc, $"{distanceMeters:0.0}m", centerX, bottomLabelY, fontSize * 0.88, esp.DistanceColor.MediaBrush, pixelsPerDip, above: false);
            }
        }
    }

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

        // Bereken echte 3D hoofd-radius (~10.5 cm) in schermpixels zodat de cirkel op elke afstand exact klopt
        if (cam.Valid && hasHeadCenter && ent.HeadPosition != Vector3.Zero)
        {
            Vector3 headEdgeWorld = ent.HeadPosition + cam.Right * 0.105f;
            if (GameEngine.WorldToScreen(headEdgeWorld, cam, screenW, screenH, out Vector2 screenEdge))
            {
                float projectedRadius = Vector2.Distance(screenHeadCenter, screenEdge);
                if (projectedRadius >= 1.5f && projectedRadius <= 48f)
                {
                    headRadius = projectedRadius;
                }
            }
        }

        Point center = new(screenHeadCenter.X, screenHeadCenter.Y);

        // Subtiele transparante vulling zodat het hoofd/gezicht van de speler zichtbaar blijft
        Color tintColor = Color.FromArgb(38, indicatorColor.R, indicatorColor.G, indicatorColor.B);
        var tintBrush = CreateFrozenBrush(tintColor);

        var ringOutlinePen = CreateFrozenPen(Color.FromArgb(220, 8, 10, 14), 2.4 * scale);
        var ringPen = CreateFrozenPen(indicatorColor, 1.35 * scale);

        dc.DrawEllipse(tintBrush, ringOutlinePen, center, headRadius, headRadius);
        dc.DrawEllipse(null, ringPen, center, headRadius, headRadius);

        // Klein precisie-puntje exact in het midden van het hoofd
        double dotRadius = Math.Clamp(1.4 * scale, 1.1, 2.4);
        var dotBrush = CreateFrozenBrush(Color.FromArgb(245, indicatorColor.R, indicatorColor.G, indicatorColor.B));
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
        (Point A, Point B)[] segments =
        [
            (tl, new Point(tl.X + cw, tl.Y)), (tl, new Point(tl.X, tl.Y + ch)),
            (tr, new Point(tr.X - cw, tr.Y)), (tr, new Point(tr.X, tr.Y + ch)),
            (bl, new Point(bl.X + cw, bl.Y)), (bl, new Point(bl.X, bl.Y - ch)),
            (br, new Point(br.X - cw, br.Y)), (br, new Point(br.X, br.Y - ch))
        ];

        foreach (var (a, b) in segments)
        {
            dc.DrawLine(outlinePen, a, b);
            dc.DrawLine(pen, a, b);
        }
    }

    private static void DrawLive3DBox(DrawingContext dc, Vector3[] worldCorners, in CameraData cam, int screenW, int screenH, Pen outlinePen, Pen pen)
    {
        Span<Vector2> c = stackalloc Vector2[8];
        for (int i = 0; i < 8; i++)
        {
            if (!GameEngine.WorldToScreen(worldCorners[i], cam, screenW, screenH, out c[i]))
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
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, HudTypeface, size, brush, pixelsPerDip);
        var shadow = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, HudTypeface, size, ShadowBrush, pixelsPerDip);

        double drawX = centerX - formatted.Width * 0.5;
        double drawY = above ? y - formatted.Height : y;

        dc.DrawText(shadow, new Point(drawX + 1.0, drawY + 1.0));
        dc.DrawText(formatted, new Point(drawX, drawY));
        return formatted.Height + 1.0;
    }

    private static void DrawCrosshair(DrawingContext dc, MiscSettings misc, double w, double h, double scale)
    {
        double cx = w * 0.5;
        double cy = h * 0.5;
        double len = misc.CrosshairSize * scale;
        double gap = 3.0 * scale;
        var pen = CreateFrozenPen(misc.CrosshairColor.MediaColor, misc.CrosshairThickness * scale);

        dc.DrawLine(pen, new Point(cx - len, cy), new Point(cx - gap, cy));
        dc.DrawLine(pen, new Point(cx + gap, cy), new Point(cx + len, cy));
        dc.DrawLine(pen, new Point(cx, cy - len), new Point(cx, cy - gap));
        dc.DrawLine(pen, new Point(cx, cy + gap), new Point(cx, cy + len));
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen CreateFrozenPen(Color color, double thickness)
    {
        var pen = new Pen(CreateFrozenBrush(color), thickness) { LineJoin = PenLineJoin.Round };
        pen.Freeze();
        return pen;
    }
}