using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace OpenUISharp.Avalonia.WebView.Controls;

/// <summary>
/// Clips a <see cref="NativeWebView"/>'s native child HWND to its ancestor <see cref="ScrollViewer"/>
/// viewport (and optional rounded corners) on Windows so scrolling never bleeds over sibling controls.
/// </summary>
internal static class NativeWebViewScrollClipper
{
    private const int RgnAnd = 1;

    public static void Attach(NativeWebView webView, double cornerRadius = 0.0)
    {
        ScrollViewer? sv = null;
        var lastRect = new PixelRect(-1, -1, -1, -1);
        var lastSize = new PixelSize(-1, -1);

        void UpdateClip()
        {
            if (!OperatingSystem.IsWindows()) return;
            var hwnd = webView.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (hwnd == IntPtr.Zero) return;

            var scale = TopLevel.GetTopLevel(webView)?.RenderScaling ?? 1.0;
            var w = webView.Bounds.Width;
            var h = webView.Bounds.Height;
            if (w <= 0 || h <= 0) return;

            var fullW = (int)Math.Ceiling(w * scale);
            var fullH = (int)Math.Ceiling(h * scale);
            var curSize = new PixelSize(fullW, fullH);

            sv ??= webView.FindAncestorOfType<ScrollViewer>();
            PixelRect nextRect;
            if (sv is null)
            {
                nextRect = new PixelRect(0, 0, fullW, fullH);
            }
            else
            {
                var topLeft = webView.TranslatePoint(new Point(0, 0), sv);
                if (topLeft is not { } p) return;

                var visL = Math.Max(0.0, -p.X);
                var visT = Math.Max(0.0, -p.Y);
                var visR = Math.Min(w, sv.Viewport.Width - p.X);
                var visB = Math.Min(h, sv.Viewport.Height - p.Y);

                nextRect = visR <= visL || visB <= visT
                    ? new PixelRect(0, 0, 0, 0)
                    : new PixelRect(
                        (int)Math.Floor(visL * scale),
                        (int)Math.Floor(visT * scale),
                        (int)Math.Ceiling((visR - visL) * scale),
                        (int)Math.Ceiling((visB - visT) * scale));
            }

            if (nextRect == lastRect && curSize == lastSize) return;
            lastRect = nextRect;
            lastSize = curSize;

            var clipRgn = CreateRectRgn(nextRect.X, nextRect.Y, nextRect.Right, nextRect.Bottom);
            if (clipRgn == IntPtr.Zero) return;

            if (cornerRadius > 0.5 && nextRect.Width > 0 && nextRect.Height > 0)
            {
                var diam = Math.Max(2, (int)Math.Round(cornerRadius * 2.0 * scale));
                var roundRgn = CreateRoundRectRgn(0, 0, fullW + 1, fullH + 1, diam, diam);
                if (roundRgn != IntPtr.Zero)
                {
                    CombineRgn(clipRgn, clipRgn, roundRgn, RgnAnd);
                    DeleteObject(roundRgn);
                }
            }

            if (SetWindowRgn(hwnd, clipRgn, true) == 0)
                DeleteObject(clipRgn);
        }

        void OnAttached(object? s, VisualTreeAttachmentEventArgs e)
        {
            sv = webView.FindAncestorOfType<ScrollViewer>();
            if (sv is not null)
                sv.ScrollChanged += OnScrollChanged;
            lastRect = new PixelRect(-1, -1, -1, -1);
            UpdateClip();
        }

        void OnDetached(object? s, VisualTreeAttachmentEventArgs e)
        {
            if (sv is not null)
            {
                sv.ScrollChanged -= OnScrollChanged;
                sv = null;
            }
        }

        void OnScrollChanged(object? s, ScrollChangedEventArgs e) => UpdateClip();

        webView.AttachedToVisualTree += OnAttached;
        webView.DetachedFromVisualTree += OnDetached;
        webView.AdapterCreated += (_, _) => UpdateClip();
        webView.LayoutUpdated += (_, _) => UpdateClip();
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int x1, int y1, int x2, int y2);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int cx, int cy);

    [DllImport("gdi32.dll")]
    private static extern int CombineRgn(IntPtr hrgnDst, IntPtr hrgnSrc1, IntPtr hrgnSrc2, int iMode);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, [MarshalAs(UnmanagedType.Bool)] bool bRedraw);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);
}
