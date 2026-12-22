using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Grouped or stacked horizontal/vertical bar chart.</summary>
public sealed class HorizontalBarsChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<string>> LabelsProperty =
        AvaloniaProperty.Register<HorizontalBarsChart, IReadOnlyList<string>>(nameof(Labels), []);

    public static readonly StyledProperty<IReadOnlyList<TimeSeriesItem>> SeriesProperty =
        AvaloniaProperty.Register<HorizontalBarsChart, IReadOnlyList<TimeSeriesItem>>(nameof(Series), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<HorizontalBarsChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<bool> IsHorizontalProperty =
        AvaloniaProperty.Register<HorizontalBarsChart, bool>(nameof(IsHorizontal), true);

    public static readonly StyledProperty<bool> StackedProperty =
        AvaloniaProperty.Register<HorizontalBarsChart, bool>(nameof(Stacked), false);

    public static readonly StyledProperty<bool> ShowPreviousProperty =
        AvaloniaProperty.Register<HorizontalBarsChart, bool>(nameof(ShowPrevious), false);

    public static readonly StyledProperty<string> CompareLabelProperty =
        AvaloniaProperty.Register<HorizontalBarsChart, string>(nameof(CompareLabel), "Previous period");

    static HorizontalBarsChart()
    {
        RebuildOnChanged<HorizontalBarsChart>(LabelsProperty);
        RebuildOnChanged<HorizontalBarsChart>(SeriesProperty);
        RebuildOnChanged<HorizontalBarsChart>(FormatProperty);
        RebuildOnChanged<HorizontalBarsChart>(IsHorizontalProperty);
        RebuildOnChanged<HorizontalBarsChart>(StackedProperty);
        RebuildOnChanged<HorizontalBarsChart>(ShowPreviousProperty);
        RebuildOnChanged<HorizontalBarsChart>(CompareLabelProperty);
    }

    public IReadOnlyList<string> Labels { get => GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }
    public IReadOnlyList<TimeSeriesItem> Series { get => GetValue(SeriesProperty); set => SetValue(SeriesProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public bool IsHorizontal { get => GetValue(IsHorizontalProperty); set => SetValue(IsHorizontalProperty, value); }
    public bool Stacked { get => GetValue(StackedProperty); set => SetValue(StackedProperty, value); }
    public bool ShowPrevious { get => GetValue(ShowPreviousProperty); set => SetValue(ShowPreviousProperty, value); }
    public string CompareLabel { get => GetValue(CompareLabelProperty); set => SetValue(CompareLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderBarsCore(
            Labels.ToList(),
            Series.Select(s => new DashboardLibrary.SeriesSpec(
                s.Name,
                s.Values.ToList(),
                s.Previous?.ToList() ?? [],
                s.Mark?.ToLowerInvariant(),
                s.Lows?.ToList() ?? [],
                s.Highs?.ToList() ?? [])).ToList(),
            ResolveFormatValue(Format),
            IsHorizontal,
            Stacked,
            ShowPrevious,
            CompareLabel,
            palette);
}
