using System.Text;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Avalonia.WebView;
using OpenUISharp.Avalonia.WebView.Controls;
using OpenUISharp.Lang.Parser;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;
using OpenUISharp.Abstractions;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public sealed class FinalReviewBatch1EngineTests
{
    [Fact]
    public async Task L01_TwoFailingQueries_DoNotPingPongRetryAndUnrelatedStateDoesNotRefetch()
    {
        var calls1 = 0;
        var calls2 = 0;

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        engine.RegisterTool("boom1", async (_, _) =>
        {
            Interlocked.Increment(ref calls1);
            await Task.Delay(10);
            throw new InvalidOperationException("fail-1");
        });
        engine.RegisterTool("boom2", async (_, _) =>
        {
            Interlocked.Increment(ref calls2);
            await Task.Delay(25);
            throw new InvalidOperationException("fail-2");
        });

        engine.Update("""
            $search = ""
            q1 = Query("boom1", {}, "f1")
            q2 = Query("boom2", {}, "f2")
            root = Col([Text(q1), Text(q2), Text($search)])
            """, isStreaming: false);

        await Task.Delay(120);
        Assert.Equal(1, calls1);
        Assert.Equal(1, calls2);

        // Unrelated state mutations must not retry the failed queries
        engine.State.Set("$search", OpenUIValue.FromString("a"));
        engine.State.Set("$search", OpenUIValue.FromString("ab"));
        await Task.Delay(80);

        Assert.Equal(1, calls1);
        Assert.Equal(1, calls2);
        Assert.NotNull(engine.GetQueryError("q1"));
        Assert.NotNull(engine.GetQueryError("q2"));
    }

    [Fact]
    public async Task L01_SwitchingBackToCachedArg_ClearsPreviousFailedArgError()
    {
        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        engine.RegisterTool("fetch", (args, _) =>
        {
            var id = args.Properties.TryGetValue("id", out var v) ? v.ToDisplayString() : "";
            if (id == "A")
                return Task.FromResult<OpenUIValue>(new OpenUIObject(new Dictionary<string, OpenUIValue> { ["label"] = OpenUIValue.FromString("ok-A") }));
            return Task.FromException<OpenUIValue>(new InvalidOperationException("boom-B"));
        });

        engine.Update("""
            $id = "A"
            q = Query("fetch", { id: $id }, { label: "loading" })
            root = Text(q.label)
            """, isStreaming: false);
        await Task.Delay(40);
        Assert.Null(engine.GetQueryError("q"));

        engine.State.Set("$id", OpenUIValue.FromString("B"));
        await Task.Delay(40);
        Assert.NotNull(engine.GetQueryError("q"));

        // Switch back to cached A: stale error from B must be cleared
        engine.State.Set("$id", OpenUIValue.FromString("A"));
        Assert.Null(engine.GetQueryError("q"));
        Assert.DoesNotContain(engine.CurrentResult.Errors, e => e.Code == "tool-error");
    }

    [Fact]
    public void L02_SelfReferentialQueryDefault_DoesNotStackOverflow()
    {
        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        var result = engine.Update("""
            q = Query("fetch", {}, q)
            root = Text(q || "safe")
            """, isStreaming: false);

        Assert.NotNull(result.Root);
        Assert.Equal("safe", Assert.IsType<OpenUINode>(result.Root).GetString("text"));
    }

    [Fact]
    public async Task L03_L04_QueryCompletion_UpdatedSeesNotLoadingAndSyncToolNotFoundReturnedByUpdate()
    {
        var gate = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var loadingStatesInUpdated = new List<(bool Loading, bool Refetching)>();

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        engine.RegisterTool("fetch", (_, _) => gate.Task);

        // Synchronous tool-not-found must appear in Update()'s return value directly
        var missingResult = engine.Update("""
            q = Query("nonexistent", {}, "fallback")
            root = Text(q)
            """, isStreaming: false);
        Assert.Contains(missingResult.Errors, e => e.Code == "tool-not-found");

        engine.Updated += _ => loadingStatesInUpdated.Add((engine.IsQueryLoading, engine.IsQueryRefetching));

        engine.Update("""
            q = Query("fetch", {}, "fallback")
            root = Text(q)
            """, isStreaming: false);
        loadingStatesInUpdated.Clear();

        gate.SetResult(OpenUIValue.FromString("done"));
        await Task.Delay(50);

        Assert.NotEmpty(loadingStatesInUpdated);
        var last = loadingStatesInUpdated[^1];
        Assert.False(last.Loading);
        Assert.False(last.Refetching);
    }

    [Fact]
    public async Task L05_ExecuteAction_SeesFreshMutationResultAndHandlesInternalTimeout()
    {
        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        engine.RegisterTool("save", (_, _) =>
            Task.FromResult<OpenUIValue>(new OpenUIObject(new Dictionary<string, OpenUIValue>
            {
                ["id"] = OpenUIValue.FromString("item-42")
            })));
        engine.RegisterTool("timeoutSave", (_, _) =>
            Task.FromException<OpenUIValue>(new TaskCanceledException("HTTP timeout")));

        var res = engine.Update("""
            $savedId = ""
            $afterTimeout = false
            m1 = Mutation("save", {})
            m2 = Mutation("timeoutSave", {})
            b1 = Button("Save", Action([@Run(m1), @Set($savedId, m1.data.id)]))
            b2 = Button("Timeout", Action([@Run(m2), @Set($afterTimeout, true)]))
            root = Col([b1, b2])
            """, isStreaming: false);

        var col = Assert.IsType<OpenUINode>(res.Root);
        var children = Assert.IsType<OpenUIArray>(col.GetProp("children"));
        var b1 = Assert.IsType<OpenUINode>(children.Items[0]);
        var b2 = Assert.IsType<OpenUINode>(children.Items[1]);

        await engine.ExecuteActionAsync(b1.GetAction("action")!);
        Assert.Equal("item-42", engine.State.Get("$savedId").ToDisplayString());

        // Internal TaskCanceledException (while caller ct is NOT cancelled) must mark mutation as error & stop remaining steps
        await engine.ExecuteActionAsync(b2.GetAction("action")!);
        Assert.False(engine.State.Get("$afterTimeout").ToBool());
        Assert.NotNull(engine.GetQueryError("m2"));
    }

    [Fact]
    public void L06_DeepNestingDiamondDagAndHugePad_DoNotCrashOrOom()
    {
        // Deeply nested parens & unary operators
        var deepParens = new string('(', 500) + "1" + new string(')', 500);
        var deepNot = new string('!', 500) + "true";
        var parsed1 = OpenUIParser.Parse($"root = Text({deepParens})");
        var parsed2 = OpenUIParser.Parse($"root = Text({deepNot})");
        Assert.Empty(parsed1.Statements);
        Assert.Empty(parsed2.Statements);
        Assert.Contains(parsed1.Diagnostics!, d => d.Code == "max-depth");
        Assert.Contains(parsed2.Diagnostics!, d => d.Code == "max-depth");

        // Exponential diamond DAG (35 levels would be 2^35 without step budget)
        var sb = new StringBuilder();
        sb.AppendLine("s0 = \"a\"");
        for (var i = 1; i <= 35; i++)
            sb.AppendLine($"s{i} = s{i - 1} + s{i - 1}");
        sb.AppendLine("root = Text(s35)");

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        var dagResult = engine.Update(sb.ToString(), isStreaming: false);
        Assert.Contains(dagResult.Errors, e => e.Code == "resource-limit");

        // Huge @Pad length is safely clamped
        var padResult = engine.Update("""root = Text(@Pad("x", 1000000000, "0"))""", isStreaming: false);
        var padText = Assert.IsType<OpenUINode>(padResult.Root).GetString("text");
        Assert.NotNull(padText);
        Assert.True(padText!.Length <= 10_000);
    }

    [Fact]
    public void RegisterInterface_ColorCssHexAndInitDescriptorsWork()
    {
        var opaque = new OpenUIColor(255, 0x12, 0x34, 0x56);
        Assert.Equal("#123456", opaque.ToCssHex());

        // CSS Color Level 4 8-digit hex is #RRGGBBAA (NOT #AARRGGBB)
        var translucent = new OpenUIColor(0x1F, 0x02, 0x85, 0xFF);
        Assert.Equal("#0285FF1F", translucent.ToCssHex());

        var prop = new OpenUIPropDescriptor("action", "ActionExpression")
        {
            IsRequired = true,
            IsAction = true,
            Description = "Triggered on click",
            EnumValues = ["a", "b"]
        };
        Assert.True(prop.IsAction);
        Assert.Equal("Triggered on click", prop.Description);
        Assert.Equal(["a", "b"], prop.EnumValues);
    }

    [Fact]
    public void M03_MediaOptions_BlocksUncNetworkPaths()
    {
        var opts = new MediaOptions { AllowHttp = false, AllowLocalFiles = true };

        var (u1, e1) = opts.ResolveSource(@"\\fileserver\share\movie.mp4");
        Assert.Null(u1);
        Assert.NotNull(e1);

        var (u2, e2) = opts.ResolveSource("file://fileserver/share/movie.mp4");
        Assert.Null(u2);
        Assert.NotNull(e2);
    }

    [Fact]
    public void W01_W02_WebViewOptionsAndYouTubeVideoIdValidation()
    {
        var defCsp = WebViewOptions.Default.BuildHtmlContentSecurityPolicy();
        Assert.Contains("connect-src 'none'", defCsp);
        Assert.Contains("frame-src 'none'", defCsp);
        Assert.Contains("script-src 'none'", defCsp);
        Assert.False(WebViewOptions.Default.AllowScripts);

        var strictCsp = WebViewOptions.Strict.BuildHtmlContentSecurityPolicy();
        Assert.Contains("script-src 'none'", strictCsp);

        var interactiveCsp = WebViewOptions.Interactive.BuildHtmlContentSecurityPolicy();
        Assert.Contains("script-src 'unsafe-inline'", interactiveCsp);
        Assert.Contains("connect-src 'none'", interactiveCsp);
        Assert.True(WebViewOptions.Interactive.AllowScripts);

        // Valid YouTube inputs
        Assert.Equal("dQw4w9WgXcQ", YouTubeWebViewControl.ExtractVideoId("dQw4w9WgXcQ"));
        Assert.Equal("dQw4w9WgXcQ", YouTubeWebViewControl.ExtractVideoId("https://www.youtube.com/watch?v=dQw4w9WgXcQ"));
        Assert.Equal("dQw4w9WgXcQ", YouTubeWebViewControl.ExtractVideoId("https://youtu.be/dQw4w9WgXcQ"));
        Assert.Equal("dQw4w9WgXcQ", YouTubeWebViewControl.ExtractVideoId("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ"));

        // Spoofed hosts and arbitrary schemes MUST be rejected
        Assert.Null(YouTubeWebViewControl.ExtractVideoId("https://evil-youtu.be/dQw4w9WgXcQ"));
        Assert.Null(YouTubeWebViewControl.ExtractVideoId("https://youtube.com.evil.example/watch?v=dQw4w9WgXcQ"));
        Assert.Null(YouTubeWebViewControl.ExtractVideoId("file:///C:/Windows/win.ini"));
        Assert.Null(YouTubeWebViewControl.ExtractVideoId("javascript:alert(1)"));
        Assert.Null(YouTubeWebViewControl.ExtractVideoId("not-an-11-char-id!"));
    }
}

[Collection("AvaloniaUI")]
public sealed class FinalReviewBatch1AvaloniaTests
{
    [Fact]
    public void A02_DashboardSplitAndNiceScale_HandleExtremeAndNonFiniteValues()
    {
        var asm = typeof(DashboardLibrary).Assembly;
        var helpersType = asm.GetType("OpenUISharp.Avalonia.BuiltIn.DashboardHelpers")!;
        var toNullable = helpersType.GetMethod("ToNullableNumbers", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
        var nums = (List<double?>)toNullable.Invoke(null, [new OpenUIArray([
            OpenUIValue.FromString("Infinity"),
            OpenUIValue.FromString("NaN"),
            OpenUIValue.FromString("42.5"),
            OpenUIValue.FromString("-Infinity")
        ])])!;
        Assert.Equal([null, null, 42.5, null], nums);

        // Extreme IEEE-754 scale [1e16, 1e16 + 2] must produce a strictly advancing finite step
        var niceScale = typeof(DashboardLibrary).GetMethod("ComputeNiceScale", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var (min, max, step) = ((double, double, double))niceScale.Invoke(null, [1e16, 1e16 + 2, 4])!;
        Assert.True(double.IsFinite(min) && double.IsFinite(max) && double.IsFinite(step));
        Assert.True(step > 0);
        Assert.True(min + step > min);
    }
    [Fact]
    public void RegisterAdapter_ConvertsTypedCollectionsAndPreservesPropMetadata()
    {
        var lib = StandardLibrary.Create();
        object? capturedState = null;

        lib.Register(
            new OpenUIComponentDescriptor(
                "Probe",
                "Test component",
                [
                    new("val", "string") { IsBindable = true, Description = "Bound string" },
                    new("act", "ActionExpression") { IsAction = true, Description = "Click action" },
                    new("mode", "string") { EnumValues = ["a", "b"] }
                ])
            { Group = "Test" },
            (props, ctx) =>
            {
                ctx.SetState("$nums", new double[] { 1.5, 2.5 });
                ctx.SetState("$map", new Dictionary<string, string> { ["k"] = "v" });
                capturedState = props.GetString("val");
                return new TextBlock { Text = props.GetBool("flag", defaultValue: true).ToString() };
            });

        var spec = lib.Schema.Components["Probe"];
        Assert.Equal("Bound string", spec.Props[0].Description);
        Assert.True(spec.Props[1].IsAction);
        Assert.Equal(["a", "b"], spec.Props[2].EnumValues);

        using var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            $x = null
            root = Probe($x)
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? lib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: lib);

        var ctrl = Assert.IsType<TextBlock>(ctx.ReconcileChild(res.Root, existing: null));
        Assert.Null(capturedState);
        Assert.Equal("True", ctrl.Text);

        var nums = Assert.IsType<OpenUIArray>(engine.State.Get("$nums"));
        Assert.Equal(2, nums.Items.Count);
        Assert.Equal(1.5, nums.Items[0].ToNumber());

        var map = Assert.IsType<OpenUIObject>(engine.State.Get("$map"));
        Assert.Equal("v", map.Properties["k"].ToDisplayString());
    }

    [Fact]
    public void A01_IntelligentBox_RendersChildrenExactlyOnce()
    {
        var renderCount = 0;
        var lib = IntelligentUILibrary.Create();
        lib.Register(
            new OpenUIComponentDescriptor("CounterLeaf", "Counts renders", []) { Group = "Test" },
            (_, _) =>
            {
                renderCount++;
                return new TextBlock { Text = $"#{renderCount}" };
            });

        using var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Box([Box([CounterLeaf()])])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? lib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: lib);

        var rendered = ctx.ReconcileChild(res.Root, existing: null);
        Assert.NotNull(rendered);
        Assert.Equal(1, renderCount);
    }

    [Fact]
    public void A02_Sliders_DoNotCrashWhenMinExceedsDefaultMax()
    {
        var stdLib = StandardLibrary.Create();
        using var stdEngine = new OpenUIEngine(stdLib.Schema);
        var stdRes = stdEngine.Update("""
            $v = 250
            root = Slider($v, 200)
            """, isStreaming: false);
        var stdCtx = new OpenUIRenderContext(
            stdEngine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? stdLib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: stdLib);
        Assert.NotNull(stdCtx.ReconcileChild(stdRes.Root, existing: null));

        var iuiLib = IntelligentUILibrary.Create();
        using var iuiEngine = new OpenUIEngine(iuiLib.Schema);
        var iuiRes = iuiEngine.Update("""
            $v = 250
            root = Slider($v, 200, 100)
            """, isStreaming: false);
        var iuiCtx = new OpenUIRenderContext(
            iuiEngine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? iuiLib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: iuiLib);
        Assert.NotNull(iuiCtx.ReconcileChild(iuiRes.Root, existing: null));
    }

    [Fact]
    public void AudioPlayerControl_InitSyncVolumeDoesNotUnmuteMutedPlayer()
    {
        var ctrl = new AudioPlayerControl { Options = new MediaOptions { AllowHttp = true }, Volume = 80 };
        var isMutedField = typeof(AudioPlayerControl)
            .GetField("_isMuted", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var syncVolume = typeof(AudioPlayerControl)
            .GetMethod("SyncVolume", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;

        // Wire a lightweight stub engine
        var engine = new StubAudioEngine();
        typeof(AudioPlayerControl)
            .GetField("_engine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(ctrl, engine);

        isMutedField.SetValue(ctrl, true);
        engine.SetMuted(true);

        // Init sync must preserve muted state
        syncVolume.Invoke(ctrl, [80, false]);
        Assert.True((bool)isMutedField.GetValue(ctrl)!);
        Assert.True(engine.Muted);

        // User drag unmutes
        syncVolume.Invoke(ctrl, [50, true]);
        Assert.False((bool)isMutedField.GetValue(ctrl)!);
        Assert.False(engine.Muted);
    }

    private sealed class StubAudioEngine : IMediaPlaybackEngine
    {
        public bool IsPlaying => false;
        public bool HasEnded => false;
        public bool HasSubtitles => false;
        public bool Muted { get; private set; }
        public int Volume { get; private set; }
        public event Action? Playing { add { } remove { } }
        public event Action? Paused { add { } remove { } }
        public event Action? Stopped { add { } remove { } }
        public event Action? Ended { add { } remove { } }
        public event Action<float>? Buffering { add { } remove { } }
        public event Action<long>? PositionChanged { add { } remove { } }
        public event Action<long>? DurationChanged { add { } remove { } }
        public event Action<string>? ErrorOccurred { add { } remove { } }
        public event Action<bool>? SubtitleAvailabilityChanged { add { } remove { } }
        public event Action<int, int>? VideoFrameReady { add { } remove { } }
        public Task<string?> LoadAsync(Uri source, bool autoPlay, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
        public void Play() { }
        public void Pause() { }
        public void Stop() { }
        public void Replay() { }
        public void Seek(long positionMs) { }
        public void SetVolume(int volume) => Volume = volume;
        public void SetMuted(bool muted) => Muted = muted;
        public void SetRate(float rate) { }
        public void AddSubtitle(Uri subtitleUri, bool select) { }
        public void SetSubtitleEnabled(bool enabled) { }
        public bool TryCopyLatestFrame(IntPtr destination, int destinationStride, int expectedWidth, int expectedHeight) => false;
        public void Dispose() { }
    }
}
