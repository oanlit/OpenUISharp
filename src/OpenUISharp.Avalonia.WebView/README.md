# OpenUISharp.Avalonia.WebView

> Part of [OpenUISharp](https://github.com/oanlit/OpenUISharp#readme) ([简体中文](https://github.com/oanlit/OpenUISharp/blob/main/README.zh-CN.md))

Optional native WebView extension for Avalonia powered by `Avalonia.Controls.WebView` (depends only on `OpenUISharp.Abstractions`). Replaces the lightweight native fallback cards for `HtmlView` and `YouTube` with live sandboxed HTML rendering and embedded YouTube video playback.

## Installation

```bash
dotnet add package OpenUISharp.Avalonia.WebView
```

## Usage

Install `OpenUISharp.Avalonia` alongside `OpenUISharp.Avalonia.WebView`, then chain `.UseWebView()` onto any Avalonia `IOpenUIComponentRegistry<Control>` (such as `IntelligentUILibrary.Create()`):

```csharp
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.WebView;

// Balanced sandbox (default): blocks external network, top-level navigation, and popups;
// restricts YouTube strictly to validated 11-char IDs and official YouTube hosts.
GenUI.Library = IntelligentUILibrary.Create().UseWebView();

// Or strict static-HTML mode (disables inline scripts as well):
GenUI.Library = IntelligentUILibrary.Create().UseWebView(WebViewOptions.Strict);
```

## Platform Notes

- On **Windows**, `NativeWebView` uses WebView2 (a standard `app.manifest` declaring supported Windows 10/11 OS versions is recommended in desktop hosts).
- On **macOS / iOS**, **Linux**, and **Android**, rendering relies on WKWebView, WebKit, and Android WebView respectively.
- On **Android 9+ (API 28+)**, `YouTubeWebViewControl`'s loopback embed host (`http://127.0.0.1`) requires permitting loopback cleartext traffic in `AndroidManifest.xml` (e.g., `android:usesCleartextTraffic="true"` or a `network_security_config` allowing `127.0.0.1`).
