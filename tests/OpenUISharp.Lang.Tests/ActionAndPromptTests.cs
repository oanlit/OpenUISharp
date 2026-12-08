using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public sealed class ActionAndPromptTests
{
    private static OpenUILibrary CreateLibrary() => new OpenUILibrary { Id = "test-lib", RootComponent = "Col" }
        .AddComponent(new OpenUIComponentSpec("Col", "Vertical container", [new("children", "Component[]", IsRequired: true)]))
        .AddComponent(new OpenUIComponentSpec("Button", "Clickable button", [
            new("label", "string", IsRequired: true),
            new("action", "ActionExpression", IsAction: true)
        ]));

    [Fact]
    public async Task ActionPlanExecutesSetAndToAssistantInOrderWithUpdatedState()
    {
        const string code = """
            root = Col([btn])
            $count = 1
            btn = Button("Increment & Send", Action([@Set($count, $count + 1), @ToAssistant("Updated count", { current: $count })]))
            """;

        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update(code, isStreaming: false);

        var btn = (OpenUIElement)((OpenUIArray)res.Root!.GetProp("children")).Items[0];
        var plan = Assert.IsType<OpenUIActionPlan>(btn.GetProp("action"));

        OpenUIActionEvent? captured = null;
        engine.ActionTriggered += evt => captured = evt;

        await engine.ExecuteActionAsync(plan);

        Assert.Equal(2d, engine.State.Get("$count").ToNumber());
        Assert.NotNull(captured);
        Assert.Equal("continue_conversation", captured!.Type);
        Assert.Equal("Updated count", captured.HumanFriendlyMessage);
        Assert.Equal(2d, ((OpenUIObject)captured.Params["context"]).Get("current").ToNumber());
        Assert.Equal(2d, captured.FormState!["$count"].ToNumber());
    }

    [Fact]
    public async Task OpenUrlBlocksUnsafeSchemes()
    {
        const string code = """
            root = Col([safeBtn, unsafeBtn])
            safeBtn = Button("Docs", @OpenUrl("https://openui.com"))
            unsafeBtn = Button("XSS", @OpenUrl("javascript:alert(1)"))
            """;

        var engine = new OpenUIEngine(CreateLibrary());
        var res = engine.Update(code, isStreaming: false);
        var items = ((OpenUIArray)res.Root!.GetProp("children")).Items;

        var events = new List<OpenUIActionEvent>();
        engine.ActionTriggered += events.Add;

        await engine.ExecuteActionAsync((OpenUIActionPlan)((OpenUIElement)items[0]).GetProp("action"));
        await engine.ExecuteActionAsync((OpenUIActionPlan)((OpenUIElement)items[1]).GetProp("action"));

        Assert.Single(events);
        Assert.Equal("open_url", events[0].Type);
        Assert.Equal("https://openui.com/", events[0].Params["url"].ToDisplayString());
    }

    [Fact]
    public void GeneratesSpecJsonAndSystemPrompt()
    {
        var lib = CreateLibrary();
        var specJson = lib.ToSpecJson();
        var prompt = lib.GenerateSystemPrompt();

        Assert.Contains("\"root\": \"Col\"", specJson);
        Assert.Contains("Button(label: string, action?: ActionExpression)", specJson);
        Assert.Contains("```openui", prompt);
        Assert.Contains("## Available Components", prompt);
    }
}
