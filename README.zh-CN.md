# OpenUISharp

[![CI](https://github.com/oanlit/OpenUISharp/actions/workflows/ci.yml/badge.svg)](https://github.com/oanlit/OpenUISharp/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/OpenUISharp.Avalonia.svg)](https://www.nuget.org/packages/OpenUISharp.Avalonia)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com/)

[English](README.md) | **简体中文**

基于 C# / .NET 10 的 **OpenUI Lang** 实现，内置**原生 Avalonia 12 UI 渲染器**（核心库默认零 WebView）、可选的 **WebView**（`OpenUISharp.Avalonia.WebView`）与 **音视频**（`OpenUISharp.Avalonia.Media`）扩展包、原生 **GPU SkSL Shader**，以及一套可脱离 AI 独立使用的 **`StyledProperty` 驱动 Avalonia 控件库**。

https://github.com/user-attachments/assets/11755d8a-01e9-4f87-8457-22df38fd5b21

## 核心特性

- **零 WebView 原生渲染**：核心包纯 Avalonia 12 + Skia `DrawingContext` 自绘，原生支持 Windows、macOS、Linux 与 Android。
- **完整 OpenUI Lang 1.1 运行时 (`OpenUISharp.Lang`)**：流式优先的容错词法/语法解析器、自动闭合器、增量合并器 (`EditMerger`)、响应式 `$state` 状态库、Spec 5.4 表单校验、14 个基础 `@` 函数 + 全部 59 个 Intelligent UI `@` 函数，以及 LLM System Prompt 生成器。
- **三套内置官方标准组件库（1:1 对齐）**：
  - **`IntelligentUILibrary`（52 个组件）**：与官方 `@openuidev/intelligent-ui-library` 签名 1:1 对齐，包含原生 Skia `Svg` 与 9 种矢量图元、6 种交互式 `Chart`、`Flashcard`、`Timer`、`Celebration`、`RadioGroup`、`DatePicker`、`Popover`、`Carousel`、`Markdown`、`Code`、`Math` 等。
  - **`DashboardLibrary`（45 个组件）**：与官方 `@openuidev/dashboard-library` 1:1 对齐，包含 `GeoMap`（世界与美国地图）、`PointMap`、`Treemap`、`Waterfall`、`Funnel`、`Flow`（桑基图）、`Cohorts`、`Heatmap`、`Scatter`、`Dumbbell`、`Intervals`、`Leaderboard`、`TimeSeries`、`SmallMultiples`、`StatusTimeline`、`Kpi`/`Stat`/`Goal`、`FilterBar` 等。
  - **`StandardLibrary`（23 个组件）**：轻量级向后兼容基础组件库。
- **按需开启的原生扩展能力（Opt-In `.UseXxx()`）**：
  - **`lib.UseWebView()`（`OpenUISharp.Avalonia.WebView`）**：基于 `Avalonia.Controls.WebView`，将 `HtmlView` 与 `YouTube` 升级为真实沙箱 HTML 渲染与内嵌视频播放。
  - **`lib.UseLibVlcMedia()`（`OpenUISharp.Avalonia.Media` + `OpenUISharp.Avalonia.Media.LibVLC`）**：解码引擎无关的 `Audio`（可点击波形进度条 + 本地 WAV 峰值扫描）、`Video`（画内自动隐藏控制栏、悬停竖向音量条、封面、缓冲、字幕、移动端沉浸式全屏与自动横竖屏）、`Waveform` 与 3 模式 60fps `Spectrum` 频谱，底层抽象为 `IMediaPlaybackEngine`（默认提供 `LibVLCSharp` 后端，便于后续接入 FFmpeg / ExoPlayer 等自定义解码器）。
  - **`lib.UseShader()`（`OpenUISharp.Avalonia.Shader`）**：提供零 WebView 原生 GPU SkSL `ShaderView`（`SkslShaderControl`），支持 `$state` 实时 uniform、`iMouse`、`iPreviousFrame` 乒乓反馈缓冲、`ShaderOptions.Restricted` 安全预算与流式跳动闪卡占位。
- **可独立使用的 Avalonia 控件**：19 个 Dashboard 图表/地图控件（`OpenUISharp.Avalonia.Controls`：`TimeSeriesChart`、`WaterfallChart`、`DumbbellChart`、`TreemapChart`、`GeoMapControl`、`PointMapControl`、`CohortsChart`、`HeatmapChart`、`ScatterChart`、`FunnelChart`、`FlowChart` 等）、`IntelligentChartControl` 与 `TimerControl`（`OpenUISharp.Avalonia.BuiltIn`）、`SkslShaderControl`（`OpenUISharp.Avalonia.Shader.Controls`）以及音视频控件（`OpenUISharp.Avalonia.Media.Controls`）均支持直接在 AXAML / MVVM 中通过 `StyledProperty` 绑定使用，无需引入 OpenUI Lang。

## 项目结构

| 项目 | 说明 |
| :--- | :--- |
| `src/OpenUISharp.Abstractions` | 零依赖、跨 UI 框架的组件注册契约包（`IOpenUIComponentRegistry<TView>`、`IOpenUIProps`、`OpenUIThemeTokens`），让独立控件包彻底脱离 `OpenUISharp.Lang` 与 `OpenUISharp.Avalonia`。 |
| `src/OpenUISharp.Lang` | 零 UI 依赖的 OpenUI Lang 1.1 核心解析器、流式闭合器、响应式 `$state` 状态库、表达式求值器与 LLM System Prompt 生成器。 |
| `src/OpenUISharp.Avalonia` | 原生 Avalonia 12 渲染器（`<openui:OpenUIView />`）、`OpenUITheme`（明暗主题）、`IntelligentUILibrary` (52)、`StandardLibrary` (23) 以及 `IntelligentChartControl` / `TimerControl`。 |
| `src/OpenUISharp.Avalonia.Dashboard` | Dashboard 组件库（`DashboardLibrary`，45 个组件）与 19 个独立 `StyledProperty` 驱动的图表/地图控件（`TimeSeriesChart`、`WaterfallChart`、`GeoMapControl`、`PointMapControl`、`TreemapChart`、`HeatmapChart`、`FlowChart` 等）。 |
| `src/OpenUISharp.Avalonia.WebView` | 可选原生 WebView 扩展包（`Avalonia.Controls.WebView`），通过 `lib.UseWebView()` 覆盖 `HtmlView` 与 `YouTube` 实现真实 HTML 渲染与视频播放。 |
| `src/OpenUISharp.Avalonia.Media` | 解码引擎无关的 Avalonia + Skia 音视频 UI 与 `IMediaPlaybackEngine` 抽象包（`Audio`、`Video`、`Waveform`、`Spectrum`，零解码库依赖）。 |
| `src/OpenUISharp.Avalonia.Media.LibVLC` | 基于 `LibVLCSharp` 的播放引擎实现包（`lib.UseLibVlcMedia()`），为 `OpenUISharp.Avalonia.Media` 提供无 Airspace 溢出的 BGRA32 视频与音频解码。 |
| `src/OpenUISharp.Avalonia.Shader` | 可选原生 GPU SkSL 着色器扩展包（`lib.UseShader()`），提供 `ShaderView`、`ShaderOptions` 与独立 `SkslShaderControl` 控件（零额外原生依赖）。 |
| `samples/OpenUISharp.Avalonia.Demo` | 桌面端交互式 Playground：支持实时源码编辑、两套组件库预设、慢/中/快逐字 **Stream Input** 流式模拟、明暗主题切换、Desktop / Mobile (`412px`) 视口切换、`$state` 状态检查器与宿主事件日志。 |
| `samples/OpenUISharp.Avalonia.Chat` | 完整的 AI Agent 对话应用：支持兼容 OpenAI / DeepSeek 的 SSE 流式输出、多步工具调用、本地会话持久化、开场提示词与 `<OpenUIView>` 实时渲染。 |
| `samples/OpenUISharp.Avalonia.Android` | Android 端 Playground（`net10.0-android`，最低 API 24，包含 Preview / Source / Inspector 标签页、流式模拟与系统安全区适配）。因需安装 .NET `android` workload，未包含在 `OpenUISharp.slnx` 中。 |
| `samples/OpenUI.React.ReferenceDemo` | 基于官方 `@openuidev/intelligent-ui-library` 与 `@openuidev/dashboard-library` 的本地 Vite + React 对照参考工程，用于逐项验证视觉与交互一致性。 |
| `tests/OpenUISharp.Lang.Tests` | xUnit 测试套件：覆盖语法解析、流式等价性、响应式状态、组件渲染、窄屏响应式布局、独立 `StyledProperty` 控件与 WebView 扩展。 |

## 安装

按需通过 NuGet 安装对应的包：

```bash
# 原生 Avalonia 12 渲染器 + IntelligentUI / Standard 组件库
dotnet add package OpenUISharp.Avalonia

# 可选：DashboardLibrary（45 个组件）+ 19 个独立图表与地图控件
dotnet add package OpenUISharp.Avalonia.Dashboard

# 可选：基于 Avalonia.Controls.WebView 的真实沙箱 HtmlView 与 YouTube 内嵌播放
dotnet add package OpenUISharp.Avalonia.WebView

# 可选：解码引擎无关的音视频/波形/频谱 UI（零解码库依赖）
dotnet add package OpenUISharp.Avalonia.Media

# 可选：LibVLCSharp 播放引擎后端（应用项目需同时按平台安装 VideoLAN.LibVLC.Windows / VideoLAN.LibVLC.Android）
dotnet add package OpenUISharp.Avalonia.Media.LibVLC

# 可选：原生 GPU SkSL 着色器 ShaderView 与独立 SkslShaderControl
dotnet add package OpenUISharp.Avalonia.Shader

# 或仅引入零 UI 依赖的 OpenUI Lang 1.1 运行时 / 跨框架插件注册契约
dotnet add package OpenUISharp.Lang
dotnet add package OpenUISharp.Abstractions
```

## 快速开始（从源码运行示例）

```bash
git clone https://github.com/oanlit/OpenUISharp.git
cd OpenUISharp

# 构建并运行全部单元测试
dotnet test OpenUISharp.slnx

# 1. 启动离线 Playground 演示（无需 API Key）
dotnet run --project samples/OpenUISharp.Avalonia.Demo

# 2. 启动 AI Agent 对话应用（兼容 DeepSeek / OpenAI）
# PowerShell: $env:DEEPSEEK_API_KEY="sk-..."
# Bash:       export DEEPSEEK_API_KEY="sk-..."
dotnet run --project samples/OpenUISharp.Avalonia.Chat
```

### Android 端演示

前置条件：JDK 17+（`JAVA_HOME`）、Android SDK（`ANDROID_HOME`），以及 .NET Android workload（在管理员终端安装一次即可）：

```bash
dotnet workload install android
```

构建并部署到真机或模拟器：

```bash
cd samples/OpenUISharp.Avalonia.Android
dotnet build -c Debug -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
dotnet build -t:Run -f net10.0-android -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
```

## 在 Avalonia 应用中使用 `<OpenUIView>`

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:openui="clr-namespace:OpenUISharp.Avalonia.Controls;assembly=OpenUISharp.Avalonia">
  <openui:OpenUIView x:Name="GenUI" />
</Window>
```

```csharp
// 选择 IntelligentUILibrary.Create() 或 DashboardLibrary.Create()
// 如需真实渲染 HtmlView / YouTube，可链式调用 .UseWebView()（需引用 OpenUISharp.Avalonia.WebView）
GenUI.Library = IntelligentUILibrary.Create().UseWebView();

// 直接接收来自 DeepSeek / OpenAI / Microsoft.Extensions.AI 的流式片段
GenUI.IsStreaming = true;
GenUI.Response = accumulatedOpenUILangText;
// ...流式结束时：
GenUI.IsStreaming = false;

// 处理 @ToAssistant / @OpenUrl 事件
GenUI.OnAction += (_, evt) =>
{
    if (evt.Type == "continue_conversation")
        SendFollowUpToLlm(evt.HumanFriendlyMessage, evt.FormState);
};
```

## 独立使用 Avalonia 图表与地图控件（AXAML / MVVM）

19 个 Dashboard 图表与地图控件均继承自 `DashboardControlBase`，提供完整 `StyledProperty` 支持，可自动响应系统明暗主题切换与移动端窄屏自适应：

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

## 注册自定义 Avalonia 控件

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

// 直接从已注册的组件库生成发给大模型的 System Prompt
string systemPrompt = lib.Prompt();
```

## 平台与渲染差异说明

由于本项目基于 **Avalonia 12 + Skia** 原生渲染（以及可选的各平台原生 `NativeWebView`），而非浏览器的 DOM / CSS / Recharts 运行时，部分视觉细节与交互表现可能与官方 React 版本存在轻微差异：

- **原生控件与排版**：字体度量、文本换行、滚动条样式、过渡动画以及窄屏/移动端的折行与裁切策略遵循 Avalonia 原生布局与各操作系统习惯。
- **WebView 扩展 (`HtmlView` 与 `YouTube`)**：未引入 `OpenUISharp.Avalonia.WebView` 时默认以轻量原生预览卡片降级展示；启用 `UseWebView()` 后实际渲染与网络行为依赖宿主机系统的 WebView 运行时（Windows WebView2、macOS/iOS WKWebView、Linux WebKit、Android WebView）。

## 致谢与协议

- 本项目基于 [MIT License](LICENSE) 开源。
- 语言规范、组件签名与视觉交互参考并对齐了 [OpenUI](https://github.com/thesysdev/openui)（`@openuidev/lang-core`、`@openuidev/intelligent-ui-library`、`@openuidev/dashboard-library`，MIT License）。
