namespace OpenUISharp.Register.Interface;

/// <summary>
/// Describes a single positional/named property of an OpenUI component for prompt generation and schema validation.
/// </summary>
public sealed record OpenUIPropDescriptor(
    string Name,
    string TypeName,
    bool IsRequired = false,
    bool IsBindable = false,
    object? DefaultValue = null,
    string? Description = null);

/// <summary>
/// Describes an OpenUI component registered into an <see cref="IOpenUIComponentRegistry{TView}"/>.
/// </summary>
public sealed record OpenUIComponentDescriptor(
    string Name,
    string Description,
    IReadOnlyList<OpenUIPropDescriptor> Props,
    string? Group = null);

/// <summary>
/// Framework-agnostic reader for evaluated OpenUI component properties.
/// Decouples control libraries from <c>OpenUISharp.Lang</c>'s AST/value types.
/// </summary>
public interface IOpenUIProps
{
    string? GetString(string name);
    bool GetBool(string name, bool defaultValue = false);
    double? GetDouble(string name);
    int? GetInt(string name);
    IReadOnlyList<object?>? GetList(string name);
    IReadOnlyDictionary<string, object?>? GetDictionary(string name);
    string? GetBoundStateName(string name);
    bool HasAction(string name);
    object? GetRaw(string name);
}

/// <summary>
/// Framework-agnostic render context passed to registered component factories and patchers.
/// </summary>
/// <typeparam name="TView">The host UI framework's base view type (e.g., <c>Avalonia.Controls.Control</c>).</typeparam>
public interface IOpenUIRenderContext<TView>
{
    bool IsStreaming { get; }
    bool IsDarkTheme { get; }
    OpenUIThemeTokens Theme { get; }

    void SetState(string stateName, object? value);
    void SetFormField(string fieldName, object? value, string componentType);
    Task TriggerActionAsync(string propName, string? fallbackMessage = null);

    TView? RenderChild(object? rawValue);
    IReadOnlyList<TView> RenderChildren(object? rawValue);

    /// <summary>
    /// Attaches an in-place update callback to <paramref name="view"/> so subsequent streaming chunks
    /// or state updates patch properties without tearing down and recreating the view instance.
    /// </summary>
    TView WithPatcher(TView view, Func<IOpenUIProps, IOpenUIRenderContext<TView>, bool> patcher);
}

/// <summary>
/// Factory delegate that instantiates a <typeparamref name="TView"/> from evaluated OpenUI properties.
/// </summary>
public delegate TView? OpenUIComponentFactory<TView>(IOpenUIProps props, IOpenUIRenderContext<TView> context);

/// <summary>
/// Typed component registry contract implemented by an OpenUI host library (such as <c>AvaloniaOpenUILibrary</c>).
/// Because <typeparamref name="TView"/> is specific to the UI framework, extension methods targeting one host
/// framework cannot be accidentally mixed into another host framework at compile time.
/// </summary>
/// <typeparam name="TView">The host UI framework's base view type.</typeparam>
public interface IOpenUIComponentRegistry<TView>
{
    /// <summary>Canonical lowercase identifier of the host UI framework (for example <c>"avalonia"</c>, <c>"wpf"</c>, <c>"maui"</c>).</summary>
    string HostId { get; }

    /// <summary>Registers or overrides a component with the host library.</summary>
    void Register(OpenUIComponentDescriptor descriptor, OpenUIComponentFactory<TView> factory);
}

/// <summary>
/// Optional module interface for self-contained plugin packages that register one or more components.
/// </summary>
/// <typeparam name="TView">The target UI framework's base view type.</typeparam>
public interface IOpenUIComponentModule<TView>
{
    /// <summary>Target host identifier (for example <c>"avalonia"</c>) verified at runtime during dynamic registration.</summary>
    string TargetHostId { get; }

    /// <summary>Registers this module's components into <paramref name="registry"/>.</summary>
    void Register(IOpenUIComponentRegistry<TView> registry);
}
