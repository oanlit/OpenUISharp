using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Bridge / waterfall chart showing running totals, increases, and decreases.</summary>
public sealed class WaterfallChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<WaterfallEntry>> ItemsProperty =
        AvaloniaProperty.Register<WaterfallChart, IReadOnlyList<WaterfallEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<WaterfallChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<string> EndLabelProperty =
        AvaloniaProperty.Register<WaterfallChart, string>(nameof(EndLabel), "End");

    public static readonly StyledProperty<string> GoodWhenProperty =
        AvaloniaProperty.Register<WaterfallChart, string>(nameof(GoodWhen), "up");

    static WaterfallChart()
    {
        RebuildOnChanged<WaterfallChart>(ItemsProperty);
        RebuildOnChanged<WaterfallChart>(FormatProperty);
        RebuildOnChanged<WaterfallChart>(EndLabelProperty);
        RebuildOnChanged<WaterfallChart>(GoodWhenProperty);
    }

    public IReadOnlyList<WaterfallEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public string EndLabel { get => GetValue(EndLabelProperty); set => SetValue(EndLabelProperty, value); }
    public string GoodWhen { get => GetValue(GoodWhenProperty); set => SetValue(GoodWhenProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderWaterfallCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Value).ToList(),
            ResolveFormatValue(Format),
            EndLabel,
            (GoodWhen ?? "up").ToLowerInvariant(),
            Items.Where(x => x.IsSubtotal).Select(x => x.Label).ToHashSet(StringComparer.Ordinal),
            palette);
}
