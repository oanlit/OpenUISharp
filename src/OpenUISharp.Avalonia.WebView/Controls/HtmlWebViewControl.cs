using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using OpenUISharp.Abstractions;

namespace OpenUISharp.Avalonia.WebView.Controls;

/// <summary>
/// Renders sandboxed HTML snippets inside a native platform WebView (<see cref="NativeWebView"/>).
/// </summary>
public sealed class HtmlWebViewControl : Border
{
    public static readonly StyledProperty<string> HtmlProperty =
        AvaloniaProperty.Register<HtmlWebViewControl, string>(nameof(Html), string.Empty);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<HtmlWebViewControl, string?>(nameof(Title));

    public static readonly StyledProperty<double> ViewHeightProperty =
        AvaloniaProperty.Register<HtmlWebViewControl, double>(nameof(ViewHeight), double.NaN);

    public static readonly StyledProperty<WebViewOptions?> OptionsProperty =
        AvaloniaProperty.Register<HtmlWebViewControl, WebViewOptions?>(nameof(Options), WebViewOptions.Default);

    private const int MaxPendingInlineDocs = 32;
    private readonly NativeWebView _webView;
    private readonly OpenUIThemeTokens? _explicitTheme;
    private readonly List<string> _pendingInlineDocs = [];
    private bool _adapterReady;
    private int _navigationGeneration;
    private string _pendingDoc = string.Empty;

    static HtmlWebViewControl()
    {
        HtmlProperty.Changed.AddClassHandler<HtmlWebViewControl>((c, _) => c.LoadHtml());
        OptionsProperty.Changed.AddClassHandler<HtmlWebViewControl>((c, _) =>
        {
            c._pendingInlineDocs.Clear();
            c.LoadHtml();
        });
        ViewHeightProperty.Changed.AddClassHandler<HtmlWebViewControl>((c, e) =>
        {
            if (e.NewValue is double h && !double.IsNaN(h))
                c._webView.Height = Math.Clamp(h, 36, 720);
            else
                c._webView.Height = 74.0;
        });
    }

    public HtmlWebViewControl() : this(null)
    {
    }

    internal HtmlWebViewControl(OpenUIThemeTokens? explicitTheme)
    {
        _explicitTheme = explicitTheme;

        _webView = new NativeWebView
        {
            Height = double.IsNaN(ViewHeight) ? 74.0 : Math.Clamp(ViewHeight, 36, 720),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        NativeWebViewScrollClipper.Attach(_webView, cornerRadius: 8.0);
        _webView.NavigationStarted += (_, e) =>
        {
            var opts = Options ?? WebViewOptions.Default;
            if (!ShouldAllowNavigation(e.Request, opts.AllowNavigation))
                e.Cancel = true;
        };
        _webView.NewWindowRequested += (_, e) =>
        {
            var opts = Options ?? WebViewOptions.Default;
            if (!opts.AllowPopups)
                e.Handled = true;
        };
        _webView.AdapterCreated += (_, _) =>
        {
            _adapterReady = true;
            NavigateCurrentHtml();
        };
        _webView.NavigationCompleted += async (_, e) =>
        {
            if (!e.IsSuccess || !double.IsNaN(ViewHeight)) return;

            var gen = _navigationGeneration;
            try
            {
                var raw = await _webView.InvokeScript("Math.ceil(document.body.scrollHeight).toString()");
                if (gen != _navigationGeneration || !double.IsNaN(ViewHeight))
                    return;

                var cleaned = raw?.Trim().Trim('"');
                if (double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var measured) && measured > 0)
                    _webView.Height = Math.Clamp(measured, 36, 520);
            }
            catch
            {
                // Keep fallback height if script evaluation is unavailable on a platform.
            }
        };

        BorderThickness = new Thickness(0);
        ClipToBounds = true;
        Child = _webView;

        ActualThemeVariantChanged += (_, _) =>
        {
            ApplyTheme();
            LoadHtml();
        };
        ApplyTheme();
    }

    public string Html { get => GetValue(HtmlProperty); set => SetValue(HtmlProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public double ViewHeight { get => GetValue(ViewHeightProperty); set => SetValue(ViewHeightProperty, value); }
    public WebViewOptions? Options { get => GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

    private void ApplyTheme()
    {
        var t = _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        Background = new SolidColorBrush(Color.FromArgb(t.Surface.A, t.Surface.R, t.Surface.G, t.Surface.B));
        CornerRadius = new CornerRadius(t.RadiusLg);
    }

    private void LoadHtml()
    {
        var t = _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        var opts = Options ?? WebViewOptions.Default;
        var bg = t.Surface.ToCssHex();
        var fg = t.TextPrimary.ToCssHex();
        var csp = opts.BuildHtmlContentSecurityPolicy();
        var body = Html ?? string.Empty;

        _pendingDoc = new StringBuilder()
            .Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">")
            .Append("<meta http-equiv=\"Content-Security-Policy\" content=\"")
            .Append(csp)
            .Append("\">")
            .Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">")
            .Append("<style>html,body{margin:0;padding:0;background:")
            .Append(bg)
            .Append(";color:")
            .Append(fg)
            .Append(";font-family:Inter,-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;}</style></head><body>")
            .Append(body)
            .Append("</body></html>")
            .ToString();

        NavigateCurrentHtml();
    }

    private void NavigateCurrentHtml()
    {
        if (!_adapterReady || string.IsNullOrEmpty(_pendingDoc)) return;
        _navigationGeneration++;
        EnqueuePendingInlineDoc(_pendingDoc);
        _webView.NavigateToString(_pendingDoc, new Uri("about:blank"));
    }

    internal void EnqueuePendingInlineDoc(string doc)
    {
        if (_pendingInlineDocs.Count >= MaxPendingInlineDocs)
            _pendingInlineDocs.RemoveAt(0);
        _pendingInlineDocs.Add(doc);
    }

    internal bool ShouldAllowNavigation(Uri? req, bool allowNavigation)
    {
        if (req is null)
            return true;

        var matchedPendingInlineDoc = TryConsumePendingInlineDoc(req);
        if (allowNavigation)
            return true;

        if (IsAboutBlankUri(req))
            return true;

        return matchedPendingInlineDoc;
    }

    private bool TryConsumePendingInlineDoc(Uri req)
    {
        // WebView2's NavigateToString initiates an internal data:text/html navigation carrying
        // the exact HTML document. Allow it ONLY when the decoded payload matches a host-queued
        // document in _pendingInlineDocs, consuming that entry and any older superseded entries.
        if (_pendingInlineDocs.Count == 0 || !TryDecodeDataHtml(req, out var decodedHtml))
            return false;

        for (var i = 0; i < _pendingInlineDocs.Count; i++)
        {
            if (string.Equals(_pendingInlineDocs[i], decodedHtml, StringComparison.Ordinal))
            {
                _pendingInlineDocs.RemoveRange(0, i + 1);
                return true;
            }
        }

        return false;
    }

    internal static bool IsAboutBlankUri(Uri uri) =>
        uri.AbsoluteUri.Equals("about:blank", StringComparison.OrdinalIgnoreCase);

    internal static bool IsDataHtmlUri(Uri uri) =>
        uri.Scheme.Equals("data", StringComparison.OrdinalIgnoreCase)
        && uri.AbsoluteUri.StartsWith("data:text/html", StringComparison.OrdinalIgnoreCase);

    internal static bool TryDecodeDataHtml(Uri uri, out string html)
    {
        html = string.Empty;
        if (!IsDataHtmlUri(uri))
            return false;

        var raw = string.IsNullOrEmpty(uri.OriginalString) ? uri.AbsoluteUri : uri.OriginalString;
        var comma = raw.IndexOf(',');
        if (comma < 0)
            return false;

        var header = raw[..comma];
        var payload = raw[(comma + 1)..];
        var isBase64 = header.EndsWith(";base64", StringComparison.OrdinalIgnoreCase)
            || header.Contains(";base64;", StringComparison.OrdinalIgnoreCase);

        try
        {
            if (isBase64)
            {
                var unescaped = payload.Contains('%') ? Uri.UnescapeDataString(payload) : payload;
                html = Encoding.UTF8.GetString(Convert.FromBase64String(unescaped));
            }
            else
            {
                html = Uri.UnescapeDataString(payload);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
