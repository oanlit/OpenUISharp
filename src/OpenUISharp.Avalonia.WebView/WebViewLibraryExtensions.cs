using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.WebView.Controls;

namespace OpenUISharp.Avalonia.WebView;

/// <summary>
/// Extension methods to upgrade <c>HtmlView</c> and <c>YouTube</c> components in an
/// <see cref="AvaloniaOpenUILibrary"/> from lightweight placeholder cards to live native WebView rendering.
/// </summary>
public static class WebViewLibraryExtensions
{
    /// <summary>
    /// Replaces both <c>HtmlView</c> and <c>YouTube</c> renderers with native <c>Avalonia.Controls.WebView</c> controls.
    /// </summary>
    public static AvaloniaOpenUILibrary UseWebView(this AvaloniaOpenUILibrary library) =>
        library.UseWebViewHtmlView().UseWebViewYouTube();

    /// <summary>
    /// Overrides the <c>HtmlView</c> component with <see cref="HtmlWebViewControl"/>.
    /// </summary>
    public static AvaloniaOpenUILibrary UseWebViewHtmlView(this AvaloniaOpenUILibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);

        library.Register("HtmlView",
            "Sandboxed HTML viewer rendered via native WebView.",
            [
                new("html", "string", IsRequired: true),
                new("height", "number"),
                new("title", "string")
            ],
            (el, ctx) =>
            {
                static double ResolveHeight(Lang.Values.OpenUIElement e) =>
                    e.GetProp("height") is Lang.Values.OpenUINumber hn ? Math.Clamp(hn.Value, 36, 520) : double.NaN;

                var ctrl = new HtmlWebViewControl(ctx.Theme)
                {
                    Html = el.GetString("html") ?? string.Empty,
                    Title = el.GetString("title"),
                    ViewHeight = ResolveHeight(el)
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    ctrl.Html = nextEl.GetString("html") ?? string.Empty;
                    ctrl.Title = nextEl.GetString("title");
                    ctrl.ViewHeight = ResolveHeight(nextEl);
                    return true;
                });
            },
            group: "Media");

        return library;
    }

    /// <summary>
    /// Overrides the <c>YouTube</c> component with <see cref="YouTubeWebViewControl"/>.
    /// </summary>
    public static AvaloniaOpenUILibrary UseWebViewYouTube(this AvaloniaOpenUILibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);

        library.Register("YouTube",
            "Embedded YouTube video player rendered via native WebView.",
            [
                new("video", "string", IsRequired: true),
                new("title", "string")
            ],
            (el, ctx) =>
            {
                var ctrl = new YouTubeWebViewControl(ctx.Theme)
                {
                    Video = el.GetString("video") ?? string.Empty,
                    Title = el.GetString("title")
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    ctrl.Video = nextEl.GetString("video") ?? string.Empty;
                    ctrl.Title = nextEl.GetString("title");
                    return true;
                });
            },
            group: "Media");

        return library;
    }
}
