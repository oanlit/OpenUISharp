using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Shader.Controls;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Shader;

/// <summary>
/// Extension methods to register native GPU SkSL <c>ShaderView</c> in an <see cref="AvaloniaOpenUILibrary"/>.
/// </summary>
public static class ShaderLibraryExtensions
{
    /// <summary>
    /// Registers the <c>ShaderView</c> component rendered via <see cref="SkslShaderControl"/>.
    /// Supports real-time <c>$state</c> uniform binding without recompiling the shader on every update.
    /// </summary>
    public static AvaloniaOpenUILibrary UseShader(this AvaloniaOpenUILibrary library, ShaderOptions? options = null) =>
        UseShader(library, restricted: options?.IsRestricted == true);

    /// <summary>Restricted mode admits two attached views per library, with loop-free shaders and 30 Hz animation.</summary>
    public static AvaloniaOpenUILibrary UseShader(this AvaloniaOpenUILibrary library, bool restricted)
    {
        ArgumentNullException.ThrowIfNull(library);

        var budget = restricted ? new ShaderBudget() : null;
        library.Register("ShaderView",
            "Native GPU-accelerated SkSL fragment shader view with built-in iResolution/iTime/iMouse, streaming shimmer card placeholder, and reactive $state uniforms.",
            [
                new("code", "string"),
                new("uniforms", "object"),
                new("height", "number"),
                new("playing", "boolean")
            ],
            (el, ctx) =>
            {
                static double ResolveHeight(OpenUINode e) =>
                    e.GetProp("height") is OpenUINumber n ? Math.Clamp(n.Value, 80.0, 720.0) : 260.0;

                static IReadOnlyDictionary<string, object>? ResolveUniforms(OpenUINode e)
                {
                    if (e.GetProp("uniforms") is not OpenUIObject obj || obj.Properties.Count == 0)
                        return null;

                    var dict = new Dictionary<string, object>(StringComparer.Ordinal);
                    foreach (var (k, v) in obj.Properties)
                    {
                        switch (v)
                        {
                            case OpenUINumber n:
                                dict[k] = (float)n.Value;
                                break;
                            case OpenUIBool b:
                                dict[k] = b.Value ? 1.0f : 0.0f;
                                break;
                            case OpenUIArray arr when arr.Items.Count is >= 1 and <= 4:
                                var vec = new float[arr.Items.Count];
                                for (var i = 0; i < arr.Items.Count; i++)
                                    vec[i] = arr.Items[i] is OpenUINumber an ? (float)an.Value : 0.0f;
                                dict[k] = vec;
                                break;
                        }
                    }
                    return dict;
                }

                var ctrl = new SkslShaderControl(ctx.Theme, budget)
                {
                    IsStreaming = ctx.IsStreaming,
                    ShaderCode = el.GetString("code") ?? string.Empty,
                    Uniforms = ResolveUniforms(el),
                    ViewHeight = ResolveHeight(el),
                    IsPlaying = el.GetBool("playing", true)
                };

                return OpenUIRenderContext.WithPatcher(ctrl, (nextEl, nextCtx) =>
                {
                    ctrl.IsStreaming = nextCtx.IsStreaming;
                    var nextCode = nextEl.GetString("code") ?? string.Empty;
                    if (!string.Equals(ctrl.ShaderCode, nextCode, StringComparison.Ordinal))
                        ctrl.ShaderCode = nextCode;
                    ctrl.Uniforms = ResolveUniforms(nextEl);
                    ctrl.ViewHeight = ResolveHeight(nextEl);
                    ctrl.IsPlaying = nextEl.GetBool("playing", true);
                    return true;
                });
            },
            group: "Drawing");

        return library;
    }
}
