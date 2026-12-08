using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public sealed class EvaluatorAndStateTests
{
    private static OpenUILibrary CreateTestLibrary() => new OpenUILibrary { RootComponent = "Col" }
        .AddComponent(new OpenUIComponentSpec("Col", "Column", [new("children", "Component[]", IsRequired: true)]))
        .AddComponent(new OpenUIComponentSpec("Text", "Text", [new("text", "string", IsRequired: true)]))
        .AddComponent(new OpenUIComponentSpec("Input", "Input", [
            new("name", "string", IsRequired: true),
            new("value", "string", IsBindable: true)
        ]));

    [Fact]
    public void EvaluatesBuiltinFunctionsPluckAndEach()
    {
        const string code = """
            root = Col([summary, items])
            rows = [
              { name: "Alpha", score: 80, active: true },
              { name: "Beta", score: 45, active: false },
              { name: "Gamma", score: 95, active: true }
            ]
            activeRows = @Filter(rows, "active", "==", true)
            ordered = @Sort(activeRows, "score", "desc")
            total = @Sum(ordered.score)
            avg = @Round(@Avg(ordered.score), 1)
            summary = Text("Count=" + @Count(ordered) + ",Sum=" + total + ",Avg=" + avg + ",Top=" + @First(ordered).name)
            items = Col(@Each(ordered, "r", Text(r.name + ":" + r.score)))
            """;

        var engine = new OpenUIEngine(CreateTestLibrary());
        var res = engine.Update(code, isStreaming: false);

        var col = Assert.IsType<OpenUIElement>(res.Root);
        var children = Assert.IsType<OpenUIArray>(col.GetProp("children"));
        var summary = Assert.IsType<OpenUIElement>(children.Items[0]);
        Assert.Equal("Count=2,Sum=175,Avg=87.5,Top=Gamma", summary.GetProp("text").ToDisplayString());

        var itemsCol = Assert.IsType<OpenUIElement>(children.Items[1]);
        var itemNodes = Assert.IsType<OpenUIArray>(itemsCol.GetProp("children"));
        Assert.Equal(2, itemNodes.Items.Count);
        Assert.Equal("Gamma:95", ((OpenUIElement)itemNodes.Items[0]).GetProp("text").ToDisplayString());
        Assert.Equal("Alpha:80", ((OpenUIElement)itemNodes.Items[1]).GetProp("text").ToDisplayString());
    }

    [Fact]
    public void ReactiveStatePreservesUserInputAcrossReparses()
    {
        const string code = """
            root = Col([inp, preview])
            $name = "Initial"
            inp = Input("user", $name)
            preview = Text("Hello " + $name)
            """;

        var engine = new OpenUIEngine(CreateTestLibrary());
        engine.Update(code, isStreaming: false);

        // User edits $name
        engine.State.Set("$name", OpenUIValue.FromString("LinTao"));
        var preview1 = ((OpenUIElement)((OpenUIArray)engine.CurrentResult.Root!.GetProp("children")).Items[1]).GetProp("text").ToDisplayString();
        Assert.Equal("Hello LinTao", preview1);

        // Re-parsing must NOT overwrite user-modified $name with "Initial"
        engine.Update(code, isStreaming: false);
        var preview2 = ((OpenUIElement)((OpenUIArray)engine.CurrentResult.Root!.GetProp("children")).Items[1]).GetProp("text").ToDisplayString();
        Assert.Equal("Hello LinTao", preview2);
    }

    [Fact]
    public void ValidatesAllSpecFormRules()
    {
        var rules = new OpenUIObject(new Dictionary<string, OpenUIValue>
        {
            ["required"] = OpenUIValue.True,
            ["email"] = OpenUIValue.True,
            ["minLength"] = OpenUIValue.FromNumber(6)
        });

        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromString(""), rules));
        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromString("bad-email"), rules));
        Assert.Null(OpenUIValidator.Validate(OpenUIValue.FromString("a@b.co"), rules));

        var numRules = new OpenUIObject(new Dictionary<string, OpenUIValue>
        {
            ["numeric"] = OpenUIValue.True,
            ["min"] = OpenUIValue.FromNumber(10),
            ["max"] = OpenUIValue.FromNumber(100)
        });
        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromString("abc"), numRules));
        Assert.NotNull(OpenUIValidator.Validate(OpenUIValue.FromNumber(5), numRules));
        Assert.Null(OpenUIValidator.Validate(OpenUIValue.FromNumber(42), numRules));
    }
}
