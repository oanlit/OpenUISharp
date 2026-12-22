using System.Reflection;
using System.Globalization;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Controls;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Media.LibVLC;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Avalonia.WebView.Controls;
using OpenUISharp.Lang.Ast;
using OpenUISharp.Lang.Parser;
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
    public void ParserAndEditMerger_LongBinaryAndMemberChains_DoNotStackOverflow()
    {
        var longSum = "x = " + string.Join(" + ", Enumerable.Repeat("1", 5000)) + "\nroot = Text(x)";
        var longMember = "x = a" + string.Concat(Enumerable.Repeat(".b", 5000)) + "\nroot = Text(x)";

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        var r1 = engine.Update(longSum, isStreaming: false);
        Assert.Contains(r1.Errors, e => e.Code is "max-depth" or "resource-limit");
        var merged1 = EditMerger.Merge(longSum, "y = 2\nroot = Text(y)");
        Assert.Contains("y = 2", merged1);

        var r2 = engine.Update(longMember, isStreaming: false);
        Assert.Contains(r2.Errors, e => e.Code is "max-depth" or "resource-limit");
        var merged2 = EditMerger.Merge(longMember, "y = 2\nroot = Text(y)");
        Assert.Contains("y = 2", merged2);
    }

    [Fact]
    public void OpenUINumber_ToJsonNode_PreservesNearIntegerDoublePrecision()
    {
        var v = OpenUIValue.FromNumber(1.0000000000001);
        var json = v.ToJsonNode()?.ToJsonString();
        Assert.NotEqual("1", json);
        Assert.Equal(1.0000000000001, v.ToJsonNode()!.GetValue<double>());

        var exact = OpenUIValue.FromNumber(42.0);
        Assert.Equal("42", exact.ToJsonNode()?.ToJsonString());
    }

    [Fact]
    public void MediaOptions_DisallowedDirectory_CheckedBeforeFileExists()
    {
        var allowedDir = Path.Combine(Path.GetTempPath(), "OpenUISharp_Allowed_" + Guid.NewGuid().ToString("N"));
        var outsideNonExistent = Path.Combine(Path.GetTempPath(), "OpenUISharp_Outside_" + Guid.NewGuid().ToString("N"), "nope.mp4");

        var opts = new MediaOptions
        {
            AllowLocalFiles = true,
            AllowedLocalDirectories = [allowedDir]
        };

        var (uri, err) = opts.ResolveSource(outsideNonExistent);
        Assert.Null(uri);
        Assert.NotNull(err);
        Assert.Contains("AllowedLocalDirectories", err, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenUIEngine_CancelPendingQueries_DoesNotCancelMutation_AndResumeQueriesRestartsQueries()
    {
        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        var queryCalls = 0;
        var queryGate = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var mutGate = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var mutCanceled = false;

        engine.RegisterTool("fetchData", async (_, ct) =>
        {
            var n = Interlocked.Increment(ref queryCalls);
            if (n == 1)
            {
                using var reg = ct.Register(() => queryGate.TrySetCanceled(ct));
                return await queryGate.Task;
            }
            return OpenUIValue.FromString("resumed-ok");
        });

        engine.RegisterTool("saveItem", async (_, ct) =>
        {
            try
            {
                using var reg = ct.Register(() => mutGate.TrySetCanceled(ct));
                return await mutGate.Task;
            }
            catch (OperationCanceledException)
            {
                mutCanceled = true;
                throw;
            }
        });

        engine.Update("""
            q = Query("fetchData", {}, { fallback: "loading" })
            m = Mutation("saveItem", {})
            root = Button("Save", @Run(m))
            """, isStreaming: false);

        // Start mutation via ExecuteActionAsync
        var btn = Assert.IsType<OpenUINode>(engine.CurrentResult.Root);
        var plan = Assert.IsType<OpenUIActionPlan>(btn.GetProp("action"));
        var mutTask = engine.ExecuteActionAsync(plan);

        // Detaching view cancels pending queries only — must NOT cancel the in-flight mutation
        engine.CancelPendingQueries();
        mutGate.TrySetResult(OpenUIValue.FromString("saved"));
        await mutTask;
        Assert.False(mutCanceled);

        // Re-attaching view resumes queries
        engine.ResumeQueries();
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (Volatile.Read(ref queryCalls) < 2 && DateTime.UtcNow < deadline)
            await Task.Delay(20);
        Assert.True(Volatile.Read(ref queryCalls) >= 2);
    }

    [Fact]
    public void AlternatingOperatorNestingAndDeepValueComparer_DoNotStackOverflow()
    {
        // Build a 30-level alternating-operator expression (~15KB) that previously bypassed per-loop limits
        var inner = "1";
        for (var level = 0; level < 30; level++)
        {
            var op = (level % 3) switch { 0 => " + ", 1 => " * ", _ => " == " };
            inner = "(" + string.Join(op, Enumerable.Repeat(inner.Length > 200 ? "1" : inner, 20)) + ")";
        }
        var exprText = "a = " + string.Join(" || ", Enumerable.Repeat(inner, 10)) + "\nroot = Button(\"Go\", @Set($x, a))";

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        var r1 = engine.Update(exprText, isStreaming: false);
        var r2 = engine.Update(exprText, isStreaming: false);
        Assert.True(OpenUIValueComparer.DeepEquals(r1.Root, r2.Root));

        // Even a manually constructed 20,000-node deep BinaryExpr must compare iteratively without stack overflow
        ExprNode deepA = new NumberLiteralExpr(1);
        ExprNode deepB = new NumberLiteralExpr(1);
        for (var i = 0; i < 20_000; i++)
        {
            deepA = new BinaryExpr("+", deepA, new NumberLiteralExpr(1));
            deepB = new BinaryExpr("+", deepB, new NumberLiteralExpr(1));
        }
        Assert.True(OpenUIValueComparer.DeepEquals(new OpenUIReactiveAssign("$x", deepA), new OpenUIReactiveAssign("$x", deepB)));
        var deepC = new BinaryExpr("-", deepB, new NumberLiteralExpr(2));
        Assert.False(OpenUIValueComparer.DeepEquals(new OpenUIReactiveAssign("$x", deepA), new OpenUIReactiveAssign("$x", deepC)));
    }

    [Fact]
    public async Task OpenUIEngine_DynamicRefreshSeconds_ReconfiguresAndStopsPollingLoop()
    {
        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        var calls = 0;
        engine.RegisterTool("tick", (_, _) =>
        {
            var n = Interlocked.Increment(ref calls);
            return Task.FromResult<OpenUIValue>(OpenUIValue.FromNumber(n));
        });

        engine.Update("""
            $interval = 60
            q = Query("tick", {}, { fallback: 0 }, $interval)
            root = Text(q)
            """, isStreaming: false);

        // Wait for initial fetch
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (Volatile.Read(ref calls) < 1 && DateTime.UtcNow < deadline)
            await Task.Delay(15);
        Assert.Equal(1, Volatile.Read(ref calls));

        // Dynamically shorten interval to 0.06s: loop must be reconfigured and poll quickly
        engine.State.Set("$interval", OpenUIValue.FromNumber(0.06));
        deadline = DateTime.UtcNow.AddSeconds(2);
        while (Volatile.Read(ref calls) < 3 && DateTime.UtcNow < deadline)
            await Task.Delay(20);
        Assert.True(Volatile.Read(ref calls) >= 3);

        // Dynamically set interval to 0: loop must stop
        engine.State.Set("$interval", OpenUIValue.FromNumber(0));
        await Task.Delay(80);
        var settledCount = Volatile.Read(ref calls);
        await Task.Delay(250);
        Assert.Equal(settledCount, Volatile.Read(ref calls));
    }

    [Fact]
    public void LibVlcPlaybackEngine_CachesDesiredVolumeMuteRateBeforePlayerCreation()
    {
        using var engine = new LibVlcPlaybackEngine(enableVideo: false);
        engine.SetVolume(25);
        engine.SetMuted(true);
        engine.SetRate(1.5f);

        var t = typeof(LibVlcPlaybackEngine);
        var vol = (int)t.GetField("_desiredVolume", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(engine)!;
        var muted = (bool)t.GetField("_desiredMuted", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(engine)!;
        var rate = (float)t.GetField("_desiredRate", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(engine)!;

        Assert.Equal(25, vol);
        Assert.True(muted);
        Assert.Equal(1.5f, rate);
    }

    [Fact]
    public void ParserAstNodeBudget_40kShallowArray_DiscardsTruncatedStatementAndReportsError()
    {
        var hugeArray = "arr = [" + string.Join(",", Enumerable.Repeat("1", 40_000)) + "]\nroot = Text(@Count(arr))";
        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        var res = engine.Update(hugeArray, isStreaming: false);

        // Must explicitly report max-depth in CurrentResult.Errors and NOT retain a silently null-padded arr
        Assert.Contains(res.Errors, e => e.Code == "max-depth");
        Assert.False(res.Statements.ContainsKey("arr"));
    }

    [Fact]
    public void HtmlWebViewControl_InlineNavigationQueue_HandlesRapidABUpdatesAndBlocksForgedDataUris()
    {
        var t = typeof(HtmlWebViewControl);
        var isAboutBlank = t.GetMethod("IsAboutBlankUri", BindingFlags.NonPublic | BindingFlags.Static)!;
        var isDataHtml = t.GetMethod("IsDataHtmlUri", BindingFlags.NonPublic | BindingFlags.Static)!;
        var enqueue = t.GetMethod("EnqueuePendingInlineDoc", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var shouldAllow = t.GetMethod("ShouldAllowNavigation", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var pendingField = t.GetField("_pendingInlineDocs", BindingFlags.NonPublic | BindingFlags.Instance)!;

        Assert.True((bool)isAboutBlank.Invoke(null, [new Uri("about:blank")])!);
        Assert.False((bool)isAboutBlank.Invoke(null, [new Uri("about:srcdoc")])!);
        Assert.True((bool)isDataHtml.Invoke(null, [new Uri("data:text/html;charset=utf-8;base64,PGh0bWw+PC9odG1sPg==")])!);
        Assert.False((bool)isDataHtml.Invoke(null, [new Uri("data:text/javascript,alert(1)")])!);

        static Uri ToDataUri(string html) =>
            new("data:text/html;charset=utf-8;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(html)));

        // Use uninitialized instance with initialized _pendingInlineDocs list to test the navigation state machine
        var ctrl = (HtmlWebViewControl)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(t);
        pendingField.SetValue(ctrl, new List<string>());

        const string docA = "<!DOCTYPE html><html><body>A</body></html>";
        const string docB = "<!DOCTYPE html><html><body>B</body></html>";
        const string docEvil = "<!DOCTYPE html><html><body><script>evil()</script></body></html>";
        var uriA = ToDataUri(docA);
        var uriB = ToDataUri(docB);
        var uriEvil = ToDataUri(docEvil);

        // Scenario 1: Rapid A -> B where A starts first, gets cancelled, then B starts
        enqueue.Invoke(ctrl, [docA]);
        enqueue.Invoke(ctrl, [docB]);

        // Even while A and B are pending, forged data:text/html, external URL, and about:srcdoc are blocked
        Assert.False((bool)shouldAllow.Invoke(ctrl, [uriEvil, false])!);
        Assert.False((bool)shouldAllow.Invoke(ctrl, [new Uri("https://example.com"), false])!);
        Assert.False((bool)shouldAllow.Invoke(ctrl, [new Uri("about:srcdoc"), false])!);

        // about:blank is allowed without enabling forged data:text/html
        Assert.True((bool)shouldAllow.Invoke(ctrl, [new Uri("about:blank"), false])!);
        Assert.False((bool)shouldAllow.Invoke(ctrl, [uriEvil, false])!);

        // A arrives and is allowed (consumes A only, leaving B queued)
        Assert.True((bool)shouldAllow.Invoke(ctrl, [uriA, false])!);
        // B arrives after A was cancelled/superseded and is ALSO allowed
        Assert.True((bool)shouldAllow.Invoke(ctrl, [uriB, false])!);
        // After B is consumed, replaying either A or B is blocked
        Assert.False((bool)shouldAllow.Invoke(ctrl, [uriA, false])!);
        Assert.False((bool)shouldAllow.Invoke(ctrl, [uriB, false])!);

        // Scenario 2: Rapid A -> B where browser coalesces A and only B fires NavigationStarted
        enqueue.Invoke(ctrl, [docA]);
        enqueue.Invoke(ctrl, [docB]);
        Assert.True((bool)shouldAllow.Invoke(ctrl, [uriB, false])!);
        // Superseded A must also have been pruned when B matched
        Assert.False((bool)shouldAllow.Invoke(ctrl, [uriA, false])!);

        // Scenario 3: AllowNavigation = true still consumes matching pending docs so switching back to strict cannot replay them
        enqueue.Invoke(ctrl, [docA]);
        Assert.True((bool)shouldAllow.Invoke(ctrl, [uriA, true])!);
        Assert.False((bool)shouldAllow.Invoke(ctrl, [uriA, false])!);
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

    [Fact]
    public void FormScope_AncestorContainerRemoved_InvalidatesNestedValidators()
    {
        var formRoot = new StackPanel();
        var section = new StackPanel();
        var input = new TextBox();
        section.Children.Add(input);
        formRoot.Children.Add(section);

        var scope = new FormScope("form", formRoot);
        scope.RegisterValidator("field1", input, () => false);
        Assert.False(scope.ValidateAll());

        // Removing the ancestor section (not just the input itself) must invalidate the nested validator
        formRoot.Children.Remove(section);
        Assert.True(scope.ValidateAll());
    }

    [Fact]
    public void StandardLibrary_FormScope_InvalidatesNestedInputWhenParentContainerRemoved()
    {
        var lib = StandardLibrary.Create();
        using var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            $email = ""
            root = Form("signup", [
              Stack([
                Input("email", "Email", "text", { required: true }, $email)
              ])
            ], [
              Button("Submit", @ToAssistant("go"))
            ])
            """, isStreaming: false);

        FormScope? capturedScope = null;
        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) =>
            {
                if (c.CurrentForm is not null) capturedScope = c.CurrentForm;
                return v is OpenUINode n ? lib.Render(n, c) : null;
            },
            (_, _) => Task.CompletedTask,
            libraryKey: lib);

        var formStack = Assert.IsType<StackPanel>(ctx.ReconcileChild(res.Root, existing: null));
        Assert.NotNull(capturedScope);
        Assert.False(capturedScope!.ValidateAll());

        // Remove the enclosing Stack container holding the required Input
        var wrapperStack = Assert.IsType<StackPanel>(formStack.Children[0]);
        formStack.Children.Remove(wrapperStack);
        Assert.True(capturedScope.ValidateAll());
    }
}
