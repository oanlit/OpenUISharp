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
    public void ParserRecordsDiagnosticsSkipsInvalidLinesAndReportsParseFailedWhenEmpty()
    {
        // Spec §1.4: lines without `name = expr` are skipped without error in Errors,
        // while OpenUIProgram.Diagnostics exposes them for host tooling.
        var program = OpenUIParser.Parse("""
            root = Col([t])
            t = Text(text: "hi")
            this is garbage
            """, isStreaming: false);

        Assert.Contains(program.Diagnostics!, d => d.Code == "named-args-unsupported");
        Assert.Contains(program.Diagnostics!, d => d.Code == "expected-assign");

        // Spec §8.2: non-empty response yielding 0 statements reports fatal `parse-failed`.
        var engine = new OpenUIEngine(CreateLibrary());
        var failed = engine.Update("this is only prose with no statements", isStreaming: false);
        Assert.Null(failed.Root);
        Assert.Contains(failed.Errors, e => e.Code == "parse-failed");

        // Trailing incomplete statement while streaming must not emit premature diagnostics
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
    public async Task EnginePreservesStateAcrossReparsesAndInvalidatesChangedQueries()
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
            $temp = "kept"
            q = Query("fetchUser", { id: "1" })
            root = Col([Text(q.data)])
            """, isStreaming: false);
        await Task.Delay(50);

        Assert.Equal("kept", engine.State.Get("$temp").ToDisplayString());
        Assert.Equal(1, callCount);

        // Same program again -> query result is cached, tool not called a second time
        engine.Update("""
            $temp = "kept"
            q = Query("fetchUser", { id: "1" })
            root = Col([Text(q.data)])
            """, isStreaming: false);
        await Task.Delay(50);
        Assert.Equal(1, callCount);

        // Spec §5.1 & §7: re-parsing never deletes a key from state store; changed Query args trigger re-fetch
        engine.Update("""
            q = Query("fetchUser", { id: "2" })
            root = Col([Text(q.data)])
            """, isStreaming: false);
        await Task.Delay(50);

        Assert.Equal("kept", engine.State.Get("$temp").ToDisplayString());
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
    public void ValidatorMatchesSpecNumericParseFloatAndMinMax()
    {
        // Spec §5.4: numeric uses ECMAScript parseFloat semantics (`"12abc"` passes, `"abc"` fails)
        var numRules = new OpenUIObject(new Dictionary<string, OpenUIValue>
        {
            ["numeric"] = OpenUIValue.True
        });
        Assert.Null(OpenUIValidator.Validate(OpenUIValue.FromString("12abc"), numRules));
        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromString("abc"), numRules));
        Assert.Null(OpenUIValidator.Validate(OpenUIValue.FromString("42.5"), numRules));

        // min/max skip non-numeric strings rather than coercing them to 0
        var negMinRules = new OpenUIObject(new Dictionary<string, OpenUIValue>
        {
            ["min"] = OpenUIValue.FromNumber(-5)
        });
        Assert.Null(OpenUIValidator.Validate(OpenUIValue.FromString("abc"), negMinRules));
        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromString("-10"), negMinRules));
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
    public void BuiltinsTakePriorityOverCustomFunctionsAndAreCaseInsensitive()
    {
        // Spec §3.6: Built-ins are looked up first; custom functions cannot shadow built-ins.
        var lib = CreateLibrary();
        lib.AddFunction(new OpenUIFunctionSpec(
            "Count",
            "Shadow attempt",
            [new("list", "any[]", true)],
            "number",
            _ => OpenUIValue.FromNumber(999)));
        lib.AddFunction(new OpenUIFunctionSpec(
            "DoubleIt",
            "Custom function",
            [new("n", "number", true)],
            "number",
            args => OpenUIValue.FromNumber(args[0].ToNumber() * 2)));

        var engine = new OpenUIEngine(lib);
        var res = engine.Update("""
            root = Col([Text(@Count([1, 2, 3])), Text(@count([1, 2, 3])), Text(@upper("hi")), Text(@DoubleIt(21))])
            """, isStreaming: false);
        var children = ((OpenUIArray)res.Root!.GetProp("children")).Items;
        Assert.Equal("3", ((OpenUINode)children[0]).GetProp("text").ToDisplayString());
        Assert.Equal("3", ((OpenUINode)children[1]).GetProp("text").ToDisplayString());
        Assert.Equal("HI", ((OpenUINode)children[2]).GetProp("text").ToDisplayString());
        Assert.Equal("42", ((OpenUINode)children[3]).GetProp("text").ToDisplayString());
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
    public void LexerMatchesSpecSingleAmpersandPipeAndSortLocale()
    {
        // Spec §1.3: single `&` or `|` means `&&` or `||`
        var tokens = OpenUILexer.Tokenize("a & b | c");
        Assert.Contains(tokens, t => t.Kind == TokenKind.And);
        Assert.Contains(tokens, t => t.Kind == TokenKind.Or);

        // Spec §3.4: @Sort compares non-numeric strings with locale collation (`a` before `B`)
        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update("""
            root = Col([Text(@Join(@Sort(["b", "B", "a"], "", "asc"), ","))])
            """, isStreaming: false);

        var text = ((OpenUINode)((OpenUIArray)res.Root!.GetProp("children")).Items[0]).GetProp("text").ToDisplayString();
        Assert.StartsWith("a,", text);
    }

    [Fact]
    public void MessageProtocolExtractsLastContentAndStripsContextSection()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update("""
            ]]>openui:content?library=demo%401.0.0
            root = Col([Text("Old Attempt")])
            ]]>openui:content?library=demo%401.0.0
            root = Col([Text("Final Answer")])
            ]]>openui:context
            {"formState":{"note":"rush"}}
            ]]>openui:end
            """, isStreaming: false);

        var text = ((OpenUINode)((OpenUIArray)res.Root!.GetProp("children")).Items[0]).GetProp("text").ToDisplayString();
        Assert.Equal("Final Answer", text);
        Assert.Empty(res.Errors);
    }

    [Fact]
    public async Task EngineReportsToolNotFoundAndRejectsConcurrentMutationRun()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        engine.Update("""
            q = Query("missingTool", {}, "fallback")
            root = Col([Text(q)])
            """, isStreaming: false);

        Assert.Contains(engine.CurrentResult.Errors, e => e.Code == "tool-not-found");

        // Spec §6.2: While a Mutation is loading, a second run is rejected
        var gate = new TaskCompletionSource();
        var runCount = 0;
        engine.RegisterTool("save", async (_, _) =>
        {
            Interlocked.Increment(ref runCount);
            await gate.Task;
            return OpenUIValue.FromString("ok");
        });

        var res = engine.Update("""
            saveMut = Mutation("save", {})
            btn = Button("Save", @Run(saveMut))
            root = Col([btn])
            """, isStreaming: false);

        var btn = (OpenUINode)((OpenUIArray)res.Root!.GetProp("children")).Items[0];
        var plan = Assert.IsType<OpenUIActionPlan>(btn.GetProp("action"));

        var firstRun = engine.ExecuteActionAsync(plan);
        await Task.Delay(20);
        await engine.ExecuteActionAsync(plan); // Rejected while loading
        gate.TrySetResult();
        await firstRun;

        Assert.Equal(1, runCount);
    }
}
