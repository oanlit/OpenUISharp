using System.Globalization;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Controls;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public sealed class FinalReviewBatch2CoreTests
{
    [Fact]
    public void OpenUIValue_JsonRoundTrip_PreservesIntegersAndLargeDoubles()
    {
        var intNode = OpenUIValue.FromNumber(42).ToJsonNode();
        var roundTripped = OpenUIValue.FromJsonNode(intNode);
        Assert.Equal(OpenUIValueKind.Number, roundTripped.Kind);
        Assert.Equal(42.0, roundTripped.ToNumber());

        // 2^63 must NOT overflow (long) cast into long.MinValue (-9223372036854775808)
        var twoTo63 = 9223372036854775808.0;
        var bigJson = OpenUIValue.FromNumber(twoTo63).ToJsonNode()!.ToJsonString();
        Assert.DoesNotContain("-", bigJson);
    }

    [Fact]
    public void OpenUITheme_ResolveRadius_UsesInvariantCulture()
    {
        var prev = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var radius = OpenUITheme.Light.ResolveRadius("8.5px");
            Assert.Equal(8.5, radius.TopLeft, precision: 5);
        }
        finally
        {
            CultureInfo.CurrentCulture = prev;
        }
    }
}

[Collection("AvaloniaUI")]
public sealed class FinalReviewBatch2AvaloniaTests
{
    [Fact]
    public void OpenUIRenderContext_ScalarFastPath_DoesNotReuseStyledTitleTextBlock()
    {
        var lib = IntelligentUILibrary.Create();
        using var engine = new OpenUIEngine(lib.Schema);

        var r1 = engine.Update("""
            $big = true
            root = Col([$big ? Title("Heading", "3xl", "danger") : "plain text"])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v switch
            {
                OpenUINode n => lib.Render(n, c),
                OpenUIString or OpenUINumber or OpenUIBool => new TextBlock { Text = v.ToDisplayString() },
                _ => null
            },
            (_, _) => Task.CompletedTask,
            libraryKey: lib);

        var col1 = Assert.IsType<StackPanel>(ctx.ReconcileChild(r1.Root, existing: null));
        var titleTb = Assert.IsType<TextBlock>(col1.Children[0]);
        Assert.True(titleTb.FontSize >= 30);

        engine.State.Set("$big", OpenUIValue.FromBool(false));
        var col2 = Assert.IsType<StackPanel>(ctx.ReconcileChild(engine.CurrentResult.Root, existing: col1));
        var plainTb = Assert.IsType<TextBlock>(col2.Children[0]);
        Assert.NotSame(titleTb, plainTb);
        Assert.Equal("plain text", plainTb.Text);
    }

    [Fact]
    public void FormScope_IgnoresRemovedConditionalInputValidators()
    {
        var lib = IntelligentUILibrary.Create();
        using var engine = new OpenUIEngine(lib.Schema);

        var r1 = engine.Update("""
            $show = true
            $email = ""
            root = Col([
              $show ? Input($email, "Email", "text", null, { required: true }) : null,
              Button("Submit", @ToAssistant("go"))
            ])
            """, isStreaming: false);

        var scope = new FormScope("test");
        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? lib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            currentForm: scope,
            libraryKey: lib);

        var form = Assert.IsType<StackPanel>(ctx.ReconcileChild(r1.Root, existing: null));
        // Initially required input is empty -> ValidateAll is false
        Assert.False(scope.ValidateAll());

        // Hide the conditional input -> removed control's validator must not block form submission
        engine.State.Set("$show", OpenUIValue.FromBool(false));
        var patched = ctx.ReconcileChild(engine.CurrentResult.Root, existing: form);
        Assert.Same(form, patched);
        Assert.True(scope.ValidateAll());
    }

    [Fact]
    public void MediaPatchers_PreserveUserAdjustedVolumeAndSpectrumMode()
    {
        var lib = IntelligentUILibrary.Create().UseMedia(new MediaOptions { AllowHttp = true });
        using var engine = new OpenUIEngine(lib.Schema);

        var r1 = engine.Update("""
            $playing = false
            $bands = [0.2, 0.5, 0.8]
            root = Col([
              Audio("https://example.com/a.mp3", "Song", "Artist", false, false, true, "", 100, true, $playing),
              Spectrum("bars", true, $bands, 180, true)
            ])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v switch
            {
                OpenUINode n => lib.Render(n, c),
                OpenUIString or OpenUINumber or OpenUIBool => new TextBlock { Text = v.ToDisplayString() },
                _ => null
            },
            (_, _) => Task.CompletedTask,
            libraryKey: lib);

        var col = Assert.IsType<StackPanel>(ctx.ReconcileChild(r1.Root, existing: null));
        var audio = Assert.IsType<AudioPlayerControl>(col.Children[0]);
        var spectrum = Assert.IsType<AudioSpectrumControl>(col.Children[1]);

        // User lowers audio volume to 35 and switches spectrum to circle + paused
        audio.Volume = 35;
        spectrum.Mode = "circle";
        spectrum.IsPlaying = false;

        // Reactive update to $playing and $bands (without changing volume/mode props) must NOT clobber user settings
        engine.State.Set("$playing", OpenUIValue.FromBool(true));
        engine.State.Set("$bands", new OpenUIArray([OpenUIValue.FromNumber(0.4), OpenUIValue.FromNumber(0.6)]));
        var patched = ctx.ReconcileChild(engine.CurrentResult.Root, existing: col);
        Assert.Same(col, patched);

        Assert.Equal(35, audio.Volume);
        Assert.Equal("circle", spectrum.Mode);
        Assert.False(spectrum.IsPlaying);
    }

    [Fact]
    public void OpenUIView_DisposeAndNullLibraryReuse_WorkCleanly()
    {
        using var view = new OpenUIView();
        view.Library = null;
        view.Response = """root = Text("Hello")""";
        Assert.NotNull(view.Engine.CurrentResult.Root);
    }

    [Fact]
    public void DashboardCompareToggle_MultipleInstances_DoNotMutateStateDuringRender()
    {
        var dashLib = DashboardLibrary.Create();
        using var engine = new OpenUIEngine(dashLib.Schema);
        var stateChangedCount = 0;
        engine.State.StateChanged += (_, _) => stateChangedCount++;

        var res = engine.Update("""
            root = FilterBar([
              CompareToggle("Prev period", true),
              CompareToggle("Last year", false)
            ])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? dashLib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: dashLib);

        var rendered = ctx.ReconcileChild(res.Root, existing: null);
        Assert.NotNull(rendered);
        Assert.Equal(0, stateChangedCount);
    }
}
