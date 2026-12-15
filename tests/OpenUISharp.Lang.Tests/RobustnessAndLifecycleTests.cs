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
    public void EvaluatorEvaluatesReferencesSeparatelyAndInitializesStateDefaultsOncePerParse()
    {
        // Spec §2.3 & §5.1: $s evaluates `total` while `$a` (declared later) is still null (0),
        // and `root` must NOT reuse any cached `0` for `total` — it must evaluate `total` to 10!
        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update("""
            $s = total
            $a = 5
            total = $a * 2
            root = Col([Text(total), Text($s)])
            """, isStreaming: false);

        var items = ((OpenUIArray)res.Root!.GetProp("children")).Items;
        Assert.Equal("10", ((OpenUINode)items[0]).GetProp("text").ToDisplayString());
        Assert.Equal("0", ((OpenUINode)items[1]).GetProp("text").ToDisplayString());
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

    [Fact]
    public async Task UpdateResetsStuckMutationLoadingStateAndRunQueryDoesNotBlock()
    {
        var firstGate = new TaskCompletionSource();
        var runCount = 0;
        var engine = new OpenUIEngine(CreateLibrary());
        engine.RegisterTool("save", async (_, ct) =>
        {
            var n = Interlocked.Increment(ref runCount);
            if (n == 1)
            {
                await firstGate.Task;
                return OpenUIValue.FromString("old");
            }
            return OpenUIValue.FromString("new");
        });

        var res1 = engine.Update("""
            saveMut = Mutation("save", {})
            btn = Button("Save", @Run(saveMut))
            root = Col([btn])
            """, isStreaming: false);
        var plan1 = Assert.IsType<OpenUIActionPlan>(((OpenUINode)((OpenUIArray)res1.Root!.GetProp("children")).Items[0]).GetProp("action"));

        var firstRun = engine.ExecuteActionAsync(plan1);
        await Task.Delay(20);

        // Update before first mutation resolves -> loading state must reset so new @Run is not stuck
        var res2 = engine.Update("""
            saveMut = Mutation("save", {})
            btn = Button("Save", @Run(saveMut))
            root = Col([btn])
            """, isStreaming: false);
        var plan2 = Assert.IsType<OpenUIActionPlan>(((OpenUINode)((OpenUIArray)res2.Root!.GetProp("children")).Items[0]).GetProp("action"));

        await engine.ExecuteActionAsync(plan2);
        firstGate.TrySetResult();
        await firstRun;

        Assert.Equal(2, runCount);

        // Spec §6.3: @Run(query) does not block subsequent actions in Action([...])
        var queryGate = new TaskCompletionSource();
        engine.RegisterTool("slowQ", async (_, _) =>
        {
            await queryGate.Task;
            return OpenUIValue.FromString("done");
        });
        var events = new List<OpenUIActionEvent>();
        engine.OnAction += e => events.Add(e);

        var res3 = engine.Update("""
            q = Query("slowQ", {}, "init")
            btn = Button("Go", Action([@Run(q), @ToAssistant("immediate")]))
            root = Col([btn])
            """, isStreaming: false);
        await Task.Delay(20);
        var plan3 = Assert.IsType<OpenUIActionPlan>(((OpenUINode)((OpenUIArray)res3.Root!.GetProp("children")).Items[0]).GetProp("action"));
        await engine.ExecuteActionAsync(plan3);

        Assert.Single(events);
        Assert.Equal("immediate", events[0].HumanFriendlyMessage);
        queryGate.TrySetResult();
    }

    [Fact]
    public async Task QueryDepsWaitDetectCyclesAndReportToolError()
    {
        var order = new List<string>();
        var engine = new OpenUIEngine(CreateLibrary());
        engine.RegisterTool("first", async (_, _) =>
        {
            await Task.Delay(30);
            order.Add("first");
            return new OpenUIObject(new Dictionary<string, OpenUIValue> { ["id"] = OpenUIValue.FromString("42") });
        });
        engine.RegisterTool("second", (args, _) =>
        {
            order.Add($"second:{args.Get("id").ToDisplayString()}");
            return Task.FromResult<OpenUIValue>(OpenUIValue.FromString("ok"));
        });
        engine.RegisterTool("boom", (_, _) => throw new InvalidOperationException("tool exploded"));

        engine.Update("""
            q1 = Query("first", {})
            q2 = Query("second", { id: q1.id })
            root = Col([Text(q2)])
            """, isStreaming: false);
        await Task.Delay(120);

        Assert.Equal(["first", "second:42"], order);

        // Cyclic queries report `query-cycle`
        engine.Update("""
            qa = Query("second", { id: qb })
            qb = Query("second", { id: qa })
            root = Col([Text(qa)])
            """, isStreaming: false);
        await Task.Delay(30);
        Assert.Contains(engine.CurrentResult.Errors, e => e.Code == "query-cycle");

        // Throwing query handler reports `tool-error`
        engine.Update("""
            qf = Query("boom", {}, "fallback")
            root = Col([Text(qf)])
            """, isStreaming: false);
        await Task.Delay(50);
        Assert.Contains(engine.CurrentResult.Errors, e => e.Code == "tool-error");
    }

    [Fact]
    public async Task CustomActionTypeMismatchDefaultsAndReactiveAssignWorkPerSpec()
    {
        var lib = CreateLibrary();
        lib.AddComponent(new OpenUIComponentSpec("Badge", "Badge",
        [
            new("label", "string", IsRequired: true, DefaultValue: OpenUIValue.FromString("DefaultLabel")),
            new("tone", "string", EnumValues: ["info", "warn"])
        ]));
        lib.AddAction(new OpenUIActionSpec("CopyText", "Copy", [new("text", "string", IsRequired: true)]));

        var engine = new OpenUIEngine(lib);
        var events = new List<OpenUIActionEvent>();
        engine.OnAction += e => events.Add(e);

        var res = engine.Update("""
            computed = 1 + Query("x", {})
            b1 = Badge(null, "bad-enum")
            btn = Button("Copy", @CopyText("hello"))
            root = Col([b1, btn])
            """, isStreaming: false);

        // Computed Query returns null with NO `inline-reserved` error (§2.1)
        Assert.DoesNotContain(res.Errors, e => e.Code == "inline-reserved");
        // Invalid enum triggers `type-mismatch`
        Assert.Contains(res.Errors, e => e.Code == "type-mismatch");
        // DefaultValue fills null required prop
        var b1 = (OpenUINode)((OpenUIArray)res.Root!.GetProp("children")).Items[0];
        Assert.Equal("DefaultLabel", b1.GetProp("label").ToDisplayString());

        // Standalone custom action packs params by schema param name
        var btn = (OpenUINode)((OpenUIArray)res.Root!.GetProp("children")).Items[1];
        var plan = Assert.IsType<OpenUIActionPlan>(btn.GetProp("action"));
        await engine.ExecuteActionAsync(plan);
        Assert.Single(events);
        Assert.Equal("CopyText", events[0].Type);
        Assert.Equal("hello", events[0].Params["text"].ToDisplayString());

        // Inline reactive assign `$x = $x + 1` parses to OpenUIReactiveAssign
        var assignRes = engine.Update("""
            $x = 1
            root = Col([Text($x = $x + 1)])
            """, isStreaming: false);
        var textNode = (OpenUINode)((OpenUIArray)assignRes.Root!.GetProp("children")).Items[0];
        Assert.IsType<OpenUIReactiveAssign>(textNode.GetProp("text"));
    }

    [Fact]
    public void StreamingPendingStateDefaultIsReplacedWhenFullStatementArrives()
    {
        var engine = new OpenUIEngine(CreateLibrary());

        // Chunk 1: pending statement without trailing newline (WasImplicitlyClosed == false, IsPending == true)
        engine.Update("$x = 1", isStreaming: true);
        Assert.Equal(1d, engine.State.Get("$x").ToNumber());

        // Chunk 2: expression completes -> default MUST update from 1 to 3 (spec §4 rule 6)
        engine.Update("$x = 1 + 2\nroot = Col([Text($x)])", isStreaming: true);
        Assert.Equal(3d, engine.State.Get("$x").ToNumber());

        engine.Update("$x = 1 + 2\nroot = Col([Text($x)])", isStreaming: false);
        Assert.Equal(3d, engine.State.Get("$x").ToNumber());
    }

    [Fact]
    public void EvaluateReactiveAssignReadsDollarValueAndDeepEqualsMatches()
    {
        var engine = new OpenUIEngine(CreateLibrary());
        var res1 = engine.Update("""
            $x = 1
            root = Col([Text($x = $value * 10)])
            """, isStreaming: false);
        var res2 = engine.Update("""
            $x = 1
            root = Col([Text($x = $value * 10)])
            """, isStreaming: false);

        var assign1 = Assert.IsType<OpenUIReactiveAssign>(((OpenUINode)((OpenUIArray)res1.Root!.GetProp("children")).Items[0]).GetProp("text"));
        var assign2 = Assert.IsType<OpenUIReactiveAssign>(((OpenUINode)((OpenUIArray)res2.Root!.GetProp("children")).Items[0]).GetProp("text"));
        Assert.True(OpenUIValueComparer.DeepEquals(assign1, assign2));

        var evaluator = new OpenUIEvaluator(CreateLibrary(), engine.State);
        evaluator.EvaluateReactiveAssign(assign1, OpenUIValue.FromNumber(4), res1.Statements);
        Assert.Equal(40d, engine.State.Get("$x").ToNumber());
    }

    [Fact]
    public async Task DroppedRefOmittedFromArrayAndCyclicQueryClearsStaleCache()
    {
        var lib = CreateLibrary();
        lib.AddComponent(new OpenUIComponentSpec("NeedNum", "Needs number", [new("n", "number", IsRequired: true)]));
        var engine = new OpenUIEngine(lib);

        // bad is a dropped invalid component referenced via IdentifierExpr -> omitted from Col's array
        var res = engine.Update("""
            bad = NeedNum("not-a-number")
            ok = Text("good")
            root = Col([bad, ok])
            """, isStreaming: false);
        var items = ((OpenUIArray)res.Root!.GetProp("children")).Items;
        Assert.Single(items);
        Assert.Equal("good", ((OpenUINode)items[0]).GetProp("text").ToDisplayString());

        // Cached query becomes cyclic -> stale cached result cleared, falls back to default
        engine.RegisterTool("fetch", (_, _) => Task.FromResult<OpenUIValue>(OpenUIValue.FromString("cached-ok")));
        engine.Update("""
            qa = Query("fetch", {}, "default-val")
            root = Col([Text(qa)])
            """, isStreaming: false);
        await Task.Delay(50);
        Assert.Equal("cached-ok", ((OpenUINode)((OpenUIArray)engine.CurrentResult.Root!.GetProp("children")).Items[0]).GetProp("text").ToDisplayString());

        engine.Update("""
            qa = Query("fetch", { x: qb }, "default-val")
            qb = Query("fetch", { x: qa }, "default-b")
            root = Col([Text(qa)])
            """, isStreaming: false);
        await Task.Delay(50);
        Assert.Equal("default-val", ((OpenUINode)((OpenUIArray)engine.CurrentResult.Root!.GetProp("children")).Items[0]).GetProp("text").ToDisplayString());
        Assert.Contains(engine.CurrentResult.Errors, e => e.Code == "query-cycle");
    }

    [Fact]
    public void LibrarySpecEmitsValidJsonSchemaAndUnifiedOtherGroup()
    {
        var lib = CreateLibrary();
        lib.AddAction(new OpenUIActionSpec("CopyText", "Copy", [new("text", "string", IsRequired: true)]));
        var specJson = lib.ToSpecJson();
        var prompt = lib.Prompt(new OpenUILibraryPromptOptions(Bindings: false, ToolCalls: false));

        Assert.Contains("\"type\": \"array\"", specJson);
        Assert.Contains("\"$ref\": \"#/$defs/ActionExpression\"", specJson);
        Assert.Contains("\"actions\":", specJson);
        Assert.Contains("\"name\": \"Other\"", specJson);
        Assert.Contains("### Other", prompt);
        Assert.DoesNotContain("$count = 1", prompt);
        Assert.DoesNotContain("Query(tool", prompt);
    }
}
