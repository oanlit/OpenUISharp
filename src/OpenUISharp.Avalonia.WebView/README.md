# OpenUISharp.Avalonia.WebView

> Part of [OpenUISharp](../../README.md) ([简体中文](../../README.zh-CN.md))

Optional native WebView extension for `OpenUISharp.Avalonia` powered by `Avalonia.Controls.WebView`. Replaces the lightweight native fallback cards for `HtmlView` and `YouTube` with live sandboxed HTML rendering and embedded YouTube video playback.

## Installation

```bash
dotnet add package OpenUISharp.Avalonia.WebView
```

## Usage

Chain `.UseWebView()` onto any `AvaloniaOpenUILibrary` (such as `IntelligentUILibrary.Create()`):

```csharp
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.WebView;

GenUI.Library = IntelligentUILibrary.Create().UseWebView();
```

## Platform Notes

- On **Windows**, `NativeWebView` uses WebView2 (a standard `app.manifest` declaring supported Windows 10/11 OS versions is recommended in desktop hosts).
- On **macOS / iOS**, **Linux**, and **Android**, rendering relies on WKWebView, WebKit, and Android WebView respectively.
