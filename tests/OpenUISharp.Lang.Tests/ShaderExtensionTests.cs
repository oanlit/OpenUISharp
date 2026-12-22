using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Shader;
using OpenUISharp.Avalonia.Shader.Controls;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using Xunit;

namespace OpenUISharp.Lang.Tests;

[Collection("AvaloniaUI")]
public sealed class ShaderExtensionTests
{
    [Fact]
    public void ValidateShaderSource_AllowsBoundedForAndRejectsUnsafeLoops()
    {
        var valid = """
            uniform float2 iResolution;
            half4 main(float2 p) {
                float s = 0.0;
                for (int i = 0; i < 4; i++) { s += 0.25; }
                return half4(s, s, s, 1.0);
            }
            """;
        Assert.Null(SkslShaderControl.ValidateShaderSource(valid));

        Assert.NotNull(SkslShaderControl.ValidateShaderSource(""));
        Assert.NotNull(SkslShaderControl.ValidateShaderSource("half4 main(float2 p) { while (true) {} return half4(1); }"));
        Assert.NotNull(SkslShaderControl.ValidateShaderSource("half4 main(float2 p) { do {} while (true); return half4(1); }"));
        Assert.NotNull(SkslShaderControl.ValidateShaderSource(new string('a', 20000)));
    }

    [Fact]
    public void UseShader_RegistersShaderViewAndBindsReactiveUniforms()
    {
        var lib = IntelligentUILibrary.Create().UseShader();
        Assert.Contains("ShaderView(", lib.Prompt(), StringComparison.Ordinal);

        var engine = new OpenUIEngine(lib.Schema);
        var result = engine.Update(
            """
            $speed = 1.5
            root = ShaderView("half4 main(float2 p) { return half4(1.0); }", { uSpeed: $speed, uTint: [0.2, 0.5, 0.9] }, 320, true)
            """,
            isStreaming: false);

        Assert.NotNull(result.Root);
        Assert.Empty(result.Errors);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is Lang.Values.OpenUINode el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rendered = lib.Render(result.Root, ctx);

        var ctrl = Assert.IsType<SkslShaderControl>(rendered);
        Assert.Equal(320, ctrl.ViewHeight);
        Assert.True(ctrl.IsPlaying);
        Assert.NotNull(ctrl.Uniforms);
        Assert.Equal(1.5f, Assert.IsType<float>(ctrl.Uniforms!["uSpeed"]));
        var tint = Assert.IsType<float[]>(ctrl.Uniforms["uTint"]);
        Assert.Equal([0.2f, 0.5f, 0.9f], tint);
    }
}
