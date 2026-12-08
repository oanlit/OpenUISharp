# OpenUISharp

C# / .NET 10 implementation of **OpenUI Lang** with a **native Avalonia 12 UI renderer** (zero WebView).

## Projects

| Project | Description |
| :--- | :--- |
| `src/OpenUISharp.Lang` | Zero-UI-dependency OpenUI Lang 1.1 core: preprocessor, fault-tolerant lexer, streaming auto-closer, recursive-descent parser, incremental edit merger (`EditMerger`), reactive `$state` store, spec 5.4 form validator, 14 core `@` functions + all **59 Intelligent UI `@` functions** (`@Append`, `@Allocate`, `@Payment`, `@Convert`, `@MixColor`, `@GroupBy`, `@Pivot`, `@Stats`, `@Histogram`, `@AddDays`, ...), `Query`/`Mutation` & `ActionPlan` engine, `LibrarySpec` JSON exporter, and LLM System Prompt generator. |
| `src/OpenUISharp.Avalonia` | Native Avalonia 12 UI renderer (`<openui:OpenUIView />`), `OpenUITheme` (Light/Dark official OpenUI palette), `AvaloniaOpenUILibrary` registration API, the complete **52-component `IntelligentUILibrary`** (1:1 signatures with `@openuidev/intelligent-ui-library`, including native Skia `Svg` + 9 vector primitives, 6-type `Chart`, `Flashcard`, `Timer`, `Celebration`, `RadioGroup`, `DatePicker`, `Popover`, `Carousel`, `Markdown`, `Code`, `Math`), plus backward-compatible `StandardLibrary` (23 components). |
| `samples/OpenUISharp.Avalonia.Demo` | Interactive desktop Playground featuring live editing, 5 built-in presets (2 `IntelligentUILibrary` showcases + 3 `StandardLibrary` presets), slow/medium/fast token-by-token **Stream Input**, Light/Dark theme switching, `$state` inspector, host event log, and one-click System Prompt copy. |
| `samples/OpenUISharp.Avalonia.Chat` | Full-featured AI Agent Chat app (inspired by OpenUI's `vercel-ai-sdk` example) powered by `IntelligentUILibrary` (all 52 components + 59 `@functions`), with OpenAI/DeepSeek SSE streaming, multi-step tool calling (`get_weather`, `get_stock_price`, `search_web`), local thread persistence, starter prompts, and live `<OpenUIView>` rendering. |
| `tests/OpenUISharp.Lang.Tests` | xUnit tests covering parsing, streaming equivalence, incremental editing, expressions, built-ins, reactive state, form validation, actions, and prompt generation. |

## Quick Start

```powershell
cd D:\User\Documents\Code\Project\CSharp\OpenUISharp

# Build and run all unit tests
dotnet test OpenUISharp.slnx

# 1. Launch the offline Playground demo (no API key needed)
dotnet run --project samples/OpenUISharp.Avalonia.Demo

# 2. Launch the full AI Agent Chat app (DeepSeek / OpenAI-compatible)
$env:DEEPSEEK_API_KEY="sk-..."
dotnet run --project samples/OpenUISharp.Avalonia.Chat
```

## Using `<OpenUIView>` in your Avalonia App

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:openui="clr-namespace:OpenUISharp.Avalonia.Controls;assembly=OpenUISharp.Avalonia">
  <openui:OpenUIView x:Name="GenUI" />
</Window>
```

```csharp
// Stream chunks directly from DeepSeek / OpenAI / Microsoft.Extensions.AI
GenUI.IsStreaming = true;
GenUI.Source = accumulatedOpenUILangText;
// ...when finished:
GenUI.IsStreaming = false;

// Handle @ToAssistant / @OpenUrl events
GenUI.ActionTriggered += (_, evt) =>
{
    if (evt.Type == "continue_conversation")
        SendFollowUpToLlm(evt.HumanFriendlyMessage, evt.FormState);
};
```

## Registering Custom Avalonia Controls

```csharp
var lib = StandardLibrary.Create();
lib.Register(
    "StatusLamp",
    "Shows an online/offline indicator lamp.",
    [new("label", "string", IsRequired: true), new("online", "boolean", IsRequired: true)],
    (el, ctx) => new TextBlock
    {
        Text = $"{(el.GetProp("online").ToBool() ? "●" : "○")} {el.GetProp("label").ToDisplayString()}"
    },
    group: "Custom");

GenUI.Library = lib;

// Generate System Prompt for your LLM directly from the registered library
string systemPrompt = lib.GenerateSystemPrompt();
```
