using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Horizontal box-plot distribution chart (min, Q1, median, Q3, max).</summary>
public sealed class DistributionChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<DistributionEntry>> ItemsProperty =
        AvaloniaProperty.Register<DistributionChart, IReadOnlyList<DistributionEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<DistributionChart, string>(nameof(Format), "number");

    static DistributionChart()
    {
        RebuildOnChanged<DistributionChart>(ItemsProperty);
        RebuildOnChanged<DistributionChart>(FormatProperty);
    }

    public IReadOnlyList<DistributionEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderDistributionCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Min).ToList(),
            Items.Select(x => x.Q1).ToList(),
            Items.Select(x => x.Median).ToList(),
            Items.Select(x => x.Q3).ToList(),
            Items.Select(x => x.Max).ToList(),
            ResolveFormatValue(Format),
            palette);
}
