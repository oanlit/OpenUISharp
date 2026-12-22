using LibVLCSharp.Shared;
using VlcInstance = LibVLCSharp.Shared.LibVLC;

namespace OpenUISharp.Avalonia.Media.LibVLC;

/// <summary>
/// Thread-safe lazy initializer for the shared <see cref="VlcInstance"/> runtime instance.
/// Initialization runs asynchronously off the UI thread so loading native VLC plugins never freezes Avalonia.
/// </summary>
public static class LibVlcRuntime
{
    private static readonly Lock Sync = new();
    private static Task<(VlcInstance? Instance, string? Error)>? _initTask;
    private static volatile bool _coreInitialized;

    /// <summary>
    /// Optional explicit native library directory passed to <c>Core.Initialize(path)</c>
    /// (for example <c>ApplicationInfo.NativeLibraryDir</c> on Android).
    /// </summary>
    public static string? NativeLibraryDirectory { get; set; }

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
            // Clear any previously cached failed initialization so subsequent GetAsync retries cleanly.
            if (_initTask is { IsCompleted: true } t && (!t.IsCompletedSuccessfully || t.Result.Instance is null))
                _initTask = null;
        }
    }

    /// <summary>
    /// Asynchronously initializes (on a background thread) and returns the shared <see cref="VlcInstance"/> instance.
    /// Never blocks the caller's UI thread and fails gracefully if native LibVLC binaries are absent.
    /// </summary>
    public static Task<(VlcInstance? Instance, string? Error)> GetAsync(string[]? extraOptions = null)
    {
        lock (Sync)
        {
            // Do not permanently poison the cache if a previous initialization failed (e.g. before PreInitializeCore).
            if (_initTask is { IsCompleted: true } completed &&
                (!completed.IsCompletedSuccessfully || completed.Result.Instance is null))
            {
                _initTask = null;
            }

            _initTask ??= Task.Run(() => InitializeCore(extraOptions));
            return _initTask;
        }
    }

    /// <summary>
    /// Synchronously returns the shared <see cref="VlcInstance"/> instance if already initialized, or initializes it on the calling thread.
    /// Prefer <see cref="GetAsync"/> from UI threads.
    /// </summary>
    public static VlcInstance? TryGet(out string? error, string[]? extraOptions = null)
    {
        var (instance, err) = GetAsync(extraOptions).GetAwaiter().GetResult();
        error = err;
        return instance;
    }

    private static (VlcInstance? Instance, string? Error) InitializeCore(string[]? extraOptions)
    {
        try
        {
            lock (Sync)
            {
                if (!_coreInitialized)
                {
                    Core.Initialize(NativeLibraryDirectory);
                    _coreInitialized = true;
                }
            }
            var args = extraOptions is { Length: > 0 }
                ? extraOptions
                : ["--no-video-title-show", "--quiet"];
            return (new VlcInstance(args), null);
        }
        catch (Exception ex)
        {
            var err = $"LibVLC native runtime unavailable: {ex.Message} " +
                      "(Install VideoLAN.LibVLC.Windows on Windows, VideoLAN.LibVLC.Android on Android, or native libvlc on Linux/macOS.)";
            return (null, err);
        }
    }
}
