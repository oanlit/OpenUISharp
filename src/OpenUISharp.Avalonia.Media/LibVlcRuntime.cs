using LibVLCSharp.Shared;

namespace OpenUISharp.Avalonia.Media;

/// <summary>
/// Thread-safe lazy initializer for the shared <see cref="LibVLC"/> runtime instance.
/// Initialization runs asynchronously off the UI thread so loading native VLC plugins never freezes Avalonia.
/// </summary>
public static class LibVlcRuntime
{
    private static readonly Lock Sync = new();
    private static Task<(LibVLC? Instance, string? Error)>? _initTask;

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
            Core.Initialize();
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
