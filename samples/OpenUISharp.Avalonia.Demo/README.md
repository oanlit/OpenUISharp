# OpenUISharp.Avalonia.Demo

> Part of [OpenUISharp](../../README.md) ([简体中文](../../README.zh-CN.md))

Interactive desktop Playground for **OpenUISharp** built with Avalonia 12 + `OpenUISharp.Avalonia.WebView`, `OpenUISharp.Avalonia.Media.LibVLC`, and `OpenUISharp.Avalonia.Shader`.

## Features

- Live OpenUI Lang source editor with instant re-evaluation.
- Built-in presets for both **`IntelligentUILibrary` (52 core + 5 Media/Shader extensions)** and **`DashboardLibrary` (45 components)**, including native Audio/Video (`LibVLC`) and GPU SkSL Shader presets in `demo-presets.json`.
- Token-by-token **Stream Input** simulator (`Slow` / `Medium` / `Fast`).
- **Desktop (Full Width) / Mobile (412px)** viewport toggle and **Light / Dark** theme toggle.
- Live **`$State` Store** and **Host Events (`@ToAssistant` / `@OpenUrl`)** inspector.

## Run

```bash
dotnet run --project samples/OpenUISharp.Avalonia.Demo
```
