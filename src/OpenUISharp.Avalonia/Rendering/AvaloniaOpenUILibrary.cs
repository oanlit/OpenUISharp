using Avalonia.Controls;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.Rendering;

/// <summary>
/// Pairs an `OpenUILibrary` (schema + prompt generator) with native Avalonia control renderers.
/// Implements <see cref="IOpenUIComponentRegistry{TView}"/> for <see cref="Control"/> so standalone
/// Avalonia control libraries can register components without referencing <c>OpenUISharp.Avalonia</c> or <c>OpenUISharp.Lang</c>.
/// </summary>
public sealed class AvaloniaOpenUILibrary : IOpenUIComponentRegistry<Control>
{
    public const string AvaloniaHostId = "avalonia";

    private readonly Dictionary<string, AvaloniaComponentRenderer> _renderers = new(StringComparer.Ordinal);

    public string HostId => AvaloniaHostId;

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

    /// <summary>
    /// Registers a framework-decoupled component via <see cref="IOpenUIComponentRegistry{TView}"/>.
    /// </summary>
    public void Register(OpenUIComponentDescriptor descriptor, OpenUIComponentFactory<Control> factory)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(factory);

        var props = descriptor.Props.Select(OpenUIRegistryAdapters.ToPropSpec).ToArray();
        Register(
            descriptor.Name,
            descriptor.Description,
            props,
            (el, ctx) => factory(new OpenUINodePropsAdapter(el), new AvaloniaRenderContextAdapter(ctx, el)),
            descriptor.Group);
    }

    /// <summary>
    /// Registers an <see cref="IOpenUIComponentModule{TView}"/> after verifying its <see cref="IOpenUIComponentModule{TView}.TargetHostId"/> matches <see cref="HostId"/>.
    /// </summary>
    public AvaloniaOpenUILibrary RegisterModule(IOpenUIComponentModule<Control> module)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (!string.Equals(module.TargetHostId, HostId, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Component module '{module.GetType().Name}' targets host '{module.TargetHostId}', which is incompatible with '{HostId}'.");
        }
        module.Register(this);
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

    public Control? Render(OpenUINode element, OpenUIRenderContext context)
    {
        if (_renderers.TryGetValue(element.TypeName, out var renderer))
            return renderer(element, context);
        return null;
    }

    public string ToSpecJson(bool indented = true) => Schema.ToSpecJson(indented);

    public string Prompt(OpenUILibraryPromptOptions? options = null) =>
        Schema.Prompt(options);
}
