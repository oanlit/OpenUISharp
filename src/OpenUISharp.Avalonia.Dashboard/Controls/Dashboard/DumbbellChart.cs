using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Before/after dumbbell comparison chart with directional delta indicators.</summary>
public sealed class DumbbellChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<DumbbellEntry>> ItemsProperty =
        AvaloniaProperty.Register<DumbbellChart, IReadOnlyList<DumbbellEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<DumbbellChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<string> BeforeLabelProperty =
        AvaloniaProperty.Register<DumbbellChart, string>(nameof(BeforeLabel), "Before");

    public static readonly StyledProperty<string> AfterLabelProperty =
        AvaloniaProperty.Register<DumbbellChart, string>(nameof(AfterLabel), "After");

    public static readonly StyledProperty<string> GoodWhenProperty =
        AvaloniaProperty.Register<DumbbellChart, string>(nameof(GoodWhen), "up");

    static DumbbellChart()
    {
        RebuildOnChanged<DumbbellChart>(ItemsProperty);
        RebuildOnChanged<DumbbellChart>(FormatProperty);
        RebuildOnChanged<DumbbellChart>(BeforeLabelProperty);
        RebuildOnChanged<DumbbellChart>(AfterLabelProperty);
        RebuildOnChanged<DumbbellChart>(GoodWhenProperty);
    }

    public IReadOnlyList<DumbbellEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public string BeforeLabel { get => GetValue(BeforeLabelProperty); set => SetValue(BeforeLabelProperty, value); }
    public string AfterLabel { get => GetValue(AfterLabelProperty); set => SetValue(AfterLabelProperty, value); }
    public string GoodWhen { get => GetValue(GoodWhenProperty); set => SetValue(GoodWhenProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderDumbbellCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Before).ToList(),
            Items.Select(x => x.After).ToList(),
            ResolveFormatValue(Format),
            BeforeLabel,
            AfterLabel,
            (GoodWhen ?? "up").ToLowerInvariant(),
            palette);
}
