using Avalonia.Controls;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.Media.LibVLC;

/// <summary>
/// <see cref="IMediaEngineFactory"/> that creates <see cref="LibVlcPlaybackEngine"/> instances.
/// </summary>
public sealed class LibVlcMediaEngineFactory : IMediaEngineFactory
{
    /// <summary>Shared default instance using standard LibVLC arguments.</summary>
    public static LibVlcMediaEngineFactory Default { get; } = new();

    private readonly string[]? _libVlcOptions;

    public LibVlcMediaEngineFactory(string[]? libVlcOptions = null)
    {
        _libVlcOptions = libVlcOptions;
    }

    public IMediaPlaybackEngine CreateAudioEngine(MediaOptions options) =>
        new LibVlcPlaybackEngine(enableVideo: false, _libVlcOptions);

    public IMediaPlaybackEngine CreateVideoEngine(MediaOptions options) =>
        new LibVlcPlaybackEngine(enableVideo: true, _libVlcOptions);
}

/// <summary>
/// Convenience extension methods to wire LibVLC playback into any Avalonia
/// <see cref="IOpenUIComponentRegistry{TView}"/> and <see cref="MediaOptions"/>.
/// </summary>
public static class LibVlcMediaLibraryExtensions
{
    /// <summary>
    /// Returns a copy of <paramref name="options"/> configured to use <see cref="LibVlcMediaEngineFactory"/>.
    /// </summary>
    public static MediaOptions WithLibVlc(this MediaOptions options, string[]? libVlcOptions = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        var factory = libVlcOptions is { Length: > 0 }
            ? new LibVlcMediaEngineFactory(libVlcOptions)
            : LibVlcMediaEngineFactory.Default;
        return options.WithEngineFactory(factory);
    }

    /// <summary>
    /// Registers <c>Audio</c>, <c>Video</c>, <c>Waveform</c>, and <c>Spectrum</c> components backed by LibVLCSharp,
    /// and sets <see cref="MediaPlatform.DefaultEngineFactory"/> if none is registered yet.
    /// </summary>
    public static TRegistry UseLibVlcMedia<TRegistry>(
        this TRegistry registry,
        MediaOptions? options = null,
        string[]? libVlcOptions = null)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);
        var factory = libVlcOptions is { Length: > 0 }
            ? new LibVlcMediaEngineFactory(libVlcOptions)
            : LibVlcMediaEngineFactory.Default;

        MediaPlatform.DefaultEngineFactory ??= factory;
        var resolved = (options ?? MediaOptions.Default).WithEngineFactory(factory);
        return registry.UseMedia(resolved);
    }
}
