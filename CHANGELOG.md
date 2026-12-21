# Changelog

All notable changes to **OpenUISharp** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- **`OpenUISharp.Avalonia.Media`** (optional native media extension powered by `LibVLCSharp` + Skia):
  - `lib.UseMedia()` registers `Audio`, `Video`, `Waveform`, and `Spectrum` components with `MediaOptions` security defaults (HTTP/HTTPS allowed, local files opt-in with `AllowedLocalDirectories` traversal guard).
  - Airspace-free `VideoPlayerControl` rendering frames via LibVLC video callbacks into Avalonia `WriteableBitmap`, with auto-hiding in-video overlay controls, hover vertical volume bar, poster cover, buffering indicator, external/embedded subtitles, and seamless fullscreen.
  - `AudioPlayerControl` with clickable `AudioWaveformControl`, zero-dependency local PCM WAV peak analyzer (`AudioWaveformAnalyzer`), poster art, buffering badge, volume scrub bar, and playback rate toggle.
  - 60fps Skia `AudioSpectrumControl` supporting `bars`, `line`, and `circle` modes.
- **Native GPU SkSL Shader (`OpenUISharp.Avalonia`)**:
  - Added standalone `SkslShaderControl` and `lib.UseShader()` (`ShaderView`) supporting `iResolution`, `iTime`, `iMouse`, `iPrevMouse`, reactive `$state` uniforms, automatic `iPreviousFrame` ping-pong feedback buffers, GPU safety validation, and a streaming pearlescent shimmer placeholder.
- **Demo Playground**:
  - Extracted Demo-specific presets (`Native Audio & Video (LibVLC)` and `Native SkSL Shader`) into embedded `demo-presets.json`.

## [0.1.1] - 2026-12-15

### Changed

- Added embedded 128×128 `icon.png` (`PackageIcon`) for all NuGet packages (`OpenUISharp.Lang`, `OpenUISharp.Avalonia`, `OpenUISharp.Avalonia.WebView`).
- Updated NuGet `PackageTags` (`avalonia`, `dotnet`, `openui`, `generative-ui`, `skia`, `llm`, `ai`, `charts`) and refreshed GitHub Actions / test SDK dependencies.

## [0.1.0] - 2026-12-15

### Added

- **`OpenUISharp.Lang`** (zero UI dependencies):
  - OpenUI Lang 1.1 streaming-first, fault-tolerant lexer, parser (with syntax diagnostics), auto-closer, and `EditMerger`.
  - Reactive `$state` store with Spec 5.4 form validation (`@Required`, `@MinLength`, `@MaxLength`, `@Pattern`, `@Min`, `@Max`, `@Email`, `@Url`, `@Numeric`) and reactive assignment expressions (`$x = expr`).
  - Full expression evaluator with 14 core `@` functions and all 59 Intelligent UI `@` functions (`@Payment`, `@Stats`, `@Allocate`, `@MixColor`, `@Sort`, `@Filter`, etc.).
  - Asynchronous `Query` / `Mutation` lifecycle with dependency waiting, cycle detection (`query-cycle`), periodic refresh (`refreshSeconds`), reserved metadata keys, and thread-safe engine disposal.
  - Message protocol extraction (`]]>openui:` fences) and LLM System Prompt / JSON Schema (`ToSpecJson()`) generation aligned with the OpenUI Prompt 1.0 specification.
- **`OpenUISharp.Avalonia`** (native Avalonia 12 + Skia, zero WebView):
  - `<openui:OpenUIView />` renderer with `Response`, `OnAction`, `Library`, and `Engine` APIs aligned with official OpenUI naming.
  - `OpenUITheme` with full Light and Dark theme support across Windows, macOS, Linux, and Android.
  - Three built-in component libraries: `IntelligentUILibrary` (52 components), `DashboardLibrary` (45 components), and `StandardLibrary` (23 components).
  - 19 standalone `StyledProperty`-driven Dashboard chart/map controls (`TimeSeriesChart`, `WaterfallChart`, `DumbbellChart`, `TreemapChart`, `GeoMapControl`, `PointMapControl`, `CohortsChart`, `HeatmapChart`, `ScatterChart`, `FunnelChart`, `FlowChart`, etc.) plus `IntelligentChartControl` and `TimerControl` usable directly in AXAML/MVVM without OpenUI Lang.
- **`OpenUISharp.Avalonia.WebView`** (optional extension):
  - `lib.UseWebView()` extension built on `Avalonia.Controls.WebView` to upgrade `HtmlView` and `YouTube` to live sandboxed HTML rendering and embedded YouTube playback.
- **Samples & Tooling**:
  - `OpenUISharp.Avalonia.Demo` (desktop Playground with token-by-token stream simulator, Desktop/Mobile viewport toggle, `$state` inspector, and host event log).
  - `OpenUISharp.Avalonia.Chat` (AI Agent Chat app with OpenAI/DeepSeek-compatible SSE streaming and multi-step tool calling).
  - `OpenUISharp.Avalonia.Android` (Android Playground, `net10.0-android`, min API 24).
  - `OpenUI.React.ReferenceDemo` (local Vite + React reference host for side-by-side visual parity verification).
  - Cross-platform GitHub Actions CI (`windows-latest`, `ubuntu-latest`, `macos-latest`) and NuGet release workflow.
