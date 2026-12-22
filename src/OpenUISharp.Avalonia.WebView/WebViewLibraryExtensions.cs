using Avalonia.Controls;
using OpenUISharp.Avalonia.WebView.Controls;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.WebView;

/// <summary>
/// Extension methods to upgrade <c>HtmlView</c> and <c>YouTube</c> components in any Avalonia
/// <see cref="IOpenUIComponentRegistry{TView}"/> from lightweight placeholder cards to live native WebView rendering.
/// </summary>
public static class WebViewLibraryExtensions
{
    /// <summary>
    /// Replaces both <c>HtmlView</c> and <c>YouTube</c> renderers with native <c>Avalonia.Controls.WebView</c> controls.
    /// </summary>
    public static TRegistry UseWebView<TRegistry>(this TRegistry registry, WebViewOptions? options = null)
        where TRegistry : IOpenUIComponentRegistry<Control> =>
        registry.UseWebViewHtmlView(options).UseWebViewYouTube(options);

    /// <summary>
    /// Overrides the <c>HtmlView</c> component with <see cref="HtmlWebViewControl"/>.
    /// </summary>
    public static TRegistry UseWebViewHtmlView<TRegistry>(this TRegistry registry, WebViewOptions? options = null)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);
        var resolvedOptions = options ?? WebViewOptions.Default;

        registry.Register(
            new OpenUIComponentDescriptor(
                "HtmlView",
                "Sandboxed HTML viewer rendered via native WebView.",
                [
                    new("html", "string") { IsRequired = true },
                    new("height", "number"),
                    new("title", "string")
                ])
            { Group = "Media" },
            (props, ctx) =>
            {
                static double ResolveHeight(IOpenUIProps p) =>
                    p.GetDouble("height") is double h ? Math.Clamp(h, 36, 720) : double.NaN;

                var ctrl = new HtmlWebViewControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Html = props.GetString("html") ?? string.Empty,
                    Title = props.GetString("title"),
                    ViewHeight = ResolveHeight(props)
                };

                return ctx.WithPatcher(ctrl, (nextProps, _) =>
                {
                    ctrl.Html = nextProps.GetString("html") ?? string.Empty;
                    ctrl.Title = nextProps.GetString("title");
                    ctrl.ViewHeight = ResolveHeight(nextProps);
                    return true;
                });
            });

        return registry;
    }

    /// <summary>
    /// Overrides the <c>YouTube</c> component with <see cref="YouTubeWebViewControl"/>.
    /// </summary>
    public static TRegistry UseWebViewYouTube<TRegistry>(this TRegistry registry, WebViewOptions? options = null)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);
        var resolvedOptions = options ?? WebViewOptions.Default;

        registry.Register(
            new OpenUIComponentDescriptor(
                "YouTube",
                "Embedded YouTube video player rendered via native WebView.",
                [
                    new("video", "string") { IsRequired = true },
                    new("title", "string")
                ])
            { Group = "Media" },
            (props, ctx) =>
            {
                var ctrl = new YouTubeWebViewControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Video = props.GetString("video") ?? string.Empty,
                    Title = props.GetString("title")
                };

                return ctx.WithPatcher(ctrl, (nextProps, _) =>
                {
                    ctrl.Video = nextProps.GetString("video") ?? string.Empty;
                    ctrl.Title = nextProps.GetString("title");
                    return true;
                });
            });

        return registry;
    }
}
