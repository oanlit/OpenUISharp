using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Media;

/// <summary>
/// Extension methods to register native <c>Audio</c> and <c>Video</c> components powered by LibVLCSharp
/// in an <see cref="AvaloniaOpenUILibrary"/>.
/// </summary>
public static class MediaLibraryExtensions
{
    /// <summary>
    /// Registers both <c>Audio</c> and <c>Video</c> components in the library.
    /// </summary>
    public static AvaloniaOpenUILibrary UseMedia(this AvaloniaOpenUILibrary library, MediaOptions? options = null) =>
        library.UseMediaAudio(options).UseMediaVideo(options);

    /// <summary>
    /// Registers the <c>Audio</c> component rendered via <see cref="AudioPlayerControl"/>.
    /// </summary>
    public static AvaloniaOpenUILibrary UseMediaAudio(this AvaloniaOpenUILibrary library, MediaOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        var resolvedOptions = options ?? MediaOptions.Default;

        library.Register("Audio",
            "Native audio player card with optional poster, play/pause, buffering indicator, seek bar, volume slider, mute, and playback rate controls.",
            [
                new("src", "string", IsRequired: true),
                new("title", "string"),
                new("subtitle", "string"),
                new("autoplay", "boolean"),
                new("loop", "boolean"),
                new("controls", "boolean"),
                new("poster", "string"),
                new("volume", "number")
            ],
            (el, ctx) =>
            {
                static int ResolveVolume(OpenUINode e) =>
                    e.GetProp("volume") is OpenUINumber vn ? Math.Clamp((int)Math.Round(vn.Value), 0, 100) : 100;

                var ctrl = new AudioPlayerControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Source = el.GetString("src") ?? string.Empty,
                    Title = el.GetString("title"),
                    Subtitle = el.GetString("subtitle"),
                    AutoPlay = el.GetBool("autoplay"),
                    Loop = el.GetBool("loop"),
                    ShowControls = el.GetBool("controls", true),
                    Poster = el.GetString("poster"),
                    Volume = ResolveVolume(el)
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    ctrl.Source = nextEl.GetString("src") ?? string.Empty;
                    ctrl.Title = nextEl.GetString("title");
                    ctrl.Subtitle = nextEl.GetString("subtitle");
                    ctrl.AutoPlay = nextEl.GetBool("autoplay");
                    ctrl.Loop = nextEl.GetBool("loop");
                    ctrl.ShowControls = nextEl.GetBool("controls", true);
                    ctrl.Poster = nextEl.GetString("poster");
                    ctrl.Volume = ResolveVolume(nextEl);
                    return true;
                });
            },
            group: "Media");

        return library;
    }

    /// <summary>
    /// Registers the <c>Video</c> component rendered via <see cref="VideoPlayerControl"/>.
    /// </summary>
    public static AvaloniaOpenUILibrary UseMediaVideo(this AvaloniaOpenUILibrary library, MediaOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        var resolvedOptions = options ?? MediaOptions.Default;

        library.Register("Video",
            "Native airspace-free video player powered by LibVLCSharp with poster cover, buffering indicator, volume slider, subtitle support, and fullscreen.",
            [
                new("src", "string", IsRequired: true),
                new("title", "string"),
                new("autoplay", "boolean"),
                new("loop", "boolean"),
                new("muted", "boolean"),
                new("controls", "boolean"),
                new("height", "number"),
                new("poster", "string"),
                new("subtitle", "string"),
                new("volume", "number")
            ],
            (el, ctx) =>
            {
                static double ResolveHeight(OpenUINode e) =>
                    e.GetProp("height") is OpenUINumber hn ? Math.Clamp(hn.Value, 120, 720) : double.NaN;

                static int ResolveVolume(OpenUINode e) =>
                    e.GetProp("volume") is OpenUINumber vn ? Math.Clamp((int)Math.Round(vn.Value), 0, 100) : 100;

                var ctrl = new VideoPlayerControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Source = el.GetString("src") ?? string.Empty,
                    Title = el.GetString("title"),
                    AutoPlay = el.GetBool("autoplay"),
                    Loop = el.GetBool("loop"),
                    Muted = el.GetBool("muted"),
                    ShowControls = el.GetBool("controls", true),
                    ViewHeight = ResolveHeight(el),
                    Poster = el.GetString("poster"),
                    Subtitle = el.GetString("subtitle"),
                    Volume = ResolveVolume(el)
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    ctrl.Source = nextEl.GetString("src") ?? string.Empty;
                    ctrl.Title = nextEl.GetString("title");
                    ctrl.AutoPlay = nextEl.GetBool("autoplay");
                    ctrl.Loop = nextEl.GetBool("loop");
                    ctrl.Muted = nextEl.GetBool("muted");
                    ctrl.ShowControls = nextEl.GetBool("controls", true);
                    ctrl.ViewHeight = ResolveHeight(nextEl);
                    ctrl.Poster = nextEl.GetString("poster");
                    ctrl.Subtitle = nextEl.GetString("subtitle");
                    ctrl.Volume = ResolveVolume(nextEl);
                    return true;
                });
            },
            group: "Media");

        return library;
    }
}
