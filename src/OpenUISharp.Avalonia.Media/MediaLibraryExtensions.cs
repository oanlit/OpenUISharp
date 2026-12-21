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
            "Native audio player card with play/pause, seek bar, mute, and playback rate controls.",
            [
                new("src", "string", IsRequired: true),
                new("title", "string"),
                new("subtitle", "string"),
                new("autoplay", "boolean"),
                new("loop", "boolean"),
                new("controls", "boolean")
            ],
            (el, ctx) =>
            {
                var ctrl = new AudioPlayerControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Source = el.GetString("src") ?? string.Empty,
                    Title = el.GetString("title"),
                    Subtitle = el.GetString("subtitle"),
                    AutoPlay = el.GetBool("autoplay"),
                    Loop = el.GetBool("loop"),
                    ShowControls = el.GetBool("controls", true)
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    ctrl.Source = nextEl.GetString("src") ?? string.Empty;
                    ctrl.Title = nextEl.GetString("title");
                    ctrl.Subtitle = nextEl.GetString("subtitle");
                    ctrl.AutoPlay = nextEl.GetBool("autoplay");
                    ctrl.Loop = nextEl.GetBool("loop");
                    ctrl.ShowControls = nextEl.GetBool("controls", true);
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
            "Native video player powered by LibVLCSharp with transport controls, seek bar, mute, and playback rate.",
            [
                new("src", "string", IsRequired: true),
                new("title", "string"),
                new("autoplay", "boolean"),
                new("loop", "boolean"),
                new("muted", "boolean"),
                new("controls", "boolean"),
                new("height", "number")
            ],
            (el, ctx) =>
            {
                static double ResolveHeight(OpenUINode e) =>
                    e.GetProp("height") is OpenUINumber hn ? Math.Clamp(hn.Value, 120, 720) : double.NaN;

                var ctrl = new VideoPlayerControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Source = el.GetString("src") ?? string.Empty,
                    Title = el.GetString("title"),
                    AutoPlay = el.GetBool("autoplay"),
                    Loop = el.GetBool("loop"),
                    Muted = el.GetBool("muted"),
                    ShowControls = el.GetBool("controls", true),
                    ViewHeight = ResolveHeight(el)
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
                    return true;
                });
            },
            group: "Media");

        return library;
    }
}
