using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Multi-series line or area time-series chart with optional forecast, markers, and comparison lines.</summary>
public sealed class TimeSeriesChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<string>> LabelsProperty =
        AvaloniaProperty.Register<TimeSeriesChart, IReadOnlyList<string>>(nameof(Labels), []);

    public static readonly StyledProperty<IReadOnlyList<TimeSeriesItem>> SeriesProperty =
        AvaloniaProperty.Register<TimeSeriesChart, IReadOnlyList<TimeSeriesItem>>(nameof(Series), []);

    public static readonly StyledProperty<string> ChartTypeProperty =
        AvaloniaProperty.Register<TimeSeriesChart, string>(nameof(ChartType), "line");

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<TimeSeriesChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<IReadOnlyList<TimeSeriesReference>> ReferencesProperty =
        AvaloniaProperty.Register<TimeSeriesChart, IReadOnlyList<TimeSeriesReference>>(nameof(References), []);

    public static readonly StyledProperty<IReadOnlyList<TimeSeriesMarker>> MarkersProperty =
        AvaloniaProperty.Register<TimeSeriesChart, IReadOnlyList<TimeSeriesMarker>>(nameof(Markers), []);

    public static readonly StyledProperty<string> CurveProperty =
        AvaloniaProperty.Register<TimeSeriesChart, string>(nameof(Curve), "smooth");

    public static readonly StyledProperty<string?> ForecastFromProperty =
        AvaloniaProperty.Register<TimeSeriesChart, string?>(nameof(ForecastFrom));

    public static readonly StyledProperty<bool> ShowPreviousProperty =
        AvaloniaProperty.Register<TimeSeriesChart, bool>(nameof(ShowPrevious), false);

    public static readonly StyledProperty<string> CompareLabelProperty =
        AvaloniaProperty.Register<TimeSeriesChart, string>(nameof(CompareLabel), "Previous period");

    static TimeSeriesChart()
    {
        RebuildOnChanged<TimeSeriesChart>(LabelsProperty);
        RebuildOnChanged<TimeSeriesChart>(SeriesProperty);
        RebuildOnChanged<TimeSeriesChart>(ChartTypeProperty);
        RebuildOnChanged<TimeSeriesChart>(FormatProperty);
        RebuildOnChanged<TimeSeriesChart>(ReferencesProperty);
        RebuildOnChanged<TimeSeriesChart>(MarkersProperty);
        RebuildOnChanged<TimeSeriesChart>(CurveProperty);
        RebuildOnChanged<TimeSeriesChart>(ForecastFromProperty);
        RebuildOnChanged<TimeSeriesChart>(ShowPreviousProperty);
        RebuildOnChanged<TimeSeriesChart>(CompareLabelProperty);
    }

    public IReadOnlyList<string> Labels { get => GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }
    public IReadOnlyList<TimeSeriesItem> Series { get => GetValue(SeriesProperty); set => SetValue(SeriesProperty, value); }
    public string ChartType { get => GetValue(ChartTypeProperty); set => SetValue(ChartTypeProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public IReadOnlyList<TimeSeriesReference> References { get => GetValue(ReferencesProperty); set => SetValue(ReferencesProperty, value); }
    public IReadOnlyList<TimeSeriesMarker> Markers { get => GetValue(MarkersProperty); set => SetValue(MarkersProperty, value); }
    public string Curve { get => GetValue(CurveProperty); set => SetValue(CurveProperty, value); }
    public string? ForecastFrom { get => GetValue(ForecastFromProperty); set => SetValue(ForecastFromProperty, value); }
    public bool ShowPrevious { get => GetValue(ShowPreviousProperty); set => SetValue(ShowPreviousProperty, value); }
    public string CompareLabel { get => GetValue(CompareLabelProperty); set => SetValue(CompareLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderTimeSeriesCore(
            Labels.ToList(),
            Series.Select(s => new DashboardLibrary.SeriesSpec(
                s.Name,
                s.Values.ToList(),
                s.Previous?.ToList() ?? [],
                s.Mark?.ToLowerInvariant(),
                s.Lows?.ToList() ?? [],
                s.Highs?.ToList() ?? [])).ToList(),
            (ChartType ?? "line").ToLowerInvariant(),
            ResolveFormatValue(Format),
            References.Select(r => new DashboardLibrary.ReferenceSpec(r.Label, r.Value, (r.Axis ?? "y").ToLowerInvariant())).ToList(),
            Markers.Select(m => new DashboardLibrary.MarkerSpec(m.Label, m.At)).ToList(),
            (Curve ?? "smooth").ToLowerInvariant(),
            ForecastFrom,
            ShowPrevious,
            CompareLabel,
            palette);
}
