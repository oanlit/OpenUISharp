using Avalonia.Controls;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Rendering;

/// <summary>
/// Pairs an `OpenUILibrary` (schema + prompt generator) with native Avalonia control renderers.
/// </summary>
public sealed class AvaloniaOpenUILibrary
{
    private readonly Dictionary<string, AvaloniaComponentRenderer> _renderers = new(StringComparer.Ordinal);

    public OpenUILibrary Schema { get; }

    public AvaloniaOpenUILibrary(string? id = null, string? rootComponent = null)
    {
        Schema = new OpenUILibrary
        {
            Id = id,
            RootComponent = rootComponent
        };
    }

    public AvaloniaOpenUILibrary Register(
        string name,
        string description,
        IReadOnlyList<OpenUIPropSpec> props,
        AvaloniaComponentRenderer renderer,
        string? group = null)
    {
        Schema.AddComponent(new OpenUIComponentSpec(name, description, props, group));
        _renderers[name] = renderer;
        return this;
    }

    public AvaloniaOpenUILibrary RegisterAlias(string aliasName, string targetName, string description, IReadOnlyList<OpenUIPropSpec> props, string? group = null)
    {
        if (!_renderers.TryGetValue(targetName, out var target))
            throw new InvalidOperationException($"Target component `{targetName}` is not registered.");
        return Register(aliasName, description, props, target, group);
    }

    public AvaloniaOpenUILibrary RegisterFunction(OpenUIFunctionSpec spec)
    {
        Schema.AddFunction(spec);
        return this;
    }

    public Control? Render(OpenUIElement element, OpenUIRenderContext context)
    {
        if (_renderers.TryGetValue(element.TypeName, out var renderer))
            return renderer(element, context);
        return null;
    }

    public string ToSpecJson(bool indented = true) => Schema.ToSpecJson(indented);

    public string GenerateSystemPrompt(OpenUILibraryPromptOptions? options = null) =>
        Schema.GenerateSystemPrompt(options);
}
