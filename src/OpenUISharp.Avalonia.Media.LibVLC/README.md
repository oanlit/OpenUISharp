# OpenUISharp.Avalonia.Media.LibVLC

LibVLCSharp playback engine backend for `OpenUISharp.Avalonia.Media`.

## Quick Start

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

Install the matching native LibVLC package in your executable app project:
- **Windows**: `VideoLAN.LibVLC.Windows`
- **Android**: `VideoLAN.LibVLC.Android` (call `LibVlcRuntime.PreInitializeCore(ApplicationInfo?.NativeLibraryDir)` in `MainActivity.OnCreate`)
- **Linux / macOS**: system `libvlc`
