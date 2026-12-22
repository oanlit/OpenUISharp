using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>
/// Base class for standalone, theme-aware OpenUISharp Dashboard controls.
/// Automatically rebuilds visual content when <see cref="StyledElement.ActualThemeVariantChanged"/> fires
/// or when subclass <see cref="StyledProperty{TValue}"/> values change.
/// </summary>
public abstract class DashboardControlBase : Border
{
    internal static readonly StyledProperty<OpenUITheme?> ThemeOverrideProperty =
        AvaloniaProperty.Register<DashboardControlBase, OpenUITheme?>(nameof(ThemeOverride));

    private OpenUIValue? _rawFormatSpec;
    private bool _isInitializing;

    internal OpenUITheme? ThemeOverride
    {
        get => GetValue(ThemeOverrideProperty);
        set => SetValue(ThemeOverrideProperty, value);
    }

    internal OpenUIValue? RawFormatSpec
    {
        get => _rawFormatSpec;
        set
        {
            _rawFormatSpec = value;
            if (!_isInitializing) Rebuild();
        }
    }

    static DashboardControlBase()
    {
        ThemeOverrideProperty.Changed.AddClassHandler<DashboardControlBase>((c, _) =>
        {
            if (!c._isInitializing) c.Rebuild();
        });
    }

    protected DashboardControlBase()
    {
        ActualThemeVariantChanged += (_, _) =>
        {
            if (!_isInitializing) Rebuild();
        };
    }

    public override void BeginInit()
    {
        _isInitializing = true;
        base.BeginInit();
    }

    public override void EndInit()
    {
        base.EndInit();
        _isInitializing = false;
        Rebuild();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (Child is null && !_isInitializing)
            Rebuild();
    }

    /// <summary>Rebuilds the control's visual tree using the current theme and properties.</summary>
    protected void Rebuild()
    {
        var theme = ThemeOverride ?? OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        var palette = DashboardPalette.Resolve(theme);
        Child = BuildContent(palette);
    }

    /// <summary>Constructs the visual content for the given resolved <see cref="DashboardPalette"/>.</summary>
    internal abstract Control BuildContent(DashboardPalette palette);

    /// <summary>Helper for subclasses to trigger <see cref="Rebuild"/> on property changes.</summary>
    protected static void RebuildOnChanged<TControl>(AvaloniaProperty property)
        where TControl : DashboardControlBase
    {
        property.Changed.AddClassHandler<TControl>((c, _) =>
        {
            if (!c._isInitializing) c.Rebuild();
        });
    }

    internal OpenUIValue ResolveFormatValue(string? format) =>
        _rawFormatSpec is not null and not OpenUINull
            ? _rawFormatSpec
            : OpenUIValue.FromString(string.IsNullOrWhiteSpace(format) ? "number" : format);
}
