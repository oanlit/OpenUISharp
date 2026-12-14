using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Proportional horizontal segmented bar with interactive legend.</summary>
public sealed class SegmentedBarChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<SegmentEntry>> ItemsProperty =
        AvaloniaProperty.Register<SegmentedBarChart, IReadOnlyList<SegmentEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<SegmentedBarChart, string>(nameof(Format), "number");

    static SegmentedBarChart()
    {
        RebuildOnChanged<SegmentedBarChart>(ItemsProperty);
        RebuildOnChanged<SegmentedBarChart>(FormatProperty);
    }

    public IReadOnlyList<SegmentEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderSegmentedBarCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Value).ToList(),
            ResolveFormatValue(Format),
            palette);
}
