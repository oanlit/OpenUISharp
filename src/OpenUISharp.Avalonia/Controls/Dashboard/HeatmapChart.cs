using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>2D matrix heatmap with optional midpoint diverging scale and cell view switcher.</summary>
public sealed class HeatmapChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<string>> RowsProperty =
        AvaloniaProperty.Register<HeatmapChart, IReadOnlyList<string>>(nameof(Rows), []);

    public static readonly StyledProperty<IReadOnlyList<string>> ColumnsProperty =
        AvaloniaProperty.Register<HeatmapChart, IReadOnlyList<string>>(nameof(Columns), []);

    public static readonly StyledProperty<IReadOnlyList<double?>> ValuesProperty =
        AvaloniaProperty.Register<HeatmapChart, IReadOnlyList<double?>>(nameof(Values), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<HeatmapChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<double?> MidpointProperty =
        AvaloniaProperty.Register<HeatmapChart, double?>(nameof(Midpoint));

    public static readonly StyledProperty<bool> ShowValuesProperty =
        AvaloniaProperty.Register<HeatmapChart, bool>(nameof(ShowValues), true);

    public static readonly StyledProperty<string> ViewModeProperty =
        AvaloniaProperty.Register<HeatmapChart, string>(nameof(ViewMode), "count");

    static HeatmapChart()
    {
        RebuildOnChanged<HeatmapChart>(RowsProperty);
        RebuildOnChanged<HeatmapChart>(ColumnsProperty);
        RebuildOnChanged<HeatmapChart>(ValuesProperty);
        RebuildOnChanged<HeatmapChart>(FormatProperty);
        RebuildOnChanged<HeatmapChart>(MidpointProperty);
        RebuildOnChanged<HeatmapChart>(ShowValuesProperty);
        RebuildOnChanged<HeatmapChart>(ViewModeProperty);
    }

    public IReadOnlyList<string> Rows { get => GetValue(RowsProperty); set => SetValue(RowsProperty, value); }
    public IReadOnlyList<string> Columns { get => GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public IReadOnlyList<double?> Values { get => GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public double? Midpoint { get => GetValue(MidpointProperty); set => SetValue(MidpointProperty, value); }
    public bool ShowValues { get => GetValue(ShowValuesProperty); set => SetValue(ShowValuesProperty, value); }
    public string ViewMode { get => GetValue(ViewModeProperty); set => SetValue(ViewModeProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderHeatmapCore(
            Rows.ToList(),
            Columns.ToList(),
            Values.ToList(),
            ResolveFormatValue(Format),
            Midpoint,
            ShowValues,
            ViewMode,
            palette);
}
