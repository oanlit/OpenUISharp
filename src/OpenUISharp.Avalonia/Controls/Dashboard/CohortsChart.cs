using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Retention cohort matrix with animated view switching.</summary>
public sealed class CohortsChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<string>> CohortsProperty =
        AvaloniaProperty.Register<CohortsChart, IReadOnlyList<string>>(nameof(Cohorts), []);

    public static readonly StyledProperty<IReadOnlyList<string>> PeriodsProperty =
        AvaloniaProperty.Register<CohortsChart, IReadOnlyList<string>>(nameof(Periods), []);

    public static readonly StyledProperty<IReadOnlyList<double?>> ValuesProperty =
        AvaloniaProperty.Register<CohortsChart, IReadOnlyList<double?>>(nameof(Values), []);

    public static readonly StyledProperty<IReadOnlyList<double?>> SizesProperty =
        AvaloniaProperty.Register<CohortsChart, IReadOnlyList<double?>>(nameof(Sizes), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<CohortsChart, string>(nameof(Format), "percent");

    public static readonly StyledProperty<bool> ShowValuesProperty =
        AvaloniaProperty.Register<CohortsChart, bool>(nameof(ShowValues), true);

    public static readonly StyledProperty<string> ViewModeProperty =
        AvaloniaProperty.Register<CohortsChart, string>(nameof(ViewMode), "percent");

    static CohortsChart()
    {
        RebuildOnChanged<CohortsChart>(CohortsProperty);
        RebuildOnChanged<CohortsChart>(PeriodsProperty);
        RebuildOnChanged<CohortsChart>(ValuesProperty);
        RebuildOnChanged<CohortsChart>(SizesProperty);
        RebuildOnChanged<CohortsChart>(FormatProperty);
        RebuildOnChanged<CohortsChart>(ShowValuesProperty);
        RebuildOnChanged<CohortsChart>(ViewModeProperty);
    }

    public IReadOnlyList<string> Cohorts { get => GetValue(CohortsProperty); set => SetValue(CohortsProperty, value); }
    public IReadOnlyList<string> Periods { get => GetValue(PeriodsProperty); set => SetValue(PeriodsProperty, value); }
    public IReadOnlyList<double?> Values { get => GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public IReadOnlyList<double?> Sizes { get => GetValue(SizesProperty); set => SetValue(SizesProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public bool ShowValues { get => GetValue(ShowValuesProperty); set => SetValue(ShowValuesProperty, value); }
    public string ViewMode { get => GetValue(ViewModeProperty); set => SetValue(ViewModeProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderCohortsCore(
            Cohorts.ToList(),
            Periods.ToList(),
            Values.ToList(),
            Sizes.ToList(),
            ResolveFormatValue(Format),
            ShowValues,
            ViewMode,
            palette);
}
