namespace OpenUISharp.Avalonia.Media;

/// <summary>
/// Security and playback options for <c>Audio</c> and <c>Video</c> components.
/// By default, only <c>http://</c> and <c>https://</c> media URLs are permitted so untrusted LLM output
/// cannot probe arbitrary local files.
/// </summary>
public sealed class MediaOptions
{
    /// <summary>Default secure options (HTTP/HTTPS allowed, local files blocked).</summary>
    public static MediaOptions Default { get; } = new();

    /// <summary>Whether <c>http://</c> and <c>https://</c> URLs are permitted. Defaults to <c>true</c>.</summary>
    public bool AllowHttp { get; init; } = true;

    /// <summary>
    /// Whether local file paths and <c>file://</c> URIs are permitted. Defaults to <c>false</c>.
    /// When <see cref="AllowedLocalDirectories"/> is non-empty, local files are restricted to those directories.
    /// </summary>
    public bool AllowLocalFiles { get; init; }

    /// <summary>
    /// Optional allow-list of local directory roots. When non-empty (and <see cref="AllowLocalFiles"/> is <c>true</c>),
    /// only files residing inside one of these directories (after canonical path resolution) are allowed.
    /// </summary>
    public IReadOnlyList<string>? AllowedLocalDirectories { get; init; }

    /// <summary>
    /// Optional custom resolver that maps a raw OpenUI <c>src</c> string to a playable <see cref="Uri"/>.
    /// Returning <c>null</c> rejects the source.
    /// </summary>
    public Func<string, Uri?>? SourceResolver { get; init; }

    /// <summary>
    /// Optional playback engine factory (for example <c>LibVlcMediaEngineFactory</c> from
    /// <c>OpenUISharp.Avalonia.Media.LibVLC</c>, or a custom FFmpeg/ExoPlayer backend).
    /// When <c>null</c>, falls back to <see cref="MediaPlatform.DefaultEngineFactory"/>.
    /// </summary>
    public IMediaEngineFactory? EngineFactory { get; init; }

    /// <summary>
    /// Resolves the effective <see cref="IMediaEngineFactory"/> from <see cref="EngineFactory"/>
    /// or <see cref="MediaPlatform.DefaultEngineFactory"/>.
    /// </summary>
    public IMediaEngineFactory? ResolveEngineFactory() => EngineFactory ?? MediaPlatform.DefaultEngineFactory;

    /// <summary>
    /// Returns a shallow copy of these options with <see cref="EngineFactory"/> set to <paramref name="factory"/>.
    /// </summary>
    public MediaOptions WithEngineFactory(IMediaEngineFactory factory) => new()
    {
        AllowHttp = AllowHttp,
        AllowLocalFiles = AllowLocalFiles,
        AllowedLocalDirectories = AllowedLocalDirectories,
        SourceResolver = SourceResolver,
        EngineFactory = factory
    };

    /// <summary>
    /// Validates and resolves a raw media <paramref name="rawSource"/> according to these options.
    /// </summary>
    public (Uri? Uri, string? ErrorMessage) ResolveSource(string? rawSource)
    {
        if (string.IsNullOrWhiteSpace(rawSource))
            return (null, "No media source specified.");

        var trimmed = rawSource.Trim();

        if (SourceResolver is not null)
        {
            var custom = SourceResolver(trimmed);
            return custom is not null
                ? (custom, null)
                : (null, "Media source rejected by host resolver.");
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            if (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            {
                return AllowHttp
                    ? (uri, null)
                    : (null, "Remote HTTP/HTTPS media sources are disabled by host policy.");
            }

            if (uri.IsFile)
                return ResolveLocalPath(uri.LocalPath);

            return (null, $"Unsupported media URI scheme '{uri.Scheme}'.");
        }

        // Treat non-URI strings as local file paths.
        return ResolveLocalPath(trimmed);
    }

    private (Uri? Uri, string? ErrorMessage) ResolveLocalPath(string path)
    {
        if (!AllowLocalFiles)
            return (null, "Local file playback is disabled by default. Enable MediaOptions.AllowLocalFiles to allow it.");

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            return (null, $"Invalid local media path: {ex.Message}");
        }

        if (AllowedLocalDirectories is { Count: > 0 })
        {
            var comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            var allowed = false;
            foreach (var dir in AllowedLocalDirectories)
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                var fullDir = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                if (fullPath.StartsWith(fullDir, comparison))
                {
                    allowed = true;
                    break;
                }
            }

            if (!allowed)
                return (null, "Local media file is outside the host's AllowedLocalDirectories.");
        }

        if (!File.Exists(fullPath))
            return (null, $"Local media file not found: {Path.GetFileName(fullPath)}");

        return (new Uri(fullPath), null);
    }
}
