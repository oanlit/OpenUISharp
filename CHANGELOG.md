# Changelog

All notable changes to **OpenUISharp** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-22

### Breaking Changes

- **`OpenUISharp.Avalonia` → `OpenUISharp.Avalonia.Dashboard` extraction**:
  - `DashboardLibrary` (45 components), all 19 standalone Dashboard chart/map controls (`TimeSeriesChart`, `WaterfallChart`, `GeoMapControl`, `PointMapControl`, `TreemapChart`, `HeatmapChart`, `FlowChart`, etc.), and embedded `dashboard-maps.json` have been moved out of `OpenUISharp.Avalonia` into the new `OpenUISharp.Avalonia.Dashboard` package.
  - Install `OpenUISharp.Avalonia.Dashboard` if you use `DashboardLibrary` or standalone Dashboard chart/map controls.
- **`OpenUISharp.Avalonia.WebView` decoupling & stricter defaults**:
  - `OpenUISharp.Avalonia.WebView` no longer depends on `OpenUISharp.Avalonia` or `OpenUISharp.Lang`; its only OpenUISharp dependency is `OpenUISharp.Abstractions` (it still references `Avalonia` and `Avalonia.Controls.WebView`). Apps calling `IntelligentUILibrary.Create().UseWebView()` must add a direct package reference to `OpenUISharp.Avalonia`.
  - `WebViewOptions.Default` now sets `AllowScripts = false`, injects a strict CSP (`default-src 'none'; script-src 'none'; connect-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'`), blocks top-level navigation (allowing `about:blank` and queued host-originated `NavigateToString` `data:text/html` payloads) and popups, and restricts `YouTube` embeds strictly to validated 11-character official YouTube video IDs (arbitrary URL fallback removed). Pass `WebViewOptions.Interactive` only for trusted HTML requiring inline `<script>` execution.
- **`OpenUIView` lifecycle (`IDisposable`)**:
  - `OpenUIView` now implements `IDisposable`, cancels pending queries when detached from the visual tree, and resumes them automatically on re-attach. Hosts should call `Dispose()` on dynamically created views that are no longer needed.

### Added

- **`OpenUISharp.Avalonia.Dashboard`** (extracted Dashboard & BI charts/maps package):
  - Extracted `DashboardLibrary` (45 components), all 19 standalone `StyledProperty`-driven chart & map controls (`TimeSeriesChart`, `WaterfallChart`, `GeoMapControl`, `PointMapControl`, `TreemapChart`, `HeatmapChart`, `FlowChart`, etc.), and embedded `dashboard-maps.json` out of `OpenUISharp.Avalonia`, reducing the compressed `OpenUISharp.Avalonia` `.nupkg` from 380.4 KiB to 126.3 KiB (−66.8%).
- **`OpenUISharp.Abstractions`** (zero-dependency, UI-framework-agnostic contracts targeting `net8.0`, `net10.0`, and `net11.0` when built with .NET 11 SDK):
  - Provides `IOpenUIComponentRegistry<TView>`, `IOpenUIComponentModule<TView>`, `IOpenUIProps`, `IOpenUIRenderContext<TView>`, `OpenUIThemeTokens`, and `OpenUIColor` so standalone control libraries (`Media`, `Shader`, `WebView`, and third-party packages) have zero dependency on `OpenUISharp.Lang` or `OpenUISharp.Avalonia`.
- **`OpenUISharp.Avalonia.Media`** + **`OpenUISharp.Avalonia.Media.LibVLC`** (decoupled engine-agnostic UI + pluggable LibVLCSharp backend):
  - `OpenUISharp.Avalonia.Media` (`lib.UseMedia()`) provides `AudioPlayerControl`, `VideoPlayerControl`, `AudioWaveformControl`, `AudioSpectrumControl`, `AudioWaveformAnalyzer`, `IMediaPlaybackEngine`, and `MediaOptions` (HTTP/HTTPS allowed by default; local files opt-in with canonical symlink/junction, UNC, and Windows mapped network drive protection).
  - `OpenUISharp.Avalonia.Media.LibVLC` (`lib.UseLibVlcMedia()`) provides airspace-free BGRA32 video & audio decoding via `LibVLCSharp` (capped at 4K frame buffers), plus Android immersive fullscreen, top back bar, touch gestures, and aspect-ratio auto-orientation.
- **`OpenUISharp.Avalonia.Shader`** (optional native GPU SkSL shader package):
  - Extracted standalone `SkslShaderControl`, `ShaderOptions` (`Default` / `Restricted`), and `lib.UseShader()` (`ShaderView`) supporting `iResolution`, `iTime`, `iMouse`, `iPrevMouse`, reactive `$state` uniforms, automatic `iPreviousFrame` ping-pong feedback buffers, and a streaming shimmer placeholder.
- **`OpenUISharp.Avalonia.WebView` Sandboxing**:
  - Added `WebViewOptions` (`Default` / `Strict` / `Interactive`) with CSP injection, top-level navigation and popup blocking, strict official YouTube host & 11-char video ID validation, and concurrency- and deadline-bounded loopback embed hosting.
- **Demo Playground & CI**:
  - Extracted Demo-specific presets (`Native Audio & Video (LibVLC)` and `Native SkSL Shader`) into embedded `demo-presets.json` shared with the Android app, added `macos-latest` and Android APK CI jobs, and added an 8-scenario NuGet consumer smoke test (`scripts/verify-nuget.sh`).

### Fixed

- Enforced cumulative AST nesting depth and node budgets in `OpenUIParser` and converted both `EditMerger.CollectReferences` and `OpenUIValueComparer` (`DeepEquals` / `ExprEquals`) to iterative stack traversals to prevent stack overflows on deeply nested or alternating-operator expressions.
- Fixed async `Query`/`Mutation` race conditions, cache-hit invalidation of stale in-flight queries, dynamic `refreshSeconds` polling reconfiguration/cancellation, `OpenUIEngine.Reevaluate` stale-version publishing, `OpenUINumber.ToJsonNode()` double precision rounding, and ancestor-removal `FormScope` validation across both `IntelligentUILibrary` and `StandardLibrary`.
- Fixed `HtmlWebViewControl` rapid-update inline `NavigateToString` allow-listing on WebView2 (matching decoded host-queued `data:text/html` payloads across concurrent A→B updates) and static-HTML auto-height measurement under `script-src 'none'`.
- Fixed `LibVlcPlaybackEngine` pre-play volume/mute/rate caching (applied before `MediaPlayer.Play()`), `VideoPlayerControl` subtitle deduplication, rapid source switching, and `WriteableBitmap` allocation error handling.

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
