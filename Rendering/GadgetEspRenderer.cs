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

    private static readonly Dictionary<uint, SolidColorBrush> BrushCache = new();
    private static readonly Dictionary<(uint ColorKey, int WidthKey, bool Dashed), Pen> PenCache = new();

    private static readonly Brush ShadowBrush = GetCachedBrush(Color.FromArgb(215, 10, 12, 16));
    private static readonly Brush TagBackgroundBrush = GetCachedBrush(Color.FromArgb(175, 14, 16, 22));
    private static readonly Pen DarkOutlinePen = GetCachedPen(Color.FromArgb(220, 8, 10, 14), 2.6, dashed: false);

    private static readonly Color DebugCyanColor = Color.FromRgb(34, 211, 238);
    private static readonly Color DebugAmberColor = Color.FromRgb(251, 191, 36);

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
        bool debugMode = utility.DebugGadgetScanner;
        if (!utility.Enabled && !debugMode) return;

        double scale = Math.Clamp(settings.Misc.InterfaceScaling, 0.75, 2.0);
        double fontSize = Math.Clamp(settings.Esp.EspFontSize, 9.0, 22.0) * scale;

        bool showDebugHud = (debugMode || (settings.Misc.FpsDisplay && snapshot.Gadgets.Count == 0)) &&
                            !string.IsNullOrWhiteSpace(snapshot.GadgetDebugSummary);

        if (showDebugHud)
        {
            DrawGadgetDebugHud(dc, snapshot.GadgetDebugSummary, scale, pixelsPerDip);
        }

        CameraData cam = liveCamera is { Valid: true } lc ? lc : default;
        int screenW = (int)Math.Round(viewportWidth);
        int screenH = (int)Math.Round(viewportHeight);

        foreach (var gadget in snapshot.Gadgets)
        {
            if (!debugMode && settings.TeamCheck.Enabled)
            {
                if (gadget.IsEnemy && !settings.TeamCheck.EnemyFilter) continue;
                if (!gadget.IsEnemy && !settings.TeamCheck.FriendlyFilter) continue;
            }

            Vector2 sp = gadget.ScreenPosition;
            float dist = gadget.DistanceMeters;

            if (cam.Valid && screenW > 0 && screenH > 0 && gadget.WorldPosition != Vector3.Zero)
            {
                dist = Vector3.Distance(cam.Translation, gadget.WorldPosition);
                if (dist < 0.25f || dist > utility.UtilityDistance) continue;
                if (!GameEngine.WorldToScreen(cam, gadget.WorldPosition, screenW, screenH, out sp)) continue;
            }
            else if (dist > utility.UtilityDistance)
            {
                continue;
            }

            Point center = new(sp.X, sp.Y);

            if (debugMode)
            {
                Color markerColor = gadget.IsKnownGadget || gadget.IsFromGadgetPool
                    ? DebugCyanColor
                    : DebugAmberColor;

                var markerBrush = GetCachedBrush(markerColor);
                var markerPen = GetCachedPen(markerColor, 1.8 * scale, dashed: false);
                double r = 7.5 * scale;

                var diamond = BuildPolygon(
                    new Point(center.X, center.Y - r),
                    new Point(center.X + r, center.Y),
                    new Point(center.X, center.Y + r),
                    new Point(center.X - r, center.Y));

                dc.DrawGeometry(null, DarkOutlinePen, diamond);
                dc.DrawGeometry(null, markerPen, diamond);
                dc.DrawEllipse(markerBrush, null, center, r * 0.26, r * 0.26);

                DrawDebugCandidateLabel(dc, gadget, center, r, dist, fontSize * 0.88, pixelsPerDip, markerBrush);
                continue;
            }

            ColorSettings colorSetting = GetCategoryColor(gadget.Category, utility);
            byte effectiveAlpha = gadget.IsVisible
                ? colorSetting.A
                : (byte)Math.Clamp(colorSetting.A * 0.55, 65, 255);

            Color primaryColor = Color.FromArgb(effectiveAlpha, colorSetting.R, colorSetting.G, colorSetting.B);
            var primaryBrush = GetCachedBrush(primaryColor);
            var strokePen = GetCachedPen(primaryColor, 1.75 * scale, dashed: !gadget.IsVisible);

            double distanceFactor = Math.Clamp(1.15 - (dist / Math.Max(15.0, utility.UtilityDistance)) * 0.45, 0.65, 1.15);
            double radius = 10.5 * scale * distanceFactor;

            DrawCategoryGlyph(dc, gadget.Category, center, radius, primaryBrush, strokePen, gadget.RemainingFuseSeconds);

            if (utility.UtilityVisibility && settings.WallCheck.Enabled && settings.WallCheck.VisibilityIndicator)
            {
                Brush visDotBrush = gadget.IsVisible
                    ? GetCachedBrush(settings.WallCheck.VisibleTargetColor.MediaColor)
                    : GetCachedBrush(settings.WallCheck.OccludedTargetColor.MediaColor);

                dc.DrawEllipse(visDotBrush, DarkOutlinePen, new Point(center.X + radius + 3.0, center.Y - radius), 3.0 * scale, 3.0 * scale);
            }

            if (utility.UtilityLabels)
            {
                DrawGadgetLabel(dc, gadget, utility, settings.TeamCheck, center, radius, dist, fontSize, pixelsPerDip, primaryBrush);
            }
        }

        if (settings.Misc.FpsDisplay)
        {
            DrawTelemetryBadge(dc, snapshot, scale, pixelsPerDip, debugMode, showDebugHud);
        }
    }

    private static void DrawGadgetDebugHud(DrawingContext dc, string summary, double scale, double pixelsPerDip)
    {
        var formatted = CreateFormattedText(summary, 11.5 * scale, GetCachedBrush(DebugCyanColor), pixelsPerDip);
        Rect pill = new(16.0, 40.0, formatted.Width + 14.0, formatted.Height + 6.0);
        dc.DrawRoundedRectangle(TagBackgroundBrush, null, pill, 4.0, 4.0);
        dc.DrawText(formatted, new Point(pill.Left + 7.0, pill.Top + 3.0));
    }

    private static void DrawDebugCandidateLabel(
        DrawingContext dc,
        ProjectedGadget gadget,
        Point center,
        double radius,
        float distanceMeters,
        double fontSize,
        double pixelsPerDip,
        Brush accentBrush)
    {
        string line1 = $"[{gadget.SourcePoolTag}] {gadget.DisplayName}";
        string line2 = $"{gadget.PositionChain} | team={gadget.TeamId} | {distanceMeters:0.0}m";
        string line3 = $"+0x88=0x{gadget.TypeHash:X}  +0x8C=0x{gadget.RawOffset8C:X}  +0x94=0x{gadget.RawOffset94:X}";

        var t1 = CreateFormattedText(line1, fontSize, accentBrush, pixelsPerDip);
        var t2 = CreateFormattedText(line2, fontSize * 0.90, Brushes.WhiteSmoke, pixelsPerDip);
        var t3 = CreateFormattedText(line3, fontSize * 0.86, GetCachedBrush(Color.FromRgb(180, 195, 210)), pixelsPerDip);

        double width = Math.Max(t1.Width, Math.Max(t2.Width, t3.Width)) + 12.0;
        double height = t1.Height + t2.Height + t3.Height + 6.0;
        double x = center.X - (width * 0.5);
        double y = center.Y + radius + 5.0;

        dc.DrawRoundedRectangle(TagBackgroundBrush, null, new Rect(x, y, width, height), 3.0, 3.0);
        dc.DrawText(t1, new Point(center.X - t1.Width * 0.5, y + 2.0));
        dc.DrawText(t2, new Point(center.X - t2.Width * 0.5, y + 2.0 + t1.Height));
        dc.DrawText(t3, new Point(center.X - t3.Width * 0.5, y + 2.0 + t1.Height + t2.Height));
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
                    dc.DrawEllipse(null, DarkOutlinePen, center, r, r);
                    dc.DrawEllipse(null, pen, center, r, r);
                    dc.DrawEllipse(null, pen, center, r * 0.55, r * 0.55);
                    break;
                }

            case UtilityCategory.Flashbang:
                {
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
        string categoryTag = gadget.Category switch
        {
            UtilityCategory.Grenade => "GRENADE",
            UtilityCategory.Smoke => "SMOKE",
            UtilityCategory.Flashbang => "FLASH",
            UtilityCategory.ExplosiveGadget => "EXPLOSIVE",
            _ when gadget.DisplayName.Contains("DRONE", StringComparison.OrdinalIgnoreCase) => "DRONE",
            _ when gadget.DisplayName.Contains("CAM", StringComparison.OrdinalIgnoreCase) ||
                   gadget.DisplayName.Contains("EYE", StringComparison.OrdinalIgnoreCase) => "CAMERA",
            _ => "SENSOR"
        };

        string fuseSuffix = gadget.RemainingFuseSeconds > 0.05f
            ? $" {gadget.RemainingFuseSeconds:0.0}s"
            : string.Empty;

        string teamPrefix = teamCheck.Enabled
            ? (gadget.IsEnemy ? "ENM " : "ALLY ")
            : string.Empty;

        string badgeText = $"[ {teamPrefix}{categoryTag}{fuseSuffix} ]";
        string subText = $"{gadget.DisplayName} • {distanceMeters:0.0}m";

        var titleText = CreateFormattedText(badgeText, fontSize * 0.92, ShadowBrush, pixelsPerDip);
        var metaText = CreateFormattedText(subText, fontSize * 0.80, Brushes.WhiteSmoke, pixelsPerDip);

        double width = Math.Max(titleText.Width, metaText.Width) + 10.0;
        double height = titleText.Height + metaText.Height + 4.0;

        // Compact paneel rechtsboven het objectanker met dunne verbindingslijn
        double panelLeft = utility.ShowConnectorLine ? center.X + radius + 10.0 : center.X - (width * 0.5);
        double panelTop = utility.ShowConnectorLine ? center.Y - height * 0.5 : center.Y + radius + 4.0;

        if (utility.ShowConnectorLine)
        {
            var linePen = GetCachedPen(((SolidColorBrush)accentBrush).Color, 1.0, dashed: false);
            dc.DrawLine(linePen, center, new Point(panelLeft, center.Y));
        }

        dc.DrawRoundedRectangle(TagBackgroundBrush, null, new Rect(panelLeft, panelTop, width, height), 3.0, 3.0);

        Point titlePos = new(panelLeft + 5.0, panelTop + 2.0);
        Point metaPos = new(panelLeft + 5.0, panelTop + 2.0 + titleText.Height);

        dc.DrawText(titleText, new Point(titlePos.X + 1.0, titlePos.Y + 1.0));
        titleText.SetForegroundBrush(accentBrush);
        dc.DrawText(titleText, titlePos);
        dc.DrawText(metaText, metaPos);
    }

    private static void DrawTelemetryBadge(
        DrawingContext dc,
        RenderFrameSnapshot snapshot,
        double scale,
        double pixelsPerDip,
        bool debugMode,
        bool showDebugHud)
    {
        string mode = snapshot.IsLiveProcessAttached ? "LIVE PROCESS" : "OFFLINE PREVIEW";
        string debugTag = debugMode ? "  |  GADGET DEBUG" : string.Empty;
        string text = $"SiegeThrowback Utility ESP  |  {mode}{debugTag}  |  {snapshot.Gadgets.Count} items  |  {snapshot.EngineTickFps:0} Hz";
        double topY = showDebugHud ? 68.0 : 40.0;

        var formatted = CreateFormattedText(text, 11.5 * scale, Brushes.WhiteSmoke, pixelsPerDip);
        Rect pill = new(16.0, topY, formatted.Width + 16.0, formatted.Height + 8.0);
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

    private static Pen GetCachedPen(Color color, double thickness, bool dashed)
    {
        uint colorKey = ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        int widthKey = (int)Math.Round(thickness * 10);
        var key = (colorKey, widthKey, dashed);
        if (!PenCache.TryGetValue(key, out var pen))
        {
            pen = new Pen(GetCachedBrush(color), thickness)
            {
                DashStyle = dashed ? DashStyles.Dash : DashStyles.Solid,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            PenCache[key] = pen;
        }
        return pen;
    }
}