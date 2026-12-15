# OpenUISharp.Avalonia.Android

> Part of [OpenUISharp](../../README.md) ([简体中文](../../README.zh-CN.md))

Android Playground (`net10.0-android`, min API 24) showcasing native mobile rendering for `IntelligentUILibrary` and `DashboardLibrary`.

> Note: This project is intentionally excluded from `OpenUISharp.slnx` because building it requires the .NET `android` workload and Android SDK.

## Prerequisites

- JDK 17+ (`JAVA_HOME`)
- Android SDK (`ANDROID_HOME`)
- .NET Android workload (install once from an elevated terminal):

```bash
dotnet workload install android
```

## Build & Deploy

```bash
cd samples/OpenUISharp.Avalonia.Android
dotnet build -c Debug -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
dotnet build -t:Run -f net10.0-android -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"
```
