namespace OpenUISharp.Avalonia.Controls;

/// <summary>Entry for <see cref="HorizontalBarsChart"/>.</summary>
public sealed record BarEntry(string Label, double Value, double? Previous = null, string? Group = null);

/// <summary>Box-plot summary entry for <see cref="DistributionChart"/>.</summary>
public sealed record DistributionEntry(string Label, double Min, double Q1, double Median, double Q3, double Max);

/// <summary>Before/after comparison entry for <see cref="DumbbellChart"/>.</summary>
public sealed record DumbbellEntry(string Label, double Before, double After);

/// <summary>Confidence/error interval entry for <see cref="IntervalsChart"/>.</summary>
public sealed record IntervalEntry(string Label, double Estimate, double Low, double High);

/// <summary>Ranked list entry for <see cref="LeaderboardChart"/>.</summary>
public sealed record RankedEntry(string Label, double Value, double? Previous = null);

/// <summary>Slice entry for <see cref="DonutChart"/>.</summary>
public sealed record SliceEntry(string Label, double Value);

/// <summary>Segment entry for <see cref="SegmentedBarChart"/>.</summary>
public sealed record SegmentEntry(string Label, double Value);

/// <summary>Tile entry for <see cref="TreemapChart"/>.</summary>
public sealed record TreemapEntry(string Label, double Value, string? Group = null, double? Previous = null);

/// <summary>Step or subtotal entry for <see cref="WaterfallChart"/>.</summary>
public sealed record WaterfallEntry(string Label, double Value, bool IsSubtotal = false);

/// <summary>Stage entry for <see cref="FunnelChart"/>.</summary>
public sealed record FunnelEntry(string Label, double Value, double? Previous = null);

/// <summary>Directed flow link for <see cref="FlowChart"/>.</summary>
public sealed record FlowLinkEntry(string Source, string Target, double Value, double? Previous = null);

/// <summary>Cohort row entry for <see cref="CohortsChart"/>.</summary>
public sealed record CohortRowEntry(string Label, double? Size, IReadOnlyList<double?> Values);

/// <summary>Point entry for <see cref="ScatterChart"/>.</summary>
public sealed record ScatterPointEntry(string Label, double X, double Y, double? Size = null, string? Group = null);

/// <summary>Region entry for <see cref="GeoMapControl"/>.</summary>
public sealed record GeoMapItem(string Region, double Value, double? Previous = null);

/// <summary>Geo-located point entry for <see cref="PointMapControl"/>.</summary>
public sealed record PointMapItem(string Label, double Latitude, double Longitude, double Value, double? Previous = null, string? Group = null);

/// <summary>Series definition for <see cref="TimeSeriesChart"/> and <see cref="HorizontalBarsChart"/>.</summary>
public sealed record TimeSeriesItem(
    string Name,
    IReadOnlyList<double?> Values,
    IReadOnlyList<double?>? Previous = null,
    string? Mark = null,
    IReadOnlyList<double?>? Lows = null,
    IReadOnlyList<double?>? Highs = null);

/// <summary>Reference line for <see cref="TimeSeriesChart"/>.</summary>
public sealed record TimeSeriesReference(double Value, string Label = "Reference", string Axis = "y");

/// <summary>X-axis event marker for <see cref="TimeSeriesChart"/>.</summary>
public sealed record TimeSeriesMarker(string Label, string At);

/// <summary>Sparkline series item for <see cref="SmallMultiplesChart"/>.</summary>
public sealed record SmallMultipleItem(string Label, IReadOnlyList<double?> Values, IReadOnlyList<double?>? Previous = null);

/// <summary>Service uptime row for <see cref="StatusTimelineChart"/>.</summary>
public sealed record StatusTimelineService(string Name, IReadOnlyList<string?> Statuses);

/// <summary>Split segment for <see cref="KpiCardControl"/>.</summary>
public sealed record KpiSplitEntry(string Label, double Value);

/// <summary>Status pill for <see cref="KpiCardControl"/>.</summary>
public sealed record KpiStateEntry(string Label, string Tone = "neutral");
