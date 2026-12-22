namespace OpenUISharp.Avalonia.Media;

/// <summary>
/// Pluggable audio/video playback engine abstraction consumed by
/// <see cref="Controls.AudioPlayerControl"/> and <see cref="Controls.VideoPlayerControl"/>.
/// Implement this interface to plug in LibVLC, FFmpeg, Media3/ExoPlayer, AVPlayer, or custom decoders
/// while reusing all Avalonia UI controls, gestures, fullscreen, and OpenUI bindings.
/// </summary>
public interface IMediaPlaybackEngine : IDisposable
{
    /// <summary>Whether the engine is currently playing.</summary>
    bool IsPlaying { get; }

    /// <summary>Whether playback has reached the end of the current media.</summary>
    bool HasEnded { get; }

    /// <summary>Whether the current media exposes selectable subtitle tracks.</summary>
    bool HasSubtitles { get; }

    /// <summary>Raised when playback starts or resumes.</summary>
    event Action? Playing;

    /// <summary>Raised when playback is paused.</summary>
    event Action? Paused;

    /// <summary>Raised when playback stops.</summary>
    event Action? Stopped;

    /// <summary>Raised when playback reaches the end of the stream.</summary>
    event Action? Ended;

    /// <summary>Raised with buffering progress in the range <c>0..100</c>.</summary>
    event Action<float>? Buffering;

    /// <summary>Raised with current playback position in milliseconds.</summary>
    event Action<long>? PositionChanged;

    /// <summary>Raised with total media duration in milliseconds.</summary>
    event Action<long>? DurationChanged;

    /// <summary>Raised when the decoder/player encounters a fatal playback error.</summary>
    event Action<string>? ErrorOccurred;

    /// <summary>Raised when embedded or external subtitle availability changes.</summary>
    event Action<bool>? SubtitleAvailabilityChanged;

    /// <summary>
    /// Raised (typically on a decoder thread) whenever a new BGRA32 video frame of size
    /// <c>(width, height)</c> is ready to be copied via <see cref="TryCopyLatestFrame"/>.
    /// </summary>
    event Action<int, int>? VideoFrameReady;

    /// <summary>
    /// Asynchronously initializes the underlying runtime and loads <paramref name="source"/>.
    /// Returns <c>null</c> on success, or a human-readable error message if the runtime is unavailable.
    /// </summary>
    Task<string?> LoadAsync(Uri source, bool autoPlay, CancellationToken cancellationToken = default);

    /// <summary>Starts or resumes playback.</summary>
    void Play();

    /// <summary>Pauses playback.</summary>
    void Pause();

    /// <summary>Stops playback.</summary>
    void Stop();

    /// <summary>Restarts playback from the beginning of the currently loaded media.</summary>
    void Replay();

    /// <summary>Seeks to <paramref name="positionMs"/> milliseconds.</summary>
    void Seek(long positionMs);

    /// <summary>Sets output volume in the range <c>0..100</c>.</summary>
    void SetVolume(int volume);

    /// <summary>Mutes or unmutes audio output.</summary>
    void SetMuted(bool muted);

    /// <summary>Sets playback speed multiplier (for example <c>1.0f</c>, <c>1.5f</c>, <c>2.0f</c>).</summary>
    void SetRate(float rate);

    /// <summary>Attaches an external subtitle URI and optionally selects it.</summary>
    void AddSubtitle(Uri subtitleUri, bool select);

    /// <summary>Enables or disables subtitle rendering.</summary>
    void SetSubtitleEnabled(bool enabled);

    /// <summary>
    /// Copies the latest decoded BGRA32 video frame into <paramref name="destination"/>
    /// with row stride <paramref name="destinationStride"/> bytes.
    /// Returns <c>false</c> if no matching frame of <paramref name="expectedWidth"/>x<paramref name="expectedHeight"/> is available.
    /// </summary>
    bool TryCopyLatestFrame(IntPtr destination, int destinationStride, int expectedWidth, int expectedHeight);
}

/// <summary>
/// Factory that creates <see cref="IMediaPlaybackEngine"/> instances for audio and video controls.
/// </summary>
public interface IMediaEngineFactory
{
    /// <summary>Creates an engine configured for audio playback.</summary>
    IMediaPlaybackEngine CreateAudioEngine(MediaOptions options);

    /// <summary>Creates an engine configured for video playback (with BGRA32 frame output).</summary>
    IMediaPlaybackEngine CreateVideoEngine(MediaOptions options);
}
