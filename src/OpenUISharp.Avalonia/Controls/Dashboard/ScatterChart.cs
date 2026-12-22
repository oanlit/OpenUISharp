using Avalonia;
using Avalonia.Controls;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>Multi-group / bubble scatter plot with reference lines and quadrant labels.</summary>
public sealed class ScatterChart : DashboardControlBase
{
    public static readonly StyledProperty<IReadOnlyList<ScatterPointEntry>> PointsProperty =
        AvaloniaProperty.Register<ScatterChart, IReadOnlyList<ScatterPointEntry>>(nameof(Points), []);

    public static readonly StyledProperty<string> XLabelProperty =
        AvaloniaProperty.Register<ScatterChart, string>(nameof(XLabel), "X");

    public static readonly StyledProperty<string> YLabelProperty =
        AvaloniaProperty.Register<ScatterChart, string>(nameof(YLabel), "Y");

    public static readonly StyledProperty<string> XFormatProperty =
        AvaloniaProperty.Register<ScatterChart, string>(nameof(XFormat), "number");

    public static readonly StyledProperty<string> YFormatProperty =
        AvaloniaProperty.Register<ScatterChart, string>(nameof(YFormat), "number");

    public static readonly StyledProperty<string> SizeLabelProperty =
        AvaloniaProperty.Register<ScatterChart, string>(nameof(SizeLabel), "Size");

    public static readonly StyledProperty<IReadOnlyList<TimeSeriesReference>> ReferencesProperty =
        AvaloniaProperty.Register<ScatterChart, IReadOnlyList<TimeSeriesReference>>(nameof(References), []);

    public static readonly StyledProperty<IReadOnlyList<string>> QuadrantsProperty =
        AvaloniaProperty.Register<ScatterChart, IReadOnlyList<string>>(nameof(Quadrants), []);

    private OpenUIValue? _rawXFormatSpec;
    private OpenUIValue? _rawYFormatSpec;

    internal OpenUIValue? RawXFormatSpec
    {
        get => _rawXFormatSpec;
        set
        {
            if (Equals(_rawXFormatSpec, value)) return;
            _rawXFormatSpec = value;
            Rebuild();
        }
    }

    internal OpenUIValue? RawYFormatSpec
    {
        get => _rawYFormatSpec;
        set
        {
            if (Equals(_rawYFormatSpec, value)) return;
            _rawYFormatSpec = value;
            Rebuild();
        }
    }

    static ScatterChart()
    {
        RebuildOnChanged<ScatterChart>(PointsProperty);
        RebuildOnChanged<ScatterChart>(XLabelProperty);
        RebuildOnChanged<ScatterChart>(YLabelProperty);
        RebuildOnChanged<ScatterChart>(XFormatProperty);
        RebuildOnChanged<ScatterChart>(YFormatProperty);
        RebuildOnChanged<ScatterChart>(SizeLabelProperty);
        RebuildOnChanged<ScatterChart>(ReferencesProperty);
        RebuildOnChanged<ScatterChart>(QuadrantsProperty);
    }

    public IReadOnlyList<ScatterPointEntry> Points { get => GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
    public string XLabel { get => GetValue(XLabelProperty); set => SetValue(XLabelProperty, value); }
    public string YLabel { get => GetValue(YLabelProperty); set => SetValue(YLabelProperty, value); }
    public string XFormat { get => GetValue(XFormatProperty); set => SetValue(XFormatProperty, value); }
    public string YFormat { get => GetValue(YFormatProperty); set => SetValue(YFormatProperty, value); }
    public string SizeLabel { get => GetValue(SizeLabelProperty); set => SetValue(SizeLabelProperty, value); }
    public IReadOnlyList<TimeSeriesReference> References { get => GetValue(ReferencesProperty); set => SetValue(ReferencesProperty, value); }
    public IReadOnlyList<string> Quadrants { get => GetValue(QuadrantsProperty); set => SetValue(QuadrantsProperty, value); }

    internal override Control BuildContent(DashboardPalette palette) =>
        DashboardLibrary.RenderScatterCore(
            Points.Select(x => x.Label).ToList(),
            Points.Select(x => (double?)x.X).ToList(),
            Points.Select(x => (double?)x.Y).ToList(),
            XLabel,
            YLabel,
            _rawXFormatSpec is not (null or OpenUINull) ? _rawXFormatSpec : OpenUIValue.FromString(string.IsNullOrWhiteSpace(XFormat) ? "number" : XFormat),
            _rawYFormatSpec is not (null or OpenUINull) ? _rawYFormatSpec : OpenUIValue.FromString(string.IsNullOrWhiteSpace(YFormat) ? "number" : YFormat),
            Points.Select(x => x.Size).ToList(),
            Points.Select(x => x.Group ?? string.Empty).ToList(),
            References.Select(r => new DashboardLibrary.ReferenceSpec(r.Label, r.Value, (r.Axis ?? "y").ToLowerInvariant())).ToList(),
            SizeLabel,
            Quadrants.ToList(),
            palette);
}
