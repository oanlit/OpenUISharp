# OpenUISharp.Avalonia.Media.LibVLC

LibVLCSharp playback engine backend for `OpenUISharp.Avalonia.Media`.

## Quick Start

Install `OpenUISharp.Avalonia` (when using `IntelligentUILibrary`) alongside `OpenUISharp.Avalonia.Media.LibVLC`:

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
- **Android**: `VideoLAN.LibVLC.Android`
  1. Add `android:extractNativeLibs="true"` and `<uses-permission android:name="android.permission.INTERNET" />` to `Properties/AndroidManifest.xml`.
  2. In `MainActivity.OnCreate`, preload native libraries on the main thread before initializing LibVLC:
     ```csharp
     Java.Lang.JavaSystem.LoadLibrary("c++_shared");
     Java.Lang.JavaSystem.LoadLibrary("vlc");
     LibVlcRuntime.PreInitializeCore(ApplicationInfo?.NativeLibraryDir);
     ```
- **Linux / macOS**: system `libvlc`
