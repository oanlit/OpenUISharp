namespace OpenUISharp.Avalonia.Media;

/// <summary>
/// Requested screen orientation for mobile fullscreen playback.
/// </summary>
public enum MediaScreenOrientation
{
    /// <summary>Restore the host application's default orientation policy.</summary>
    Unspecified = 0,
    /// <summary>Prefer portrait orientation (e.g., vertical 9:16 video).</summary>
    Portrait = 1,
    /// <summary>Prefer landscape orientation (e.g., horizontal 16:9 video).</summary>
    Landscape = 2
}

/// <summary>
/// Platform-agnostic host hooks and default engine registration for <see cref="OpenUISharp.Avalonia.Media"/>.
/// </summary>
public static class MediaPlatform
{
    /// <summary>
    /// Optional default <see cref="IMediaEngineFactory"/> used when <see cref="MediaOptions.EngineFactory"/> is not set.
    /// Backend packages (such as <c>OpenUISharp.Avalonia.Media.LibVLC</c> or a future FFmpeg backend)
    /// register themselves here automatically when enabled.
    /// </summary>
    public static IMediaEngineFactory? DefaultEngineFactory { get; set; }

    /// <summary>
    /// Optional platform hook invoked by <see cref="Controls.VideoPlayerControl"/> when entering/exiting
    /// mobile fullscreen or manually toggling orientation. On Android, wire this to <c>Activity.RequestedOrientation</c>.
    /// </summary>
    public static Action<MediaScreenOrientation>? SetScreenOrientation { get; set; }

    /// <summary>
    /// Optional platform hook invoked by <see cref="Controls.VideoPlayerControl"/> when entering (<c>true</c>)
    /// or exiting (<c>false</c>) mobile fullscreen so the host can hide/show system status and navigation bars.
    /// </summary>
    public static Action<bool>? SetFullscreenSystemUi { get; set; }
}
