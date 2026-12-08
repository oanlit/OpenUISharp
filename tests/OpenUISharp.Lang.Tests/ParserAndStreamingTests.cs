using OpenUISharp.Lang.Parser;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public sealed class ParserAndStreamingTests
{
    private static OpenUILibrary CreateTestLibrary() => new OpenUILibrary { RootComponent = "Card" }
        .AddComponent(new OpenUIComponentSpec("Card", "Container", [new("children", "Component[]", IsRequired: true)]))
        .AddComponent(new OpenUIComponentSpec("Header", "Header", [new("title", "string", IsRequired: true), new("subtitle", "string")]))
        .AddComponent(new OpenUIComponentSpec("Metric", "KPI", [new("label", "string", IsRequired: true), new("value", "any", IsRequired: true)]));

    [Fact]
    public void ExtractsMarkdownFenceAndStripsComments()
    {
        const string raw = """
            Here is your dashboard:

            ```openui
            // Root card
            root = Card([header])
            # Title line
            header = Header("Revenue", "Q4")
            ```

            ```openui-js
            console.log("should be skipped");
            ```
            """;

        var engine = new OpenUIEngine(CreateTestLibrary());
        var result = engine.Update(raw, isStreaming: false);

        Assert.NotNull(result.Root);
        Assert.Equal("Card", result.Root!.TypeName);
        var children = Assert.IsType<OpenUIArray>(result.Root.GetProp("children"));
        var header = Assert.IsType<OpenUIElement>(children.Items[0]);
        Assert.Equal("Revenue", header.GetProp("title").ToDisplayString());
        Assert.Equal("Q4", header.GetProp("subtitle").ToDisplayString());
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void ParsesMultilineTernaryAndForwardReferences()
    {
        const string code = """
            root = Card([status])
            $count = 3
            status = $count > 0
              ? Header("Active", "Items ready")
              : Header("Empty")
            """;

        var engine = new OpenUIEngine(CreateTestLibrary());
        var res = engine.Update(code, isStreaming: false);

        var card = Assert.IsType<OpenUIElement>(res.Root);
        var children = Assert.IsType<OpenUIArray>(card.GetProp("children"));
        var header = Assert.IsType<OpenUIElement>(children.Items[0]);
        Assert.Equal("Active", header.GetProp("title").ToDisplayString());
    }

    [Fact]
    public void StreamingChunkByChunkEqualsBatchParse()
    {
        const string full = """
            root = Card([header, m1, m2])
            header = Header("Support Overview", "Today")
            m1 = Metric("Open", 12)
            m2 = Metric("Closed", 8)
            """;

        var lib = CreateTestLibrary();
        var streamingEngine = new OpenUIEngine(lib);
        for (var i = 1; i < full.Length; i += 7)
        {
            var partial = streamingEngine.Update(full[..i], isStreaming: true);
            // Must never throw and never report fatal errors while streaming
            Assert.NotNull(partial);
        }

        var streamFinal = streamingEngine.Update(full, isStreaming: false);
        var batchFinal = new OpenUIEngine(lib).Update(full, isStreaming: false);

        Assert.Equal(batchFinal.Root!.ToJsonNode()!.ToJsonString(), streamFinal.Root!.ToJsonNode()!.ToJsonString());
        Assert.Empty(streamFinal.Errors);
    }

    [Fact]
    public void IncrementalEditMergerReplacesDeletesAndGarbageCollects()
    {
        const string baseProgram = """
            root = Card([header, oldMetric])
            header = Header("Monthly")
            oldMetric = Metric("Legacy", 10)
            """;

        const string patch = """
            root = Card([header, newMetric])
            header = Header("Weekly")
            newMetric = Metric("Fresh", 42)
            """;

        var merged = EditMerger.Merge(baseProgram, patch);
        Assert.Contains("Header(\"Weekly\")", merged);
        Assert.Contains("newMetric = Metric(\"Fresh\", 42)", merged);
        Assert.DoesNotContain("oldMetric", merged);
    }
}
