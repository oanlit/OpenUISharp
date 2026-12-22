using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using OpenUISharp.Avalonia.Controls;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

public static partial class DashboardLibrary
{
    internal sealed record SeriesSpec(
        string Name,
        List<double?> Values,
        List<double?> Previous,
        string? Mark,
        List<double?> Lows,
        List<double?> Highs);

    internal sealed record ReferenceSpec(string Label, double Value, string Axis);
    internal sealed record MarkerSpec(string Label, string At);

    private static void RegisterTrendAndComparisonComponents(AvaloniaOpenUILibrary lib)
    {
        // ── Trends (6) ──

        // 24. Series(name, values, previous?, mark?, lows?, highs?)
        lib.Register("Series",
            "Named series of numbers for TimeSeries, Bars, Funnel, and SmallMultiples.",
            [
                new("name", "string", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("previous", "number[]"),
                new("mark", "\"line\" | \"area\" | \"bar\""),
                new("lows", "number[]"),
                new("highs", "number[]")
            ],
            (el, ctx) => new TextBlock { Text = el.GetString("name") ?? "Series", Foreground = OpenUITheme.Brush(ctx.Theme.TextMuted) },
            group: "Trends");

        // 25. Reference(label, value, axis?)
        lib.Register("Reference",
            "Target/threshold dashed line on TimeSeries, Bars, or Scatter.",
            [
                new("label", "string", IsRequired: true),
                new("value", "number", IsRequired: true),
                new("axis", "\"y\" | \"x\"")
            ],
            (el, ctx) => new TextBlock { Text = el.GetString("label") ?? "Reference", Foreground = OpenUITheme.Brush(ctx.Theme.TextMuted) },
            group: "Trends");

        // 26. Marker(label, at)
        lib.Register("Marker",
            "Vertical event annotation marker on TimeSeries.",
            [
                new("label", "string", IsRequired: true),
                new("at", "string", IsRequired: true)
            ],
            (el, ctx) => new TextBlock { Text = el.GetString("label") ?? "Marker", Foreground = OpenUITheme.Brush(ctx.Theme.TextMuted) },
            group: "Trends");

        // 27. TimeSeries(labels, series, type?, format?, stacked?, references?, goodWhen?, markers?, curve?, forecastFrom?)
        lib.Register("TimeSeries",
            "Line, area, or bar time-series chart with previous comparison, references, markers, and forecast tail.",
            [
                new("labels", "string[]", IsRequired: true),
                new("series", "Series[]", IsRequired: true),
                new("type", "\"line\" | \"area\" | \"bar\""),
                new("format", "Format"),
                new("stacked", "boolean | \"percent\""),
                new("references", "Reference[]"),
                new("goodWhen", "GoodWhen"),
                new("markers", "Marker[]"),
                new("curve", "\"smooth\" | \"linear\" | \"step\""),
                new("forecastFrom", "string")
            ],
            (el, ctx) => BuildTimeSeries(el, ctx),
            group: "Trends");

        // 28. SmallMultiples(labels, series, type?, format?, columns?)
        lib.Register("SmallMultiples",
            "Grid of synchronized mini time-series tiles sharing scale.",
            [
                new("labels", "string[]", IsRequired: true),
                new("series", "Series[]", IsRequired: true),
                new("type", "\"area\" | \"line\""),
                new("format", "Format"),
                new("columns", "number")
            ],
            (el, ctx) => BuildSmallMultiples(el, ctx),
            group: "Trends");

        // 29. StatusTimeline(labels, periods, states)
        lib.Register("StatusTimeline",
            "Service uptime grid across periods (`good`, `warning`, `bad`, `null`).",
            [
                new("labels", "string[]", IsRequired: true),
                new("periods", "string[]", IsRequired: true),
                new("states", "(\"good\" | \"warning\" | \"bad\" | null)[]", IsRequired: true)
            ],
            (el, ctx) => BuildStatusTimeline(el, ctx),
            group: "Trends");

        // ── Comparison (5) ──

        // 30. Bars(labels, series, format?, orientation?, stacked?, goodWhen?, references?, diverging?)
        lib.Register("Bars",
            "Vertical or horizontal grouped/stacked/diverging category bar chart.",
            [
                new("labels", "string[]", IsRequired: true),
                new("series", "Series[]", IsRequired: true),
                new("format", "Format"),
                new("orientation", "\"horizontal\" | \"vertical\""),
                new("stacked", "boolean | \"percent\""),
                new("goodWhen", "GoodWhen"),
                new("references", "Reference[]"),
                new("diverging", "string[]")
            ],
            (el, ctx) => BuildBars(el, ctx),
            group: "Comparison");

        // 31. Distribution(labels, mins, q1s, medians, q3s, maxes, format?)
        lib.Register("Distribution",
            "Five-number summary box-and-whisker distribution chart.",
            [
                new("labels", "string[]", IsRequired: true),
                new("mins", "number[]", IsRequired: true),
                new("q1s", "number[]", IsRequired: true),
                new("medians", "number[]", IsRequired: true),
                new("q3s", "number[]", IsRequired: true),
                new("maxes", "number[]", IsRequired: true),
                new("format", "Format")
            ],
            (el, ctx) => BuildDistribution(el, ctx),
            group: "Comparison");

        // 32. Dumbbell(labels, before, after, format?, beforeLabel?, afterLabel?, goodWhen?)
        lib.Register("Dumbbell",
            "Connected before/after change dot plot with formatted delta.",
            [
                new("labels", "string[]", IsRequired: true),
                new("before", "number[]", IsRequired: true),
                new("after", "number[]", IsRequired: true),
                new("format", "Format"),
                new("beforeLabel", "string"),
                new("afterLabel", "string"),
                new("goodWhen", "GoodWhen")
            ],
            (el, ctx) => BuildDumbbell(el, ctx),
            group: "Comparison");

        // 33. Intervals(labels, estimates, lows, highs, format?, baseline?, baselineLabel?, goodWhen?)
        lib.Register("Intervals",
            "Estimate + confidence interval whisker plot against optional baseline.",
            [
                new("labels", "string[]", IsRequired: true),
                new("estimates", "number[]", IsRequired: true),
                new("lows", "number[]", IsRequired: true),
                new("highs", "number[]", IsRequired: true),
                new("format", "Format"),
                new("baseline", "number"),
                new("baselineLabel", "string"),
                new("goodWhen", "GoodWhen")
            ],
            (el, ctx) => BuildIntervals(el, ctx),
            group: "Comparison");

        // 34. Leaderboard(labels, values, format?, previous?, goodWhen?, limit?)
        lib.Register("Leaderboard",
            "Ranked horizontal bar leaderboard with deltas.",
            [
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("previous", "number[]"),
                new("goodWhen", "GoodWhen"),
                new("limit", "number")
            ],
            (el, ctx) => BuildLeaderboard(el, ctx),
            group: "Comparison");
    }

    internal static List<SeriesSpec> ParseSeriesList(OpenUIValue? raw)
    {
        if (raw is not OpenUIArray arr) return [];
        var list = new List<SeriesSpec>(arr.Items.Count);
        foreach (var item in arr.Items.OfType<OpenUINode>())
        {
            list.Add(new SeriesSpec(
                item.GetString("name") ?? "Series",
                DashboardHelpers.ToNullableNumbers(item.GetProp("values")),
                DashboardHelpers.ToNullableNumbers(item.GetProp("previous")),
                item.GetString("mark")?.ToLowerInvariant(),
                DashboardHelpers.ToNullableNumbers(item.GetProp("lows")),
                DashboardHelpers.ToNullableNumbers(item.GetProp("highs"))));
        }
        return list;
    }

    internal static List<ReferenceSpec> ParseReferences(OpenUIValue? raw)
    {
        if (raw is not OpenUIArray arr) return [];
        return arr.Items.OfType<OpenUINode>()
            .Select(r => new ReferenceSpec(r.GetString("label") ?? "", r.GetNumber("value"), (r.GetString("axis") ?? "y").ToLowerInvariant()))
            .ToList();
    }

    private static List<MarkerSpec> ParseMarkers(OpenUIValue? raw)
    {
        if (raw is not OpenUIArray arr) return [];
        return arr.Items.OfType<OpenUINode>()
            .Select(m => new MarkerSpec(m.GetString("label") ?? "", m.GetString("at") ?? ""))
            .ToList();
    }

    internal static FormattedText MeasureText(string text, double size, FontWeight weight, Color color) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Inter", FontStyle.Normal, weight), size, OpenUITheme.Brush(color));

    internal static (double Min, double Max, double Step) ComputeNiceScale(double minVal, double maxVal, int targetTicks = 4)
    {
        if (!double.IsFinite(minVal) || !double.IsFinite(maxVal))
            return (0, 1, 0.25);

        if (maxVal < minVal) (minVal, maxVal) = (maxVal, minVal);

        if (Math.Abs(maxVal - minVal) < 1e-9)
        {
            var pad = Math.Abs(maxVal) < 1e-6 ? 1.0 : Math.Abs(maxVal) * 0.2;
            var lo = Math.Min(0, minVal - pad);
            var hi = maxVal + pad;
            if (lo + pad <= lo) pad = Math.Max(1.0, (hi - lo) / 4.0);
            return (lo, hi, pad);
        }

        var span = maxVal - minVal;
        var rough = span / Math.Max(2, targetTicks);
        var pow10 = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var norm = rough / pow10;
        var niceNorm = norm <= 1 ? 1 : norm <= 2 ? 2 : norm <= 2.5 ? 2.5 : norm <= 5 ? 5 : 10;
        var step = niceNorm * pow10;
        var min = Math.Floor(minVal / step) * step;
        var max = Math.Ceiling(maxVal / step) * step;
        if (!double.IsFinite(step) || step <= 0 || min + step <= min || (max - min) / step > 64)
        {
            step = Math.Max((max - min) / Math.Max(2, targetTicks), Math.Abs(min) * 1e-12);
            if (!double.IsFinite(step) || step <= 0 || min + step <= min)
                return (0, 1, 0.25);
        }
        return (min, max, step);
    }

    internal enum DashboardLegendKind { Swatch, Dashed, Dotted, HollowCircle, FilledCircle, PillBar }

    internal static WrapPanel BuildLegendRow(IEnumerable<(string Label, Color Color, bool Dashed)> items, DashboardPalette p, Action<string?>? onHover = null) =>
        BuildLegendRow(items.Select(x => (x.Label, x.Color, x.Dashed ? DashboardLegendKind.Dashed : DashboardLegendKind.Swatch)), p, onHover);

    internal static WrapPanel BuildLegendRow(IEnumerable<(string Label, Color Color, DashboardLegendKind Kind)> items, DashboardPalette p, Action<string?>? onHover = null)
    {
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        foreach (var (lbl, col, kind) in items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 14, 4), VerticalAlignment = VerticalAlignment.Center };
            if (onHover is not null)
            {
                row.Background = Brushes.Transparent;
                row.PointerEntered += (_, _) => onHover(lbl);
                row.PointerExited += (_, _) => onHover(null);
            }
            Control glyph = kind switch
            {
                DashboardLegendKind.HollowCircle => new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(99),
                    BorderBrush = OpenUITheme.Brush(col),
                    BorderThickness = new Thickness(1.6),
                    Background = Brushes.Transparent,
                    VerticalAlignment = VerticalAlignment.Center
                },
                DashboardLegendKind.FilledCircle => new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(99),
                    Background = OpenUITheme.Brush(col),
                    VerticalAlignment = VerticalAlignment.Center
                },
                DashboardLegendKind.PillBar => new Border
                {
                    Width = 14,
                    Height = 6,
                    CornerRadius = new CornerRadius(3),
                    Background = OpenUITheme.Brush(col),
                    VerticalAlignment = VerticalAlignment.Center
                },
                DashboardLegendKind.Dashed => new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 2,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new Border { Width = 4, Height = 1.8, CornerRadius = new CornerRadius(1), Background = OpenUITheme.Brush(col) },
                        new Border { Width = 4, Height = 1.8, CornerRadius = new CornerRadius(1), Background = OpenUITheme.Brush(col) },
                        new Border { Width = 4, Height = 1.8, CornerRadius = new CornerRadius(1), Background = OpenUITheme.Brush(col) }
                    }
                },
                DashboardLegendKind.Dotted => new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 2,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new Border { Width = 2.2, Height = 2.2, CornerRadius = new CornerRadius(99), Background = OpenUITheme.Brush(col) },
                        new Border { Width = 2.2, Height = 2.2, CornerRadius = new CornerRadius(99), Background = OpenUITheme.Brush(col) },
                        new Border { Width = 2.2, Height = 2.2, CornerRadius = new CornerRadius(99), Background = OpenUITheme.Brush(col) },
                        new Border { Width = 2.2, Height = 2.2, CornerRadius = new CornerRadius(99), Background = OpenUITheme.Brush(col) }
                    }
                },
                _ => new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(2.5),
                    Background = OpenUITheme.Brush(col),
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            row.Children.Add(glyph);
            row.Children.Add(new TextBlock
            {
                Text = lbl,
                FontSize = 11.5,
                Foreground = OpenUITheme.Brush(p.InkSecondary),
                VerticalAlignment = VerticalAlignment.Center
            });
            wrap.Children.Add(row);
        }
        return wrap;
    }

    /// <summary>Computes responsive floating tooltip coordinates relative to its host chart bounds.</summary>
    public static Point ComputeFloatingTooltipPosition(Point pos, Size tipSize, Size hostSize, bool preferBelow = false, bool preferAbove = false)
    {
        var tipW = tipSize.Width;
        var tipH = tipSize.Height;
        var boundsW = hostSize.Width;
        var boundsH = hostSize.Height;
        if (preferAbove)
        {
            var aboveX = Math.Clamp(pos.X - tipW * 0.5, -16.0, Math.Max(-16.0, boundsW - tipW + 16.0));
            return new Point(aboveX, pos.Y - tipH - 14.0);
        }
        if (preferBelow)
        {
            var belowX = Math.Clamp(pos.X - tipW * 0.5, -16.0, Math.Max(-16.0, boundsW - tipW + 16.0));
            return new Point(belowX, pos.Y + 14.0);
        }
        var preferRight = pos.X + 14 + tipW <= boundsW - 4;
        var tx = preferRight
            ? pos.X + 14
            : pos.X - tipW - 14;
        double ty;
        if (boundsH <= 64)
        {
            ty = -tipH + 8;
        }
        else
        {
            var minTy = Math.Min(-24.0, boundsH - tipH);
            var maxTy = Math.Max(minTy, boundsH - tipH + 24.0);
            ty = Math.Clamp(pos.Y - tipH / 2, minTy, maxTy);
        }
        return new Point(tx, ty);
    }

    internal static Grid WithFloatingTooltip(Control chartCanvas, Func<Point, (string Title, List<(string Name, string Value, Color Dot)> Rows)?> hitTest, DashboardPalette p, bool preferBelow = false, bool preferAbove = false, bool usePopupOverlay = false)
    {
        var grid = new Grid { ZIndex = 50 };
        grid.Children.Add(chartCanvas);

        var overlay = new Canvas { IsHitTestVisible = false, ZIndex = 50 };
        var tipCard = new Border
        {
            IsVisible = usePopupOverlay,
            MinWidth = 184,
            IsHitTestVisible = false,
            Background = OpenUITheme.Brush(p.Surface),
            BorderBrush = OpenUITheme.Brush(p.Border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 10),
            BoxShadow = new BoxShadows(new BoxShadow
            {
                OffsetX = 0,
                OffsetY = 8,
                Blur = 24,
                Color = Color.Parse(p.IsDark ? "#66000000" : "#1F000000")
            })
        };
        var tipContent = new StackPanel { Spacing = 2 };
        tipCard.Child = tipContent;

        Popup? popup = null;
        if (usePopupOverlay)
        {
            popup = new Popup
            {
                PlacementTarget = chartCanvas,
                Placement = PlacementMode.AnchorAndGravity,
                PlacementAnchor = PopupAnchor.TopLeft,
                PlacementGravity = PopupGravity.BottomRight,
                IsLightDismissEnabled = false,
                IsHitTestVisible = false,
                Child = tipCard
            };
        }
        else
        {
            overlay.Children.Add(tipCard);
        }
        grid.Children.Add(overlay);

        string? lastTipKey = null;
        void HideTooltip()
        {
            if (popup is not null) popup.IsOpen = false;
            else tipCard.IsVisible = false;
            lastTipKey = null;
            hitTest(new Point(-1000, -1000));
        }

        chartCanvas.PointerMoved += (_, e) =>
        {
            var pos = e.GetPosition(chartCanvas);
            var hit = hitTest(pos);
            if (hit is null)
            {
                if (popup is not null) popup.IsOpen = false;
                else if (tipCard.IsVisible) tipCard.IsVisible = false;
                lastTipKey = null;
                return;
            }

            var tipKey = hit.Value.Title + "|" + string.Join(";", hit.Value.Rows.Select(r => $"{r.Name}:{r.Value}"));
            if (!string.Equals(tipKey, lastTipKey, StringComparison.Ordinal))
            {
                lastTipKey = tipKey;
                tipContent.Children.Clear();
                tipContent.Children.Add(new Border
                {
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 0, 0, 6),
                    Margin = new Thickness(0, 0, 0, 3),
                    Child = new TextBlock
                    {
                        Text = hit.Value.Title,
                        FontSize = 12,
                        FontWeight = FontWeight.SemiBold,
                        Foreground = OpenUITheme.Brush(p.Ink)
                    }
                });

                foreach (var (name, value, dot) in hit.Value.Rows)
                {
                    var rowGrid = new Grid { ColumnSpacing = 20, Margin = new Thickness(0, 1.5) };
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

                    var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
                    left.Children.Add(new Border
                    {
                        Width = 8,
                        Height = 8,
                        CornerRadius = new CornerRadius(2),
                        Background = OpenUITheme.Brush(dot),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    left.Children.Add(new TextBlock
                    {
                        Text = name,
                        FontSize = 12,
                        Foreground = OpenUITheme.Brush(p.InkSecondary),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    Grid.SetColumn(left, 0);
                    rowGrid.Children.Add(left);

                    var valTb = new TextBlock
                    {
                        Text = value,
                        FontSize = 12,
                        FontWeight = FontWeight.SemiBold,
                        Foreground = OpenUITheme.Brush(p.Ink),
                        TextAlignment = TextAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(valTb, 1);
                    rowGrid.Children.Add(valTb);
                    tipContent.Children.Add(rowGrid);
                }
                tipCard.IsVisible = true;
                tipCard.Measure(new Size(320, 240));
            }
            else if (!tipCard.IsVisible)
            {
                tipCard.IsVisible = true;
            }

            var tipPos = ComputeFloatingTooltipPosition(pos, tipCard.DesiredSize, chartCanvas.Bounds.Size, preferBelow, preferAbove);
            if (popup is not null)
            {
                if (TopLevel.GetTopLevel(chartCanvas) is { } top)
                {
                    var tipW = Math.Max(184, tipCard.DesiredSize.Width);
                    var tipH = tipCard.DesiredSize.Height;
                    var wp = chartCanvas.TranslatePoint(tipPos, top);
                    if (wp is { } pt)
                    {
                        if (pt.X < 6)
                            tipPos = new Point(pos.X + 14, tipPos.Y);
                        else if (pt.X + tipW > top.Bounds.Width - 6)
                            tipPos = new Point(pos.X - tipW - 14, tipPos.Y);
                        if (pt.Y < 6)
                            tipPos = new Point(tipPos.X, tipPos.Y + (6 - pt.Y));
                        else if (pt.Y + tipH > top.Bounds.Height - 6)
                            tipPos = new Point(tipPos.X, tipPos.Y - (pt.Y + tipH - (top.Bounds.Height - 6)));
                    }
                }
                popup.HorizontalOffset = tipPos.X;
                popup.VerticalOffset = tipPos.Y;
                if (!popup.IsOpen) popup.IsOpen = true;
            }
            else
            {
                Canvas.SetLeft(tipCard, tipPos.X);
                Canvas.SetTop(tipCard, tipPos.Y);
            }
        };
        chartCanvas.PointerExited += (_, _) => HideTooltip();
        chartCanvas.PointerWheelChanged += (_, _) => HideTooltip();
        chartCanvas.DetachedFromVisualTree += (_, _) => HideTooltip();
        return grid;
    }

    private static readonly global::System.Collections.Concurrent.ConcurrentDictionary<(Color Color, int Pattern, byte Alpha), DrawingBrush> s_textureBrushCache = new();

    internal static DrawingBrush GetTiledTextureBrush(Color color, int patternIndex, byte inkAlpha = 88)
    {
        var key = (color, Math.Abs(patternIndex) % 6, inkAlpha);
        return s_textureBrushCache.GetOrAdd(key, static k =>
        {
            var (col, pat, alpha) = k;
            var inkBrush = new SolidColorBrush(Color.FromArgb(alpha, col.R, col.G, col.B));
            var pen = new Pen(inkBrush, 0.9);
            var group = new DrawingGroup();

            double tw, th;
            switch (pat)
            {
                case 0: // dots on 45-degree staggered lattice
                    tw = 6.5;
                    th = 9.2;
                    group.Children.Add(new GeometryDrawing { Brush = Brushes.Transparent, Geometry = new RectangleGeometry(new global::Avalonia.Rect(0, 0, tw, th)) });
                    group.Children.Add(new GeometryDrawing { Brush = inkBrush, Geometry = new EllipseGeometry { Center = new Point(1.6, 2.3), RadiusX = 0.85, RadiusY = 0.85 } });
                    group.Children.Add(new GeometryDrawing { Brush = inkBrush, Geometry = new EllipseGeometry { Center = new Point(4.85, 6.9), RadiusX = 0.85, RadiusY = 0.85 } });
                    break;
                case 1: // slash (+45 deg)
                    tw = 6.0;
                    th = 6.0;
                    group.Children.Add(new GeometryDrawing { Brush = Brushes.Transparent, Geometry = new RectangleGeometry(new global::Avalonia.Rect(0, 0, tw, th)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(0, th), new Point(tw, 0)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(-1, 1), new Point(1, -1)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(tw - 1, th + 1), new Point(tw + 1, th - 1)) });
                    break;
                case 2: // back-slash (-45 deg)
                    tw = 6.0;
                    th = 6.0;
                    group.Children.Add(new GeometryDrawing { Brush = Brushes.Transparent, Geometry = new RectangleGeometry(new global::Avalonia.Rect(0, 0, tw, th)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(0, 0), new Point(tw, th)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(-1, th - 1), new Point(1, th + 1)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(tw - 1, -1), new Point(tw + 1, 1)) });
                    break;
                case 3: // horizontal
                    tw = 6.0;
                    th = 4.5;
                    group.Children.Add(new GeometryDrawing { Brush = Brushes.Transparent, Geometry = new RectangleGeometry(new global::Avalonia.Rect(0, 0, tw, th)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(0, th / 2), new Point(tw, th / 2)) });
                    break;
                case 4: // crosshatch
                    tw = 6.0;
                    th = 6.0;
                    group.Children.Add(new GeometryDrawing { Brush = Brushes.Transparent, Geometry = new RectangleGeometry(new global::Avalonia.Rect(0, 0, tw, th)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(0, th), new Point(tw, 0)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(0, 0), new Point(tw, th)) });
                    break;
                default: // vertical
                    tw = 4.5;
                    th = 6.0;
                    group.Children.Add(new GeometryDrawing { Brush = Brushes.Transparent, Geometry = new RectangleGeometry(new global::Avalonia.Rect(0, 0, tw, th)) });
                    group.Children.Add(new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(new Point(tw / 2, 0), new Point(tw / 2, th)) });
                    break;
            }

            return new DrawingBrush
            {
                Drawing = group,
                TileMode = TileMode.Tile,
                Stretch = Stretch.None,
                SourceRect = new RelativeRect(0, 0, tw, th, RelativeUnit.Absolute),
                DestinationRect = new RelativeRect(0, 0, tw, th, RelativeUnit.Absolute)
            };
        });
    }

    // ── TimeSeries ──

    private static Control BuildTimeSeries(OpenUINode el, OpenUIRenderContext ctx)
    {
        var seriesSpecs = ParseSeriesList(el.GetProp("series"));
        var items = seriesSpecs.Select(s => new TimeSeriesItem(s.Name, s.Values, s.Previous, s.Mark, s.Lows, s.Highs)).ToList();
        var references = ParseReferences(el.GetProp("references")).Select(r => new TimeSeriesReference(r.Value, r.Label, r.Axis)).ToList();
        var markers = ParseMarkers(el.GetProp("markers")).Select(m => new TimeSeriesMarker(m.Label, m.At)).ToList();
        var ctrl = new Controls.TimeSeriesChart
        {
            ThemeOverride = ctx.Theme,
            Labels = DashboardHelpers.ToStrings(el.GetProp("labels")),
            Series = items,
            ChartType = (el.GetString("type") ?? "line").ToLowerInvariant(),
            References = references,
            Markers = markers,
            Curve = (el.GetString("curve") ?? "smooth").ToLowerInvariant(),
            ForecastFrom = el.GetString("forecastFrom"),
            ShowPrevious = DashboardHelpers.IsCompareEnabled(ctx),
            CompareLabel = DashboardHelpers.CompareLabel(ctx),
            RawFormatSpec = el.GetProp("format")
        };
        return ctrl;
    }

    internal static Control RenderTimeSeriesCore(
        List<string> labels,
        List<SeriesSpec> series,
        string type,
        OpenUIValue fmt,
        List<ReferenceSpec> references,
        List<MarkerSpec> markers,
        string curve,
        string? forecastFrom,
        bool showPrev,
        string prevLabel,
        DashboardPalette p)
    {
        var forecastIdx = !string.IsNullOrWhiteSpace(forecastFrom) ? labels.IndexOf(forecastFrom) : -1;

        var legendItems = new List<(string, Color, DashboardLegendKind)>();
        for (var i = 0; i < series.Count; i++)
            legendItems.Add((series[i].Name, p.SeriesAt(i), DashboardLegendKind.Swatch));
        if (showPrev && series.Any(s => s.Previous.Count > 0))
            legendItems.Add((prevLabel, p.MutedMark, DashboardLegendKind.Dashed));
        foreach (var r in references)
            legendItems.Add((r.Label, p.InkSecondary, DashboardLegendKind.Dotted));
        if (forecastIdx > 0 && series.Any(s => s.Values.Count > forecastIdx))
            legendItems.Add(("Forecast", series.Count > 0 ? p.SeriesAt(0) : p.InkSecondary, DashboardLegendKind.Dashed));

        var plot = new TimeSeriesPlotControl(labels, series, type, fmt, references, markers, curve, forecastFrom, showPrev, p);
        var container = new StackPanel { Spacing = 8 };
        if (legendItems.Count > 0) container.Children.Add(BuildLegendRow(legendItems, p));

        container.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));
        return container;
    }

    private sealed class TimeSeriesPlotControl(
        List<string> labels,
        List<SeriesSpec> series,
        string type,
        OpenUIValue fmt,
        List<ReferenceSpec> references,
        List<MarkerSpec> markers,
        string curve,
        string? forecastFrom,
        bool showPrev,
        DashboardPalette p) : Control
    {
        private global::Avalonia.Rect _plotRect;
        private int _hoverIdx = -1;

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 480 : availableSize.Width, 230);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            if (labels.Count == 0 || !_plotRect.Contains(pos))
            {
                if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
                return null;
            }
            var idx = labels.Count <= 1
                ? 0
                : Math.Clamp((int)Math.Round(((pos.X - _plotRect.Left) / _plotRect.Width) * (labels.Count - 1)), 0, labels.Count - 1);
            if (_hoverIdx != idx) { _hoverIdx = idx; InvalidateVisual(); }

            var rows = new List<(string, string, Color)>();
            for (var s = 0; s < series.Count; s++)
            {
                var v = idx < series[s].Values.Count ? series[s].Values[idx] : null;
                if (v.HasValue)
                    rows.Add((series[s].Name, DashboardFormat.FormatNumber(v.Value, fmt), p.SeriesAt(s)));
                if (showPrev && idx < series[s].Previous.Count && series[s].Previous[idx] is double pv)
                    rows.Add(($"Prev {series[s].Name}", DashboardFormat.FormatNumber(pv, fmt), p.MutedMark));
            }
            return rows.Count == 0 ? null : (labels[idx], rows);
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w < 60 || h < 60 || labels.Count == 0) return;

            const double padLeft = 56;
            const double padRight = 14;
            const double padTop = 26;
            const double padBottom = 26;
            _plotRect = new global::Avalonia.Rect(padLeft, padTop, Math.Max(20, w - padLeft - padRight), Math.Max(20, h - padTop - padBottom));

            var allVals = series.SelectMany(s => s.Values.Where(v => v.HasValue).Select(v => v!.Value)).ToList();
            if (showPrev)
                allVals.AddRange(series.SelectMany(s => s.Previous.Where(v => v.HasValue).Select(v => v!.Value)));
            foreach (var r in references.Where(r => r.Axis == "y"))
                allVals.Add(r.Value);
            if (allVals.Count == 0) return;

            var rawMin = type == "bar" ? Math.Min(0, allVals.Min()) : allVals.Min();
            var rawMax = allVals.Max();
            var (yMin, yMax, yStep) = ComputeNiceScale(rawMin, rawMax, 4);
            var ySpan = Math.Max(1e-6, yMax - yMin);

            double MapX(int i) => labels.Count <= 1
                ? _plotRect.Left + _plotRect.Width / 2
                : _plotRect.Left + _plotRect.Width * i / (labels.Count - 1.0);
            double MapY(double v) => _plotRect.Bottom - ((v - yMin) / ySpan) * _plotRect.Height;

            // Grid lines + Y ticks
            for (var tickIdx = 0; tickIdx < 64; tickIdx++)
            {
                var yv = yMin + tickIdx * yStep;
                if (yv > yMax + yStep * 0.01) break;
                var py = MapY(yv);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(_plotRect.Left, py), new Point(_plotRect.Right, py));
                var ft = MeasureText(DashboardFormat.FormatNumber(yv, fmt, axis: true), 11, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(Math.Max(0, _plotRect.Left - ft.Width - 8), py - ft.Height / 2));
            }

            // X labels
            var xStep = Math.Max(1, (int)Math.Ceiling(labels.Count / Math.Max(2, _plotRect.Width / 70)));
            for (var i = 0; i < labels.Count; i += xStep)
            {
                var px = MapX(i);
                var ft = MeasureText(labels[i], 11, FontWeight.Normal, p.InkMuted);
                var maxLeft = Math.Max(_plotRect.Left, _plotRect.Right - ft.Width);
                context.DrawText(ft, new Point(Math.Clamp(px - ft.Width / 2, _plotRect.Left, maxLeft), _plotRect.Bottom + 6));
            }

            // Y Reference lines + dark pill tag
            foreach (var rf in references.Where(r => r.Axis == "y"))
            {
                var py = MapY(rf.Value);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.InkSecondary), 1, DashStyle.Dash), new Point(_plotRect.Left, py), new Point(_plotRect.Right, py));
                var tagFt = MeasureText($"{rf.Label} · {DashboardFormat.FormatNumber(rf.Value, fmt, axis: true)}", 10.5, FontWeight.Medium, p.AccentInk);
                var tagRect = new global::Avalonia.Rect(_plotRect.Left + 6, py - tagFt.Height - 7, tagFt.Width + 12, tagFt.Height + 5);
                context.DrawRectangle(OpenUITheme.Brush(p.Accent), null, tagRect, 4, 4);
                context.DrawText(tagFt, new Point(tagRect.Left + 6, tagRect.Top + 2));
            }

            // Markers
            foreach (var mk in markers)
            {
                var mIdx = labels.IndexOf(mk.At);
                if (mIdx < 0) continue;
                var px = MapX(mIdx);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.InkMuted), 1, DashStyle.Dash), new Point(px, _plotRect.Top - 6), new Point(px, _plotRect.Bottom));
                var mFt = MeasureText(mk.Label, 10.5, FontWeight.Medium, p.AccentInk);
                var mRect = new global::Avalonia.Rect(Math.Clamp(px - (mFt.Width + 12) / 2, _plotRect.Left, Math.Max(_plotRect.Left, _plotRect.Right - mFt.Width - 12)), 2, mFt.Width + 12, mFt.Height + 6);
                context.DrawRectangle(OpenUITheme.Brush(p.Accent), null, mRect, 5, 5);
                context.DrawText(mFt, new Point(mRect.Left + 6, mRect.Top + 3));
            }

            var forecastIdx = !string.IsNullOrWhiteSpace(forecastFrom) ? labels.IndexOf(forecastFrom) : -1;

            // Render series
            for (var s = 0; s < series.Count; s++)
            {
                var ser = series[s];
                var col = p.SeriesAt(s);
                var mark = ser.Mark ?? type;

                if (showPrev && ser.Previous.Count > 0)
                {
                    DrawTrendPath(context, ser.Previous, MapX, MapY, p.MutedMark, area: false, dashed: true, curve, _plotRect.Bottom);
                }

                if (mark == "bar")
                {
                    var groupW = (_plotRect.Width / Math.Max(1, labels.Count)) * 0.72;
                    var barW = Math.Max(4, groupW / Math.Max(1, series.Count));
                    for (var i = 0; i < Math.Min(labels.Count, ser.Values.Count); i++)
                    {
                        if (!ser.Values[i].HasValue) continue;
                        var x0 = MapX(i) - groupW / 2 + s * barW;
                        var yVal = MapY(ser.Values[i]!.Value);
                        var yZero = MapY(0);
                        var rect = new global::Avalonia.Rect(x0, Math.Min(yVal, yZero), Math.Max(2, barW - 2), Math.Max(1, Math.Abs(yZero - yVal)));
                        context.DrawRectangle(OpenUITheme.Brush(col), null, rect, 3, 3);
                    }
                }
                else if (forecastIdx > 0 && forecastIdx < ser.Values.Count)
                {
                    // Actuals solid up to forecastIdx, forecast dashed from forecastIdx - 1 onward
                    var actual = ser.Values.Take(forecastIdx).ToList();
                    var forecast = new List<double?>();
                    for (var i = 0; i < ser.Values.Count; i++)
                        forecast.Add(i >= forecastIdx - 1 ? ser.Values[i] : null);
                    DrawTrendPath(context, actual, MapX, MapY, col, area: mark == "area", dashed: false, curve, _plotRect.Bottom);
                    DrawTrendPath(context, forecast, MapX, MapY, col, area: false, dashed: true, curve, _plotRect.Bottom);
                }
                else
                {
                    DrawTrendPath(context, ser.Values, MapX, MapY, col, area: mark == "area", dashed: false, curve, _plotRect.Bottom);
                }
            }

            // Hover crosshair + active dots
            if (_hoverIdx >= 0 && _hoverIdx < labels.Count)
            {
                var hx = MapX(_hoverIdx);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.BorderStrong), 1), new Point(hx, _plotRect.Top), new Point(hx, _plotRect.Bottom));
                for (var s = 0; s < series.Count; s++)
                {
                    if (_hoverIdx < series[s].Values.Count && series[s].Values[_hoverIdx] is double hv)
                    {
                        var hp = new Point(hx, MapY(hv));
                        context.DrawEllipse(OpenUITheme.Brush(p.SeriesAt(s)), new Pen(OpenUITheme.Brush(p.Surface), 2), hp, 4.5, 4.5);
                    }
                }
            }
        }
    }

    internal static void DrawTrendPath(
        DrawingContext ctx,
        IReadOnlyList<double?> values,
        Func<int, double> mapX,
        Func<double, double> mapY,
        Color color,
        bool area,
        bool dashed,
        string curve,
        double bottomY)
    {
        var pts = new List<Point>();
        for (var i = 0; i < values.Count; i++)
        {
            if (values[i].HasValue) pts.Add(new Point(mapX(i), mapY(values[i]!.Value)));
        }
        if (pts.Count == 0) return;

        var lineGeo = new StreamGeometry();
        var areaGeo = new StreamGeometry();
        using (var lc = lineGeo.Open())
        using (var ac = areaGeo.Open())
        {
            lc.BeginFigure(pts[0], false);
            if (area) ac.BeginFigure(new Point(pts[0].X, bottomY), true);
            if (area) ac.LineTo(pts[0]);

            for (var i = 1; i < pts.Count; i++)
            {
                var prev = pts[i - 1];
                var cur = pts[i];
                if (curve == "step")
                {
                    var mid = new Point(cur.X, prev.Y);
                    lc.LineTo(mid);
                    lc.LineTo(cur);
                    if (area) { ac.LineTo(mid); ac.LineTo(cur); }
                }
                else if (curve == "smooth" && pts.Count >= 3)
                {
                    var c1 = new Point(prev.X + (cur.X - prev.X) * 0.45, prev.Y);
                    var c2 = new Point(cur.X - (cur.X - prev.X) * 0.45, cur.Y);
                    lc.CubicBezierTo(c1, c2, cur);
                    if (area) ac.CubicBezierTo(c1, c2, cur);
                }
                else
                {
                    lc.LineTo(cur);
                    if (area) ac.LineTo(cur);
                }
            }
            if (area) ac.LineTo(new Point(pts[^1].X, bottomY));
        }

        if (area)
        {
            var topY = pts.Min(pt => pt.Y);
            if (Math.Abs(bottomY - topY) < 1) topY = bottomY - 1;
            var grad = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(new Point(0, topY), RelativeUnit.Absolute),
                EndPoint = new RelativePoint(new Point(0, bottomY), RelativeUnit.Absolute),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(34, color.R, color.G, color.B), 0.04),
                    new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 0.96)
                }
            };
            ctx.DrawGeometry(grad, null, areaGeo);

            var fadeMask = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(new Point(0, topY), RelativeUnit.Absolute),
                EndPoint = new RelativePoint(new Point(0, bottomY), RelativeUnit.Absolute),
                GradientStops =
                {
                    new GradientStop(Colors.White, 0.04),
                    new GradientStop(Colors.Transparent, 0.96)
                }
            };
            var dotsBrush = GetTiledTextureBrush(color, 0, 68);
            using (ctx.PushOpacityMask(fadeMask, areaGeo.Bounds))
                ctx.DrawGeometry(dotsBrush, null, areaGeo);
        }
        ctx.DrawGeometry(null, new Pen(OpenUITheme.Brush(color), dashed ? 1.5 : 2.0, dashed ? DashStyle.Dash : null, PenLineCap.Round, PenLineJoin.Round), lineGeo);
    }

    // ── SmallMultiples ──

    internal static (double Min, double Max) ComputeSmallMultiplesDomain(
        IReadOnlyList<SeriesSpec> series,
        string type,
        bool showPrevious)
    {
        var vals = new List<double>();
        foreach (var s in series)
        {
            foreach (var v in s.Values) if (v.HasValue) vals.Add(v.Value);
            if (showPrevious)
            {
                foreach (var pv in s.Previous) if (pv.HasValue) vals.Add(pv.Value);
            }
        }
        if (vals.Count == 0) return (0, 1);
        var lo = string.Equals(type, "line", StringComparison.OrdinalIgnoreCase) ? vals.Min() : Math.Min(0, vals.Min());
        var hi = vals.Max();
        var (dMin, dMax, _) = ComputeNiceScale(lo, hi, 4);
        return (dMin, dMax);
    }

    private sealed class DottedDividerControl(bool horizontal, Color color) : Control
    {
        protected override Size MeasureOverride(Size availableSize) =>
            horizontal
                ? new Size(double.IsInfinity(availableSize.Width) ? 100 : availableSize.Width, 1)
                : new Size(1, double.IsInfinity(availableSize.Height) ? 100 : availableSize.Height);

        public override void Render(DrawingContext context)
        {
            var pen = new Pen(OpenUITheme.Brush(color), 1.0, new DashStyle([1.5, 3.0], 0));
            if (horizontal)
                context.DrawLine(pen, new Point(0, 0.5), new Point(Bounds.Width, 0.5));
            else
                context.DrawLine(pen, new Point(0.5, 0), new Point(0.5, Bounds.Height));
        }
    }

    private sealed class SmallMultiplePlotControl(
        IReadOnlyList<string> labels,
        SeriesSpec ser,
        double domainMin,
        double domainMax,
        bool isArea,
        bool showPrevious,
        bool showEdgeLabels,
        string compareLabel,
        Color color,
        OpenUIValue fmt,
        DashboardPalette p) : Control
    {
        private int _hoverIdx = -1;

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 180 : availableSize.Width, 84);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            var n = Math.Min(labels.Count, ser.Values.Count);
            if (n <= 0 || Bounds.Width < 16) return null;
            var idx = Math.Clamp((int)Math.Round(pos.X / Math.Max(1.0, Bounds.Width - 4) * Math.Max(1, n - 1)), 0, n - 1);
            if (_hoverIdx != idx) { _hoverIdx = idx; InvalidateVisual(); }

            var v = ser.Values[idx];
            if (!v.HasValue) return null;
            var rows = new List<(string, string, Color)>
            {
                (ser.Name, DashboardFormat.FormatNumber(v.Value, fmt), color)
            };
            if (showPrevious && idx < ser.Previous.Count && ser.Previous[idx] is double pv)
                rows.Add((compareLabel, DashboardFormat.FormatNumber(pv, fmt), p.MutedMark));
            return (labels[idx], rows);
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            var n = Math.Min(labels.Count, ser.Values.Count);
            if (n == 0 || Bounds.Width < 16 || Bounds.Height < 20) return;

            const double padX = 2.0;
            const double padT = 4.0;
            var plotW = Math.Max(4.0, Bounds.Width - padX * 2);
            var plotH = Math.Max(12.0, Bounds.Height - padT);
            var bottomY = padT + plotH;
            var span = Math.Max(1e-6, domainMax - domainMin);

            double MapX(int i) => n <= 1 ? padX + plotW / 2.0 : padX + (i * plotW / (n - 1));
            double MapY(double v) => bottomY - ((v - domainMin) / span) * plotH;

            var gridPen = new Pen(OpenUITheme.Brush(p.GridLine), 1);
            context.DrawLine(gridPen, new Point(padX, padT), new Point(Bounds.Width - padX, padT));
            context.DrawLine(gridPen, new Point(padX, bottomY - 0.5), new Point(Bounds.Width - padX, bottomY - 0.5));
            if (showEdgeLabels)
            {
                var topFt = MeasureText(DashboardFormat.FormatNumber(domainMax, fmt, axis: true), 11, FontWeight.Normal, p.InkMuted);
                context.DrawText(topFt, new Point(padX + 2, padT + 2));
                var botFt = MeasureText(DashboardFormat.FormatNumber(domainMin, fmt, axis: true), 11, FontWeight.Normal, p.InkMuted);
                context.DrawText(botFt, new Point(padX + 2, bottomY - botFt.Height - 2));
            }

            if (showPrevious && ser.Previous.Any(v => v.HasValue))
                DrawTrendPath(context, ser.Previous, MapX, MapY, p.MutedMark, area: false, dashed: true, "smooth", bottomY);

            DrawTrendPath(context, ser.Values, MapX, MapY, color, area: isArea, dashed: false, "smooth", bottomY);

            if (_hoverIdx >= 0 && _hoverIdx < n && ser.Values[_hoverIdx] is double hv)
            {
                var hx = MapX(_hoverIdx);
                var hy = MapY(hv);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.BorderStrong), 1), new Point(hx, padT), new Point(hx, bottomY));
                context.DrawEllipse(OpenUITheme.Brush(color), new Pen(OpenUITheme.Brush(p.Surface), 2), new Point(hx, hy), 4, 4);
            }
        }
    }

    private static Control BuildSmallMultiples(OpenUINode el, OpenUIRenderContext ctx)
    {
        var seriesSpecs = ParseSeriesList(el.GetProp("series"));
        return new Controls.SmallMultiplesChart
        {
            ThemeOverride = ctx.Theme,
            Labels = DashboardHelpers.ToStrings(el.GetProp("labels")),
            Items = seriesSpecs.Select(s => new SmallMultipleItem(s.Name, s.Values, s.Previous)).ToList(),
            ChartType = string.Equals(el.GetString("type"), "line", StringComparison.OrdinalIgnoreCase) ? "line" : "area",
            Columns = el.GetProp("columns") is OpenUINumber cn ? Math.Max(1, (int)cn.Value) : Math.Min(3, Math.Max(1, seriesSpecs.Count)),
            ShowPrevious = DashboardHelpers.IsCompareEnabled(ctx),
            CompareLabel = DashboardHelpers.CompareLabel(ctx),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderSmallMultiplesCore(
        List<string> labels,
        List<SeriesSpec> series,
        string type,
        OpenUIValue? fmt,
        int cols,
        bool compareEnabled,
        string compareLabel,
        DashboardPalette p)
    {
        var effectiveFmt = fmt is null or OpenUINull ? OpenUIValue.FromString("number") : fmt;

        if (labels.Count == 0 || series.Count == 0)
        {
            return new TextBlock
            {
                Text = "No small multiples data",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24)
            };
        }

        var hasPrevious = series.Any(s => s.Previous.Any(v => v.HasValue));
        var showPrevious = hasPrevious && compareEnabled;
        var (domainMin, domainMax) = ComputeSmallMultiplesDomain(series, type, showPrevious);
        var color = p.SeriesAt(0);
        cols = Math.Max(1, cols);

        var outerStack = new StackPanel { Spacing = 12 };
        if (showPrevious)
            outerStack.Children.Add(BuildLegendRow([(compareLabel, p.MutedMark, true)], p));

        var rowsStack = new StackPanel { Spacing = 0 };
        var rowCount = (int)Math.Ceiling(series.Count / (double)cols);

        for (var r = 0; r < rowCount; r++)
        {
            if (r > 0)
            {
                rowsStack.Children.Add(new DottedDividerControl(horizontal: true, p.BorderStrong)
                {
                    Margin = new Thickness(0, 16, 0, 16)
                });
            }

            var rowGrid = new Grid();
            for (var c = 0; c < cols; c++)
            {
                if (c > 0)
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition(21, GridUnitType.Pixel));
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            }

            for (var c = 0; c < cols; c++)
            {
                var idx = r * cols + c;
                if (idx >= series.Count) break;
                var colIdx = c * 2;

                if (c > 0)
                {
                    var vDiv = new DottedDividerControl(horizontal: false, p.BorderStrong)
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Stretch
                    };
                    Grid.SetColumn(vDiv, colIdx - 1);
                    rowGrid.Children.Add(vDiv);
                }

                var ser = series[idx];
                var latest = ser.Values.LastOrDefault(v => v.HasValue);

                var cellStack = new StackPanel { Spacing = 0 };
                var headDock = new DockPanel { LastChildFill = true };
                var valTb = new TextBlock
                {
                    Text = latest.HasValue ? DashboardFormat.FormatNumber(latest.Value, effectiveFmt) : "—",
                    FontSize = 12,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(p.Ink)
                };
                DockPanel.SetDock(valTb, Dock.Right);
                headDock.Children.Add(valTb);
                headDock.Children.Add(new TextBlock
                {
                    Text = ser.Name,
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(p.InkSecondary),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                cellStack.Children.Add(headDock);

                var plot = new SmallMultiplePlotControl(
                    labels,
                    ser,
                    domainMin,
                    domainMax,
                    isArea: type == "area",
                    showPrevious,
                    showEdgeLabels: c == 0,
                    compareLabel,
                    color,
                    effectiveFmt,
                    p)
                {
                    Margin = new Thickness(0, 6, 0, 0)
                };
                var tipPlot = WithFloatingTooltip(plot, pos => plot.HitTest(pos), p, preferBelow: true);
                tipPlot.PointerEntered += (_, _) => { cellStack.ZIndex = 60; rowGrid.ZIndex = 60; };
                tipPlot.PointerExited += (_, _) => { cellStack.ZIndex = 0; rowGrid.ZIndex = 0; };
                cellStack.Children.Add(tipPlot);

                var endsDock = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 4, 0, 0) };
                endsDock.Children.Add(new TextBlock
                {
                    Text = labels[0],
                    FontSize = 11,
                    Foreground = OpenUITheme.Brush(p.InkMuted)
                });
                if (labels.Count > 1)
                {
                    var endTb = new TextBlock
                    {
                        Text = labels[^1],
                        FontSize = 11,
                        Foreground = OpenUITheme.Brush(p.InkMuted)
                    };
                    DockPanel.SetDock(endTb, Dock.Right);
                    endsDock.Children.Add(endTb);
                }
                cellStack.Children.Add(endsDock);

                Grid.SetColumn(cellStack, colIdx);
                rowGrid.Children.Add(cellStack);
            }

            rowsStack.Children.Add(rowGrid);
        }

        outerStack.Children.Add(rowsStack);
        return outerStack;
    }

    // ── StatusTimeline ──

    internal static double? ComputeStatusTimelineUptime(IReadOnlyList<string?> rowStates)
    {
        var known = 0;
        var up = 0;
        foreach (var raw in rowStates)
        {
            if (string.Equals(raw, "good", StringComparison.OrdinalIgnoreCase))
            {
                known++;
                up++;
            }
            else if (string.Equals(raw, "warning", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(raw, "bad", StringComparison.OrdinalIgnoreCase))
            {
                known++;
            }
        }
        return known > 0 ? (up * 100.0) / known : null;
    }

    private sealed class StatusStripControl(
        int rowIndex,
        string rowLabel,
        IReadOnlyList<string> periods,
        IReadOnlyList<string?> states,
        Color noDataColor,
        DashboardPalette p,
        Func<(int Row, int Col)?> getActive,
        Action<int, int?> setActive) : Control
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            var n = Math.Max(1, states.Count);
            var w = double.IsInfinity(availableSize.Width) ? Math.Max(160, n * 48.0) : availableSize.Width;
            var cellSize = Math.Clamp((w - Math.Max(0, n - 1) * 3.0) / n, 18.0, 76.0);
            return new Size(w, cellSize);
        }

        private (string Label, Color Color, int? Texture) ResolveState(string? state)
        {
            if (string.Equals(state, "good", StringComparison.OrdinalIgnoreCase)) return ("Up", p.GoodMark, 0);
            if (string.Equals(state, "warning", StringComparison.OrdinalIgnoreCase)) return ("Degraded", p.WarningMark, 1);
            if (string.Equals(state, "bad", StringComparison.OrdinalIgnoreCase)) return ("Down", p.BadMark, 2);
            return ("No data", noDataColor, null);
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            var n = states.Count;
            if (n == 0 || Bounds.Width <= 0) return null;
            const double gap = 3.0;
            var cellW = (Bounds.Width - Math.Max(0, n - 1) * gap) / n;
            var col = (int)Math.Floor(pos.X / Math.Max(1.0, cellW + gap));
            if (col >= 0 && col < n)
            {
                var x0 = col * (cellW + gap);
                if (pos.X >= x0 && pos.X <= x0 + cellW && pos.Y >= 0 && pos.Y <= Bounds.Height)
                {
                    setActive(rowIndex, col);
                    var periodName = col < periods.Count ? periods[col] : $"#{col + 1}";
                    var (stLabel, stCol, _) = ResolveState(states[col]);
                    return ($"{rowLabel} · {periodName}", [(stLabel, string.Empty, stCol)]);
                }
            }
            setActive(rowIndex, null);
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            var n = states.Count;
            if (n == 0 || Bounds.Width <= 0 || Bounds.Height <= 0) return;

            const double gap = 3.0;
            var cellW = Math.Max(4.0, (Bounds.Width - Math.Max(0, n - 1) * gap) / n);
            var cellH = Bounds.Height;
            var texAlpha = p.IsDark ? (byte)42 : (byte)28;
            var active = getActive();

            for (var c = 0; c < n; c++)
            {
                var x = c * (cellW + gap);
                var rect = new global::Avalonia.Rect(x, 0, cellW, cellH);
                var (_, col, tex) = ResolveState(states[c]);
                var op = (active is var (hr, hc) && (hr != rowIndex || hc != c)) ? 0.75 : 1.0;
                using (context.PushOpacity(op))
                {
                    context.DrawRectangle(OpenUITheme.Brush(col), null, rect, 3, 3);
                    if (tex is int pat)
                        context.DrawRectangle(GetTiledTextureBrush(Colors.Black, pat, texAlpha), null, rect, 3, 3);
                }
            }
        }
    }

    private static Control BuildStatusTimeline(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var periods = DashboardHelpers.ToStrings(el.GetProp("periods"));
        var rawStates = el.GetProp("states") is OpenUIArray arr
            ? arr.Items.Select(x => x is OpenUINull ? null : x.ToDisplayString()).ToList()
            : new List<string?>();
        return new Controls.StatusTimelineChart
        {
            ThemeOverride = ctx.Theme,
            Labels = labels,
            Periods = periods,
            States = rawStates
        };
    }

    internal static Control RenderStatusTimelineCore(
        List<string> labels,
        List<string> periods,
        List<string?> rawStates,
        DashboardPalette p)
    {
        var (rows, cols, grid) = DashboardHelpers.ToGrid(labels, periods, rawStates);
        var noDataColor = Color.FromArgb(20, p.Ink.R, p.Ink.G, p.Ink.B);

        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(BuildLegendRow(
        [
            ("Up", p.GoodMark, false),
            ("Degraded", p.WarningMark, false),
            ("Down", p.BadMark, false),
            ("No data", noDataColor, false)
        ], p));

        if (rows.Count == 0 || cols.Count == 0)
            return stack;

        (int Row, int Col)? activeCell = null;
        var strips = new List<(StatusStripControl Strip, Grid TipWrap)>(rows.Count);
        void SetActive(int r, int? c)
        {
            if (c is int col)
            {
                var next = (r, col);
                if (activeCell == next) return;
                activeCell = next;
            }
            else
            {
                if (activeCell is not var (ar, _) || ar != r) return;
                activeCell = null;
            }

            foreach (var (s, tw) in strips)
            {
                s.InvalidateVisual();
                tw.ZIndex = activeCell?.Row == strips.IndexOf((s, tw)) ? 60 : 50;
            }
        }

        var tableGrid = new Grid();
        tableGrid.ColumnDefinitions.Add(new ColumnDefinition(0.8, GridUnitType.Star) { MinWidth = 96 });
        tableGrid.ColumnDefinitions.Add(new ColumnDefinition(14, GridUnitType.Pixel));
        tableGrid.ColumnDefinitions.Add(new ColumnDefinition(3.0, GridUnitType.Star));
        tableGrid.ColumnDefinitions.Add(new ColumnDefinition(14, GridUnitType.Pixel));
        tableGrid.ColumnDefinitions.Add(new ColumnDefinition(60, GridUnitType.Pixel));

        for (var r = 0; r < rows.Count; r++)
        {
            if (r > 0)
                tableGrid.RowDefinitions.Add(new RowDefinition(new GridLength(10)));
            var gridRow = tableGrid.RowDefinitions.Count;
            tableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            var rowStates = new List<string?>(cols.Count);
            for (var c = 0; c < cols.Count; c++)
                rowStates.Add(grid[r, c]);

            var lblTb = new TextBlock
            {
                Text = rows[r],
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.Ink),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetRow(lblTb, gridRow);
            Grid.SetColumn(lblTb, 0);
            tableGrid.Children.Add(lblTb);

            var strip = new StatusStripControl(r, rows[r], cols, rowStates, noDataColor, p, () => activeCell, SetActive);
            var tipStrip = WithFloatingTooltip(strip, pos => strip.HitTest(pos), p);
            strips.Add((strip, tipStrip));
            Grid.SetRow(tipStrip, gridRow);
            Grid.SetColumn(tipStrip, 2);
            tableGrid.Children.Add(tipStrip);

            var uptime = ComputeStatusTimelineUptime(rowStates);
            var uptimeTb = new TextBlock
            {
                Text = uptime is double upPct ? $"{upPct:0.0}%" : "—",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.Ink),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(uptimeTb, gridRow);
            Grid.SetColumn(uptimeTb, 4);
            tableGrid.Children.Add(uptimeTb);
        }

        tableGrid.RowDefinitions.Add(new RowDefinition(new GridLength(10)));
        var axisRow = tableGrid.RowDefinitions.Count;
        tableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        var endsDock = new DockPanel { LastChildFill = false };
        endsDock.Children.Add(new TextBlock
        {
            Text = cols[0],
            FontSize = 12,
            Foreground = OpenUITheme.Brush(p.InkMuted)
        });
        if (cols.Count > 1)
        {
            var lastPeriodTb = new TextBlock
            {
                Text = cols[^1],
                FontSize = 12,
                Foreground = OpenUITheme.Brush(p.InkMuted)
            };
            DockPanel.SetDock(lastPeriodTb, Dock.Right);
            endsDock.Children.Add(lastPeriodTb);
        }
        Grid.SetRow(endsDock, axisRow);
        Grid.SetColumn(endsDock, 2);
        tableGrid.Children.Add(endsDock);

        var uptimeHdr = new TextBlock
        {
            Text = "Uptime",
            FontSize = 12,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        Grid.SetRow(uptimeHdr, axisRow);
        Grid.SetColumn(uptimeHdr, 4);
        tableGrid.Children.Add(uptimeHdr);

        stack.Children.Add(tableGrid);
        return stack;
    }

    // ── Bars ──

    private static Control BuildBars(OpenUINode el, OpenUIRenderContext ctx)
    {
        var seriesSpecs = ParseSeriesList(el.GetProp("series"));
        return new Controls.HorizontalBarsChart
        {
            ThemeOverride = ctx.Theme,
            Labels = DashboardHelpers.ToStrings(el.GetProp("labels")),
            Series = seriesSpecs.Select(s => new TimeSeriesItem(s.Name, s.Values, s.Previous, s.Mark, s.Lows, s.Highs)).ToList(),
            IsHorizontal = !string.Equals(el.GetString("orientation"), "vertical", StringComparison.OrdinalIgnoreCase),
            Stacked = el.GetBool("stacked"),
            ShowPrevious = DashboardHelpers.IsCompareEnabled(ctx),
            CompareLabel = DashboardHelpers.CompareLabel(ctx),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderBarsCore(
        List<string> labels,
        List<SeriesSpec> series,
        OpenUIValue fmt,
        bool isHoriz,
        bool stacked,
        bool showPrev,
        string compareLabel,
        DashboardPalette p)
    {
        var plot = new BarsPlotControl(labels, series, fmt, isHoriz, stacked, showPrev, p);
        var stack = new StackPanel { Spacing = 8 };
        if (series.Count > 0)
        {
            var leg = series.Select((s, i) => (s.Name, p.SeriesAt(i), DashboardLegendKind.Swatch)).ToList();
            if (showPrev && series.Any(s => s.Previous.Count > 0))
                leg.Add((compareLabel, p.MutedMark, DashboardLegendKind.Dashed));
            stack.Children.Add(BuildLegendRow(leg, p));
        }
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p, preferAbove: true));
        return stack;
    }

    private sealed class BarsPlotControl(
        List<string> labels,
        List<SeriesSpec> series,
        OpenUIValue fmt,
        bool isHoriz,
        bool stacked,
        bool showPrev,
        DashboardPalette p) : Control
    {
        private readonly List<(global::Avalonia.Rect HitRect, int LabelIdx)> _hits = [];
        private int _hoverIdx = -1;

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 420 : availableSize.Width,
                isHoriz ? Math.Max(192, labels.Count * 38 + 28) : 220);

        private static Geometry BuildPartialRoundedRect(global::Avalonia.Rect r, double tl, double tr, double br, double bl)
        {
            var maxR = Math.Min(r.Width, r.Height) * 0.5;
            tl = Math.Clamp(tl, 0, maxR);
            tr = Math.Clamp(tr, 0, maxR);
            br = Math.Clamp(br, 0, maxR);
            bl = Math.Clamp(bl, 0, maxR);
            var g = new StreamGeometry();
            using var gc = g.Open();
            gc.BeginFigure(new Point(r.Left + tl, r.Top), true);
            gc.LineTo(new Point(r.Right - tr, r.Top));
            if (tr > 0) gc.ArcTo(new Point(r.Right, r.Top + tr), new Size(tr, tr), 0, false, SweepDirection.Clockwise);
            gc.LineTo(new Point(r.Right, r.Bottom - br));
            if (br > 0) gc.ArcTo(new Point(r.Right - br, r.Bottom), new Size(br, br), 0, false, SweepDirection.Clockwise);
            gc.LineTo(new Point(r.Left + bl, r.Bottom));
            if (bl > 0) gc.ArcTo(new Point(r.Left, r.Bottom - bl), new Size(bl, bl), 0, false, SweepDirection.Clockwise);
            gc.LineTo(new Point(r.Left, r.Top + tl));
            if (tl > 0) gc.ArcTo(new Point(r.Left + tl, r.Top), new Size(tl, tl), 0, false, SweepDirection.Clockwise);
            gc.EndFigure(true);
            return g;
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (rect, idx) in _hits)
            {
                if (!rect.Contains(pos)) continue;
                if (_hoverIdx != idx) { _hoverIdx = idx; InvalidateVisual(); }
                var rows = new List<(string, string, Color)>();
                for (var s = 0; s < series.Count; s++)
                {
                    if (idx < series[s].Values.Count && series[s].Values[idx] is double v)
                        rows.Add((series[s].Name, DashboardFormat.FormatNumber(v, fmt), p.SeriesAt(s)));
                    if (showPrev && idx < series[s].Previous.Count && series[s].Previous[idx] is double pv)
                        rows.Add(($"Prev {series[s].Name}", DashboardFormat.FormatNumber(pv, fmt), p.MutedMark));
                }
                return rows.Count > 0 ? (labels[idx], rows) : null;
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _hits.Clear();
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w < 60 || h < 60 || labels.Count == 0 || series.Count == 0) return;

            var maxVal = 0.0;
            for (var i = 0; i < labels.Count; i++)
            {
                if (stacked)
                {
                    var sum = series.Sum(s => i < s.Values.Count ? (s.Values[i] ?? 0) : 0);
                    maxVal = Math.Max(maxVal, sum);
                }
                else
                {
                    foreach (var s in series)
                    {
                        if (i < s.Values.Count && s.Values[i].HasValue) maxVal = Math.Max(maxVal, s.Values[i]!.Value);
                        if (showPrev && i < s.Previous.Count && s.Previous[i].HasValue) maxVal = Math.Max(maxVal, s.Previous[i]!.Value);
                    }
                }
            }
            var (_, yMax, yStep) = ComputeNiceScale(0, Math.Max(1, maxVal), 4);

            if (isHoriz)
            {
                var maxLblW = labels.Max(l => MeasureText(l, 12, FontWeight.Normal, p.InkMuted).Width);
                var padL = Math.Clamp(maxLblW + 16.0, 72.0, 132.0);
                const double padR = 54;
                const double padT = 8;
                const double padB = 22;
                var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, w - padL - padR), Math.Max(20, h - padT - padB));
                var rowH = plot.Height / labels.Count;

                for (var v = 0.0; v <= yMax + yStep * 0.01; v += yStep)
                {
                    var px = plot.Left + (v / yMax) * plot.Width;
                    context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(px, plot.Top), new Point(px, plot.Bottom));
                    var ft = MeasureText(DashboardFormat.FormatNumber(v, fmt, axis: true), 11, FontWeight.Normal, p.InkMuted);
                    context.DrawText(ft, new Point(px - ft.Width / 2, plot.Bottom + 4));
                }

                for (var i = 0; i < labels.Count; i++)
                {
                    var ry = plot.Top + i * rowH;
                    var isHover = _hoverIdx == i;
                    _hits.Add((new global::Avalonia.Rect(0, ry, w, rowH), i));

                    var lblFt = MeasureText(labels[i], 12, isHover ? FontWeight.Medium : FontWeight.Normal, isHover ? p.Ink : p.InkMuted);
                    context.DrawText(lblFt, new Point(Math.Max(0, padL - lblFt.Width - 10), ry + (rowH - lblFt.Height) / 2));

                    if (stacked)
                    {
                        var barH = Math.Min(12.0, rowH * 0.42);
                        var by = ry + (rowH - barH) / 2;
                        var cursor = plot.Left;
                        for (var s = 0; s < series.Count; s++)
                        {
                            var val = i < series[s].Values.Count ? (series[s].Values[i] ?? 0) : 0;
                            var bw = (val / yMax) * plot.Width;
                            if (bw > 0.5)
                            {
                                var barRect = new global::Avalonia.Rect(cursor, by, bw, barH);
                                var isLast = s == series.Count - 1;
                                var geo = isLast ? BuildPartialRoundedRect(barRect, 0, 4, 4, 0) : new RectangleGeometry(barRect);
                                context.DrawGeometry(OpenUITheme.Brush(p.SeriesAt(s)), null, geo);
                                context.DrawGeometry(GetTiledTextureBrush(Colors.Black, s, p.IsDark ? (byte)36 : (byte)22), null, geo);
                                cursor += bw;
                            }
                        }
                    }
                    else
                    {
                        var singleH = Math.Min(12.0, rowH * 0.42);
                        var groupBarH = series.Count == 1 ? singleH : Math.Max(5.0, Math.Min(10.0, (rowH * 0.64) / series.Count));
                        var totalGroupH = series.Count * groupBarH + Math.Max(0, series.Count - 1) * 3.0;
                        var startY = ry + (rowH - totalGroupH) / 2.0;

                        for (var s = 0; s < series.Count; s++)
                        {
                            var val = i < series[s].Values.Count ? (series[s].Values[i] ?? 0) : 0;
                            var bw = Math.Max(2.0, (val / yMax) * plot.Width);
                            var by = startY + s * (groupBarH + 3.0);
                            var col = p.SeriesAt(s);

                            if (showPrev && series.Count == 1 && i < series[s].Previous.Count && series[s].Previous[i] is double pv)
                            {
                                var pw = (pv / yMax) * plot.Width;
                                context.DrawRectangle(OpenUITheme.Brush(p.SurfaceSubtle), new Pen(OpenUITheme.Brush(p.MutedMark), 1, DashStyle.Dash), new global::Avalonia.Rect(plot.Left, by + 2, pw, groupBarH), 3, 3);
                            }

                            var barRect = new global::Avalonia.Rect(plot.Left, by, bw, groupBarH);
                            var geo = BuildPartialRoundedRect(barRect, 0, 4, 4, 0);
                            context.DrawGeometry(OpenUITheme.Brush(col), null, geo);
                            context.DrawGeometry(GetTiledTextureBrush(Colors.Black, s, p.IsDark ? (byte)36 : (byte)22), null, geo);

                            if (series.Count == 1)
                            {
                                var vFt = MeasureText(DashboardFormat.FormatNumber(val, fmt), 11.5, FontWeight.Normal, p.InkSecondary);
                                context.DrawText(vFt, new Point(plot.Left + bw + 8, ry + (rowH - vFt.Height) / 2));
                            }
                        }
                    }

                    // Draw InkCursor after bars and value label so the horizontal hairline crosses cleanly through the bar
                    if (isHover)
                    {
                        var midY = ry + rowH / 2.0;
                        var endAlpha = Color.FromArgb(51, p.Ink.R, p.Ink.G, p.Ink.B);
                        var cursorBrush = new LinearGradientBrush
                        {
                            StartPoint = new RelativePoint(new Point(plot.Left, midY), RelativeUnit.Absolute),
                            EndPoint = new RelativePoint(new Point(plot.Right, midY), RelativeUnit.Absolute),
                            GradientStops =
                            {
                                new GradientStop(endAlpha, 0.0),
                                new GradientStop(p.Ink, 0.5),
                                new GradientStop(endAlpha, 1.0)
                            }
                        };
                        context.DrawLine(new Pen(cursorBrush, 1.0), new Point(plot.Left, midY), new Point(plot.Right, midY));
                        var capPen = new Pen(OpenUITheme.Brush(endAlpha), 1.0);
                        context.DrawLine(capPen, new Point(plot.Left, midY - 3), new Point(plot.Left, midY + 3));
                        context.DrawLine(capPen, new Point(plot.Right, midY - 3), new Point(plot.Right, midY + 3));
                    }
                }
            }
            else
            {
                const double padL = 54;
                const double padR = 12;
                const double padT = 10;
                const double padB = 26;
                var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, w - padL - padR), Math.Max(20, h - padT - padB));

                for (var v = 0.0; v <= yMax + yStep * 0.01; v += yStep)
                {
                    var py = plot.Bottom - (v / yMax) * plot.Height;
                    context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(plot.Left, py), new Point(plot.Right, py));
                    var ft = MeasureText(DashboardFormat.FormatNumber(v, fmt, axis: true), 10.5, FontWeight.Normal, p.InkMuted);
                    context.DrawText(ft, new Point(Math.Max(0, plot.Left - ft.Width - 6), py - ft.Height / 2));
                }

                var colW = plot.Width / labels.Count;
                for (var i = 0; i < labels.Count; i++)
                {
                    var cx = plot.Left + i * colW;
                    _hits.Add((new global::Avalonia.Rect(cx, plot.Top, colW, plot.Height), i));
                    var lblFt = MeasureText(labels[i], 11, FontWeight.Normal, p.InkMuted);
                    context.DrawText(lblFt, new Point(cx + (colW - lblFt.Width) / 2, plot.Bottom + 5));

                    var groupW = Math.Min(42, colW * 0.68);
                    if (stacked)
                    {
                        var cursor = plot.Bottom;
                        for (var s = 0; s < series.Count; s++)
                        {
                            var val = i < series[s].Values.Count ? (series[s].Values[i] ?? 0) : 0;
                            var bh = (val / yMax) * plot.Height;
                            if (bh > 0.5)
                            {
                                context.DrawRectangle(OpenUITheme.Brush(p.SeriesAt(s)), null, new global::Avalonia.Rect(cx + (colW - groupW) / 2, cursor - bh, groupW, bh), 3, 3);
                                cursor -= bh;
                            }
                        }
                    }
                    else
                    {
                        var bw = Math.Max(5, groupW / series.Count);
                        for (var s = 0; s < series.Count; s++)
                        {
                            var val = i < series[s].Values.Count ? (series[s].Values[i] ?? 0) : 0;
                            var bh = (val / yMax) * plot.Height;
                            var bx = cx + (colW - groupW) / 2 + s * bw;
                            if (showPrev && i < series[s].Previous.Count && series[s].Previous[i] is double pv)
                            {
                                var ph = (pv / yMax) * plot.Height;
                                context.DrawRectangle(OpenUITheme.Brush(p.SurfaceSubtle), new Pen(OpenUITheme.Brush(p.MutedMark), 1, DashStyle.Dash), new global::Avalonia.Rect(bx + 2, plot.Bottom - ph, Math.Max(3, bw - 3), ph), 3, 3);
                            }
                            context.DrawRectangle(OpenUITheme.Brush(p.SeriesAt(s)), null, new global::Avalonia.Rect(bx, plot.Bottom - bh, Math.Max(3, bw - 3), Math.Max(2, bh)), 3, 3);
                        }
                    }
                }
            }
        }
    }

    // ── Distribution (Box & Whisker) ──

    private static Control BuildDistribution(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var mins = DashboardHelpers.ToNumbers(el.GetProp("mins"));
        var q1s = DashboardHelpers.ToNumbers(el.GetProp("q1s"));
        var medians = DashboardHelpers.ToNumbers(el.GetProp("medians"));
        var q3s = DashboardHelpers.ToNumbers(el.GetProp("q3s"));
        var maxes = DashboardHelpers.ToNumbers(el.GetProp("maxes"));
        var count = new[] { labels.Count, mins.Count, q1s.Count, medians.Count, q3s.Count, maxes.Count }.Min();
        var items = new List<DistributionEntry>(count);
        for (var i = 0; i < count; i++)
            items.Add(new DistributionEntry(labels[i], mins[i], q1s[i], medians[i], q3s[i], maxes[i]));

        return new Controls.DistributionChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderDistributionCore(
        List<string> labels,
        List<double> mins,
        List<double> q1s,
        List<double> medians,
        List<double> q3s,
        List<double> maxes,
        OpenUIValue fmt,
        DashboardPalette p)
    {
        var plot = new DistributionPlotControl(labels, mins, q1s, medians, q3s, maxes, fmt, p);
        return WithFloatingTooltip(plot, pos => plot.HitTest(pos), p);
    }

    private static void DrawRowAxisTicks(
        DrawingContext context,
        global::Avalonia.Rect plot,
        double xMin,
        double xMax,
        double xStep,
        OpenUIValue fmt,
        DashboardPalette p)
    {
        var span = Math.Max(1e-6, xMax - xMin);
        var gridPen = new Pen(OpenUITheme.Brush(p.GridLine), 1);
        var lastRight = double.NegativeInfinity;
        for (var tickIdx = 0; tickIdx < 64; tickIdx++)
        {
            var xv = xMin + tickIdx * xStep;
            if (xv > xMax + xStep * 0.01) break;
            var px = plot.Left + ((xv - xMin) / span) * plot.Width;
            context.DrawLine(gridPen, new Point(px, plot.Top), new Point(px, plot.Bottom));
            var ft = MeasureText(DashboardFormat.FormatNumber(xv, fmt, axis: true), 11, FontWeight.Normal, p.InkMuted);
            var tx = Math.Clamp(px - ft.Width / 2, plot.Left, Math.Max(plot.Left, plot.Right - ft.Width));
            if (tx < lastRight + 6.0) continue;
            context.DrawText(ft, new Point(tx, plot.Bottom + 4));
            lastRight = tx + ft.Width;
        }
    }

    private sealed class DistributionPlotControl(
        List<string> labels, List<double> mins, List<double> q1s, List<double> medians, List<double> q3s, List<double> maxes,
        OpenUIValue fmt, DashboardPalette p) : Control
    {
        private const double NarrowThreshold = 400.0;
        private readonly List<(global::Avalonia.Rect HitRect, int Idx)> _hits = [];
        private int _hoverIdx = -1;
        private readonly Color _lowerFill = Color.FromArgb(108, p.Series[0].R, p.Series[0].G, p.Series[0].B);
        private readonly Color _upperFill = Color.FromArgb(52, p.Series[0].R, p.Series[0].G, p.Series[0].B);

        protected override Size MeasureOverride(Size availableSize)
        {
            var w = double.IsInfinity(availableSize.Width) ? 340 : availableSize.Width;
            var narrow = !double.IsInfinity(availableSize.Width) && w < NarrowThreshold;
            var rowH = narrow ? 52.0 : 38.0;
            return new(w, Math.Max(160, labels.Count * rowH + 26));
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (r, idx) in _hits)
            {
                if (!r.Contains(pos)) continue;
                if (_hoverIdx != idx) { _hoverIdx = idx; InvalidateVisual(); }
                return (labels[idx],
                [
                    ("Max", DashboardFormat.FormatNumber(maxes[idx], fmt), p.InkMuted),
                    ("Upper quartile", DashboardFormat.FormatNumber(q3s[idx], fmt), _upperFill),
                    ("Median", DashboardFormat.FormatNumber(medians[idx], fmt), p.Series[0]),
                    ("Lower quartile", DashboardFormat.FormatNumber(q1s[idx], fmt), _lowerFill),
                    ("Min", DashboardFormat.FormatNumber(mins[idx], fmt), p.InkMuted)
                ]);
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _hits.Clear();
            var w = Bounds.Width;
            var h = Bounds.Height;
            var count = new[] { labels.Count, mins.Count, q1s.Count, medians.Count, q3s.Count, maxes.Count }.Min();
            if (count == 0 || w < 100) return;

            var (xMin, xMax, xStep) = ComputeNiceScale(mins.Take(count).Min(), maxes.Take(count).Max(), 4);
            var span = Math.Max(1e-6, xMax - xMin);
            var paddedMedians = DashboardFormat.PadColumnDecimals(
                medians.Take(count).Select(m => DashboardFormat.FormatNumber(m, fmt)).ToList());

            var narrow = w < NarrowThreshold;
            var padL = narrow ? 6.0 : 88.0;
            var padR = narrow
                ? Math.Clamp(paddedMedians.Max(m => MeasureText(m, 12.5, FontWeight.SemiBold, p.Ink).Width) + 16.0, 52.0, 88.0)
                : 64.0;
            const double padB = 24;
            var plot = new global::Avalonia.Rect(padL, 8, Math.Max(20, w - padL - padR), Math.Max(20, h - 8 - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / span) * plot.Width;

            DrawRowAxisTicks(context, plot, xMin, xMax, xStep, fmt, p);

            var rowH = plot.Height / count;
            var guidePen = new Pen(OpenUITheme.Brush(p.Border), 1);
            var whiskerPen = new Pen(OpenUITheme.Brush(p.InkMuted), 1.5);
            for (var i = 0; i < count; i++)
            {
                var rowTop = plot.Top + i * rowH;
                var cy = narrow ? rowTop + 34.0 : rowTop + rowH / 2;
                if (_hoverIdx == i)
                    context.DrawRectangle(OpenUITheme.Brush(Color.FromArgb(8, p.Ink.R, p.Ink.G, p.Ink.B)), null, new global::Avalonia.Rect(0, rowTop, w, rowH), 6, 6);
                _hits.Add((new global::Avalonia.Rect(0, rowTop, w, rowH), i));

                context.DrawLine(guidePen, new Point(plot.Left, cy), new Point(plot.Right, cy));

                var lblFt = MeasureText(labels[i], 12.5, FontWeight.Normal, p.InkSecondary);
                context.DrawText(lblFt, new Point(4, narrow ? rowTop + 3.0 : cy - lblFt.Height / 2));

                var x0 = MapX(mins[i]);
                var x1 = MapX(q1s[i]);
                var xm = MapX(medians[i]);
                var x3 = MapX(q3s[i]);
                var x4 = MapX(maxes[i]);

                context.DrawLine(whiskerPen, new Point(x0, cy), new Point(x4, cy));
                context.DrawLine(whiskerPen, new Point(x0, cy - 5), new Point(x0, cy + 5));
                context.DrawLine(whiskerPen, new Point(x4, cy - 5), new Point(x4, cy + 5));

                if (xm > x1)
                {
                    var lowerRect = new global::Avalonia.RoundedRect(new global::Avalonia.Rect(x1, cy - 8, xm - x1, 16), 4, 0, 0, 4);
                    context.DrawRectangle(OpenUITheme.Brush(_lowerFill), null, lowerRect);
                }
                if (x3 > xm)
                {
                    var upperRect = new global::Avalonia.RoundedRect(new global::Avalonia.Rect(xm, cy - 8, x3 - xm, 16), 0, 4, 4, 0);
                    context.DrawRectangle(OpenUITheme.Brush(_upperFill), null, upperRect);
                }
                context.DrawLine(new Pen(OpenUITheme.Brush(p.Series[0]), 2.2), new Point(xm, cy - 8), new Point(xm, cy + 8));

                var medFt = MeasureText(paddedMedians[i], 12.5, FontWeight.SemiBold, p.Ink);
                context.DrawText(medFt, new Point(w - medFt.Width - 4, cy - medFt.Height / 2));
            }
        }
    }

    // ── Dumbbell ──

    private static Control BuildDumbbell(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var before = DashboardHelpers.ToNumbers(el.GetProp("before"));
        var after = DashboardHelpers.ToNumbers(el.GetProp("after"));
        var count = Math.Min(labels.Count, Math.Min(before.Count, after.Count));
        var items = new List<DumbbellEntry>(count);
        for (var i = 0; i < count; i++)
            items.Add(new DumbbellEntry(labels[i], before[i], after[i]));

        return new Controls.DumbbellChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            BeforeLabel = el.GetString("beforeLabel") ?? "Before",
            AfterLabel = el.GetString("afterLabel") ?? "After",
            GoodWhen = (el.GetString("goodWhen") ?? "up").ToLowerInvariant(),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderDumbbellCore(
        List<string> labels,
        List<double> before,
        List<double> after,
        OpenUIValue fmt,
        string bLabel,
        string aLabel,
        string goodWhen,
        DashboardPalette p)
    {
        var count = Math.Min(labels.Count, Math.Min(before.Count, after.Count));
        var hasBetter = false;
        var hasWorse = false;
        for (var i = 0; i < count; i++)
        {
            if (goodWhen == "neutral" || Math.Abs(after[i] - before[i]) < 1e-12) continue;
            var isUp = after[i] > before[i];
            if (isUp == (goodWhen != "down")) hasBetter = true;
            else hasWorse = true;
        }

        var legendItems = new List<(string Label, Color Color, DashboardLegendKind Kind)>
        {
            (bLabel, p.Ink, DashboardLegendKind.HollowCircle),
            (aLabel, p.Ink, DashboardLegendKind.FilledCircle)
        };
        if (hasBetter) legendItems.Add(("Better", p.GoodMark, DashboardLegendKind.PillBar));
        if (hasWorse) legendItems.Add(("Worse", p.BadMark, DashboardLegendKind.PillBar));

        var plot = new DumbbellPlotControl(labels, before, after, fmt, bLabel, aLabel, goodWhen, p);
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(BuildLegendRow(legendItems, p));
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p, preferAbove: true));
        return stack;
    }

    private sealed class DumbbellPlotControl(
        List<string> labels, List<double> before, List<double> after,
        OpenUIValue fmt, string beforeLabel, string afterLabel, string goodWhen, DashboardPalette p) : Control
    {
        private readonly List<(global::Avalonia.Rect HitRect, int Idx)> _hits = [];
        private int _hoverIdx = -1;

        private const double NarrowThreshold = 400.0;

        protected override Size MeasureOverride(Size availableSize)
        {
            var count = Math.Min(labels.Count, Math.Min(before.Count, after.Count));
            var w = double.IsInfinity(availableSize.Width) ? 340 : availableSize.Width;
            var narrow = !double.IsInfinity(availableSize.Width) && w < NarrowThreshold;
            var rowH = narrow ? 52.0 : 36.0;
            return new(w, Math.Max(140, count * rowH + 26));
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (r, idx) in _hits)
            {
                if (!r.Contains(pos)) continue;
                if (_hoverIdx != idx) { _hoverIdx = idx; InvalidateVisual(); }
                return (labels[idx],
                [
                    (afterLabel, DashboardFormat.FormatNumber(after[idx], fmt), p.Ink),
                    (beforeLabel, DashboardFormat.FormatNumber(before[idx], fmt), p.InkMuted)
                ]);
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _hits.Clear();
            var w = Bounds.Width;
            var count = Math.Min(labels.Count, Math.Min(before.Count, after.Count));
            if (count == 0 || w < 120) return;

            var (xMin, xMax, xStep) = ComputeNiceScale(before.Take(count).Concat(after.Take(count)).Min(), before.Take(count).Concat(after.Take(count)).Max(), 4);
            var span = Math.Max(1e-6, xMax - xMin);
            var paddedAfter = DashboardFormat.PadColumnDecimals(
                after.Take(count).Select(v => DashboardFormat.FormatNumber(v, fmt)).ToList());

            var narrow = w < NarrowThreshold;
            var padL = narrow ? 6.0 : 88.0;
            var padR = 112.0;
            if (narrow)
            {
                var maxRightW = 0.0;
                for (var i = 0; i < count; i++)
                {
                    var vw = MeasureText(paddedAfter[i], 12.5, FontWeight.SemiBold, p.Ink).Width;
                    var delta = DashboardFormat.ComputeDelta(after[i], before[i], fmt);
                    var dw = delta is not null ? MeasureText(delta.Value.Text, 12, FontWeight.Medium, p.Series[0]).Width + 8.0 : 0.0;
                    maxRightW = Math.Max(maxRightW, vw + dw);
                }
                padR = Math.Clamp(maxRightW + 16.0, 88.0, 128.0);
            }
            const double padB = 24;
            var plot = new global::Avalonia.Rect(padL, 8, Math.Max(20, w - padL - padR), Math.Max(20, Bounds.Height - 8 - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / span) * plot.Width;

            DrawRowAxisTicks(context, plot, xMin, xMax, xStep, fmt, p);

            var rowH = plot.Height / count;
            var guidePen = new Pen(OpenUITheme.Brush(p.Border), 1);
            var beforePen = new Pen(OpenUITheme.Brush(p.Ink), 1.8);
            for (var i = 0; i < count; i++)
            {
                var rowTop = plot.Top + i * rowH;
                var cy = narrow ? rowTop + 34.0 : rowTop + rowH / 2;
                if (_hoverIdx == i)
                    context.DrawRectangle(OpenUITheme.Brush(Color.FromArgb(8, p.Ink.R, p.Ink.G, p.Ink.B)), null, new global::Avalonia.Rect(0, rowTop, w, rowH), 6, 6);
                _hits.Add((new global::Avalonia.Rect(0, rowTop, w, rowH), i));

                context.DrawLine(guidePen, new Point(plot.Left, cy), new Point(plot.Right, cy));

                var lblFt = MeasureText(labels[i], 12.5, FontWeight.Normal, p.InkSecondary);
                context.DrawText(lblFt, new Point(4, narrow ? rowTop + 3.0 : cy - lblFt.Height / 2));

                var x1 = MapX(before[i]);
                var x2 = MapX(after[i]);
                var delta = DashboardFormat.ComputeDelta(after[i], before[i], fmt);
                var sigCol = goodWhen == "neutral"
                    ? p.Series[0]
                    : (Math.Abs(after[i] - before[i]) < 1e-12
                        ? p.MutedMark
                        : (((after[i] > before[i]) == (goodWhen != "down")) ? p.GoodMark : p.BadMark));
                var txtDeltaCol = delta is not null ? p.DeltaColor(delta.Value.Direction, goodWhen) : p.Series[0];

                if (Math.Abs(x2 - x1) > 2)
                {
                    var loX = Math.Min(x1, x2);
                    var hiX = Math.Max(x1, x2);
                    var grad = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(new Point(x1, cy), RelativeUnit.Absolute),
                        EndPoint = new RelativePoint(new Point(x2, cy), RelativeUnit.Absolute),
                        GradientStops =
                        {
                            new GradientStop(Color.FromArgb(40, sigCol.R, sigCol.G, sigCol.B), 0.0),
                            new GradientStop(Color.FromArgb(190, sigCol.R, sigCol.G, sigCol.B), 1.0)
                        }
                    };
                    context.DrawRectangle(grad, null, new global::Avalonia.Rect(loX, cy - 3, hiX - loX, 6), 3, 3);
                }

                context.DrawEllipse(OpenUITheme.Brush(p.Surface), beforePen, new Point(x1, cy), 4.2, 4.2);
                context.DrawEllipse(OpenUITheme.Brush(p.Ink), null, new Point(x2, cy), 4.8, 4.8);

                var valFt = MeasureText(paddedAfter[i], 12.5, FontWeight.SemiBold, p.Ink);
                var valX = w - valFt.Width - 4;
                context.DrawText(valFt, new Point(valX, cy - valFt.Height / 2));

                if (delta is not null)
                {
                    var dFt = MeasureText(delta.Value.Text, 12, FontWeight.Medium, txtDeltaCol);
                    context.DrawText(dFt, new Point(Math.Max(plot.Right + 6, valX - dFt.Width - 8), cy - dFt.Height / 2));
                }
            }
        }
    }

    // ── Intervals ──

    private static Control BuildIntervals(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var estimates = DashboardHelpers.ToNumbers(el.GetProp("estimates"));
        var lows = DashboardHelpers.ToNumbers(el.GetProp("lows"));
        var highs = DashboardHelpers.ToNumbers(el.GetProp("highs"));
        var count = Math.Min(labels.Count, Math.Min(estimates.Count, Math.Min(lows.Count, highs.Count)));
        var items = new List<IntervalEntry>(count);
        for (var i = 0; i < count; i++)
            items.Add(new IntervalEntry(labels[i], estimates[i], lows[i], highs[i]));

        var hasBaseline = el.GetProp("baseline") is OpenUINumber;
        return new Controls.IntervalsChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            Baseline = hasBaseline ? el.GetNumber("baseline", 0) : 0,
            BaselineLabel = el.GetString("baselineLabel") ?? "No effect",
            GoodWhen = (el.GetString("goodWhen") ?? "up").ToLowerInvariant(),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderIntervalsCore(
        List<string> labels,
        List<double> estimates,
        List<double> lows,
        List<double> highs,
        OpenUIValue fmt,
        double baseline,
        string baselineLbl,
        string goodWhen,
        DashboardPalette p)
    {
        var count = Math.Min(labels.Count, Math.Min(estimates.Count, Math.Min(lows.Count, highs.Count)));
        var present = new Dictionary<string, Color>(StringComparer.Ordinal);
        for (var i = 0; i < count; i++)
        {
            var clears = lows[i] > baseline || highs[i] < baseline;
            if (!clears) { present.TryAdd("No clear effect", p.MutedMark); continue; }
            if (goodWhen == "neutral") { present.TryAdd("Clear effect", p.Series[0]); continue; }
            var better = (lows[i] > baseline) == (goodWhen != "down");
            if (better) present.TryAdd("Better", p.GoodMark);
            else present.TryAdd("Worse", p.BadMark);
        }

        string[] order = ["Better", "Worse", "Clear effect", "No clear effect"];
        var leg = order.Where(present.ContainsKey).Select(k => (k, present[k], DashboardLegendKind.Swatch)).ToList();

        var plot = new IntervalsPlotControl(labels, estimates, lows, highs, fmt, baseline, baselineLbl, goodWhen, p);
        var stack = new StackPanel { Spacing = 8 };
        if (leg.Count > 0) stack.Children.Add(BuildLegendRow(leg, p));
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p, preferAbove: true));
        return stack;
    }

    private sealed class IntervalsPlotControl(
        List<string> labels, List<double> estimates, List<double> lows, List<double> highs,
        OpenUIValue fmt, double baseline, string baselineLbl, string goodWhen, DashboardPalette p) : Control
    {
        private const double NarrowThreshold = 400.0;
        private readonly List<(global::Avalonia.Rect HitRect, int Idx, Color Col)> _hits = [];
        private int _hoverIdx = -1;

        protected override Size MeasureOverride(Size availableSize)
        {
            var count = Math.Min(labels.Count, Math.Min(estimates.Count, Math.Min(lows.Count, highs.Count)));
            var w = double.IsInfinity(availableSize.Width) ? 340 : availableSize.Width;
            var narrow = !double.IsInfinity(availableSize.Width) && w < NarrowThreshold;
            var rowH = narrow ? 52.0 : 36.0;
            return new(w, Math.Max(154, count * rowH + 38));
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (r, idx, col) in _hits)
            {
                if (!r.Contains(pos)) continue;
                if (_hoverIdx != idx) { _hoverIdx = idx; InvalidateVisual(); }
                var lo = lows[idx];
                var hi = highs[idx];
                var sep = (lo < 0 || hi < 0) ? " to " : "–";
                var rangeTxt = $"{DashboardFormat.FormatNumber(lo, fmt)}{sep}{DashboardFormat.FormatNumber(hi, fmt)}";
                return (labels[idx],
                [
                    ("Estimate", DashboardFormat.FormatNumber(estimates[idx], fmt), col),
                    ("Interval", rangeTxt, col)
                ]);
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _hits.Clear();
            var w = Bounds.Width;
            var count = Math.Min(labels.Count, Math.Min(estimates.Count, Math.Min(lows.Count, highs.Count)));
            if (count == 0 || w < 100) return;

            var all = lows.Take(count).Concat(highs.Take(count)).Append(baseline).ToList();
            var (xMin, xMax, xStep) = ComputeNiceScale(all.Min(), all.Max(), 4);
            var span = Math.Max(1e-6, xMax - xMin);
            var paddedEst = DashboardFormat.PadColumnDecimals(
                estimates.Take(count).Select(v => DashboardFormat.FormatNumber(v, fmt)).ToList());

            var narrow = w < NarrowThreshold;
            var padL = narrow ? 6.0 : 96.0;
            var padR = narrow
                ? Math.Clamp(paddedEst.Max(e => MeasureText(e, 12.5, FontWeight.SemiBold, p.Ink).Width) + 16.0, 50.0, 84.0)
                : 60.0;
            const double padT = 24;
            const double padB = 24;
            var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, w - padL - padR), Math.Max(20, Bounds.Height - padT - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / span) * plot.Width;

            DrawRowAxisTicks(context, plot, xMin, xMax, xStep, fmt, p);

            var bx = MapX(baseline);
            var chipText = $"{baselineLbl} · {DashboardFormat.FormatNumber(baseline, fmt, axis: true)}";
            var bFt = MeasureText(chipText, 10.5, FontWeight.Medium, p.AccentInk);
            var chipW = bFt.Width + 12;
            var chipH = bFt.Height + 5;
            var chipX = Math.Clamp(bx - chipW / 2, plot.Left, Math.Max(plot.Left, plot.Right - chipW));
            context.DrawRectangle(OpenUITheme.Brush(p.Accent), null, new global::Avalonia.Rect(chipX, 1, chipW, chipH), 4, 4);
            context.DrawText(bFt, new Point(chipX + 6, 3));
            context.DrawLine(new Pen(OpenUITheme.Brush(p.InkMuted), 1.1, new DashStyle([1.5, 2.5], 0)), new Point(bx, chipH + 3), new Point(bx, plot.Bottom));

            var rowH = plot.Height / count;
            var guidePen = new Pen(OpenUITheme.Brush(p.Border), 1);
            for (var i = 0; i < count; i++)
            {
                var rowTop = plot.Top + i * rowH;
                var cy = narrow ? rowTop + 34.0 : rowTop + rowH / 2;
                if (_hoverIdx == i)
                    context.DrawRectangle(OpenUITheme.Brush(Color.FromArgb(8, p.Ink.R, p.Ink.G, p.Ink.B)), null, new global::Avalonia.Rect(0, rowTop, w, rowH), 6, 6);

                context.DrawLine(guidePen, new Point(plot.Left, cy), new Point(plot.Right, cy));

                var lblFt = MeasureText(labels[i], 12.5, FontWeight.Normal, p.InkSecondary);
                context.DrawText(lblFt, new Point(4, narrow ? rowTop + 3.0 : cy - lblFt.Height / 2));

                var clearsBaseline = lows[i] > baseline || highs[i] < baseline;
                var markCol = !clearsBaseline
                    ? p.MutedMark
                    : (goodWhen == "neutral" ? p.Series[0] : ((lows[i] > baseline) == (goodWhen != "down") ? p.GoodMark : p.BadMark));
                _hits.Add((new global::Avalonia.Rect(0, rowTop, w, rowH), i, markCol));

                var xLo = MapX(lows[i]);
                var xHi = MapX(highs[i]);
                var xEst = MapX(estimates[i]);
                context.DrawLine(new Pen(OpenUITheme.Brush(markCol), 2), new Point(xLo, cy), new Point(xHi, cy));
                context.DrawLine(new Pen(OpenUITheme.Brush(markCol), 1.6), new Point(xLo, cy - 4.5), new Point(xLo, cy + 4.5));
                context.DrawLine(new Pen(OpenUITheme.Brush(markCol), 1.6), new Point(xHi, cy - 4.5), new Point(xHi, cy + 4.5));
                context.DrawEllipse(OpenUITheme.Brush(markCol), new Pen(OpenUITheme.Brush(p.Surface), 1.5), new Point(xEst, cy), 4.5, 4.5);

                var eFt = MeasureText(paddedEst[i], 12.5, FontWeight.SemiBold, p.Ink);
                context.DrawText(eFt, new Point(w - eFt.Width - 4, cy - eFt.Height / 2));
            }
        }
    }

    internal sealed record RankedListEntry(string Label, double Value, double? Previous = null, Color? BarColor = null);

    internal static Button CreateSortToggleButton(bool desc, DashboardPalette p, Action onClick)
    {
        var sortTip = desc ? "Highest first. Switch to lowest first" : "Lowest first. Switch to highest first";
        var sortBtn = OpenUIControlChrome.CreateStyledButton(
            new SortArrowIcon(p.Ink, desc),
            normalBg: p.Surface,
            hoverBg: p.Surface,
            pressedBg: p.NeutralSoft,
            fg: p.Ink,
            border: p.Border,
            cornerRadius: new CornerRadius(8),
            borderThickness: new Thickness(1),
            padding: new Thickness(0),
            minHeight: 24);
        sortBtn.Width = 24;
        sortBtn.Height = 24;
        var hoverBorderStyle = new Style(x => x.OfType<Button>().Class(":pointerover"));
        hoverBorderStyle.Setters.Add(new Setter(
            TemplatedControl.BorderBrushProperty,
            OpenUITheme.Brush(Color.FromArgb(46, p.Ink.R, p.Ink.G, p.Ink.B))));
        sortBtn.Styles.Add(hoverBorderStyle);
        global::Avalonia.Automation.AutomationProperties.SetName(sortBtn, sortTip);
        ToolTip.SetTip(sortBtn, sortTip);
        sortBtn.Click += (_, _) => onClick();
        return sortBtn;
    }

    // ── Leaderboard ──

    private static Control BuildLeaderboard(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var previous = DashboardHelpers.ToNullableNumbers(el.GetProp("previous"));
        var rawCount = Math.Min(labels.Count, values.Count);
        var items = new List<RankedEntry>(rawCount);
        for (var i = 0; i < rawCount; i++)
            items.Add(new RankedEntry(labels[i], values[i], i < previous.Count ? previous[i] : null));

        return new Controls.LeaderboardChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            GoodWhen = (el.GetString("goodWhen") ?? "up").ToLowerInvariant(),
            Limit = el.GetProp("limit") is OpenUINumber ln ? Math.Max(1, (int)ln.Value) : null,
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderLeaderboardCore(
        List<RankedListEntry> rawItems,
        OpenUIValue fmt,
        string goodWhen,
        int? limit,
        bool initialDesc,
        DashboardPalette p)
    {
        var items = rawItems.OrderByDescending(x => x.Value).Take(limit ?? rawItems.Count).ToList();
        var desc = initialDesc;
        var container = new StackPanel { Spacing = 10 };

        void Rebuild()
        {
            container.Children.Clear();
            var ordered = desc ? items : Enumerable.Reverse(items).ToList();

            var hdrDock = new DockPanel { LastChildFill = false };
            var sortBtn = CreateSortToggleButton(desc, p, () => { desc = !desc; Rebuild(); });
            DockPanel.SetDock(sortBtn, Dock.Right);
            hdrDock.Children.Add(sortBtn);
            container.Children.Add(hdrDock);

            var plot = new LeaderboardPlotControl(ordered, fmt, goodWhen, p);
            container.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));
        }

        Rebuild();
        return container;
    }

    internal sealed class LeaderboardPlotControl : Control
    {
        private readonly IReadOnlyList<RankedListEntry> _items;
        private readonly OpenUIValue _fmt;
        private readonly string _goodWhen;
        private readonly DashboardPalette _p;
        private readonly double _scaleMaxVal;
        private readonly Action<string?>? _onHoverLabel;
        private readonly Func<RankedListEntry, string?, (string Title, List<(string Name, string Value, Color Dot)> Rows)>? _customTooltip;
        private readonly List<(global::Avalonia.Rect HitRect, int Idx, string? DeltaText)> _hits = [];
        private readonly double[] _scales;
        private int _hoverIdx = -1;
        private string? _linkedLabel;
        private global::Avalonia.Threading.DispatcherTimer? _animTimer;
        private DateTime _lastTickUtc;

        public LeaderboardPlotControl(
            IReadOnlyList<RankedListEntry> items,
            OpenUIValue fmt,
            string goodWhen,
            DashboardPalette p,
            double? maxValOverride = null,
            Action<string?>? onHoverLabel = null,
            Func<RankedListEntry, string?, (string Title, List<(string Name, string Value, Color Dot)> Rows)>? customTooltip = null)
        {
            _items = items;
            _fmt = fmt;
            _goodWhen = goodWhen;
            _p = p;
            _onHoverLabel = onHoverLabel;
            _customTooltip = customTooltip;
            _scales = new double[items.Count];
            Array.Fill(_scales, 1.0);
            _scaleMaxVal = Math.Max(1e-6, maxValOverride ?? items.Select(x => Math.Abs(x.Value)).DefaultIfEmpty(1).Max());
            DetachedFromVisualTree += (_, _) => _animTimer?.Stop();
        }

        public void SetLinkedLabel(string? label)
        {
            if (string.Equals(_linkedLabel, label, StringComparison.Ordinal)) return;
            _linkedLabel = label;
            EnsureAnimating();
        }

        private void EnsureAnimating()
        {
            _lastTickUtc = DateTime.UtcNow;
            if (_animTimer is null)
            {
                _animTimer = new global::Avalonia.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(16), global::Avalonia.Threading.DispatcherPriority.Render, (_, _) =>
                {
                    var now = DateTime.UtcNow;
                    var dt = Math.Clamp((now - _lastTickUtc).TotalSeconds, 0.008, 0.05);
                    _lastTickUtc = now;
                    var factor = Math.Min(1.0, dt * 18.0); // ~150ms ease-out
                    var anyMoving = false;
                    for (var i = 0; i < _scales.Length; i++)
                    {
                        var isActive = i == _hoverIdx || (_linkedLabel is not null && string.Equals(_linkedLabel, _items[i].Label, StringComparison.Ordinal));
                        var target = isActive ? 1.5 : 1.0;
                        var diff = target - _scales[i];
                        if (Math.Abs(diff) < 0.005)
                        {
                            _scales[i] = target;
                        }
                        else
                        {
                            _scales[i] += diff * factor;
                            anyMoving = true;
                        }
                    }
                    InvalidateVisual();
                    if (!anyMoving) _animTimer?.Stop();
                });
            }
            if (!_animTimer.IsEnabled) _animTimer.Start();
        }

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 420 : availableSize.Width, Math.Max(48, _items.Count * 46));

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (r, idx, dTxt) in _hits)
            {
                if (!r.Contains(pos)) continue;
                if (_hoverIdx != idx)
                {
                    _hoverIdx = idx;
                    EnsureAnimating();
                    _onHoverLabel?.Invoke(_items[idx].Label);
                }
                var item = _items[idx];
                if (_customTooltip is not null)
                    return _customTooltip(item, dTxt);
                var col = item.BarColor ?? _p.Series[0];
                var rows = new List<(string, string, Color)>();
                var valStr = DashboardFormat.FormatNumber(item.Value, _fmt);
                if (item.Previous is double pv)
                {
                    var nowStr = string.IsNullOrEmpty(dTxt) ? valStr : $"{dTxt}  {valStr}";
                    rows.Add(("Now", nowStr, col));
                    rows.Add(("Previous", DashboardFormat.FormatNumber(pv, _fmt), _p.MutedMark));
                }
                else
                {
                    rows.Add(("Value", valStr, col));
                }
                return (item.Label, rows);
            }
            if (_hoverIdx != -1)
            {
                _hoverIdx = -1;
                EnsureAnimating();
                _onHoverLabel?.Invoke(null);
            }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _hits.Clear();
            var w = Bounds.Width;
            if (w < 60 || _items.Count == 0) return;

            var paddedVals = DashboardFormat.PadColumnDecimals(
                _items.Select(x => DashboardFormat.FormatNumber(x.Value, _fmt)).ToList());
            var rawDeltas = _items.Select(x => x.Previous is double pv ? DashboardFormat.ComputeDelta(x.Value, pv, _fmt) : null).ToList();
            var paddedDeltaTexts = DashboardFormat.PadColumnDecimals(
                rawDeltas.Select(d => d?.Text ?? string.Empty).ToList());

            const double rowH = 46.0;
            var trackBg = Color.FromArgb(23, _p.Ink.R, _p.Ink.G, _p.Ink.B);

            for (var i = 0; i < _items.Count; i++)
            {
                var y = i * rowH;
                var hitRect = new global::Avalonia.Rect(0, y, w, rowH);

                var dInfo = rawDeltas[i];
                var dText = dInfo is not null ? paddedDeltaTexts[i] : null;
                _hits.Add((hitRect, i, dText));

                var valFt = MeasureText(paddedVals[i], 13, FontWeight.SemiBold, _p.Ink);
                var valX = w - valFt.Width - 6;
                var valY = y + 6;
                context.DrawText(valFt, new Point(valX, valY));

                var rightUsed = valFt.Width + 14;
                if (dInfo is not null && !string.IsNullOrEmpty(dText))
                {
                    var dFt = MeasureText(dText, 12, FontWeight.Medium, _p.DeltaColor(dInfo.Value.Direction, _goodWhen));
                    var dx = Math.Max(6, valX - dFt.Width - 8);
                    context.DrawText(dFt, new Point(dx, valY + 1));
                    rightUsed += dFt.Width + 8;
                }

                var nameMaxW = Math.Max(40, w - rightUsed - 12);
                var nameFt = MeasureText(_items[i].Label, 13, FontWeight.Medium, _p.Ink);
                nameFt.MaxTextWidth = nameMaxW;
                nameFt.MaxLineCount = 1;
                nameFt.Trimming = TextTrimming.CharacterEllipsis;
                context.DrawText(nameFt, new Point(6, valY));

                var scale = i < _scales.Length ? _scales[i] : 1.0;
                var trackH = 4.0 * scale;
                var trackCenterY = y + 31.0;
                var trackTop = trackCenterY - trackH / 2.0;
                var trackW = Math.Max(20, w - 12);
                context.DrawRectangle(OpenUITheme.Brush(trackBg), null, new global::Avalonia.Rect(6, trackTop, trackW, trackH), trackH / 2, trackH / 2);

                var barColor = _items[i].BarColor ?? _p.Series[0];
                var ratio = Math.Clamp(Math.Abs(_items[i].Value) / _scaleMaxVal, 0, 1);
                var fillW = Math.Max(trackH, trackW * ratio);
                var fillRect = new global::Avalonia.Rect(6, trackTop, fillW, trackH);
                context.DrawRectangle(OpenUITheme.Brush(barColor), null, fillRect, trackH / 2, trackH / 2);
                context.DrawRectangle(GetTiledTextureBrush(Colors.White, 0, 42), null, fillRect, trackH / 2, trackH / 2);
            }
        }
    }

    private sealed class SortArrowIcon(Color ink, bool desc) : Control
    {
        protected override Size MeasureOverride(Size availableSize) => new(14, 14);

        public override void Render(DrawingContext context)
        {
            var s = Math.Min(Bounds.Width, Bounds.Height) / 24.0;
            if (s <= 0) return;
            double MapY(double y) => (desc ? y : 24.0 - y) * s;
            var g = new StreamGeometry();
            using (var gc = g.Open())
            {
                gc.BeginFigure(new Point(12 * s, MapY(5)), false);
                gc.LineTo(new Point(12 * s, MapY(19)));
                gc.EndFigure(false);
                gc.BeginFigure(new Point(7 * s, MapY(14)), false);
                gc.LineTo(new Point(12 * s, MapY(19)));
                gc.LineTo(new Point(17 * s, MapY(14)));
                gc.EndFigure(false);
            }
            var pen = new Pen(OpenUITheme.Brush(ink), 1.75 * s, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
            context.DrawGeometry(null, pen, g);
        }
    }
}
