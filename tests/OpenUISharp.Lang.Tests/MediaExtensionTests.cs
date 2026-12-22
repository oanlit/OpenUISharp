using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Media.LibVLC;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using Xunit;

namespace OpenUISharp.Lang.Tests;

[Collection("AvaloniaUI")]
public sealed class MediaExtensionTests
{
    [Fact]
    public void MediaOptions_Default_AllowsHttpAndBlocksLocalFiles()
    {
        var opts = MediaOptions.Default;

        var (httpUri, httpErr) = opts.ResolveSource("https://example.com/audio.mp3");
        Assert.Null(httpErr);
        Assert.Equal("https://example.com/audio.mp3", httpUri?.AbsoluteUri);

        var (localUri, localErr) = opts.ResolveSource("C:/secret/private.mp4");
        Assert.Null(localUri);
        Assert.NotNull(localErr);

        var (fileUri, fileErr) = opts.ResolveSource("file:///C:/secret/private.mp4");
        Assert.Null(fileUri);
        Assert.NotNull(fileErr);
    }

    [Fact]
    public void MediaOptions_AllowedLocalDirectories_EnforcesDirectoryBoundary()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"openui-media-test-{Guid.NewGuid():N}");
        var allowedDir = Path.Combine(tempRoot, "allowed");
        var outsideDir = Path.Combine(tempRoot, "outside");
        Directory.CreateDirectory(allowedDir);
        Directory.CreateDirectory(outsideDir);

        var allowedFile = Path.Combine(allowedDir, "sample.mp3");
        var outsideFile = Path.Combine(outsideDir, "secret.mp3");
        File.WriteAllBytes(allowedFile, [0x00]);
        File.WriteAllBytes(outsideFile, [0x00]);

        try
        {
            var opts = new MediaOptions
            {
                AllowLocalFiles = true,
                AllowedLocalDirectories = [allowedDir]
            };

            var (okUri, okErr) = opts.ResolveSource(allowedFile);
            Assert.Null(okErr);
            Assert.NotNull(okUri);
            Assert.True(okUri!.IsFile);

            // Attempt path traversal out of allowedDir.
            var traversal = Path.Combine(allowedDir, "..", "outside", "secret.mp3");
            var (blockedUri, blockedErr) = opts.ResolveSource(traversal);
            Assert.Null(blockedUri);
            Assert.NotNull(blockedErr);
            Assert.Contains("AllowedLocalDirectories", blockedErr, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void MediaOptions_CustomSourceResolver_OverridesDefaultValidation()
    {
        var opts = new MediaOptions
        {
            SourceResolver = raw => raw == "asset:intro" ? new Uri("https://cdn.example.com/intro.mp4") : null
        };

        var (okUri, okErr) = opts.ResolveSource("asset:intro");
        Assert.Null(okErr);
        Assert.Equal("https://cdn.example.com/intro.mp4", okUri?.AbsoluteUri);

        var (badUri, badErr) = opts.ResolveSource("asset:unknown");
        Assert.Null(badUri);
        Assert.NotNull(badErr);
    }

    [Fact]
    public void UseMedia_RegistersAudioAndVideoAndRendersControls()
    {
        var lib = IntelligentUILibrary.Create().UseMedia();
        var prompt = lib.Prompt();
        Assert.Contains("Audio(", prompt, StringComparison.Ordinal);
        Assert.Contains("Video(", prompt, StringComparison.Ordinal);
        Assert.Contains("Waveform(", prompt, StringComparison.Ordinal);
        Assert.Contains("Spectrum(", prompt, StringComparison.Ordinal);

        var engine = new OpenUIEngine(lib.Schema);
        var result = engine.Update(
            """
            root = Col([
              Audio("https://example.com/song.mp3", "Demo Track", "Artist", false, true, true, "https://example.com/cover.png", 75, true),
              Video("https://example.com/clip.mp4", "Demo Video", false, false, true, true, 300, "https://example.com/poster.png", "https://example.com/subs.srt", 80),
              Waveform(0.45, [0.2, 0.8, 0.5, 0.9], 48, true, true),
              Spectrum("circle", true, [0.3, 0.6, 0.9], 220, true)
            ])
            """,
            isStreaming: false);

        Assert.NotNull(result.Root);
        Assert.Empty(result.Errors);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is Lang.Values.OpenUINode el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rendered = lib.Render(result.Root, ctx);
        Assert.NotNull(rendered);

        var panel = Assert.IsType<global::Avalonia.Controls.StackPanel>(rendered);
        Assert.Equal(4, panel.Children.Count);

        var audio = Assert.IsType<AudioPlayerControl>(panel.Children[0]);
        Assert.Equal("https://example.com/song.mp3", audio.Source);
        Assert.Equal("Demo Track", audio.Title);
        Assert.Equal("Artist", audio.Subtitle);
        Assert.True(audio.Loop);
        Assert.Equal("https://example.com/cover.png", audio.Poster);
        Assert.Equal(75, audio.Volume);
        Assert.True(audio.ShowWaveform);

        var video = Assert.IsType<VideoPlayerControl>(panel.Children[1]);
        Assert.Equal("https://example.com/clip.mp4", video.Source);
        Assert.Equal("Demo Video", video.Title);
        Assert.True(video.Muted);
        Assert.Equal(300, video.ViewHeight);
        Assert.Equal("https://example.com/poster.png", video.Poster);
        Assert.Equal("https://example.com/subs.srt", video.Subtitle);
        Assert.Equal(80, video.Volume);

        var waveform = Assert.IsType<AudioWaveformControl>(panel.Children[2]);
        Assert.Equal(0.45, waveform.Progress, 3);
        Assert.Equal(4, waveform.Samples?.Count);
        Assert.Equal(48, waveform.Height);
        Assert.True(waveform.IsPlaying);

        var spectrum = Assert.IsType<AudioSpectrumControl>(panel.Children[3]);
        Assert.Equal("circle", spectrum.Mode);
        Assert.True(spectrum.IsPlaying);
        Assert.Equal(3, spectrum.Bands?.Count);
        Assert.Equal(220, spectrum.ViewHeight);
        Assert.True(spectrum.ShowControls);
    }

    [Fact]
    public void UseLibVlcMedia_ConfiguresLibVlcEngineFactoryAndRegistersComponents()
    {
        var opts = new MediaOptions { AllowHttp = true, AllowLocalFiles = false }.WithLibVlc();
        Assert.IsType<LibVlcMediaEngineFactory>(opts.ResolveEngineFactory());

        var lib = IntelligentUILibrary.Create().UseLibVlcMedia(opts);
        Assert.Contains("Audio(", lib.Prompt(), StringComparison.Ordinal);
        Assert.Contains("Video(", lib.Prompt(), StringComparison.Ordinal);
        Assert.NotNull(MediaPlatform.DefaultEngineFactory);
    }

    [Fact]
    public void AudioWaveformAnalyzer_ExtractsRealNormalizedPeaksFromPcmWav()
    {
        var tempWav = Path.Combine(Path.GetTempPath(), $"openui-test-{Guid.NewGuid():N}.wav");
        try
        {
            // Write a valid 16-bit mono 8000Hz PCM WAV with a 440Hz sine wave (0.2s = 1600 samples)
            const int sampleRate = 8000;
            const int sampleCount = 1600;
            const int dataBytes = sampleCount * 2;
            using (var bw = new BinaryWriter(File.Create(tempWav)))
            {
                bw.Write("RIFF"u8);
                bw.Write(36 + dataBytes);
                bw.Write("WAVE"u8);
                bw.Write("fmt "u8);
                bw.Write(16);
                bw.Write((ushort)1); // PCM
                bw.Write((ushort)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((ushort)2);
                bw.Write((ushort)16);
                bw.Write("data"u8);
                bw.Write(dataBytes);
                for (var i = 0; i < sampleCount; i++)
                {
                    var env = i < 800 ? 0.35 : 1.0; // Second half louder than first half
                    var sample = (short)(Math.Sin(2 * Math.PI * 440 * i / sampleRate) * env * 30000);
                    bw.Write(sample);
                }
            }

            var peaks = AudioWaveformAnalyzer.TryExtractWavPeaks(tempWav, bucketCount: 16);
            Assert.NotNull(peaks);
            Assert.Equal(16, peaks!.Length);
            Assert.All(peaks, p => Assert.InRange(p, 0.08, 1.0));
            // Second half should have noticeably higher peak than first half
            Assert.True(peaks[12] > peaks[2] * 2.0);
        }
        finally
        {
            if (File.Exists(tempWav)) File.Delete(tempWav);
        }
    }
}
