using Avalonia.Controls;
using OpenUISharp.Avalonia.Shader.Controls;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.Shader;

/// <summary>
/// Extension methods to register native GPU SkSL <c>ShaderView</c> in any Avalonia
/// <see cref="IOpenUIComponentRegistry{TView}"/>.
/// </summary>
public static class ShaderLibraryExtensions
{
    /// <summary>
    /// Registers the <c>ShaderView</c> component rendered via <see cref="SkslShaderControl"/>.
    /// Supports real-time <c>$state</c> uniform binding without recompiling the shader on every update.
    /// </summary>
    public static TRegistry UseShader<TRegistry>(this TRegistry registry, ShaderOptions? options = null)
        where TRegistry : IOpenUIComponentRegistry<Control> =>
        UseShader(registry, restricted: options?.IsRestricted == true);

    /// <summary>Restricted mode admits two attached views per library, with loop-free shaders and 30 Hz animation.</summary>
    public static TRegistry UseShader<TRegistry>(this TRegistry registry, bool restricted)
        where TRegistry : IOpenUIComponentRegistry<Control>
    {
        ArgumentNullException.ThrowIfNull(registry);

        var budget = restricted ? new ShaderBudget() : null;
        registry.Register(
            new OpenUIComponentDescriptor(
                "ShaderView",
                "Native GPU-accelerated SkSL fragment shader view with built-in iResolution/iTime/iMouse, streaming shimmer card placeholder, and reactive $state uniforms.",
                [
                    new("code", "string"),
                    new("uniforms", "object"),
                    new("height", "number"),
                    new("playing", "boolean")
                ])
            { Group = "Drawing" },
            (props, ctx) =>
            {
                static double ResolveHeight(IOpenUIProps p) =>
                    p.GetDouble("height") is double h ? Math.Clamp(h, 80.0, 720.0) : 260.0;

                static IReadOnlyDictionary<string, object>? ResolveUniforms(IOpenUIProps p)
                {
                    var obj = p.GetDictionary("uniforms");
                    if (obj is null || obj.Count == 0)
                        return null;

                    var dict = new Dictionary<string, object>(StringComparer.Ordinal);
                    foreach (var (k, v) in obj)
                    {
                        switch (v)
                        {
                            case double d:
                                dict[k] = (float)d;
                                break;
                            case float f:
                                dict[k] = f;
                                break;
                            case int i:
                                dict[k] = (float)i;
                                break;
                            case bool b:
                                dict[k] = b ? 1.0f : 0.0f;
                                break;
                            case IReadOnlyList<object?> arr when arr.Count is >= 1 and <= 4:
                                var vec = new float[arr.Count];
                                for (var idx = 0; idx < arr.Count; idx++)
                                    vec[idx] = arr[idx] is double ad ? (float)ad : arr[idx] is float af ? af : 0.0f;
                                dict[k] = vec;
                                break;
                        }
                    }
                    return dict;
                }

                var ctrl = new SkslShaderControl(ctx.Theme, budget)
                {
                    IsStreaming = ctx.IsStreaming,
                    ShaderCode = props.GetString("code") ?? string.Empty,
                    Uniforms = ResolveUniforms(props),
                    ViewHeight = ResolveHeight(props),
                    IsPlaying = props.GetBool("playing", true)
                };

                return ctx.WithPatcher(ctrl, (nextProps, nextCtx) =>
                {
                    ctrl.IsStreaming = nextCtx.IsStreaming;
                    var nextCode = nextProps.GetString("code") ?? string.Empty;
                    if (!string.Equals(ctrl.ShaderCode, nextCode, StringComparison.Ordinal))
                        ctrl.ShaderCode = nextCode;
                    ctrl.Uniforms = ResolveUniforms(nextProps);
                    ctrl.ViewHeight = ResolveHeight(nextProps);
                    ctrl.IsPlaying = nextProps.GetBool("playing", true);
                    return true;
                });
            });

        return registry;
    }
}
