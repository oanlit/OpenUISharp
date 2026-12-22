# OpenUISharp.Avalonia

> Part of [OpenUISharp](https://github.com/oanlit/OpenUISharp#readme) ([简体中文](https://github.com/oanlit/OpenUISharp/blob/main/README.zh-CN.md))

Native **Avalonia 12 + Skia** UI renderer (`<openui:OpenUIView />`), built-in generative UI component libraries, Light/Dark `OpenUITheme`, and standalone `StyledProperty`-driven data-visualization controls for OpenUI Lang. Zero WebView required by default.

## Installation

```bash
dotnet add package OpenUISharp.Avalonia
```

## Built-In Component Libraries

- **`IntelligentUILibrary.Create()`** (52 components, 59 `@` functions): 1:1 parity with `@openuidev/intelligent-ui-library`, including native Skia `Svg` + 9 vector primitives, 6-type `Chart`, `Flashcard`, `Timer`, `Celebration`, `RadioGroup`, `DatePicker`, `Popover`, `Carousel`, `Markdown`, `Code`, and `Math`.
- **`StandardLibrary.Create()`** (23 components): Lightweight backward-compatible component set.
- Need the 45-component `DashboardLibrary` and 19 standalone BI chart/map controls? Install `OpenUISharp.Avalonia.Dashboard`.

## Using `<OpenUIView>` in AXAML

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:openui="clr-namespace:OpenUISharp.Avalonia.Controls;assembly=OpenUISharp.Avalonia">
  <openui:OpenUIView x:Name="GenUI" />
</Window>
```

```csharp
GenUI.Library = IntelligentUILibrary.Create();
GenUI.IsStreaming = true;
GenUI.Response = accumulatedOpenUILangText;
// ...when finished:
GenUI.IsStreaming = false;

GenUI.OnAction += (_, evt) =>
{
    if (evt.Type == "continue_conversation")
        SendFollowUpToLlm(evt.HumanFriendlyMessage, evt.FormState);
};
```

## Standalone Controls (AXAML / MVVM)

`IntelligentChartControl` and `TimerControl` can also be used directly in AXAML without OpenUI Lang. For the 19 standalone Dashboard chart/map controls (`WaterfallChart`, `GeoMapControl`, `TimeSeriesChart`, `TreemapChart`, `HeatmapChart`, `ScatterChart`, `FunnelChart`, `FlowChart`, etc.), install `OpenUISharp.Avalonia.Dashboard`.
