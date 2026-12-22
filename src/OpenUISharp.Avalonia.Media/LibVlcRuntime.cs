using LibVLCSharp.Shared;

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
/// Thread-safe lazy initializer for the shared <see cref="LibVLC"/> runtime instance.
/// Initialization runs asynchronously off the UI thread so loading native VLC plugins never freezes Avalonia.
/// </summary>
public static class LibVlcRuntime
{
    private static readonly Lock Sync = new();
    private static Task<(LibVLC? Instance, string? Error)>? _initTask;
    private static volatile bool _coreInitialized;

    /// <summary>
    /// Optional explicit native library directory passed to <c>Core.Initialize(path)</c>
    /// (for example <c>ApplicationInfo.NativeLibraryDir</c> on Android).
    /// </summary>
    public static string? NativeLibraryDirectory { get; set; }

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

    /// <summary>
    /// Eagerly runs <c>Core.Initialize</c> on the calling thread and marks core initialization complete.
    /// Call this from <c>MainActivity.OnCreate</c> on Android so native libraries are loaded under the
    /// APK's class-loader namespace (<c>clns</c>) rather than a background thread's system namespace.
    /// </summary>
    public static void PreInitializeCore(string? nativeLibraryDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(nativeLibraryDirectory))
            NativeLibraryDirectory = nativeLibraryDirectory;

        lock (Sync)
        {
            if (_coreInitialized)
                return;

            Core.Initialize(NativeLibraryDirectory);
            _coreInitialized = true;
        }
    }

    /// <summary>
    /// Asynchronously initializes (on a background thread) and returns the shared <see cref="LibVLC"/> instance.
    /// Never blocks the caller's UI thread and fails gracefully if native LibVLC binaries are absent.
    /// </summary>
    public static Task<(LibVLC? Instance, string? Error)> GetAsync(string[]? extraOptions = null)
    {
        lock (Sync)
        {
            _initTask ??= Task.Run(() => InitializeCore(extraOptions));
            return _initTask;
        }
    }

    /// <summary>
    /// Synchronously returns the shared <see cref="LibVLC"/> instance if already initialized, or initializes it on the calling thread.
    /// Prefer <see cref="GetAsync"/> from UI threads.
    /// </summary>
    public static LibVLC? TryGet(out string? error, string[]? extraOptions = null)
    {
        var (instance, err) = GetAsync(extraOptions).GetAwaiter().GetResult();
        error = err;
        return instance;
    }

    private static (LibVLC? Instance, string? Error) InitializeCore(string[]? extraOptions)
    {
        try
        {
            if (!_coreInitialized)
            {
                Core.Initialize(NativeLibraryDirectory);
                _coreInitialized = true;
            }
            var args = extraOptions is { Length: > 0 }
                ? extraOptions
                : ["--no-video-title-show", "--quiet"];
            return (new LibVLC(args), null);
        }
        catch (Exception ex)
        {
            var err = $"LibVLC native runtime unavailable: {ex.Message} " +
                      "(Install VideoLAN.LibVLC.Windows on Windows, or native libvlc on Linux/macOS.)";
            return (null, err);
        }
    }
}
