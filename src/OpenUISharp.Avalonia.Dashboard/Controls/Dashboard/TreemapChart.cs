using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Squarified hierarchical treemap with optional group headers and period comparison.</summary>
public sealed class TreemapChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<TreemapEntry>> ItemsProperty =
        AvaloniaProperty.Register<TreemapChart, IReadOnlyList<TreemapEntry>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<TreemapChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<bool> ShowCompareProperty =
        AvaloniaProperty.Register<TreemapChart, bool>(nameof(ShowCompare), false);

    public static readonly StyledProperty<string> CompareLabelProperty =
        AvaloniaProperty.Register<TreemapChart, string>(nameof(CompareLabel), "Previous period");

    static TreemapChart()
    {
        RebuildOnChanged<TreemapChart>(ItemsProperty);
        RebuildOnChanged<TreemapChart>(FormatProperty);
        RebuildOnChanged<TreemapChart>(ShowCompareProperty);
        RebuildOnChanged<TreemapChart>(CompareLabelProperty);
    }

    public IReadOnlyList<TreemapEntry> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public bool ShowCompare { get => GetValue(ShowCompareProperty); set => SetValue(ShowCompareProperty, value); }
    public string CompareLabel { get => GetValue(CompareLabelProperty); set => SetValue(CompareLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette)
    {
        var hasGroups = Items.Any(x => !string.IsNullOrEmpty(x.Group));
        return DashboardLibrary.RenderTreemapCore(
            Items.Select(x => x.Label).ToList(),
            Items.Select(x => x.Value).ToList(),
            ResolveFormatValue(Format),
            Items.Select(x => x.Group ?? string.Empty).ToList(),
            hasGroups,
            ShowCompare,
            ShowCompare ? Items.Select(x => x.Previous).ToList() : [],
            CompareLabel,
            palette);
    }
}
