using SiegeThrowback.Engine;
using SiegeThrowback.Models;
using SiegeThrowback.Modules;
using System.Globalization;
using System.Numerics;
using System.Windows;
using System.Windows.Media;

namespace SiegeThrowback.Rendering;

public sealed class GadgetEspRenderer
{
    private static readonly Typeface HudTypeface = new(
        new FontFamily("Segoe UI"),
        FontStyles.Normal,
        FontWeights.SemiBold,
        FontStretches.Normal);

    private static readonly Brush ShadowBrush = CreateFrozenBrush(Color.FromArgb(215, 10, 12, 16));
    private static readonly Brush TagBackgroundBrush = CreateFrozenBrush(Color.FromArgb(175, 14, 16, 22));
    private static readonly Pen DarkOutlinePen = CreateFrozenPen(Color.FromArgb(220, 8, 10, 14), 2.6, dashed: false);

    public void Render(
        DrawingContext dc,
        RenderFrameSnapshot snapshot,
        MenuSettings settings,
        double viewportWidth,
        double viewportHeight,
        double pixelsPerDip,
        CameraData? liveCamera = null)
    {
        var utility = settings.UtilityEsp;
        if (!utility.Enabled) return;

        double scale = Math.Clamp(settings.Misc.InterfaceScaling, 0.75, 2.0);
        double fontSize = Math.Clamp(settings.Esp.EspFontSize, 9.0, 22.0) * scale;

        CameraData cam = liveCamera is { Valid: true } lc ? lc : default;
        int screenW = (int)Math.Round(viewportWidth);
        int screenH = (int)Math.Round(viewportHeight);

        foreach (var gadget in snapshot.Gadgets)
        {
            Vector2 sp = gadget.ScreenPosition;
            float dist = gadget.DistanceMeters;

            if (cam.Valid && screenW > 0 && screenH > 0 && gadget.WorldPosition != System.Numerics.Vector3.Zero)
            {
                dist = System.Numerics.Vector3.Distance(cam.Translation, gadget.WorldPosition);
                if (dist < 0.5f || dist > utility.UtilityDistance) continue;
                if (!GameEngine.WorldToScreen(cam, gadget.WorldPosition, screenW, screenH, out sp)) continue;
            }

            ColorSettings colorSetting = GetCategoryColor(gadget.Category, utility);
            byte effectiveAlpha = gadget.IsVisible
                ? colorSetting.A
                : (byte)Math.Clamp(colorSetting.A * 0.55, 65, 255);

            Color primaryColor = Color.FromArgb(effectiveAlpha, colorSetting.R, colorSetting.G, colorSetting.B);
            var primaryBrush = GetCachedBrush(primaryColor);
            var strokePen = CreateFrozenPen(primaryColor, 1.75 * scale, dashed: !gadget.IsVisible);

            // Distance-attenuated reticle radius
            double distanceFactor = Math.Clamp(1.15 - (dist / Math.Max(15.0, utility.UtilityDistance)) * 0.45, 0.65, 1.15);
            double radius = 10.5 * scale * distanceFactor;
            Point center = new(sp.X, sp.Y);

            DrawCategoryGlyph(dc, gadget.Category, center, radius, primaryBrush, strokePen, gadget.RemainingFuseSeconds);

            // WallCheck visibility indicator dot when UtilityVisibility is active
            if (utility.UtilityVisibility && settings.WallCheck.Enabled && settings.WallCheck.VisibilityIndicator)
            {
                Brush visDotBrush = gadget.IsVisible
                    ? settings.WallCheck.VisibleTargetColor.MediaBrush
                    : settings.WallCheck.OccludedTargetColor.MediaBrush;

                dc.DrawEllipse(visDotBrush, DarkOutlinePen, new Point(center.X + radius + 3.0, center.Y - radius), 3.0 * scale, 3.0 * scale);
            }

            if (utility.UtilityLabels)
            {
                DrawGadgetLabel(dc, gadget, utility, settings.TeamCheck, center, radius, dist, fontSize, pixelsPerDip, primaryBrush);
            }
        }

        if (settings.Misc.FpsDisplay)
        {
            DrawTelemetryBadge(dc, snapshot, scale, pixelsPerDip);
        }
    }

    private static void DrawCategoryGlyph(
        DrawingContext dc,
        UtilityCategory category,
        Point center,
        double r,
        Brush fillBrush,
        Pen pen,
        float remainingFuse)
    {
        switch (category)
        {
            case UtilityCategory.Grenade:
                {
                    // Rotated diamond + inner core
                    var diamond = BuildPolygon(
                        new Point(center.X, center.Y - r),
                        new Point(center.X + r, center.Y),
                        new Point(center.X, center.Y + r),
                        new Point(center.X - r, center.Y));

                    dc.DrawGeometry(null, DarkOutlinePen, diamond);
                    dc.DrawGeometry(null, pen, diamond);
                    dc.DrawEllipse(fillBrush, null, center, r * 0.28, r * 0.28);

                    if (remainingFuse > 0f)
                    {
                        dc.DrawEllipse(null, pen, center, r * 1.38, r * 1.38);
                    }
                    break;
                }

            case UtilityCategory.Smoke:
                {
                    // Concentric dashed cloud rings
                    dc.DrawEllipse(null, DarkOutlinePen, center, r, r);
                    dc.DrawEllipse(null, pen, center, r, r);
                    dc.DrawEllipse(null, pen, center, r * 0.55, r * 0.55);
                    break;
                }

            case UtilityCategory.Flashbang:
                {
                    // 4-axis starburst reticle
                    double inner = r * 0.35;
                    dc.DrawLine(DarkOutlinePen, new Point(center.X - r, center.Y), new Point(center.X + r, center.Y));
                    dc.DrawLine(DarkOutlinePen, new Point(center.X, center.Y - r), new Point(center.X, center.Y + r));
                    dc.DrawLine(pen, new Point(center.X - r, center.Y), new Point(center.X + r, center.Y));
                    dc.DrawLine(pen, new Point(center.X, center.Y - r), new Point(center.X, center.Y + r));
                    dc.DrawEllipse(fillBrush, null, center, inner, inner);
                    break;
                }

            case UtilityCategory.ExplosiveGadget:
                {
                    // Tactical hazard square + X cross
                    double s = r * 0.85;
                    Rect box = new(center.X - s, center.Y - s, s * 2.0, s * 2.0);
                    dc.DrawRectangle(null, DarkOutlinePen, box);
                    dc.DrawRectangle(null, pen, box);
                    dc.DrawLine(pen, new Point(box.Left + 2, box.Top + 2), new Point(box.Right - 2, box.Bottom - 2));
                    dc.DrawLine(pen, new Point(box.Right - 2, box.Top + 2), new Point(box.Left + 2, box.Bottom - 2));
                    break;
                }

            case UtilityCategory.DeployableGadget:
            default:
                {
                    // Hexagonal sensor node
                    var hex = BuildPolygon(
                        new Point(center.X, center.Y - r),
                        new Point(center.X + r * 0.87, center.Y - r * 0.5),
                        new Point(center.X + r * 0.87, center.Y + r * 0.5),
                        new Point(center.X, center.Y + r),
                        new Point(center.X - r * 0.87, center.Y + r * 0.5),
                        new Point(center.X - r * 0.87, center.Y - r * 0.5));

                    dc.DrawGeometry(null, DarkOutlinePen, hex);
                    dc.DrawGeometry(null, pen, hex);
                    dc.DrawEllipse(fillBrush, null, center, r * 0.25, r * 0.25);
                    break;
                }
        }
    }

    private static void DrawGadgetLabel(
        DrawingContext dc,
        ProjectedGadget gadget,
        UtilityEspSettings utility,
        TeamCheckSettings teamCheck,
        Point center,
        double radius,
        float distanceMeters,
        double fontSize,
        double pixelsPerDip,
        Brush accentBrush)
    {
        string fuseSuffix = gadget.RemainingFuseSeconds > 0.05f
            ? $" [{gadget.RemainingFuseSeconds:0.0}s]"
            : string.Empty;

        string teamPrefix = teamCheck.Enabled
            ? (gadget.IsEnemy ? "[ENM] " : "[ALLY] ")
            : string.Empty;

        string visSuffix = utility.UtilityVisibility
            ? (gadget.IsVisible ? " • VIS" : " • OCC")
            : string.Empty;

        string line1 = $"{teamPrefix}{gadget.DisplayName}{fuseSuffix}";
        string line2 = $"{distanceMeters:0.0}m{visSuffix}";

        var titleText = CreateFormattedText(line1, fontSize, accentBrush, pixelsPerDip);
        var metaText = CreateFormattedText(line2, fontSize * 0.86, Brushes.WhiteSmoke, pixelsPerDip);

        double width = Math.Max(titleText.Width, metaText.Width) + 10.0;
        double height = titleText.Height + metaText.Height + 4.0;
        double x = center.X - (width * 0.5);
        double y = center.Y + radius + 5.0;

        dc.DrawRoundedRectangle(TagBackgroundBrush, null, new Rect(x, y, width, height), 3.0, 3.0);

        Point titlePos = new(center.X - (titleText.Width * 0.5), y + 2.0);
        Point metaPos = new(center.X - (metaText.Width * 0.5), y + 2.0 + titleText.Height);

        var titleShadow = CreateFormattedText(line1, fontSize, ShadowBrush, pixelsPerDip);
        dc.DrawText(titleShadow, new Point(titlePos.X + 1.0, titlePos.Y + 1.0));
        dc.DrawText(titleText, titlePos);
        dc.DrawText(metaText, metaPos);
    }

    private static void DrawTelemetryBadge(DrawingContext dc, RenderFrameSnapshot snapshot, double scale, double pixelsPerDip)
    {
        string mode = snapshot.IsLiveProcessAttached ? "LIVE PROCESS" : "OFFLINE PREVIEW";
        string text = $"SiegeThrowback Utility ESP  |  {mode}  |  {snapshot.Gadgets.Count} items  |  {snapshot.EngineTickFps:0} Hz";
        var formatted = CreateFormattedText(text, 11.5 * scale, Brushes.WhiteSmoke, pixelsPerDip);

        Rect pill = new(16.0, 16.0, formatted.Width + 16.0, formatted.Height + 8.0);
        dc.DrawRoundedRectangle(TagBackgroundBrush, null, pill, 4.0, 4.0);
        dc.DrawText(formatted, new Point(pill.Left + 8.0, pill.Top + 4.0));
    }

    private static ColorSettings GetCategoryColor(UtilityCategory category, UtilityEspSettings settings) => category switch
    {
        UtilityCategory.Grenade => settings.GrenadeColor,
        UtilityCategory.Smoke => settings.SmokeColor,
        UtilityCategory.Flashbang => settings.FlashbangColor,
        UtilityCategory.ExplosiveGadget => settings.ExplosiveGadgetColor,
        UtilityCategory.DeployableGadget => settings.DeployableGadgetColor,
        _ => settings.DeployableGadgetColor
    };

    private static FormattedText CreateFormattedText(string text, double size, Brush brush, double pixelsPerDip) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, HudTypeface, size, brush, pixelsPerDip);

    private static StreamGeometry BuildPolygon(params Point[] points)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(points[0], isFilled: false, isClosed: true);
            ctx.PolyLineTo(points[1..], isStroked: true, isSmoothJoin: false);
        }
        geo.Freeze();
        return geo;
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen CreateFrozenPen(Color color, double thickness, bool dashed)
    {
        var pen = new Pen(CreateFrozenBrush(color), thickness)
        {
            DashStyle = dashed ? DashStyles.Dash : DashStyles.Solid,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        return pen;
    }

    private static readonly Dictionary<uint, SolidColorBrush> BrushCache = new();
    private static readonly Dictionary<(uint ColorKey, int WidthKey, bool Dashed), Pen> PenCache = new();

    private static SolidColorBrush GetCachedBrush(Color color)
    {
        uint key = ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        if (!BrushCache.TryGetValue(key, out var brush))
        {
            brush = CreateFrozenBrush(color);
            BrushCache[key] = brush;
        }
        return brush;
    }

    private static Pen GetCachedPen(Color color, double thickness, bool dashed)
    {
        uint colorKey = ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        int widthKey = (int)Math.Round(thickness * 10);
        var key = (colorKey, widthKey, dashed);
        if (!PenCache.TryGetValue(key, out var pen))
        {
            pen = CreateFrozenPen(color, thickness, dashed);
            PenCache[key] = pen;
        }
        return pen;
    }
}