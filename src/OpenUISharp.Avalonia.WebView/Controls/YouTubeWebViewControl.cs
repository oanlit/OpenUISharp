using System.Net;
using System.Net.Sockets;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.WebView.Controls;

/// <summary>
/// Renders a YouTube video using the official embed URL inside <see cref="NativeWebView"/>
/// via a lightweight loopback HTTP origin so YouTube's Referer check succeeds across platforms.
/// </summary>
public sealed class YouTubeWebViewControl : Border
{
    public static readonly StyledProperty<string> VideoProperty =
        AvaloniaProperty.Register<YouTubeWebViewControl, string>(nameof(Video), string.Empty);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<YouTubeWebViewControl, string?>(nameof(Title));

    public static readonly StyledProperty<double> ViewHeightProperty =
        AvaloniaProperty.Register<YouTubeWebViewControl, double>(nameof(ViewHeight), double.NaN);

    private readonly NativeWebView _webView;
    private readonly OpenUIThemeTokens? _explicitTheme;

    static YouTubeWebViewControl()
    {
        VideoProperty.Changed.AddClassHandler<YouTubeWebViewControl>((c, _) => c.LoadVideo());
        ViewHeightProperty.Changed.AddClassHandler<YouTubeWebViewControl>((c, _) => c.UpdateAspectHeight(c.Bounds.Width));
    }

    public YouTubeWebViewControl() : this(null)
    {
    }

    internal YouTubeWebViewControl(OpenUIThemeTokens? explicitTheme)
    {
        _explicitTheme = explicitTheme;

        _webView = new NativeWebView
        {
            Height = 160.0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        NativeWebViewScrollClipper.Attach(_webView, cornerRadius: 8.0);

        BorderThickness = new Thickness(0);
        ClipToBounds = true;
        Child = _webView;

        SizeChanged += (_, e) => UpdateAspectHeight(e.NewSize.Width);
        ActualThemeVariantChanged += (_, _) => ApplyTheme();
        ApplyTheme();
    }

    private void UpdateAspectHeight(double width)
    {
        if (!double.IsNaN(ViewHeight))
        {
            _webView.Height = Math.Clamp(ViewHeight, 100, 640);
            return;
        }
        if (width > 40)
            _webView.Height = Math.Clamp(Math.Round(width * 9.0 / 16.0), 100, 640);
    }

    public string Video { get => GetValue(VideoProperty); set => SetValue(VideoProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public double ViewHeight { get => GetValue(ViewHeightProperty); set => SetValue(ViewHeightProperty, value); }

    /// <summary>Extracts a YouTube video ID from a raw ID or watch/share/embed URL.</summary>
    public static string? ExtractVideoId(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var s = raw.Trim();
        if (!s.Contains('/') && !s.Contains('?') && !s.Contains('&'))
            return s;

        if (!Uri.TryCreate(s, UriKind.Absolute, out var uri))
            return s;

        var host = uri.Host.ToLowerInvariant();
        if (host.EndsWith("youtu.be", StringComparison.Ordinal))
        {
            var seg = uri.AbsolutePath.Trim('/');
            return string.IsNullOrWhiteSpace(seg) ? null : seg.Split('/')[0];
        }

        if (host.Contains("youtube.com", StringComparison.Ordinal))
        {
            var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in query)
            {
                if (part.StartsWith("v=", StringComparison.OrdinalIgnoreCase))
                {
                    var v = Uri.UnescapeDataString(part[2..]);
                    if (!string.IsNullOrWhiteSpace(v)) return v;
                }
            }

            var pathSegs = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (pathSegs.Length >= 2 && pathSegs[0] is "embed" or "shorts" or "live")
                return pathSegs[1];
        }

        return null;
    }

    private void ApplyTheme()
    {
        var t = _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        Background = new SolidColorBrush(Color.FromArgb(t.Surface.A, t.Surface.R, t.Surface.G, t.Surface.B));
        CornerRadius = new CornerRadius(t.RadiusLg);
    }

    private void LoadVideo()
    {
        var raw = (Video ?? string.Empty).Trim();
        var id = ExtractVideoId(raw);
        if (!string.IsNullOrWhiteSpace(id))
        {
            var port = LoopbackEmbedServer.EnsureStarted();
            _webView.Source = new Uri($"http://127.0.0.1:{port}/embed?v={Uri.EscapeDataString(id)}");
        }
        else if (Uri.TryCreate(raw, UriKind.Absolute, out var fallback))
        {
            _webView.Source = fallback;
        }
    }

    private static class LoopbackEmbedServer
    {
        private static readonly object Gate = new();
        private static int _port;

        public static int EnsureStarted()
        {
            if (_port != 0) return _port;
            lock (Gate)
            {
                if (_port != 0) return _port;
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                _port = ((IPEndPoint)listener.LocalEndpoint).Port;
                var thread = new Thread(() => ServeLoop(listener))
                {
                    IsBackground = true,
                    Name = "OpenUISharp.YouTubeEmbedHost"
                };
                thread.Start();
                return _port;
            }
        }

        private static void ServeLoop(TcpListener listener)
        {
            while (true)
            {
                try
                {
                    using var client = listener.AcceptTcpClient();
                    using var stream = client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                    var requestLine = reader.ReadLine() ?? string.Empty;
                    while (!string.IsNullOrEmpty(reader.ReadLine())) { }

                    var id = ParseVideoIdFromRequest(requestLine);
                    var embedUrl = $"https://www.youtube.com/embed/{Uri.EscapeDataString(id)}?rel=0&playsinline=1";
                    var body = $$"""
                        <!DOCTYPE html>
                        <html>
                        <head>
                          <meta charset="utf-8">
                          <meta name="viewport" content="width=device-width,initial-scale=1">
                          <style>html,body{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#000;}iframe{border:0;width:100%;height:100%;display:block;}</style>
                        </head>
                        <body>
                          <iframe src="{{embedUrl}}" referrerpolicy="strict-origin-when-cross-origin" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" allowfullscreen></iframe>
                        </body>
                        </html>
                        """;
                    var bodyBytes = Encoding.UTF8.GetBytes(body);
                    var header =
                        "HTTP/1.1 200 OK\r\n" +
                        "Content-Type: text/html; charset=utf-8\r\n" +
                        $"Content-Length: {bodyBytes.Length}\r\n" +
                        "Connection: close\r\n\r\n";
                    var headerBytes = Encoding.ASCII.GetBytes(header);
                    stream.Write(headerBytes, 0, headerBytes.Length);
                    stream.Write(bodyBytes, 0, bodyBytes.Length);
                }
                catch
                {
                    // Ignore transient socket disconnects from WebView2.
                }
            }
        }

        private static string ParseVideoIdFromRequest(string requestLine)
        {
            var parts = requestLine.Split(' ');
            if (parts.Length < 2) return string.Empty;
            var path = parts[1];
            var qIdx = path.IndexOf("v=", StringComparison.OrdinalIgnoreCase);
            if (qIdx < 0) return string.Empty;
            var raw = path[(qIdx + 2)..];
            var amp = raw.IndexOf('&');
            if (amp >= 0) raw = raw[..amp];
            return Uri.UnescapeDataString(raw);
        }
    }
}
