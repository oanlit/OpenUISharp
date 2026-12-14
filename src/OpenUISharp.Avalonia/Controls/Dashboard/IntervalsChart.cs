using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Confidence / error interval plot with optional baseline threshold.</summary>
public sealed class IntervalsChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<IntervalEntry>> ItemsProperty =
        AvaloniaProperty.Register<IntervalsChart, IReadOnlyList<IntervalEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<IntervalsChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<double> BaselineProperty =
        AvaloniaProperty.Register<IntervalsChart, double>(nameof(Baseline), 0.0);

    public static readonly StyledProperty<string> BaselineLabelProperty =
        AvaloniaProperty.Register<IntervalsChart, string>(nameof(BaselineLabel), "No effect");

    public static readonly StyledProperty<string> GoodWhenProperty =
        AvaloniaProperty.Register<IntervalsChart, string>(nameof(GoodWhen), "up");

    static IntervalsChart()
    {
        RebuildOnChanged<IntervalsChart>(ItemsProperty);
        RebuildOnChanged<IntervalsChart>(FormatProperty);
        RebuildOnChanged<IntervalsChart>(BaselineProperty);
        RebuildOnChanged<IntervalsChart>(BaselineLabelProperty);
        RebuildOnChanged<IntervalsChart>(GoodWhenProperty);
    }

    public IReadOnlyList<IntervalEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public double Baseline { get => GetValue(BaselineProperty); set => SetValue(BaselineProperty, value); }
    public string BaselineLabel { get => GetValue(BaselineLabelProperty); set => SetValue(BaselineLabelProperty, value); }
    public string GoodWhen { get => GetValue(GoodWhenProperty); set => SetValue(GoodWhenProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderIntervalsCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Estimate).ToList(),
            Items.Select(x => x.Low).ToList(),
            Items.Select(x => x.High).ToList(),
            ResolveFormatValue(Format),
            Baseline,
            BaselineLabel,
            (GoodWhen ?? "up").ToLowerInvariant(),
            palette);
}
