# OpenUISharp.Avalonia.Shader

Optional native GPU SkSL fragment shader extension for `OpenUISharp.Avalonia`.

- **Zero extra native dependencies** — runs directly on Avalonia's built-in Skia `SKRuntimeEffect` pipeline across Windows, macOS, Linux, and Android.
- **Built-in uniforms & feedback** — `iResolution`, `iTime`, `iMouse`, `iPrevMouse`, `iPreviousFrame` ping-pong feedback, plus reactive `$state` uniforms without shader recompilation.
- **Streaming shimmer placeholder** — displays a pearlescent animated card while LLM-generated SkSL code is still streaming.
- **GPU safety profile** — pass `ShaderOptions.Restricted` in untrusted LLM chat apps.

## Quick Start

```csharp
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Shader;

// Trusted presets / authoring
var library = IntelligentUILibrary.Create().UseShader();

// Untrusted LLM chat apps (restricted budget: max 2 views, loop-free, 30 Hz)
var chatLibrary = IntelligentUILibrary.Create().UseShader(ShaderOptions.Restricted);
```
