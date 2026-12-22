# OpenUISharp

[![CI](https://github.com/oanlit/OpenUISharp/actions/workflows/ci.yml/badge.svg)](https://github.com/oanlit/OpenUISharp/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/OpenUISharp.Avalonia.svg)](https://www.nuget.org/packages/OpenUISharp.Avalonia)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com/)

**English** | [简体中文](README.zh-CN.md)

C# / .NET 10 implementation of **OpenUI Lang** with a **native Avalonia 12 UI renderer** (zero WebView by default), optional **WebView** (`OpenUISharp.Avalonia.WebView`) and **Media** (`OpenUISharp.Avalonia.Media`) extensions, native **GPU SkSL Shaders**, and a suite of **standalone `StyledProperty`-driven Avalonia controls**.

https://github.com/user-attachments/assets/11755d8a-01e9-4f87-8457-22df38fd5b21

## Highlights

- **Zero-WebView Native Rendering**: Pure Avalonia 12 + Skia `DrawingContext` rendering across Windows, macOS, Linux, and Android.
- **Full OpenUI Lang 1.1 Runtime (`OpenUISharp.Lang`)**: Streaming-first fault-tolerant lexer/parser, auto-closer, incremental `EditMerger`, reactive `$state` store, spec 5.4 form validation, 14 core `@` functions + all 59 Intelligent UI `@` functions, and LLM System Prompt generator.
- **Three Built-In Official Component Libraries (1:1 Parity)**:
  - **`IntelligentUILibrary` (52 components)**: 1:1 signatures with `@openuidev/intelligent-ui-library`, including native Skia `Svg` + 9 vector primitives, 6-type `Chart`, `Flashcard`, `Timer`, `Celebration`, `RadioGroup`, `DatePicker`, `Popover`, `Carousel`, `Markdown`, `Code`, `Math`.
  - **`DashboardLibrary` (45 components)**: 1:1 parity with `@openuidev/dashboard-library`, including `GeoMap` (World & US), `PointMap`, `Treemap`, `Waterfall`, `Funnel`, `Flow` (Sankey), `Cohorts`, `Heatmap`, `Scatter`, `Dumbbell`, `Intervals`, `Leaderboard`, `TimeSeries`, `SmallMultiples`, `StatusTimeline`, `Kpi`/`Stat`/`Goal`, and `FilterBar`.
  - **`StandardLibrary` (23 components)**: Lightweight backward-compatible component set.
- **Optional Native Extensions (Opt-In `.UseXxx()`)**:
  - **`lib.UseWebView()` (`OpenUISharp.Avalonia.WebView`)**: Upgrades `HtmlView` and `YouTube` to live native `Avalonia.Controls.WebView` rendering.
  - **`lib.UseLibVlcMedia()` (`OpenUISharp.Avalonia.Media` + `OpenUISharp.Avalonia.Media.LibVLC`)**: Engine-agnostic `Audio` (clickable Skia waveform + WAV peak scanner), `Video` (in-video auto-hiding controls, hover vertical volume, poster, buffering, subtitles, immersive fullscreen + auto-orientation), `Waveform`, and 3-mode 60fps Skia `Spectrum`, paired with the pluggable `IMediaPlaybackEngine` interface (ships with `LibVLCSharp` backend; ready for FFmpeg/ExoPlayer/custom decoders).
  - **`lib.UseShader()` (`OpenUISharp.Avalonia.Shader`)**: Adds native GPU SkSL `ShaderView` (`SkslShaderControl`) with reactive `$state` uniforms, `iMouse`, `iPreviousFrame` ping-pong feedback, `ShaderOptions.Restricted` safety profile, and streaming shimmer placeholder.
- **Standalone Avalonia Controls**: Use the 19 Dashboard chart/map controls (`OpenUISharp.Avalonia.Controls`: `TimeSeriesChart`, `WaterfallChart`, `DumbbellChart`, `TreemapChart`, `GeoMapControl`, `PointMapControl`, `CohortsChart`, `HeatmapChart`, `ScatterChart`, `FunnelChart`, `FlowChart`, etc.), `IntelligentChartControl` & `TimerControl` (`OpenUISharp.Avalonia.BuiltIn`), `SkslShaderControl` (`OpenUISharp.Avalonia.Shader.Controls`), and the Media controls (`OpenUISharp.Avalonia.Media.Controls`) directly in AXAML / MVVM without OpenUI Lang.

## Projects

| Project | Description |
| :--- | :--- |
| `src/OpenUISharp.Abstractions` | Zero-dependency, UI-framework-agnostic component registration contracts (`IOpenUIComponentRegistry<TView>`, `IOpenUIProps`, `OpenUIThemeTokens`) so standalone control packages need not depend on `OpenUISharp.Lang` or `OpenUISharp.Avalonia`. |
| `src/OpenUISharp.Lang` | Zero-UI-dependency OpenUI Lang 1.1 core parser, streaming auto-closer, reactive `$state` store, expression evaluator, and LLM System Prompt generator. |
| `src/OpenUISharp.Avalonia` | Native Avalonia 12 renderer (`<openui:OpenUIView />`), `OpenUITheme` (Light/Dark), `IntelligentUILibrary` (52), `StandardLibrary` (23), `IntelligentChartControl`, and `TimerControl`. |
| `src/OpenUISharp.Avalonia.Dashboard` | Dashboard component library (`DashboardLibrary`, 45 components) and 19 standalone `StyledProperty`-driven chart & map controls (`TimeSeriesChart`, `WaterfallChart`, `GeoMapControl`, `PointMapControl`, `TreemapChart`, `HeatmapChart`, `FlowChart`, etc.). |
| `src/OpenUISharp.Avalonia.WebView` | Optional native WebView extension (`Avalonia.Controls.WebView`) overriding `HtmlView` and `YouTube` with live sandboxed HTML and YouTube embed playback (`lib.UseWebView()`). |
| `src/OpenUISharp.Avalonia.Media` | Engine-agnostic Avalonia/Skia media UI package (`Audio`, `Video`, `Waveform`, `Spectrum`, `IMediaPlaybackEngine`, zero decoder dependency). |
| `src/OpenUISharp.Avalonia.Media.LibVLC` | `LibVLCSharp` playback engine backend (`lib.UseLibVlcMedia()`) decoding airspace-free BGRA32 video and audio for `OpenUISharp.Avalonia.Media`. |
| `src/OpenUISharp.Avalonia.Shader` | Optional native GPU SkSL fragment shader extension (`lib.UseShader()`) providing `ShaderView`, `ShaderOptions`, and standalone `SkslShaderControl` with zero extra native dependencies. |
| `samples/OpenUISharp.Avalonia.Demo` | Interactive desktop Playground with live editing, presets for both `IntelligentUILibrary` and `DashboardLibrary`, token-by-token **Stream Input**, Light/Dark theme switching, Desktop / Mobile (`412px`) viewport toggle, `$state` inspector, and host event log. |
| `samples/OpenUISharp.Avalonia.Chat` | Full-featured AI Agent Chat app with OpenAI/DeepSeek-compatible SSE streaming, multi-step tool calling, thread persistence, starter prompts, and live `<OpenUIView>` rendering. |
| `samples/OpenUISharp.Avalonia.Android` | Android Playground (`net10.0-android`, min API 24, Preview / Source / Inspector tabs, stream simulator, safe-area aware). Not part of `OpenUISharp.slnx` because it requires the .NET `android` workload. |
| `samples/OpenUI.React.ReferenceDemo` | Local Vite + React reference host wrapping official `@openuidev/intelligent-ui-library` and `@openuidev/dashboard-library` for side-by-side visual and behavior verification. |
| `tests/OpenUISharp.Lang.Tests` | xUnit test suite covering parsing, streaming equivalence, reactive state, component rendering, responsive layouts, and standalone `StyledProperty` controls. |

## Installation

Install the packages you need via NuGet:

```bash
# Native Avalonia 12 renderer + IntelligentUI / Standard libraries
dotnet add package OpenUISharp.Avalonia

# Optional: DashboardLibrary (45 components) + 19 standalone chart & map controls
dotnet add package OpenUISharp.Avalonia.Dashboard

# Optional: real sandboxed HtmlView & YouTube playback via Avalonia.Controls.WebView
dotnet add package OpenUISharp.Avalonia.WebView

# Optional: engine-agnostic Audio, Video, Waveform & Spectrum UI (zero decoder dependency)
dotnet add package OpenUISharp.Avalonia.Media

# Optional: LibVLCSharp playback engine backend (also add VideoLAN.LibVLC.Windows or VideoLAN.LibVLC.Android to your app)
dotnet add package OpenUISharp.Avalonia.Media.LibVLC

# Optional: native GPU SkSL ShaderView & standalone SkslShaderControl
dotnet add package OpenUISharp.Avalonia.Shader

# Or use only the zero-UI OpenUI Lang 1.1 parser/runtime or plugin contracts
dotnet add package OpenUISharp.Lang
dotnet add package OpenUISharp.Abstractions
```

## Quick Start (Running Samples from Source)

```bash
git clone https://github.com/oanlit/OpenUISharp.git
cd OpenUISharp

# Build and run all unit tests
dotnet test OpenUISharp.slnx

# 1. Launch the offline Playground demo (no API key needed)
dotnet run --project samples/OpenUISharp.Avalonia.Demo

# 2. Launch the AI Agent Chat app (DeepSeek / OpenAI-compatible)
# PowerShell: $env:DEEPSEEK_API_KEY="sk-..."
# Bash:       export DEEPSEEK_API_KEY="sk-..."
dotnet run --project samples/OpenUISharp.Avalonia.Chat
```

### Android Demo

Prerequisites: JDK 17+ (`JAVA_HOME`), Android SDK (`ANDROID_HOME`), and the .NET Android workload (installed once from an elevated terminal):

```bash
dotnet workload install android
```

Build and deploy to a connected device or emulator:

```bash
cd samples/OpenUISharp.Avalonia.Android
dotnet build -c Debug -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
dotnet build -t:Run -f net10.0-android -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
```

## Using `<OpenUIView>` in Your Avalonia App

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:openui="clr-namespace:OpenUISharp.Avalonia.Controls;assembly=OpenUISharp.Avalonia">
  <openui:OpenUIView x:Name="GenUI" />
</Window>
```

```csharp
// Choose IntelligentUILibrary.Create() or DashboardLibrary.Create()
GenUI.Library = IntelligentUILibrary.Create();

// Stream chunks directly from DeepSeek / OpenAI / Microsoft.Extensions.AI
GenUI.IsStreaming = true;
GenUI.Response = accumulatedOpenUILangText;
// ...when finished:
GenUI.IsStreaming = false;

// Handle @ToAssistant / @OpenUrl events
GenUI.OnAction += (_, evt) =>
{
    if (evt.Type == "continue_conversation")
        SendFollowUpToLlm(evt.HumanFriendlyMessage, evt.FormState);
};
```

## Using Standalone Avalonia Controls (AXAML / MVVM)

All 19 Dashboard chart/map controls inherit from `DashboardControlBase`, expose `StyledProperty`s, and automatically adapt to Light/Dark `ActualThemeVariant` as well as narrow mobile widths:

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:openui="clr-namespace:OpenUISharp.Avalonia.Controls;assembly=OpenUISharp.Avalonia.Dashboard">
  <StackPanel Spacing="16" Margin="16">
    <openui:WaterfallChart x:Name="BridgeChart" Format="currency-compact" EndLabel="End MRR" />
    <openui:GeoMapControl x:Name="RegionMap" Region="world" Format="currency-compact" />
  </StackPanel>
</Window>
```

```csharp
BridgeChart.Items =
[
    new WaterfallEntry("Start MRR", 420_000),
    new WaterfallEntry("New Logos", 48_000),
    new WaterfallEntry("Expansion", 29_000),
    new WaterfallEntry("Contraction", -11_000),
    new WaterfallEntry("Churn", -16_000)
];

RegionMap.Items =
[
    new GeoMapItem("United States", 482_000, 435_000),
    new GeoMapItem("Germany", 194_000, 178_000),
    new GeoMapItem("United Kingdom", 168_000, 151_000)
];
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
string systemPrompt = lib.Prompt();
```

## Platform & Rendering Differences

Because OpenUISharp renders natively through **Avalonia 12 + Skia** (and optional platform `NativeWebView` hosts) rather than a browser DOM / CSS / Recharts runtime, some minor visual or interaction details may differ from the official React implementation:

- **Native Controls & Layout**: Text shaping, font metrics, scrollbar styling, animations, and narrow-screen wrapping/clipping behavior follow native Avalonia layout and OS conventions.
- **WebView Extension (`HtmlView` & `YouTube`)**: Without `OpenUISharp.Avalonia.WebView`, `HtmlView` and `YouTube` render lightweight native preview cards; with `UseWebView()`, behavior depends on the host OS WebView runtime (WebView2 on Windows, WKWebView on macOS/iOS, WebKit on Linux, Android WebView).

## Acknowledgements & License

- Licensed under the [MIT License](LICENSE).
- Language design, component signatures, and visual behavior are inspired by and aligned with [OpenUI](https://github.com/thesysdev/openui) (`@openuidev/lang-core`, `@openuidev/intelligent-ui-library`, `@openuidev/dashboard-library`, MIT License).
