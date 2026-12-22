# OpenUISharp.Avalonia.Media

Engine-agnostic Avalonia UI controls and OpenUI Lang bindings for `Audio`, `Video`, `Waveform`, and `Spectrum`.

- **Zero decoder or OpenUI runtime dependency** — depends only on `Avalonia`, `Avalonia.Skia`, and `OpenUISharp.Register.Interface` (no dependency on `OpenUISharp.Avalonia` or `OpenUISharp.Lang`).
- **Pluggable playback backend** — implement `IMediaPlaybackEngine` + `IMediaEngineFactory` to plug in LibVLC, FFmpeg, Media3/ExoPlayer, AVPlayer, or custom decoders while reusing all Avalonia controls, touch gestures, immersive mobile fullscreen, auto-orientation, and `$state` bindings.
- **Included Skia visualizers** — `AudioWaveformControl`, `AudioSpectrumControl`, and `AudioWaveformAnalyzer` work out of the box with no native playback library.

## Using with LibVLC

Install `OpenUISharp.Avalonia.Media.LibVLC` alongside your platform's native LibVLC runtime:

```csharp
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.LibVLC;

var library = IntelligentUILibrary.Create()
    .UseLibVlcMedia(new MediaOptions
    {
        AllowHttp = true,
        AllowLocalFiles = false
    });
```

## Plugging in a Custom Engine (e.g., FFmpeg)

```csharp
var library = IntelligentUILibrary.Create()
    .UseMedia(new MediaOptions
    {
        AllowHttp = true,
        EngineFactory = new MyFfmpegEngineFactory()
    });
```
