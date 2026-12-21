# OpenUISharp.Avalonia.Media

Poster images are limited to 4 MiB encoded, 4096 pixels per side and 4,194,304 pixels total. Oversized posters are skipped.

Optional native **Audio** and **Video** playback extension for `OpenUISharp.Avalonia`, powered by [LibVLCSharp](https://github.com/videolan/libvlcsharp) with airspace-free Avalonia `WriteableBitmap` video rendering.

## Installation

Install the extension package along with the native LibVLC runtime for your target platform:

```bash
dotnet add package OpenUISharp.Avalonia.Media

# Windows desktop (x64 / x86 / ARM64)
dotnet add package VideoLAN.LibVLC.Windows

# macOS desktop
# dotnet add package VideoLAN.LibVLC.Mac

# Android
# dotnet add package VideoLAN.LibVLC.Android
```

> On Linux, install `libvlc-dev` / `vlc` via your distribution's package manager (e.g., `sudo apt install libvlc-dev vlc`).

## Usage

### 1. Register `Audio` and `Video` in OpenUI Lang

```csharp
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;

var library = IntelligentUILibrary.Create()
    .UseMedia(new MediaOptions
    {
        AllowHttp = true,
        // Local file playback is disabled by default for LLM safety.
        // Enable explicitly and restrict directories if needed:
        AllowLocalFiles = true,
        AllowedLocalDirectories = [Path.Combine(AppContext.BaseDirectory, "media")]
    });
```

OpenUI Lang example:

```openui
root = Col([
  Audio("https://example.com/demo.mp3", "Podcast Episode 1", "AI & Native UI"),
  Video("https://example.com/demo.mp4", "Product Walkthrough")
])
```

### 2. Use Standalone Controls in AXAML / MVVM

`AudioPlayerControl` and `VideoPlayerControl` expose standard Avalonia `StyledProperty` APIs and can be used directly without OpenUI Lang.

## Security Defaults

By default (`MediaOptions.Default`), only `http://` and `https://` URLs are allowed. Local file paths and `file://` URIs are rejected unless `AllowLocalFiles = true` is explicitly configured by the host application.
