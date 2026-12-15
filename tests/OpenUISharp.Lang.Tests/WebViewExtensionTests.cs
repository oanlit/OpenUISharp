using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Avalonia.WebView;
using OpenUISharp.Avalonia.WebView.Controls;
using OpenUISharp.Lang.Runtime;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace OpenUISharp.Lang.Tests;

[Collection("AvaloniaUI")]
public sealed class WebViewExtensionTests
{
    [Theory]
    [InlineData("aqz-KE-bpKQ", "aqz-KE-bpKQ")]
    [InlineData("https://www.youtube.com/watch?v=aqz-KE-bpKQ", "aqz-KE-bpKQ")]
    [InlineData("https://youtu.be/aqz-KE-bpKQ?si=test", "aqz-KE-bpKQ")]
    [InlineData("https://www.youtube.com/embed/aqz-KE-bpKQ", "aqz-KE-bpKQ")]
    [InlineData("https://www.youtube.com/shorts/aqz-KE-bpKQ", "aqz-KE-bpKQ")]
    public void YouTubeWebViewControl_ExtractsVideoIdAcrossFormats(string input, string expected)
    {
        Assert.Equal(expected, YouTubeWebViewControl.ExtractVideoId(input));
    }

    [Fact]
    public void UseWebView_OverridesHtmlViewAndYouTubeInIntelligentLibrary()
    {
        var lib = IntelligentUILibrary.Create().UseWebView();
        var engine = new OpenUIEngine(lib.Schema);

        var source = """
            root = Col([yt, html])
            yt = YouTube("https://www.youtube.com/watch?v=aqz-KE-bpKQ", "Big Buck Bunny")
            html = HtmlView("<p>Hello <strong>WebView</strong></p>", 180, "Preview")
            """;

        var eval = engine.Update(source, isStreaming: false);
        Assert.NotNull(eval.Root);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is Lang.Values.OpenUINode el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);

        var tree = lib.Render(eval.Root, ctx);
        Assert.NotNull(tree);

        var foundYt = false;
        var foundHtml = false;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is YouTubeWebViewControl ytc)
            {
                foundYt = true;
                Assert.Equal("Big Buck Bunny", ytc.Title);
                Assert.Equal("https://www.youtube.com/watch?v=aqz-KE-bpKQ", ytc.Video);
            }
            if (ctrl is HtmlWebViewControl hvc)
            {
                foundHtml = true;
                Assert.Equal("Preview", hvc.Title);
                Assert.Equal(180, hvc.ViewHeight);
                Assert.Contains("Hello", hvc.Html);
            }
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }

        Walk(tree);
        Assert.True(foundYt);
        Assert.True(foundHtml);
    }
}
