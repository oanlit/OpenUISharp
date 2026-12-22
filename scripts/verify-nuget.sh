#!/usr/bin/env bash
set -euo pipefail

NUPKG_DIR="${1:?Usage: verify-nuget.sh <nupkg-dir> <package-version>}"
PKG_VERSION="${2:?Usage: verify-nuget.sh <nupkg-dir> <package-version>}"

NUPKG_ABS="$(cd "$NUPKG_DIR" && pwd)"
WORK_DIR="$(mktemp -d)"
trap 'rm -rf "$WORK_DIR"' EXIT

NUPKG_SOURCE="$NUPKG_ABS"
if command -v cygpath >/dev/null 2>&1; then
  NUPKG_SOURCE="$(cygpath -w "$NUPKG_ABS")"
fi

echo "Verifying NuGet consumer scenarios against $NUPKG_SOURCE (version $PKG_VERSION)"

cat > "$WORK_DIR/NuGet.Config" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local-openui" value="$NUPKG_SOURCE" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local-openui">
      <package pattern="OpenUISharp.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
EOF

run_case() {
  local name="$1"
  local tfm="$2"
  local refs="$3"
  local code="$4"
  local dir="$WORK_DIR/$name"

  mkdir -p "$dir"
  cat > "$dir/$name.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Library</OutputType>
    <TargetFramework>$tfm</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
$refs
  </ItemGroup>
</Project>
EOF
  printf '%s\n' "$code" > "$dir/Smoke.cs"
  echo "  -> Building consumer scenario: $name ($tfm)"
  dotnet build "$dir/$name.csproj" --configuration Release --verbosity minimal --configfile "$WORK_DIR/NuGet.Config"
}

# 1. Pure Abstractions on net8.0 (verify multi-target net8.0;net10.0;net11.0)
run_case "abstractions-net8" "net8.0" \
  "    <PackageReference Include=\"OpenUISharp.Abstractions\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Abstractions;
public static class Smoke
{
    public static string Check() => new OpenUIColor(128, 10, 20, 30).ToCssHex();
}'

# 2. Pure language runtime (zero UI dependencies)
run_case "lang-only" "net10.0" \
  "    <PackageReference Include=\"OpenUISharp.Lang\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
public static class Smoke
{
    public static OpenUIEvaluationResult Check()
    {
        var lib = new OpenUILibrary { RootComponent = "Text" };
        lib.AddComponent(new OpenUIComponentSpec("Text", "Text", [new("text", "string", IsRequired: true)]));
        using var engine = new OpenUIEngine(lib);
        return engine.Update("root = Text(\"ok\")", isStreaming: false);
    }
}'

# 3. Core Avalonia renderer & built-in libraries
run_case "avalonia-core" "net10.0" \
  "    <PackageReference Include=\"OpenUISharp.Avalonia\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Controls;
public static class Smoke
{
    public static object Check() => (IntelligentUILibrary.Create(), StandardLibrary.Create(), typeof(OpenUIView));
}'

# 4. Dashboard charts & maps package
run_case "avalonia-dashboard" "net10.0" \
  "    <PackageReference Include=\"OpenUISharp.Avalonia.Dashboard\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Controls;
public static class Smoke
{
    public static object Check() => (DashboardLibrary.Create(), typeof(TimeSeriesChart), typeof(GeoMapControl));
}'

# 4. Standalone Media UI (zero OpenUISharp.Avalonia / OpenUISharp.Lang dependency)
run_case "media-standalone" "net10.0" \
  "    <PackageReference Include=\"OpenUISharp.Avalonia.Media\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.Controls;
public static class Smoke
{
    public static object Check() => (typeof(AudioPlayerControl), typeof(VideoPlayerControl), typeof(AudioWaveformControl), typeof(AudioSpectrumControl), MediaOptions.Default);
}'

# 5. Media + LibVLC backend
run_case "media-libvlc" "net10.0" \
  "    <PackageReference Include=\"OpenUISharp.Avalonia.Media.LibVLC\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.LibVLC;
public static class Smoke
{
    public static IMediaEngineFactory Check() => new LibVlcMediaEngineFactory();
}'

# 6. Standalone Shader control (zero OpenUISharp.Avalonia / OpenUISharp.Lang dependency)
run_case "shader-standalone" "net10.0" \
  "    <PackageReference Include=\"OpenUISharp.Avalonia.Shader\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Avalonia.Shader;
using OpenUISharp.Avalonia.Shader.Controls;
public static class Smoke
{
    public static object Check() => (typeof(SkslShaderControl), ShaderOptions.Restricted);
}'

# 8. Full OpenUI stack (Avalonia + Dashboard + Media.LibVLC + Shader + WebView)
run_case "full-stack" "net10.0" \
"    <PackageReference Include=\"OpenUISharp.Avalonia\" Version=\"$PKG_VERSION\" />
    <PackageReference Include=\"OpenUISharp.Avalonia.Dashboard\" Version=\"$PKG_VERSION\" />
    <PackageReference Include=\"OpenUISharp.Avalonia.Media.LibVLC\" Version=\"$PKG_VERSION\" />
    <PackageReference Include=\"OpenUISharp.Avalonia.Shader\" Version=\"$PKG_VERSION\" />
    <PackageReference Include=\"OpenUISharp.Avalonia.WebView\" Version=\"$PKG_VERSION\" />" \
'using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.LibVLC;
using OpenUISharp.Avalonia.Shader;
using OpenUISharp.Avalonia.WebView;
public static class Smoke
{
    public static object Check() => (
        DashboardLibrary.Create(),
        IntelligentUILibrary.Create()
            .UseLibVlcMedia(MediaOptions.Default)
            .UseShader(ShaderOptions.Restricted)
            .UseWebView(WebViewOptions.Default));
}'

echo "All 8 NuGet consumer smoke tests passed!"
