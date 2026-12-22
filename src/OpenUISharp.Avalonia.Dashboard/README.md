# OpenUISharp.Avalonia.Dashboard

> Part of [OpenUISharp](https://github.com/oanlit/OpenUISharp#readme) ([简体中文](https://github.com/oanlit/OpenUISharp/blob/main/README.zh-CN.md))

Dashboard component library (`DashboardLibrary`, 45 components aligned 1:1 with `@openuidev/dashboard-library`) and 19 standalone `StyledProperty`-driven Avalonia 12 + Skia data visualization & map controls (`TimeSeriesChart`, `WaterfallChart`, `DumbbellChart`, `TreemapChart`, `GeoMapControl`, `PointMapControl`, `CohortsChart`, `HeatmapChart`, `ScatterChart`, `FunnelChart`, `FlowChart`, `HorizontalBarsChart`, `DistributionChart`, `DonutChart`, `IntervalsChart`, `LeaderboardChart`, `SegmentedBarChart`, `SmallMultiplesChart`, `StatusTimelineChart`).

## Installation

```bash
dotnet add package OpenUISharp.Avalonia.Dashboard
```

## Using with `<OpenUIView>`

```csharp
using OpenUISharp.Avalonia.BuiltIn;

GenUI.Library = DashboardLibrary.Create();
```

## Standalone AXAML / MVVM Controls

Use any of the 19 chart & map controls directly in AXAML without OpenUI Lang:

```xml
<dash:TimeSeriesChart
    xmlns:dash="clr-namespace:OpenUISharp.Avalonia.Controls;assembly=OpenUISharp.Avalonia.Dashboard"
    Labels="{Binding Dates}"
    Series="{Binding RevenueSeries}" />
```
