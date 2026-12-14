using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Choropleth world or US geo map paired with a responsive ranked side list.</summary>
public sealed class GeoMapControl : DashboardControlBase
{
    public static readonly StyledProperty<string> RegionProperty =
        AvaloniaProperty.Register<GeoMapControl, string>(nameof(Region), "world");

    public static readonly StyledProperty<IReadOnlyList<GeoMapItem>> ItemsProperty =
        AvaloniaProperty.Register<GeoMapControl, IReadOnlyList<GeoMapItem>>(nameof(Items), []);

    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<GeoMapControl, string>(nameof(Format), "number");

    public static readonly StyledProperty<string> GoodWhenProperty =
        AvaloniaProperty.Register<GeoMapControl, string>(nameof(GoodWhen), "up");

    public static readonly StyledProperty<int?> LimitProperty =
        AvaloniaProperty.Register<GeoMapControl, int?>(nameof(Limit));

    public static readonly StyledProperty<string> ViewModeProperty =
        AvaloniaProperty.Register<GeoMapControl, string>(nameof(ViewMode), "count");

    static GeoMapControl()
    {
        RebuildOnChanged<GeoMapControl>(RegionProperty);
        RebuildOnChanged<GeoMapControl>(ItemsProperty);
        RebuildOnChanged<GeoMapControl>(FormatProperty);
        RebuildOnChanged<GeoMapControl>(GoodWhenProperty);
        RebuildOnChanged<GeoMapControl>(LimitProperty);
        RebuildOnChanged<GeoMapControl>(ViewModeProperty);
    }

    public string Region { get => GetValue(RegionProperty); set => SetValue(RegionProperty, value); }
    public IReadOnlyList<GeoMapItem> Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public string Format { get => GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public string GoodWhen { get => GetValue(GoodWhenProperty); set => SetValue(GoodWhenProperty, value); }
    public int? Limit { get => GetValue(LimitProperty); set => SetValue(LimitProperty, value); }
    public string ViewMode { get => GetValue(ViewModeProperty); set => SetValue(ViewModeProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderGeoMapCore(
            Region,
            Items.Select(x => x.Region).ToList(),
            Items.Select(x => (double?)x.Value).ToList(),
            Items.Select(x => x.Previous).ToList(),
            ResolveFormatValue(Format),
            (GoodWhen ?? "up").ToLowerInvariant(),
            Limit,
            ViewMode,
            palette);
}
