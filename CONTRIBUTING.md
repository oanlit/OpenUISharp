# Contributing to OpenUISharp

Thank you for your interest in contributing to **OpenUISharp**!

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- *(Optional, for Android sample)* JDK 17+ (`JAVA_HOME`), Android SDK (`ANDROID_HOME`), and `dotnet workload install android`
- *(Optional, for official React reference demo)* Node.js 20+ and npm

## Building & Testing

```bash
# Restore and build in Release with warnings as errors (matches CI)
dotnet build OpenUISharp.slnx -c Release -p:TreatWarningsAsErrors=true

# Run the full xUnit test suite
dotnet test OpenUISharp.slnx -c Release --no-build
```

Run the desktop Playground (offline, no API key required):

```bash
dotnet run --project samples/OpenUISharp.Avalonia.Demo
```

### Side-by-Side Parity Verification (Optional)

To compare Avalonia rendering and behavior against the official React libraries:

```bash
cd samples/OpenUI.React.ReferenceDemo
npm install
npm run dev
```

## Coding Guidelines

- Follow the repository [`.editorconfig`](.editorconfig) formatting and analyzer rules.
- Keep `OpenUISharp.Lang` **zero UI dependency** (no Avalonia or platform references).
- Keep `OpenUISharp.Avalonia` **zero WebView dependency** (WebView integrations belong in `OpenUISharp.Avalonia.WebView`).
- Public APIs should follow C#/.NET conventions while staying aligned with official OpenUI Lang 1.1 and OpenUI component/event naming.
- Ensure `dotnet build OpenUISharp.slnx -c Release -p:TreatWarningsAsErrors=true` and `dotnet test OpenUISharp.slnx -c Release` pass with zero warnings and zero failures.

## Pull Request Process

1. Fork the repository and create a feature or bugfix branch from `main`.
2. Add or update unit tests in `tests/OpenUISharp.Lang.Tests` covering your changes.
3. Update `README.md` / `README.zh-CN.md` or subproject READMEs if public APIs or user-facing behavior changed.
4. Open a Pull Request using the PR template and describe the motivation, changes, and verification steps.
