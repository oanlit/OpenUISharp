# OpenUISharp.Lang

> Part of [OpenUISharp](https://github.com/oanlit/OpenUISharp#readme) ([简体中文](https://github.com/oanlit/OpenUISharp/blob/main/README.zh-CN.md))

Framework-agnostic C# / .NET 10 implementation of the **OpenUI Lang 1.1** parser, streaming runtime, reactive `$state` store, expression evaluator, and LLM System Prompt generator. Zero UI framework dependencies.

## Installation

```bash
dotnet add package OpenUISharp.Lang
```

## Features

- **Streaming-First Parser**: Fault-tolerant lexer/parser with automatic bracket/string closing for partial LLM token chunks and incremental `EditMerger`.
- **Reactive `$state` Store & Expressions**: `$variable` bindings, `@` function evaluation (14 core functions + 59 Intelligent UI functions), and Spec 5.4 form validation.
- **Action Runtime**: Built-in `@ToAssistant`, `@OpenUrl` (with safe HTTP/HTTPS scheme validation), `@Set`, `@Reset`, and custom host actions via `OpenUIEngine.OnAction`.
- **Prompt & Spec Generation**: Generate LLM system prompts (`library.Prompt()`) and JSON component specs (`library.ToSpecJson()`) directly from registered schemas.

## Quick Usage

```csharp
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;

var library = new OpenUILibrary { RootComponent = "Col" };
library.AddComponent(new OpenUIComponentSpec(
    "Col",
    "Vertical container",
    [new("children", "Component[]", IsRequired: true)]));
library.AddComponent(new OpenUIComponentSpec(
    "Text",
    "Plain text",
    [new("text", "string", IsRequired: true)]));

// Generate System Prompt for your LLM
string systemPrompt = library.Prompt();

// Evaluate streaming or complete OpenUI Lang output
var engine = new OpenUIEngine(library);
engine.OnAction += evt => Console.WriteLine($"{evt.Type}: {evt.HumanFriendlyMessage}");

var result = engine.Update("""
    root = Col([greeting])
    greeting = Text("Hello from OpenUISharp.Lang!")
    """, isStreaming: false);
```
