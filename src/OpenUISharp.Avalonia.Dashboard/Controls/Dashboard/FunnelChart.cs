using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Conversion funnel chart supporting bars/tapered shapes and step-vs-start basis.</summary>
public sealed class FunnelChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<FunnelEntry>> ItemsProperty =
        AvaloniaProperty.Register<FunnelChart, IReadOnlyList<FunnelEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<FunnelChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<string> ShapeProperty =
        AvaloniaProperty.Register<FunnelChart, string>(nameof(Shape), "bars");

    public static readonly StyledProperty<string> BasisProperty =
        AvaloniaProperty.Register<FunnelChart, string>(nameof(Basis), "step");

    public static readonly StyledProperty<IReadOnlyList<TimeSeriesItem>> SegmentsProperty =
        AvaloniaProperty.Register<FunnelChart, IReadOnlyList<TimeSeriesItem>>(nameof(Segments), []);

    public static readonly StyledProperty<bool> ShowCompareProperty =
        AvaloniaProperty.Register<FunnelChart, bool>(nameof(ShowCompare), false);

    public static readonly StyledProperty<string> CompareLabelProperty =
        AvaloniaProperty.Register<FunnelChart, string>(nameof(CompareLabel), "Previous period");

    static FunnelChart()
    {
        RebuildOnChanged<FunnelChart>(ItemsProperty);
        RebuildOnChanged<FunnelChart>(FormatProperty);
        RebuildOnChanged<FunnelChart>(ShapeProperty);
        RebuildOnChanged<FunnelChart>(BasisProperty);
        RebuildOnChanged<FunnelChart>(SegmentsProperty);
        RebuildOnChanged<FunnelChart>(ShowCompareProperty);
        RebuildOnChanged<FunnelChart>(CompareLabelProperty);
    }

    public IReadOnlyList<FunnelEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public string Shape { get => GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }
    public string Basis { get => GetValue(BasisProperty); set => SetValue(BasisProperty, value); }
    public IReadOnlyList<TimeSeriesItem> Segments { get => GetValue(SegmentsProperty); set => SetValue(SegmentsProperty, value); }
    public bool ShowCompare { get => GetValue(ShowCompareProperty); set => SetValue(ShowCompareProperty, value); }
    public string CompareLabel { get => GetValue(CompareLabelProperty); set => SetValue(CompareLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderFunnelCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Value).ToList(),
            ResolveFormatValue(Format),
            Items.Select(x => x.Previous).ToList(),
            (Shape ?? "bars").ToLowerInvariant(),
            Segments.Select(s => new DashboardLibrary.SeriesSpec(
                s.Name,
                s.Values.ToList(),
                s.Previous?.ToList() ?? [],
                s.Mark?.ToLowerInvariant(),
                s.Lows?.ToList() ?? [],
                s.Highs?.ToList() ?? [])).ToList(),
            (Basis ?? "step").ToLowerInvariant(),
            ShowCompare,
            CompareLabel,
            palette);
}
