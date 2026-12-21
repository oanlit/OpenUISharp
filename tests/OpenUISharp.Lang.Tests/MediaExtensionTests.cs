using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.Controls;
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

        var engine = new OpenUIEngine(lib.Schema);
        var result = engine.Update(
            """
            root = Col([
              Audio("https://example.com/song.mp3", "Demo Track", "Artist", false, true, true, "https://example.com/cover.png", 75),
              Video("https://example.com/clip.mp4", "Demo Video", false, false, true, true, 300, "https://example.com/poster.png", "https://example.com/subs.srt", 80)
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
        Assert.Equal(2, panel.Children.Count);

        var audio = Assert.IsType<AudioPlayerControl>(panel.Children[0]);
        Assert.Equal("https://example.com/song.mp3", audio.Source);
        Assert.Equal("Demo Track", audio.Title);
        Assert.Equal("Artist", audio.Subtitle);
        Assert.True(audio.Loop);
        Assert.Equal("https://example.com/cover.png", audio.Poster);
        Assert.Equal(75, audio.Volume);

        var video = Assert.IsType<VideoPlayerControl>(panel.Children[1]);
        Assert.Equal("https://example.com/clip.mp4", video.Source);
        Assert.Equal("Demo Video", video.Title);
        Assert.True(video.Muted);
        Assert.Equal(300, video.ViewHeight);
        Assert.Equal("https://example.com/poster.png", video.Poster);
        Assert.Equal("https://example.com/subs.srt", video.Subtitle);
        Assert.Equal(80, video.Volume);
    }
}
