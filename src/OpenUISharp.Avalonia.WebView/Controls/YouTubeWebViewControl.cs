using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using OpenUISharp.Abstractions;

namespace OpenUISharp.Avalonia.WebView.Controls;

/// <summary>
/// Renders a YouTube video using the official embed URL inside <see cref="NativeWebView"/>
/// via a lightweight loopback HTTP origin so YouTube's Referer check succeeds across platforms.
/// </summary>
public sealed partial class YouTubeWebViewControl : Border
{
    public static readonly StyledProperty<string> VideoProperty =
        AvaloniaProperty.Register<YouTubeWebViewControl, string>(nameof(Video), string.Empty);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<YouTubeWebViewControl, string?>(nameof(Title));

    public static readonly StyledProperty<double> ViewHeightProperty =
        AvaloniaProperty.Register<YouTubeWebViewControl, double>(nameof(ViewHeight), double.NaN);

    public static readonly StyledProperty<WebViewOptions?> OptionsProperty =
        AvaloniaProperty.Register<YouTubeWebViewControl, WebViewOptions?>(nameof(Options), WebViewOptions.Default);

    [GeneratedRegex("^[A-Za-z0-9_-]{11}$", RegexOptions.CultureInvariant)]
    private static partial Regex VideoIdRegex();

    private readonly NativeWebView _webView;
    private readonly TextBlock _errorText;
    private readonly Border _errorOverlay;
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
        _webView.NavigationStarted += (_, e) =>
        {
            var opts = Options ?? WebViewOptions.Default;
            if (opts.AllowNavigation)
                return;

            var req = e.Request;
            if (req is not null && !IsAllowedYouTubeNavigation(req, LoopbackEmbedServer.Port))
                e.Cancel = true;
        };
        _webView.NewWindowRequested += (_, e) =>
        {
            var opts = Options ?? WebViewOptions.Default;
            if (!opts.AllowPopups)
                e.Handled = true;
        };

        _errorText = new TextBlock
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _errorOverlay = new Border
        {
            Padding = new Thickness(16),
            IsVisible = false,
            Child = _errorText
        };

        var rootGrid = new Grid();
        rootGrid.Children.Add(_webView);
        rootGrid.Children.Add(_errorOverlay);

        BorderThickness = new Thickness(0);
        ClipToBounds = true;
        Child = rootGrid;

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
    public WebViewOptions? Options { get => GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

    /// <summary>Extracts and validates an 11-character YouTube video ID from a raw ID or official YouTube URL.</summary>
    public static string? ExtractVideoId(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var s = raw.Trim();
        if (VideoIdRegex().IsMatch(s))
            return s;

        if (!Uri.TryCreate(s, UriKind.Absolute, out var uri))
            return null;

        if (!uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) &&
            !uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase))
            return null;

        var host = uri.Host.TrimEnd('.').ToLowerInvariant();
        if (host == "youtu.be")
        {
            var seg = uri.AbsolutePath.Trim('/').Split('/')[0];
            return VideoIdRegex().IsMatch(seg) ? seg : null;
        }

        if (host == "youtube.com" || host.EndsWith(".youtube.com", StringComparison.Ordinal) ||
            host == "youtube-nocookie.com" || host.EndsWith(".youtube-nocookie.com", StringComparison.Ordinal))
        {
            var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in query)
            {
                if (part.StartsWith("v=", StringComparison.OrdinalIgnoreCase))
                {
                    var v = Uri.UnescapeDataString(part[2..]);
                    if (VideoIdRegex().IsMatch(v)) return v;
                }
            }

            var pathSegs = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (pathSegs.Length >= 2 && pathSegs[0] is "embed" or "shorts" or "live" && VideoIdRegex().IsMatch(pathSegs[1]))
                return pathSegs[1];
        }

        return null;
    }

    private static bool IsAllowedYouTubeNavigation(Uri uri, int loopbackPort)
    {
        if (uri.Scheme.Equals("about", StringComparison.OrdinalIgnoreCase))
            return true;

        if (loopbackPort > 0 &&
            uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) &&
            uri.Host.Equals("127.0.0.1", StringComparison.Ordinal) &&
            uri.Port == loopbackPort)
            return true;

        return uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) &&
               WebViewOptions.IsOfficialYouTubeHost(uri.Host);
    }

    private void ApplyTheme()
    {
        var t = _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        Background = new SolidColorBrush(Color.FromArgb(t.Surface.A, t.Surface.R, t.Surface.G, t.Surface.B));
        CornerRadius = new CornerRadius(t.RadiusLg);
        _errorText.Foreground = new SolidColorBrush(Color.FromArgb(t.TextSecondary.A, t.TextSecondary.R, t.TextSecondary.G, t.TextSecondary.B));
    }

    private void LoadVideo()
    {
        var raw = (Video ?? string.Empty).Trim();
        var id = ExtractVideoId(raw);
        if (!string.IsNullOrWhiteSpace(id))
        {
            _errorOverlay.IsVisible = false;
            _webView.IsVisible = true;
            var port = LoopbackEmbedServer.EnsureStarted();
            _webView.Source = new Uri($"http://127.0.0.1:{port}/embed?v={Uri.EscapeDataString(id)}");
        }
        else
        {
            _webView.IsVisible = false;
            _errorText.Text = string.IsNullOrWhiteSpace(raw)
                ? "No YouTube video specified."
                : "Invalid or unsupported YouTube video URL.";
            _errorOverlay.IsVisible = true;
        }
    }

    private static class LoopbackEmbedServer
    {
        private const int MaxRequestBytes = 4096;
        private const int SocketTimeoutMs = 2000;
        private const int MaxConcurrentConnections = 16;
        private static readonly object Gate = new();
        private static readonly SemaphoreSlim ConnectionSlots = new(MaxConcurrentConnections, MaxConcurrentConnections);
        private static volatile int _port;

        public static int Port => _port;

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
                    var client = listener.AcceptTcpClient();
                    if (!ConnectionSlots.Wait(0))
                    {
                        client.Dispose();
                        continue;
                    }
                    ThreadPool.QueueUserWorkItem(HandleClient, client);
                }
                catch
                {
                    // Ignore transient listener errors.
                }
            }
        }

        private static void HandleClient(object? state)
        {
            using var client = (TcpClient)state!;
            try
            {
                client.ReceiveTimeout = SocketTimeoutMs;
                client.SendTimeout = SocketTimeoutMs;
                using var stream = client.GetStream();

                var requestLine = ReadBoundedRequestLine(client, stream);
                var id = ParseVideoIdFromRequest(requestLine);
                if (!VideoIdRegex().IsMatch(id))
                {
                    var bad = Encoding.ASCII.GetBytes("HTTP/1.1 400 Bad Request\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    stream.Write(bad, 0, bad.Length);
                    return;
                }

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
                // Ignore transient socket disconnects or timeouts from WebView2 preconnects.
            }
            finally
            {
                ConnectionSlots.Release();
            }
        }

        private static string ReadBoundedRequestLine(TcpClient client, NetworkStream stream)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var buf = new byte[MaxRequestBytes];
            var total = 0;
            while (total < MaxRequestBytes)
            {
                var remainingMs = SocketTimeoutMs - (int)sw.ElapsedMilliseconds;
                if (remainingMs <= 0)
                    throw new TimeoutException("Loopback embed request exceeded total read deadline.");

                client.ReceiveTimeout = remainingMs;
                var read = stream.Read(buf, total, MaxRequestBytes - total);
                if (read <= 0) break;
                total += read;
                // Stop once end-of-headers or first line newline is present.
                for (var i = 0; i < total; i++)
                {
                    if (buf[i] == (byte)'\n')
                    {
                        var len = i > 0 && buf[i - 1] == (byte)'\r' ? i - 1 : i;
                        return Encoding.ASCII.GetString(buf, 0, len);
                    }
                }
            }
            return Encoding.ASCII.GetString(buf, 0, total);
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
