using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Directed Sankey flow diagram across stages.</summary>
public sealed class FlowChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<FlowLinkEntry>> LinksProperty =
        AvaloniaProperty.Register<FlowChart, IReadOnlyList<FlowLinkEntry>>(nameof(Links), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<FlowChart, string>(nameof(Format), "number");

    public static readonly StyledProperty<bool> ShowCompareProperty =
        AvaloniaProperty.Register<FlowChart, bool>(nameof(ShowCompare), false);

    public static readonly StyledProperty<string> CompareLabelProperty =
        AvaloniaProperty.Register<FlowChart, string>(nameof(CompareLabel), "Previous period");

    static FlowChart()
    {
        RebuildOnChanged<FlowChart>(LinksProperty);
        RebuildOnChanged<FlowChart>(FormatProperty);
        RebuildOnChanged<FlowChart>(ShowCompareProperty);
        RebuildOnChanged<FlowChart>(CompareLabelProperty);
    }

    public IReadOnlyList<FlowLinkEntry> Links { get => GetValue(LinksProperty); set => SetValue(LinksProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public bool ShowCompare { get => GetValue(ShowCompareProperty); set => SetValue(ShowCompareProperty, value); }
    public string CompareLabel { get => GetValue(CompareLabelProperty); set => SetValue(CompareLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderFlowSankeyCore(
            Links.Select(x => x.Source).ToList(),
            Links.Select(x => x.Target).ToList(),
            Links.Select(x => x.Value).ToList(),
            Links.Select(x => x.Previous).ToList(),
            ResolveFormatValue(Format),
            ShowCompare,
            CompareLabel,
            palette);
}
