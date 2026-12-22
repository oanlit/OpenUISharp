using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Proportional-bubble world or US geo point map with responsive ranked side list.</summary>
public sealed class PointMapControl : DashboardControlBase
{
    public static readonly StyledProperty<string> RegionProperty =
        AvaloniaProperty.Register<PointMapControl, string>(nameof(Region), "world");

    public static readonly StyledProperty<IReadOnlyList<PointMapItem>> PointsProperty =
        AvaloniaProperty.Register<PointMapControl, IReadOnlyList<PointMapItem>>(nameof(Points), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<PointMapControl, string>(nameof(Format), "number");

    public static readonly StyledProperty<string> GoodWhenProperty =
        AvaloniaProperty.Register<PointMapControl, string>(nameof(GoodWhen), "up");

    public static readonly StyledProperty<string> ValueLabelProperty =
        AvaloniaProperty.Register<PointMapControl, string>(nameof(ValueLabel), "Value");

    static PointMapControl()
    {
        RebuildOnChanged<PointMapControl>(RegionProperty);
        RebuildOnChanged<PointMapControl>(PointsProperty);
        RebuildOnChanged<PointMapControl>(FormatProperty);
        RebuildOnChanged<PointMapControl>(GoodWhenProperty);
        RebuildOnChanged<PointMapControl>(ValueLabelProperty);
    }

    public string Region { get => GetValue(RegionProperty); set => SetValue(RegionProperty, value); }
    public IReadOnlyList<PointMapItem> Points { get => GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public string GoodWhen { get => GetValue(GoodWhenProperty); set => SetValue(GoodWhenProperty, value); }
    public string ValueLabel { get => GetValue(ValueLabelProperty); set => SetValue(ValueLabelProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderPointMapCore(
            Region,
            Points.Select(x => x.Label).ToList(),
            Points.Select(x => (double?)x.Latitude).ToList(),
            Points.Select(x => (double?)x.Longitude).ToList(),
            Points.Select(x => (double?)x.Value).ToList(),
            Points.Select(x => x.Previous).ToList(),
            (GoodWhen ?? "up").ToLowerInvariant(),
            Points.Select(x => x.Group ?? string.Empty).ToList(),
            ResolveFormatValue(Format),
            ValueLabel,
            palette);
}
