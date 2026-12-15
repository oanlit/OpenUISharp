using OpenUISharp.Lang.Lexer;
using OpenUISharp.Lang.Parser;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public class RobustnessAndLifecycleTests
{
    private static OpenUILibrary CreateLibrary()
    {
        var lib = new OpenUILibrary { RootComponent = "Col" };
        lib.AddComponent(new OpenUIComponentSpec("Col", "Column", [new("children", "Component[]", IsRequired: true)]));
        lib.AddComponent(new OpenUIComponentSpec("Text", "Text", [new("text", "string", IsRequired: true)]));
        lib.AddComponent(new OpenUIComponentSpec("Button", "Button",
        [
            new("label", "string", IsRequired: true),
            new("action", "ActionExpression", IsAction: true)
        ]));
        return lib;
    }

    [Fact]
    public void ValueComparerChecksPositionalArgsWithoutLibrary()
    {
        var engine = new OpenUIEngine(library: null);
        var a = engine.Update("""
            root = Col([t])
            t = Text("A")
            """).Root!;
        var b = engine.Update("""
            root = Col([t])
            t = Text("B")
            """).Root!;
        var a2 = engine.Update("""
            root = Col([t])
            t = Text("A")
            """).Root!;

        Assert.False(OpenUIValueComparer.DeepEquals(a, b));
        Assert.True(OpenUIValueComparer.DeepEquals(a, a2));
    }

    [Fact]
    public void ParserReportsGarbageAndUnsupportedNamedArgs()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update("""
            root = Col([t])
            t = Text(text: "hi")
            this is garbage
            """, isStreaming: false);

        Assert.Contains(res.Errors, e => e.Code == "named-args-unsupported");
        Assert.Contains(res.Errors, e => e.Code == "expected-assign");

        // Trailing incomplete statement while streaming must not emit premature syntax errors
        var streaming = OpenUIParser.Parse("root = Col([t])\nt = Text(\"hi\")\npartial", isStreaming: true);
        Assert.Empty(streaming.Diagnostics!);
    }

    [Fact]
    public void EvaluatorReportsNonFunctionActionStep()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update("""
            root = Col([btn])
            btn = Button("Go", Action([OpenUrl("https://openui.com")]))
            """, isStreaming: false);

        Assert.Contains(res.Errors, e => e.Code == "invalid-action-step");
    }

    [Fact]
    public async Task EnginePrunesStaleStateAndInvalidatesChangedQueries()
    {
        var callCount = 0;
        var engine = new OpenUIEngine(CreateLibrary());
        engine.RegisterTool("fetchUser", (args, _) =>
        {
            Interlocked.Increment(ref callCount);
            var id = args.Get("id").ToDisplayString();
            return Task.FromResult<OpenUIValue>(OpenUIValue.FromString($"user:{id}"));
        });

        engine.Update("""
            $temp = "stale"
            q = Query("fetchUser", { id: "1" })
            root = Col([Text(q.data)])
            """, isStreaming: false);
        await Task.Delay(50);

        Assert.Equal("stale", engine.State.Get("$temp").ToDisplayString());
        Assert.Equal(1, callCount);

        // Same program again -> query result is cached, tool not called a second time
        engine.Update("""
            $temp = "stale"
            q = Query("fetchUser", { id: "1" })
            root = Col([Text(q.data)])
            """, isStreaming: false);
        await Task.Delay(50);
        Assert.Equal(1, callCount);

        // Updated program removes $temp and changes Query args -> $temp pruned, query re-fetched
        engine.Update("""
            q = Query("fetchUser", { id: "2" })
            root = Col([Text(q.data)])
            """, isStreaming: false);
        await Task.Delay(50);

        Assert.True(engine.State.Get("$temp") is OpenUINull);
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task EngineDiscardsOutdatedInFlightQueryResults()
    {
        var firstStarted = new TaskCompletionSource();
        var releaseFirst = new TaskCompletionSource();
        var engine = new OpenUIEngine(CreateLibrary());
        engine.RegisterTool("slow", async (args, ct) =>
        {
            var id = args.Get("id").ToDisplayString();
            if (id == "1")
            {
                firstStarted.TrySetResult();
                await releaseFirst.Task;
                return OpenUIValue.FromString("old-result");
            }
            return OpenUIValue.FromString("new-result");
        });

        engine.Update("""
            q = Query("slow", { id: "1" })
            root = Col([Text(q)])
            """, isStreaming: false);
        await firstStarted.Task;

        // Second Update finishes before first query resolves
        engine.Update("""
            q = Query("slow", { id: "2" })
            root = Col([Text(q)])
            """, isStreaming: false);
        await Task.Delay(50);

        releaseFirst.TrySetResult();
        await Task.Delay(50);

        var textNode = (OpenUINode)((OpenUIArray)engine.CurrentResult.Root!.GetProp("children")).Items[0];
        Assert.Equal("new-result", textNode.GetProp("text").ToDisplayString());
    }

    [Fact]
    public void EngineGuardsAgainstStateChangedReentrancy()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var updates = 0;
        engine.Updated += _ =>
        {
            updates++;
            if (updates == 1)
                engine.State.Set("$x", OpenUIValue.FromNumber(42));
        };

        engine.Update("""
            $x = 1
            root = Col([Text($x)])
            """, isStreaming: false);

        Assert.Equal(2, updates);
        Assert.Equal(42d, engine.State.Get("$x").ToNumber());
    }

    [Fact]
    public async Task ExecuteActionAsyncSurfacesEvaluationErrors()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var captured = new List<OpenUIError>();
        engine.ActionErrors += errs => captured.AddRange(errs);

        var res = engine.Update("""
            root = Col([btn])
            btn = Button("Go", @ToAssistant(@UnknownFn()))
            """, isStreaming: false);

        var btn = (OpenUINode)((OpenUIArray)res.Root!.GetProp("children")).Items[0];
        var plan = Assert.IsType<OpenUIActionPlan>(btn.GetProp("action"));

        await engine.ExecuteActionAsync(plan);
        Assert.NotEmpty(captured);
    }

    [Fact]
    public void ValidatorRejectsTrailingGarbageInNumericAndNonNumericMinMax()
    {
        var numRules = new OpenUIObject(new Dictionary<string, OpenUIValue>
        {
            ["numeric"] = OpenUIValue.True
        });
        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromString("123abc"), numRules));
        Assert.Null(OpenUIValidator.Validate(OpenUIValue.FromString("42.5"), numRules));

        var negMinRules = new OpenUIObject(new Dictionary<string, OpenUIValue>
        {
            ["min"] = OpenUIValue.FromNumber(-5)
        });
        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromString("abc"), negMinRules));
        Assert.Null(OpenUIValidator.Validate(OpenUIValue.FromString("42.5"), negMinRules));
    }

    [Fact]
    public void EvaluatorMemoizesValueStatementsAcrossMultipleReferences()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update("""
            rand = @Shuffle([1, 2, 3, 4, 5, 6, 7, 8])
            root = Col([Text(@Join(rand, ",")), Text(@Join(rand, ","))])
            """, isStreaming: false);

        var items = ((OpenUIArray)res.Root!.GetProp("children")).Items;
        var first = ((OpenUINode)items[0]).GetProp("text").ToDisplayString();
        var second = ((OpenUINode)items[1]).GetProp("text").ToDisplayString();
        Assert.Equal(first, second);
    }

    [Fact]
    public void LibraryCustomFunctionOverridesBuiltinAndBuiltinsAreCaseInsensitive()
    {
        var lib = CreateLibrary();
        lib.AddFunction(new OpenUIFunctionSpec(
            "Count",
            "Custom override",
            [new("list", "any[]", true)],
            "number",
            _ => OpenUIValue.FromNumber(999)));

        var customEngine = new OpenUIEngine(lib);
        var customRes = customEngine.Update("""
            root = Col([Text(@Count([1, 2, 3]))])
            """, isStreaming: false);
        var customText = ((OpenUINode)((OpenUIArray)customRes.Root!.GetProp("children")).Items[0]).GetProp("text").ToDisplayString();
        Assert.Equal("999", customText);

        var defaultEngine = new OpenUIEngine(CreateLibrary());
        var defaultRes = defaultEngine.Update("""
            root = Col([Text(@count([1, 2, 3])), Text(@upper("hi"))])
            """, isStreaming: false);
        var children = ((OpenUIArray)defaultRes.Root!.GetProp("children")).Items;
        Assert.Equal("3", ((OpenUINode)children[0]).GetProp("text").ToDisplayString());
        Assert.Equal("HI", ((OpenUINode)children[1]).GetProp("text").ToDisplayString());
    }

    [Fact]
    public void StateStoreDeepEqualDedupAndSafeHydrateFromJson()
    {
        var store = new OpenUIStateStore();
        var events = 0;
        store.StateChanged += (_, _) => events++;

        store.Set("$list", new OpenUIArray([OpenUIValue.FromNumber(1), OpenUIValue.FromNumber(2)]));
        Assert.Equal(1, events);

        store.Set("$list", new OpenUIArray([OpenUIValue.FromNumber(1), OpenUIValue.FromNumber(2)]));
        Assert.Equal(1, events);

        store.HydrateFromJson("{bad json");
        Assert.Equal(1, events);

        store.HydrateFromJson("{\"$x\": 99}");
        Assert.Equal(99d, store.Get("$x").ToNumber());
        Assert.Equal(2, events);
    }

    [Fact]
    public async Task EngineRequeriesWhenStateDependencyChangesAndSupportsDispose()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var calls = new List<string>();
        engine.RegisterTool("fetch", (args, _) =>
        {
            var region = args.Get("region").ToDisplayString();
            calls.Add(region);
            return Task.FromResult<OpenUIValue>(OpenUIValue.FromString($"data:{region}"));
        });

        engine.Update("""
            $region = "US"
            q = Query("fetch", { region: $region })
            root = Col([Text(q)])
            """, isStreaming: false);
        await Task.Delay(50);

        Assert.Single(calls);
        Assert.Equal("US", calls[0]);

        engine.State.Set("$region", OpenUIValue.FromString("EU"));
        await Task.Delay(50);

        Assert.Equal(2, calls.Count);
        Assert.Equal("EU", calls[1]);
        var textNode = (OpenUINode)((OpenUIArray)engine.CurrentResult.Root!.GetProp("children")).Items[0];
        Assert.Equal("data:EU", textNode.GetProp("text").ToDisplayString());

        // Dispose cancels & ignores any further in-flight completions
        var gate = new TaskCompletionSource();
        var canceled = false;
        engine.RegisterTool("fetch", async (args, ct) =>
        {
            ct.Register(() => canceled = true);
            await gate.Task;
            return OpenUIValue.FromString("after-dispose");
        });

        engine.State.Set("$region", OpenUIValue.FromString("APAC"));
        await Task.Delay(20);
        engine.Dispose();
        gate.TrySetResult();
        await Task.Delay(30);

        Assert.True(canceled);
    }

    [Fact]
    public void LexerHandlesSingleAmpersandPipeAndTruncatedExponent()
    {
        var tokens = OpenUILexer.Tokenize("a & b | c");
        Assert.Contains(tokens, t => t.Kind == TokenKind.Invalid && t.Text == "&");
        Assert.Contains(tokens, t => t.Kind == TokenKind.Invalid && t.Text == "|");
        Assert.DoesNotContain(tokens, t => t.Kind == TokenKind.And || t.Kind == TokenKind.Or);

        var numTokens = OpenUILexer.Tokenize("1e+");
        Assert.Equal(TokenKind.Number, numTokens[0].Kind);
        Assert.Equal(1d, numTokens[0].NumericValue);
    }

    [Fact]
    public void SortUsesDeterministicOrdinalOrder()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update("""
            root = Col([Text(@Join(@Sort(["b", "B", "a"], "", "asc"), ","))])
            """, isStreaming: false);

        var text = ((OpenUINode)((OpenUIArray)res.Root!.GetProp("children")).Items[0]).GetProp("text").ToDisplayString();
        Assert.Equal("B,a,b", text);
    }
}
