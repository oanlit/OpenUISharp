using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Donut ring chart with center metric and interactive legend.</summary>
public sealed class DonutChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<SliceEntry>> ItemsProperty =
        AvaloniaProperty.Register<DonutChart, IReadOnlyList<SliceEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<DonutChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<string> CenterLabelProperty =
        AvaloniaProperty.Register<DonutChart, string>(nameof(CenterLabel), "Total");

    static DonutChart()
    {
        RebuildOnChanged<DonutChart>(ItemsProperty);
        RebuildOnChanged<DonutChart>(FormatProperty);
        RebuildOnChanged<DonutChart>(CenterLabelProperty);
    }

    public IReadOnlyList<SliceEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public string CenterLabel { get => GetValue(CenterLabelProperty); set => SetValue(CenterLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderDonutCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Value).ToList(),
            ResolveFormatValue(Format),
            CenterLabel,
            palette);
}
