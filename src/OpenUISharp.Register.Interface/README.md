# OpenUISharp.Register.Interface

Zero-dependency, UI-framework-agnostic component registration contracts for OpenUISharp.

- **Zero dependencies** — references neither `OpenUISharp.Lang` nor any UI framework (`Avalonia`, `WPF`, `MAUI`, `WinUI`, `Blazor`).
- **Compile-time host isolation** — `IOpenUIComponentRegistry<TView>` prevents accidentally mixing controls from different UI frameworks.
- **Standalone control libraries** — control packages such as `OpenUISharp.Avalonia.Media`, `OpenUISharp.Avalonia.Shader`, and `OpenUISharp.Avalonia.WebView` reference only this lightweight contract package so non-OpenUI apps can use their controls without pulling in `OpenUISharp.Lang` or `OpenUISharp.Avalonia`.
