using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using SiegeThrowback.Engine;
using SiegeThrowback.Models;
using SiegeThrowback.Rendering;

namespace SiegeThrowback.Overlay;

public partial class OverlayWindow : Window
{
    private static readonly nint HwndTopmost = new(-1);
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    public OverlayWindow()
    {
        InitializeComponent();
        ShowActivated = false;
        Topmost = true;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        nint hwnd = new WindowInteropHelper(this).Handle;
        nint exStyle = NativeOverlayMethods.GetWindowLongPtr(hwnd, NativeOverlayMethods.GwlExStyle);
        exStyle |= NativeOverlayMethods.WsExTransparent
                 | NativeOverlayMethods.WsExLayered
                 | NativeOverlayMethods.WsExToolWindow
                 | NativeOverlayMethods.WsExNoActivate;

        NativeOverlayMethods.SetWindowLongPtr(hwnd, NativeOverlayMethods.GwlExStyle, exStyle);
        EnsureTopmost();
    }

    public void EnsureTopmost()
    {
        nint hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != nint.Zero)
        {
            SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate | SwpShowWindow);
        }
    }

    public void SyncBoundsToTargetWindow(string windowTitle = "Rainbow Six")
    {
        double dpiX = 1.0;
        double dpiY = 1.0;
        if (PresentationSource.FromVisual(this)?.CompositionTarget is { } target)
        {
            dpiX = target.TransformToDevice.M11;
            dpiY = target.TransformToDevice.M22;
        }

        double newLeft = 0;
        double newTop = 0;
        double newWidth = SystemParameters.PrimaryScreenWidth;
        double newHeight = SystemParameters.PrimaryScreenHeight;

        nint targetHwnd = FindGameWindowHandle(windowTitle);
        if (targetHwnd != nint.Zero && NativeOverlayMethods.GetClientRect(targetHwnd, out var rect))
        {
            var topLeft = new NativeOverlayMethods.POINT { X = rect.Left, Y = rect.Top };
            NativeOverlayMethods.ClientToScreen(targetHwnd, ref topLeft);

            double width = (rect.Right - rect.Left) / dpiX;
            double height = (rect.Bottom - rect.Top) / dpiY;
            if (width > 10 && height > 10)
            {
                newLeft = topLeft.X / dpiX;
                newTop = topLeft.Y / dpiY;
                newWidth = width;
                newHeight = height;
            }
        }

        if (Math.Abs(Left - newLeft) > 0.5 ||
            Math.Abs(Top - newTop) > 0.5 ||
            Math.Abs(Width - newWidth) > 0.5 ||
            Math.Abs(Height - newHeight) > 0.5)
        {
            Left = newLeft;
            Top = newTop;
            Width = newWidth;
            Height = newHeight;
            EnsureTopmost();
        }
    }

    private static nint FindGameWindowHandle(string windowTitle)
    {
        nint hwnd = NativeOverlayMethods.FindWindow(null, windowTitle);
        if (hwnd != nint.Zero) return hwnd;

        hwnd = NativeOverlayMethods.FindWindow(null, "Tom Clancy's Rainbow Six Siege");
        if (hwnd != nint.Zero) return hwnd;

        nint foundHandle = nint.Zero;
        var procs = Process.GetProcessesByName("RainbowSix");
        foreach (var p in procs)
        {
            try
            {
                if (foundHandle == nint.Zero && p.MainWindowHandle != nint.Zero)
                    foundHandle = p.MainWindowHandle;
            }
            catch
            {
                // Ignore exited process
            }
            finally
            {
                p.Dispose();
            }
        }

        return foundHandle;
    }

    public void RenderSnapshot(
        PlayerEspRenderer playerRenderer,
        GameFrameSnapshot playerFrame,
        GadgetEspRenderer gadgetRenderer,
        RenderFrameSnapshot gadgetSnapshot,
        MenuSettings settings,
        CameraData? liveCamera = null)
    {
        double dpi = VisualTreeHelper.GetDpi(VisualHost).PixelsPerDip;
        using DrawingContext dc = VisualHost.OpenDrawingContext();
        playerRenderer.Render(dc, playerFrame, settings, Width, Height, dpi, liveCamera);
        gadgetRenderer.Render(dc, gadgetSnapshot, settings, Width, Height, dpi, liveCamera);
    }
}