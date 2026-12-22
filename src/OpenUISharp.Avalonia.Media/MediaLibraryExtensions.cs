using Avalonia.Controls;
using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.Media;

/// <summary>
/// Extension methods to register native <c>Audio</c>, <c>Video</c>, <c>Waveform</c>, and <c>Spectrum</c>
/// components in any Avalonia <see cref="IOpenUIComponentRegistry{TView}"/>.
/// </summary>
public static class MediaLibraryExtensions
{
    /// <summary>
    /// Registers <c>Audio</c>, <c>Video</c>, <c>Waveform</c>, and <c>Spectrum</c> components in the registry.
    /// </summary>
    public static TRegistry UseMedia<TRegistry>(this TRegistry registry, MediaOptions? options = null)
        where TRegistry : IOpenUIComponentRegistry<Control> =>
        registry
            .UseMediaAudio(options)
            .UseMediaVideo(options)
            .UseMediaWaveform()
            .UseMediaSpectrum();

    /// <summary>
    /// Registers the <c>Audio</c> component rendered via <see cref="AudioPlayerControl"/>.
    /// </summary>
    public static TRegistry UseMediaAudio<TRegistry>(this TRegistry registry, MediaOptions? options = null)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);
        var resolvedOptions = options ?? MediaOptions.Default;

        registry.Register(
            new OpenUIComponentDescriptor(
                "Audio",
                "Native audio player card with clickable waveform seek bar, optional poster, play/pause, buffering indicator, volume slider, mute, and playback rate controls.",
                [
                    new("src", "string") { IsRequired = true },
                    new("title", "string"),
                    new("subtitle", "string"),
                    new("autoplay", "boolean"),
                    new("loop", "boolean"),
                    new("controls", "boolean"),
                    new("poster", "string"),
                    new("volume", "number"),
                    new("waveform", "boolean"),
                    new("playing", "boolean") { IsBindable = true }
                ])
            { Group = "Media" },
            (props, ctx) =>
            {
                static int ResolveVolume(IOpenUIProps p) =>
                    p.GetDouble("volume") is double v ? Math.Clamp((int)Math.Round(v), 0, 100) : 100;

                var playingStateName = props.GetBoundStateName("playing");
                var lastPropVolume = ResolveVolume(props);
                var ctrl = new AudioPlayerControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Title = props.GetString("title"),
                    Subtitle = props.GetString("subtitle"),
                    AutoPlay = props.GetBool("autoplay"),
                    Loop = props.GetBool("loop"),
                    ShowControls = props.GetBool("controls", true),
                    Poster = props.GetString("poster"),
                    Volume = lastPropVolume,
                    ShowWaveform = props.GetBool("waveform", true),
                    Source = props.GetString("src") ?? string.Empty
                };
                var activeCtx = ctx;
                ctrl.PlayingChanged += isPlaying =>
                {
                    if (!string.IsNullOrEmpty(playingStateName))
                        activeCtx.SetState(playingStateName, isPlaying);
                };

                return ctx.WithPatcher(ctrl, (nextProps, nextCtx) =>
                {
                    activeCtx = nextCtx;
                    playingStateName = nextProps.GetBoundStateName("playing");
                    ctrl.Title = nextProps.GetString("title");
                    ctrl.Subtitle = nextProps.GetString("subtitle");
                    ctrl.AutoPlay = nextProps.GetBool("autoplay");
                    ctrl.Loop = nextProps.GetBool("loop");
                    ctrl.ShowControls = nextProps.GetBool("controls", true);
                    ctrl.Poster = nextProps.GetString("poster");
                    var nextPropVolume = ResolveVolume(nextProps);
                    if (nextPropVolume != lastPropVolume)
                    {
                        lastPropVolume = nextPropVolume;
                        ctrl.Volume = nextPropVolume;
                    }
                    ctrl.ShowWaveform = nextProps.GetBool("waveform", true);
                    ctrl.Source = nextProps.GetString("src") ?? string.Empty;
                    return true;
                });
            });

        return registry;
    }

    /// <summary>
    /// Registers the <c>Video</c> component rendered via <see cref="VideoPlayerControl"/>.
    /// </summary>
    public static TRegistry UseMediaVideo<TRegistry>(this TRegistry registry, MediaOptions? options = null)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);
        var resolvedOptions = options ?? MediaOptions.Default;

        registry.Register(
            new OpenUIComponentDescriptor(
                "Video",
                "Native airspace-free video player with in-video overlay controls, poster cover, buffering indicator, hover volume bar, subtitle support, and fullscreen.",
                [
                    new("src", "string") { IsRequired = true },
                    new("title", "string"),
                    new("autoplay", "boolean"),
                    new("loop", "boolean"),
                    new("muted", "boolean"),
                    new("controls", "boolean"),
                    new("height", "number"),
                    new("poster", "string"),
                    new("subtitle", "string"),
                    new("volume", "number")
                ])
            { Group = "Media" },
            (props, ctx) =>
            {
                static double ResolveHeight(IOpenUIProps p) =>
                    p.GetDouble("height") is double h ? Math.Clamp(h, 120, 720) : double.NaN;

                static int ResolveVolume(IOpenUIProps p) =>
                    p.GetDouble("volume") is double v ? Math.Clamp((int)Math.Round(v), 0, 100) : 100;

                var lastPropVolume = ResolveVolume(props);
                var ctrl = new VideoPlayerControl(ctx.Theme)
                {
                    Options = resolvedOptions,
                    Title = props.GetString("title"),
                    AutoPlay = props.GetBool("autoplay"),
                    Loop = props.GetBool("loop"),
                    Muted = props.GetBool("muted"),
                    ShowControls = props.GetBool("controls", true),
                    ViewHeight = ResolveHeight(props),
                    Poster = props.GetString("poster"),
                    Subtitle = props.GetString("subtitle"),
                    Volume = lastPropVolume,
                    Source = props.GetString("src") ?? string.Empty
                };

                return ctx.WithPatcher(ctrl, (nextProps, _) =>
                {
                    ctrl.Title = nextProps.GetString("title");
                    ctrl.AutoPlay = nextProps.GetBool("autoplay");
                    ctrl.Loop = nextProps.GetBool("loop");
                    ctrl.Muted = nextProps.GetBool("muted");
                    ctrl.ShowControls = nextProps.GetBool("controls", true);
                    ctrl.ViewHeight = ResolveHeight(nextProps);
                    ctrl.Poster = nextProps.GetString("poster");
                    var nextPropVolume = ResolveVolume(nextProps);
                    if (nextPropVolume != lastPropVolume)
                    {
                        lastPropVolume = nextPropVolume;
                        ctrl.Volume = nextPropVolume;
                    }
                    ctrl.SetSubtitleAndSource(nextProps.GetString("subtitle"), nextProps.GetString("src") ?? string.Empty);
                    return true;
                });
            });

        return registry;
    }

    /// <summary>
    /// Registers the standalone <c>Waveform</c> component rendered via <see cref="AudioWaveformControl"/>.
    /// </summary>
    public static TRegistry UseMediaWaveform<TRegistry>(this TRegistry registry)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);

        registry.Register(
            new OpenUIComponentDescriptor(
                "Waveform",
                "Native Skia audio waveform visualization with progress highlighting and optional click-to-seek.",
                [
                    new("progress", "number"),
                    new("samples", "number[]"),
                    new("height", "number"),
                    new("playing", "boolean"),
                    new("interactive", "boolean")
                ])
            { Group = "Media" },
            (props, ctx) =>
            {
                static double ResolveProgress(IOpenUIProps p) =>
                    p.GetDouble("progress") is double d ? Math.Clamp(d, 0.0, 1.0) : 0.0;

                static double ResolveHeight(IOpenUIProps p) =>
                    p.GetDouble("height") is double h ? Math.Clamp(h, 20.0, 200.0) : 44.0;

                static double[]? ResolveSamples(IOpenUIProps p) => ExtractNumberList(p.GetList("samples"));

                var ctrl = new AudioWaveformControl(ctx.Theme)
                {
                    Progress = ResolveProgress(props),
                    Samples = ResolveSamples(props),
                    Height = ResolveHeight(props),
                    IsPlaying = props.GetBool("playing"),
                    IsInteractive = props.GetBool("interactive", true)
                };

                return ctx.WithPatcher(ctrl, (nextProps, _) =>
                {
                    ctrl.Progress = ResolveProgress(nextProps);
                    ctrl.Samples = ResolveSamples(nextProps);
                    ctrl.Height = ResolveHeight(nextProps);
                    ctrl.IsPlaying = nextProps.GetBool("playing");
                    ctrl.IsInteractive = nextProps.GetBool("interactive", true);
                    return true;
                });
            });

        return registry;
    }

    /// <summary>
    /// Registers the standalone <c>Spectrum</c> component rendered via <see cref="AudioSpectrumControl"/>.
    /// </summary>
    public static TRegistry UseMediaSpectrum<TRegistry>(this TRegistry registry)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);

        registry.Register(
            new OpenUIComponentDescriptor(
                "Spectrum",
                "Native 60fps Skia audio frequency spectrum visualizer supporting bars, line, and circle modes.",
                [
                    new("mode", "\"bars\" | \"line\" | \"circle\""),
                    new("playing", "boolean"),
                    new("bands", "number[]"),
                    new("height", "number"),
                    new("showControls", "boolean")
                ])
            { Group = "Media" },
            (props, ctx) =>
            {
                static double ResolveHeight(IOpenUIProps p) =>
                    p.GetDouble("height") is double h ? Math.Clamp(h, 100.0, 480.0) : 200.0;

                static double[]? ResolveBands(IOpenUIProps p) => ExtractNumberList(p.GetList("bands"));

                var lastPropMode = props.GetString("mode") ?? "bars";
                var lastPropPlaying = props.GetBool("playing", true);
                var ctrl = new AudioSpectrumControl(ctx.Theme)
                {
                    Mode = lastPropMode,
                    IsPlaying = lastPropPlaying,
                    Bands = ResolveBands(props),
                    ViewHeight = ResolveHeight(props),
                    ShowControls = props.GetBool("showControls")
                };

                return ctx.WithPatcher(ctrl, (nextProps, _) =>
                {
                    var nextMode = nextProps.GetString("mode") ?? "bars";
                    if (!string.Equals(nextMode, lastPropMode, StringComparison.Ordinal))
                    {
                        lastPropMode = nextMode;
                        ctrl.Mode = nextMode;
                    }
                    var nextPlaying = nextProps.GetBool("playing", true);
                    if (nextPlaying != lastPropPlaying)
                    {
                        lastPropPlaying = nextPlaying;
                        ctrl.IsPlaying = nextPlaying;
                    }
                    ctrl.Bands = ResolveBands(nextProps);
                    ctrl.ViewHeight = ResolveHeight(nextProps);
                    ctrl.ShowControls = nextProps.GetBool("showControls");
                    return true;
                });
            });

        return registry;
    }

    private static double[]? ExtractNumberList(IReadOnlyList<object?>? items)
    {
        if (items is null || items.Count == 0)
            return null;

        var list = new double[items.Count];
        for (var i = 0; i < items.Count; i++)
            list[i] = items[i] is double d ? d : items[i] is int iv ? iv : items[i] is float f ? f : 0.0;
        return list;
    }
}
