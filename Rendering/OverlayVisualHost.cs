using System.Windows;
using System.Windows.Media;

namespace SiegeThrowback.Rendering;

public sealed class OverlayVisualHost : FrameworkElement
{
    private readonly DrawingVisual _visual = new();

    public OverlayVisualHost()
    {
        IsHitTestVisible = false;
        AddVisualChild(_visual);
        AddLogicalChild(_visual);
    }

    public DrawingContext OpenDrawingContext() => _visual.RenderOpen();

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) =>
        index == 0 ? _visual : throw new ArgumentOutOfRangeException(nameof(index));
}