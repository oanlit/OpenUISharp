using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Grid of synchronized sparklines sharing a common y-domain.</summary>
public sealed class SmallMultiplesChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<string>> LabelsProperty =
        AvaloniaProperty.Register<SmallMultiplesChart, IReadOnlyList<string>>(nameof(Labels), []);

    public static readonly StyledProperty<IReadOnlyList<SmallMultipleItem>> ItemsProperty =
        AvaloniaProperty.Register<SmallMultiplesChart, IReadOnlyList<SmallMultipleItem>>(nameof(Items), []);

    public static readonly StyledProperty<string> ChartTypeProperty =
        AvaloniaProperty.Register<SmallMultiplesChart, string>(nameof(ChartType), "area");

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<SmallMultiplesChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<SmallMultiplesChart, int>(nameof(Columns), 3);

    public static readonly StyledProperty<bool> ShowPreviousProperty =
        AvaloniaProperty.Register<SmallMultiplesChart, bool>(nameof(ShowPrevious), false);

    public static readonly StyledProperty<string> CompareLabelProperty =
        AvaloniaProperty.Register<SmallMultiplesChart, string>(nameof(CompareLabel), "Previous period");

    static SmallMultiplesChart()
    {
        RebuildOnChanged<SmallMultiplesChart>(LabelsProperty);
        RebuildOnChanged<SmallMultiplesChart>(ItemsProperty);
        RebuildOnChanged<SmallMultiplesChart>(ChartTypeProperty);
        RebuildOnChanged<SmallMultiplesChart>(FormatProperty);
        RebuildOnChanged<SmallMultiplesChart>(ColumnsProperty);
        RebuildOnChanged<SmallMultiplesChart>(ShowPreviousProperty);
        RebuildOnChanged<SmallMultiplesChart>(CompareLabelProperty);
    }

    public IReadOnlyList<string> Labels { get => GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }
    public IReadOnlyList<SmallMultipleItem> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string ChartType { get => GetValue(ChartTypeProperty); set => SetValue(ChartTypeProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public int Columns { get => GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public bool ShowPrevious { get => GetValue(ShowPreviousProperty); set => SetValue(ShowPreviousProperty, value); }
    public string CompareLabel { get => GetValue(CompareLabelProperty); set => SetValue(CompareLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderSmallMultiplesCore(
            Labels.ToList(),
            Items.Select(s => new DashboardLibrary.SeriesSpec(s.Label, s.Values.ToList(), s.Previous?.ToList() ?? [], null, [], [])).ToList(),
            string.Equals(ChartType, "line", StringComparison.OrdinalIgnoreCase) ? "line" : "area",
            ResolveFormatValue(Format),
            Columns,
            ShowPrevious,
            CompareLabel,
            palette);
}
