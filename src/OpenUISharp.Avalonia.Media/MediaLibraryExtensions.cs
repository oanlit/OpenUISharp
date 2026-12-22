using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Media;

/// <summary>
/// Extension methods to register native <c>Audio</c>, <c>Video</c>, <c>Waveform</c>, and <c>Spectrum</c>
/// components powered by LibVLCSharp and Skia in an <see cref="AvaloniaOpenUILibrary"/>.
/// </summary>
public static class MediaLibraryExtensions
{
    /// <summary>
    /// Registers <c>Audio</c>, <c>Video</c>, <c>Waveform</c>, and <c>Spectrum</c> components in the library.
    /// </summary>
    public static AvaloniaOpenUILibrary UseMedia(this AvaloniaOpenUILibrary library, MediaOptions? options = null) =>
        library
            .UseMediaAudio(options)
            .UseMediaVideo(options)
            .UseMediaWaveform()
            .UseMediaSpectrum();

    /// <summary>
    /// Registers the <c>Audio</c> component rendered via <see cref="AudioPlayerControl"/>.
    /// </summary>
    public static AvaloniaOpenUILibrary UseMediaAudio(this AvaloniaOpenUILibrary library, MediaOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        var resolvedOptions = options ?? MediaOptions.Default;

        library.Register("Audio",
            "Native audio player card with clickable waveform seek bar, optional poster, play/pause, buffering indicator, volume slider, mute, and playback rate controls.",
            [
                new("src", "string", IsRequired: true),
                new("title", "string"),
                new("subtitle", "string"),
                new("autoplay", "boolean"),
                new("loop", "boolean"),
                new("controls", "boolean"),
                new("poster", "string"),
                new("volume", "number"),
                new("waveform", "boolean"),
                new("playing", "boolean", IsBindable: true)
            ],
            (el, ctx) =>
            {
                static int ResolveVolume(OpenUINode e) =>
                    e.GetProp("volume") is OpenUINumber vn ? Math.Clamp((int)Math.Round(vn.Value), 0, 100) : 100;

                var playingStateName = el.GetBinding("playing")?.StateName;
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
                    Volume = ResolveVolume(el),
                    ShowWaveform = el.GetBool("waveform", true)
                };
                ctrl.PlayingChanged += isPlaying =>
                {
                    if (!string.IsNullOrEmpty(playingStateName))
                        ctx.SetState(playingStateName, OpenUIValue.FromBool(isPlaying));
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    playingStateName = nextEl.GetBinding("playing")?.StateName;
                    ctrl.Source = nextEl.GetString("src") ?? string.Empty;
                    ctrl.Title = nextEl.GetString("title");
                    ctrl.Subtitle = nextEl.GetString("subtitle");
                    ctrl.AutoPlay = nextEl.GetBool("autoplay");
                    ctrl.Loop = nextEl.GetBool("loop");
                    ctrl.ShowControls = nextEl.GetBool("controls", true);
                    ctrl.Poster = nextEl.GetString("poster");
                    ctrl.Volume = ResolveVolume(nextEl);
                    ctrl.ShowWaveform = nextEl.GetBool("waveform", true);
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
            "Native airspace-free video player powered by LibVLCSharp with in-video overlay controls, poster cover, buffering indicator, hover volume bar, subtitle support, and fullscreen.",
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

    /// <summary>
    /// Registers the standalone <c>Waveform</c> component rendered via <see cref="AudioWaveformControl"/>.
    /// </summary>
    public static AvaloniaOpenUILibrary UseMediaWaveform(this AvaloniaOpenUILibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);

        library.Register("Waveform",
            "Native Skia audio waveform visualization with progress highlighting and optional click-to-seek.",
            [
                new("progress", "number"),
                new("samples", "number[]"),
                new("height", "number"),
                new("playing", "boolean"),
                new("interactive", "boolean")
            ],
            (el, ctx) =>
            {
                static double ResolveProgress(OpenUINode e) =>
                    e.GetProp("progress") is OpenUINumber n ? Math.Clamp(n.Value, 0.0, 1.0) : 0.0;

                static double ResolveHeight(OpenUINode e) =>
                    e.GetProp("height") is OpenUINumber n ? Math.Clamp(n.Value, 20.0, 200.0) : 44.0;

                static double[]? ResolveSamples(OpenUINode e) => ExtractNumberList(e.GetProp("samples"));

                var ctrl = new AudioWaveformControl(ctx.Theme)
                {
                    Progress = ResolveProgress(el),
                    Samples = ResolveSamples(el),
                    Height = ResolveHeight(el),
                    IsPlaying = el.GetBool("playing"),
                    IsInteractive = el.GetBool("interactive", true)
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    ctrl.Progress = ResolveProgress(nextEl);
                    ctrl.Samples = ResolveSamples(nextEl);
                    ctrl.Height = ResolveHeight(nextEl);
                    ctrl.IsPlaying = nextEl.GetBool("playing");
                    ctrl.IsInteractive = nextEl.GetBool("interactive", true);
                    return true;
                });
            },
            group: "Media");

        return library;
    }

    /// <summary>
    /// Registers the standalone <c>Spectrum</c> component rendered via <see cref="AudioSpectrumControl"/>.
    /// </summary>
    public static AvaloniaOpenUILibrary UseMediaSpectrum(this AvaloniaOpenUILibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);

        library.Register("Spectrum",
            "Native 60fps Skia audio frequency spectrum visualizer supporting bars, line, and circle modes.",
            [
                new("mode", "\"bars\" | \"line\" | \"circle\""),
                new("playing", "boolean"),
                new("bands", "number[]"),
                new("height", "number"),
                new("showControls", "boolean")
            ],
            (el, ctx) =>
            {
                static double ResolveHeight(OpenUINode e) =>
                    e.GetProp("height") is OpenUINumber n ? Math.Clamp(n.Value, 100.0, 480.0) : 200.0;

                static double[]? ResolveBands(OpenUINode e) => ExtractNumberList(e.GetProp("bands"));

                var ctrl = new AudioSpectrumControl(ctx.Theme)
                {
                    Mode = el.GetString("mode") ?? "bars",
                    IsPlaying = el.GetBool("playing", true),
                    Bands = ResolveBands(el),
                    ViewHeight = ResolveHeight(el),
                    ShowControls = el.GetBool("showControls")
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, _) =>
                {
                    ctrl.Mode = nextEl.GetString("mode") ?? "bars";
                    ctrl.IsPlaying = nextEl.GetBool("playing", true);
                    ctrl.Bands = ResolveBands(nextEl);
                    ctrl.ViewHeight = ResolveHeight(nextEl);
                    ctrl.ShowControls = nextEl.GetBool("showControls");
                    return true;
                });
            },
            group: "Media");

        return library;
    }

    private static double[]? ExtractNumberList(OpenUIValue? val)
    {
        if (val is not OpenUIArray arr || arr.Items.Count == 0)
            return null;

        var list = new double[arr.Items.Count];
        for (var i = 0; i < arr.Items.Count; i++)
            list[i] = arr.Items[i] is OpenUINumber n ? n.Value : 0.0;
        return list;
    }
}
