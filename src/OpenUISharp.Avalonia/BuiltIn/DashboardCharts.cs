using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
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
        foreach (var item in arr.Items.OfType<OpenUIElement>())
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
        return arr.Items.OfType<OpenUIElement>()
            .Select(r => new ReferenceSpec(r.GetString("label") ?? "", r.GetNumber("value"), (r.GetString("axis") ?? "y").ToLowerInvariant()))
            .ToList();
    }

    private static List<MarkerSpec> ParseMarkers(OpenUIValue? raw)
    {
        if (raw is not OpenUIArray arr) return [];
        return arr.Items.OfType<OpenUIElement>()
            .Select(m => new MarkerSpec(m.GetString("label") ?? "", m.GetString("at") ?? ""))
            .ToList();
    }

    internal static FormattedText MeasureText(string text, double size, FontWeight weight, Color color) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Inter", FontStyle.Normal, weight), size, OpenUITheme.Brush(color));

    internal static (double Min, double Max, double Step) ComputeNiceScale(double minVal, double maxVal, int targetTicks = 4)
    {
        if (Math.Abs(maxVal - minVal) < 1e-9)
        {
            var pad = Math.Abs(maxVal) < 1e-6 ? 1.0 : Math.Abs(maxVal) * 0.2;
            return (Math.Min(0, minVal - pad), maxVal + pad, pad);
        }

        var span = maxVal - minVal;
        var rough = span / Math.Max(2, targetTicks);
        var pow10 = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var norm = rough / pow10;
        var niceNorm = norm <= 1 ? 1 : norm <= 2 ? 2 : norm <= 2.5 ? 2.5 : norm <= 5 ? 5 : 10;
        var step = niceNorm * pow10;
        var min = Math.Floor(minVal / step) * step;
        var max = Math.Ceiling(maxVal / step) * step;
        return (min, max, step);
    }

    internal enum DashboardLegendKind { Swatch, Dashed, Dotted }

    internal static WrapPanel BuildLegendRow(IEnumerable<(string Label, Color Color, bool Dashed)> items, DashboardPalette p) =>
        BuildLegendRow(items.Select(x => (x.Label, x.Color, x.Dashed ? DashboardLegendKind.Dashed : DashboardLegendKind.Swatch)), p);

    internal static WrapPanel BuildLegendRow(IEnumerable<(string Label, Color Color, DashboardLegendKind Kind)> items, DashboardPalette p)
    {
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        foreach (var (lbl, col, kind) in items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 14, 4), VerticalAlignment = VerticalAlignment.Center };
            Control glyph = kind switch
            {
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

    internal static Grid WithFloatingTooltip(Control chartCanvas, Func<Point, (string Title, List<(string Name, string Value, Color Dot)> Rows)?> hitTest, DashboardPalette p)
    {
        var grid = new Grid();
        grid.Children.Add(chartCanvas);

        var overlay = new Canvas { IsHitTestVisible = false };
        var tipCard = new Border
        {
            IsVisible = false,
            Background = OpenUITheme.Brush(p.Surface),
            BorderBrush = OpenUITheme.Brush(p.BorderStrong),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 7),
            BoxShadow = new BoxShadows(new BoxShadow { OffsetX = 0, OffsetY = 4, Blur = 14, Color = Color.Parse(p.IsDark ? "#55000000" : "#1C000000") })
        };
        var tipContent = new StackPanel { Spacing = 3 };
        tipCard.Child = tipContent;
        overlay.Children.Add(tipCard);
        grid.Children.Add(overlay);

        string? lastTipKey = null;
        chartCanvas.PointerMoved += (_, e) =>
        {
            var pos = e.GetPosition(chartCanvas);
            var hit = hitTest(pos);
            if (hit is null)
            {
                if (tipCard.IsVisible) tipCard.IsVisible = false;
                lastTipKey = null;
                return;
            }

            var tipKey = hit.Value.Title + "|" + string.Join(";", hit.Value.Rows.Select(r => $"{r.Name}:{r.Value}"));
            if (!string.Equals(tipKey, lastTipKey, StringComparison.Ordinal))
            {
                lastTipKey = tipKey;
                tipContent.Children.Clear();
                tipContent.Children.Add(new TextBlock { Text = hit.Value.Title, FontSize = 11.5, FontWeight = FontWeight.SemiBold, Foreground = OpenUITheme.Brush(p.Ink) });
                foreach (var (name, value, dot) in hit.Value.Rows)
                {
                    var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                    r.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(999), Background = OpenUITheme.Brush(dot), VerticalAlignment = VerticalAlignment.Center });
                    r.Children.Add(new TextBlock { Text = name, FontSize = 11.5, Foreground = OpenUITheme.Brush(p.InkSecondary) });
                    r.Children.Add(new TextBlock { Text = value, FontSize = 11.5, FontWeight = FontWeight.SemiBold, Foreground = OpenUITheme.Brush(p.Ink) });
                    tipContent.Children.Add(r);
                }
                tipCard.IsVisible = true;
                tipCard.Measure(new Size(260, 200));
            }
            else if (!tipCard.IsVisible)
            {
                tipCard.IsVisible = true;
            }

            var tx = Math.Clamp(pos.X + 12, 4, Math.Max(4, chartCanvas.Bounds.Width - tipCard.DesiredSize.Width - 6));
            var ty = Math.Clamp(pos.Y - tipCard.DesiredSize.Height / 2, 4, Math.Max(4, chartCanvas.Bounds.Height - tipCard.DesiredSize.Height - 4));
            Canvas.SetLeft(tipCard, tx);
            Canvas.SetTop(tipCard, ty);
        };
        chartCanvas.PointerExited += (_, _) =>
        {
            tipCard.IsVisible = false;
            lastTipKey = null;
            hitTest(new Point(-1000, -1000));
        };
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

    private static Control BuildTimeSeries(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var series = ParseSeriesList(el.GetProp("series"));
        var type = (el.GetString("type") ?? "line").ToLowerInvariant();
        var fmt = el.GetProp("format");
        var references = ParseReferences(el.GetProp("references"));
        var markers = ParseMarkers(el.GetProp("markers"));
        var curve = (el.GetString("curve") ?? "smooth").ToLowerInvariant();
        var forecastFrom = el.GetString("forecastFrom");
        var showPrev = DashboardHelpers.IsCompareEnabled(ctx);
        var prevLabel = DashboardHelpers.CompareLabel(ctx);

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
            for (var yv = yMin; yv <= yMax + yStep * 0.01; yv += yStep)
            {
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
                context.DrawText(ft, new Point(Math.Clamp(px - ft.Width / 2, _plotRect.Left, _plotRect.Right - ft.Width), _plotRect.Bottom + 6));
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
                var mRect = new global::Avalonia.Rect(Math.Clamp(px - (mFt.Width + 12) / 2, _plotRect.Left, _plotRect.Right - mFt.Width - 12), 2, mFt.Width + 12, mFt.Height + 6);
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
                    DrawPathSeries(context, ser.Previous, MapX, MapY, p.MutedMark, area: false, dashed: true, curve, _plotRect.Bottom);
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
                    DrawPathSeries(context, actual, MapX, MapY, col, area: mark == "area", dashed: false, curve, _plotRect.Bottom);
                    DrawPathSeries(context, forecast, MapX, MapY, col, area: false, dashed: true, curve, _plotRect.Bottom);
                }
                else
                {
                    DrawPathSeries(context, ser.Values, MapX, MapY, col, area: mark == "area", dashed: false, curve, _plotRect.Bottom);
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

        private static void DrawPathSeries(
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
    }

    // ── SmallMultiples ──

    private static Control BuildSmallMultiples(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var series = ParseSeriesList(el.GetProp("series"));
        var fmt = el.GetProp("format");
        var cols = Math.Max(1, (int)el.GetNumber("columns", Math.Min(3, Math.Max(1, series.Count))));

        var grid = new Grid();
        for (var c = 0; c < cols; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        var rows = Math.Max(1, (int)Math.Ceiling(Math.Max(1, series.Count) / (double)cols));
        for (var r = 0; r < rows; r++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var i = 0; i < series.Count; i++)
        {
            var ser = series[i];
            var col = p.SeriesAt(i);
            var latest = ser.Values.LastOrDefault(v => v.HasValue);

            var tile = new Border
            {
                Background = OpenUITheme.Brush(p.SurfaceSubtle),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8),
                Margin = new Thickness(i % cols == 0 ? 0 : 4, i / cols == 0 ? 0 : 4, i % cols == cols - 1 ? 0 : 4, 4),
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        new DockPanel
                        {
                            LastChildFill = false,
                            Children =
                            {
                                new TextBlock { Text = ser.Name, FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.InkSecondary) },
                                new TextBlock { Text = latest.HasValue ? DashboardFormat.FormatNumber(latest.Value, fmt) : "—", FontSize = 12.5, FontWeight = FontWeight.Bold, Foreground = OpenUITheme.Brush(p.Ink), [DockPanel.DockProperty] = Dock.Right }
                            }
                        },
                        new DashboardSparklineControl(ser.Values, [], col, p.MutedMark) { Height = 42 }
                    }
                }
            };
            Grid.SetRow(tile, i / cols);
            Grid.SetColumn(tile, i % cols);
            grid.Children.Add(tile);
        }
        return grid;
    }

    // ── StatusTimeline ──

    private static Control BuildStatusTimeline(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var periods = DashboardHelpers.ToStrings(el.GetProp("periods"));
        var rawStates = el.GetProp("states") is OpenUIArray arr
            ? arr.Items.Select(x => x is OpenUINull ? null : x.ToDisplayString()).ToList()
            : new List<string?>();

        var (rows, cols, grid) = DashboardHelpers.ToGrid(labels, periods, rawStates);
        var stack = new StackPanel { Spacing = 10 };

        for (var r = 0; r < rows.Count; r++)
        {
            var goodCnt = 0;
            var totalCnt = 0;
            var pills = new Grid { Height = 18 };
            for (var c = 0; c < cols.Count; c++)
                pills.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            for (var c = 0; c < cols.Count; c++)
            {
                var st = grid[r, c];
                if (st is not null) totalCnt++;
                if (string.Equals(st, "good", StringComparison.OrdinalIgnoreCase)) goodCnt++;
                var cell = new Border
                {
                    Background = OpenUITheme.Brush(p.ToneMarkColor(st)),
                    CornerRadius = new CornerRadius(3),
                    Margin = new Thickness(c == 0 ? 0 : 1.5, 0, c == cols.Count - 1 ? 0 : 1.5, 0)
                };
                ToolTip.SetTip(cell, $"{rows[r]} · {cols[c]}: {st ?? "no data"}");
                Grid.SetColumn(cell, c);
                pills.Children.Add(cell);
            }

            var pct = totalCnt > 0 ? $"{(goodCnt * 100.0 / totalCnt):0.0}%" : "—";
            var itemCol = new StackPanel { Spacing = 4 };
            var hdr = new DockPanel { LastChildFill = false };
            hdr.Children.Add(new TextBlock { Text = rows[r], FontSize = 12.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink) });
            hdr.Children.Add(new TextBlock { Text = pct, FontSize = 12, Foreground = OpenUITheme.Brush(p.Good), [DockPanel.DockProperty] = Dock.Right });
            itemCol.Children.Add(hdr);
            itemCol.Children.Add(pills);
            stack.Children.Add(itemCol);
        }

        if (cols.Count > 0)
        {
            var axis = new DockPanel { LastChildFill = false };
            axis.Children.Add(new TextBlock { Text = cols[0], FontSize = 11, Foreground = OpenUITheme.Brush(p.InkMuted) });
            axis.Children.Add(new TextBlock { Text = cols[^1], FontSize = 11, Foreground = OpenUITheme.Brush(p.InkMuted), [DockPanel.DockProperty] = Dock.Right });
            stack.Children.Add(axis);
        }

        stack.Children.Add(BuildLegendRow([("Up", p.GoodMark, false), ("Degraded", p.WarningMark, false), ("Down", p.BadMark, false)], p));
        return stack;
    }

    // ── Bars ──

    private static Control BuildBars(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var series = ParseSeriesList(el.GetProp("series"));
        var fmt = el.GetProp("format");
        var isHoriz = string.Equals(el.GetString("orientation"), "horizontal", StringComparison.OrdinalIgnoreCase);
        var stacked = el.GetBool("stacked");
        var showPrev = DashboardHelpers.IsCompareEnabled(ctx);

        var plot = new BarsPlotControl(labels, series, fmt, isHoriz, stacked, showPrev, p);
        var stack = new StackPanel { Spacing = 8 };
        if (series.Count > 1 || showPrev)
        {
            var leg = series.Select((s, i) => (s.Name, p.SeriesAt(i), false)).ToList();
            if (showPrev && series.Any(s => s.Previous.Count > 0)) leg.Add((DashboardHelpers.CompareLabel(ctx), p.MutedMark, true));
            stack.Children.Add(BuildLegendRow(leg, p));
        }
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));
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

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 420 : availableSize.Width,
                isHoriz ? Math.Max(160, labels.Count * 38 + 28) : 220);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (rect, idx) in _hits)
            {
                if (!rect.Contains(pos)) continue;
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
            return null;
        }

        public override void Render(DrawingContext context)
        {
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
                const double padL = 96;
                const double padR = 54;
                const double padT = 8;
                const double padB = 22;
                var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, w - padL - padR), Math.Max(20, h - padT - padB));
                var rowH = plot.Height / labels.Count;

                for (var v = 0.0; v <= yMax + yStep * 0.01; v += yStep)
                {
                    var px = plot.Left + (v / yMax) * plot.Width;
                    context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(px, plot.Top), new Point(px, plot.Bottom));
                    var ft = MeasureText(DashboardFormat.FormatNumber(v, fmt, axis: true), 10.5, FontWeight.Normal, p.InkMuted);
                    context.DrawText(ft, new Point(px - ft.Width / 2, plot.Bottom + 4));
                }

                for (var i = 0; i < labels.Count; i++)
                {
                    var ry = plot.Top + i * rowH;
                    _hits.Add((new global::Avalonia.Rect(0, ry, w, rowH), i));

                    var lblFt = MeasureText(labels[i], 12, FontWeight.Normal, p.Ink);
                    context.DrawText(lblFt, new Point(Math.Max(0, padL - lblFt.Width - 10), ry + (rowH - lblFt.Height) / 2));

                    var barH = Math.Min(18, rowH * 0.56);
                    var by = ry + (rowH - barH) / 2;
                    if (stacked)
                    {
                        var cursor = plot.Left;
                        for (var s = 0; s < series.Count; s++)
                        {
                            var val = i < series[s].Values.Count ? (series[s].Values[i] ?? 0) : 0;
                            var bw = (val / yMax) * plot.Width;
                            if (bw > 0.5)
                            {
                                context.DrawRectangle(OpenUITheme.Brush(p.SeriesAt(s)), null, new global::Avalonia.Rect(cursor, by, bw, barH), 3, 3);
                                cursor += bw;
                            }
                        }
                    }
                    else
                    {
                        var val = i < series[0].Values.Count ? (series[0].Values[i] ?? 0) : 0;
                        var bw = (val / yMax) * plot.Width;
                        if (showPrev && i < series[0].Previous.Count && series[0].Previous[i] is double pv)
                        {
                            var pw = (pv / yMax) * plot.Width;
                            context.DrawRectangle(OpenUITheme.Brush(p.SurfaceSubtle), new Pen(OpenUITheme.Brush(p.MutedMark), 1, DashStyle.Dash), new global::Avalonia.Rect(plot.Left, by + 2, pw, barH), 3, 3);
                        }
                        context.DrawRectangle(OpenUITheme.Brush(p.SeriesAt(0)), null, new global::Avalonia.Rect(plot.Left, by, Math.Max(2, bw), barH), 4, 4);
                        var vFt = MeasureText(DashboardFormat.FormatNumber(val, fmt), 11.5, FontWeight.Medium, p.Ink);
                        context.DrawText(vFt, new Point(plot.Left + bw + 6, ry + (rowH - vFt.Height) / 2));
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

    private static Control BuildDistribution(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var mins = DashboardHelpers.ToNumbers(el.GetProp("mins"));
        var q1s = DashboardHelpers.ToNumbers(el.GetProp("q1s"));
        var medians = DashboardHelpers.ToNumbers(el.GetProp("medians"));
        var q3s = DashboardHelpers.ToNumbers(el.GetProp("q3s"));
        var maxes = DashboardHelpers.ToNumbers(el.GetProp("maxes"));
        var fmt = el.GetProp("format");

        var plot = new DistributionPlotControl(labels, mins, q1s, medians, q3s, maxes, fmt, p);
        return WithFloatingTooltip(plot, pos => plot.HitTest(pos), p);
    }

    private sealed class DistributionPlotControl(
        List<string> labels, List<double> mins, List<double> q1s, List<double> medians, List<double> q3s, List<double> maxes,
        OpenUIValue fmt, DashboardPalette p) : Control
    {
        private readonly List<(global::Avalonia.Rect HitRect, int Idx)> _hits = [];

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 340 : availableSize.Width, Math.Max(160, labels.Count * 38 + 26));

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (r, idx) in _hits)
            {
                if (!r.Contains(pos)) continue;
                return (labels[idx],
                [
                    ("Max", DashboardFormat.FormatNumber(maxes[idx], fmt), p.InkMuted),
                    ("Q3", DashboardFormat.FormatNumber(q3s[idx], fmt), p.Series[0]),
                    ("Median", DashboardFormat.FormatNumber(medians[idx], fmt), p.Ink),
                    ("Q1", DashboardFormat.FormatNumber(q1s[idx], fmt), p.Series[0]),
                    ("Min", DashboardFormat.FormatNumber(mins[idx], fmt), p.InkMuted)
                ]);
            }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            _hits.Clear();
            var w = Bounds.Width;
            var h = Bounds.Height;
            var count = new[] { labels.Count, mins.Count, q1s.Count, medians.Count, q3s.Count, maxes.Count }.Min();
            if (count == 0 || w < 80) return;

            var (xMin, xMax, xStep) = ComputeNiceScale(mins.Take(count).Min(), maxes.Take(count).Max(), 4);
            var span = Math.Max(1e-6, xMax - xMin);
            const double padL = 78;
            const double padR = 16;
            const double padB = 22;
            var plot = new global::Avalonia.Rect(padL, 8, Math.Max(20, w - padL - padR), Math.Max(20, h - 8 - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / span) * plot.Width;

            for (var xv = xMin; xv <= xMax + xStep * 0.01; xv += xStep)
            {
                var px = MapX(xv);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(px, plot.Top), new Point(px, plot.Bottom));
                var ft = MeasureText(DashboardFormat.FormatNumber(xv, fmt, axis: true), 10.5, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(px - ft.Width / 2, plot.Bottom + 4));
            }

            var rowH = plot.Height / count;
            var boxFill = Color.FromArgb(46, p.Series[0].R, p.Series[0].G, p.Series[0].B);
            for (var i = 0; i < count; i++)
            {
                var cy = plot.Top + i * rowH + rowH / 2;
                _hits.Add((new global::Avalonia.Rect(0, plot.Top + i * rowH, w, rowH), i));

                var lblFt = MeasureText(labels[i], 12, FontWeight.Normal, p.Ink);
                context.DrawText(lblFt, new Point(Math.Max(0, padL - lblFt.Width - 10), cy - lblFt.Height / 2));

                var x0 = MapX(mins[i]);
                var x1 = MapX(q1s[i]);
                var xm = MapX(medians[i]);
                var x3 = MapX(q3s[i]);
                var x4 = MapX(maxes[i]);

                context.DrawLine(new Pen(OpenUITheme.Brush(p.InkMuted), 1.5), new Point(x0, cy), new Point(x4, cy));
                context.DrawLine(new Pen(OpenUITheme.Brush(p.InkMuted), 1.5), new Point(x0, cy - 5), new Point(x0, cy + 5));
                context.DrawLine(new Pen(OpenUITheme.Brush(p.InkMuted), 1.5), new Point(x4, cy - 5), new Point(x4, cy + 5));
                context.DrawRectangle(OpenUITheme.Brush(boxFill), new Pen(OpenUITheme.Brush(p.Series[0]), 1.5), new global::Avalonia.Rect(x1, cy - 8, Math.Max(2, x3 - x1), 16), 3, 3);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.Ink), 2.5), new Point(xm, cy - 8), new Point(xm, cy + 8));
            }
        }
    }

    // ── Dumbbell ──

    private static Control BuildDumbbell(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var before = DashboardHelpers.ToNumbers(el.GetProp("before"));
        var after = DashboardHelpers.ToNumbers(el.GetProp("after"));
        var fmt = el.GetProp("format");
        var bLabel = el.GetString("beforeLabel") ?? "Before";
        var aLabel = el.GetString("afterLabel") ?? "After";
        var goodWhen = el.GetString("goodWhen");

        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(BuildLegendRow([(bLabel, p.MutedMark, false), (aLabel, p.Series[0], false)], p));
        stack.Children.Add(new DumbbellPlotControl(labels, before, after, fmt, goodWhen, p));
        return stack;
    }

    private sealed class DumbbellPlotControl(
        List<string> labels, List<double> before, List<double> after,
        OpenUIValue fmt, string? goodWhen, DashboardPalette p) : Control
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            var count = Math.Min(labels.Count, Math.Min(before.Count, after.Count));
            return new(double.IsInfinity(availableSize.Width) ? 340 : availableSize.Width, Math.Max(140, count * 36 + 24));
        }

        public override void Render(DrawingContext context)
        {
            var count = Math.Min(labels.Count, Math.Min(before.Count, after.Count));
            if (count == 0 || Bounds.Width < 100) return;

            var (xMin, xMax, xStep) = ComputeNiceScale(before.Take(count).Concat(after.Take(count)).Min(), before.Take(count).Concat(after.Take(count)).Max(), 4);
            var span = Math.Max(1e-6, xMax - xMin);
            const double padL = 82;
            const double padR = 58;
            const double padB = 22;
            var plot = new global::Avalonia.Rect(padL, 8, Math.Max(20, Bounds.Width - padL - padR), Math.Max(20, Bounds.Height - 8 - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / span) * plot.Width;

            for (var xv = xMin; xv <= xMax + xStep * 0.01; xv += xStep)
            {
                var px = MapX(xv);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(px, plot.Top), new Point(px, plot.Bottom));
                var ft = MeasureText(DashboardFormat.FormatNumber(xv, fmt, axis: true), 10.5, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(px - ft.Width / 2, plot.Bottom + 4));
            }

            var rowH = plot.Height / count;
            for (var i = 0; i < count; i++)
            {
                var cy = plot.Top + i * rowH + rowH / 2;
                var lblFt = MeasureText(labels[i], 12, FontWeight.Normal, p.Ink);
                context.DrawText(lblFt, new Point(Math.Max(0, padL - lblFt.Width - 10), cy - lblFt.Height / 2));

                var x1 = MapX(before[i]);
                var x2 = MapX(after[i]);
                var delta = DashboardFormat.ComputeDelta(after[i], before[i], fmt);
                var dotCol = delta is not null ? p.DeltaColor(delta.Value.Direction, goodWhen) : p.Series[0];

                context.DrawLine(new Pen(OpenUITheme.Brush(p.BorderStrong), 2.5), new Point(x1, cy), new Point(x2, cy));
                context.DrawEllipse(OpenUITheme.Brush(p.MutedMark), new Pen(OpenUITheme.Brush(p.Surface), 1.5), new Point(x1, cy), 4.5, 4.5);
                context.DrawEllipse(OpenUITheme.Brush(dotCol), new Pen(OpenUITheme.Brush(p.Surface), 1.5), new Point(x2, cy), 5.5, 5.5);

                if (delta is not null)
                {
                    var dFt = MeasureText(delta.Value.Text, 11.5, FontWeight.SemiBold, dotCol);
                    context.DrawText(dFt, new Point(plot.Right + 8, cy - dFt.Height / 2));
                }
            }
        }
    }

    // ── Intervals ──

    private static Control BuildIntervals(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var estimates = DashboardHelpers.ToNumbers(el.GetProp("estimates"));
        var lows = DashboardHelpers.ToNumbers(el.GetProp("lows"));
        var highs = DashboardHelpers.ToNumbers(el.GetProp("highs"));
        var fmt = el.GetProp("format");
        var hasBaseline = el.GetProp("baseline") is OpenUINumber;
        var baseline = el.GetNumber("baseline", 0);
        var baselineLbl = el.GetString("baselineLabel") ?? "Baseline";
        var goodWhen = el.GetString("goodWhen");

        return new IntervalsPlotControl(labels, estimates, lows, highs, fmt, hasBaseline ? baseline : null, baselineLbl, goodWhen, p);
    }

    private sealed class IntervalsPlotControl(
        List<string> labels, List<double> estimates, List<double> lows, List<double> highs,
        OpenUIValue fmt, double? baseline, string baselineLbl, string? goodWhen, DashboardPalette p) : Control
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            var count = Math.Min(labels.Count, Math.Min(estimates.Count, Math.Min(lows.Count, highs.Count)));
            return new(double.IsInfinity(availableSize.Width) ? 340 : availableSize.Width, Math.Max(150, count * 36 + 28));
        }

        public override void Render(DrawingContext context)
        {
            var count = Math.Min(labels.Count, Math.Min(estimates.Count, Math.Min(lows.Count, highs.Count)));
            if (count == 0 || Bounds.Width < 100) return;

            var all = lows.Take(count).Concat(highs.Take(count)).ToList();
            if (baseline.HasValue) all.Add(baseline.Value);
            var (xMin, xMax, xStep) = ComputeNiceScale(all.Min(), all.Max(), 4);
            var span = Math.Max(1e-6, xMax - xMin);
            const double padL = 88;
            const double padR = 54;
            const double padT = 18;
            const double padB = 22;
            var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, Bounds.Width - padL - padR), Math.Max(20, Bounds.Height - padT - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / span) * plot.Width;

            for (var xv = xMin; xv <= xMax + xStep * 0.01; xv += xStep)
            {
                var px = MapX(xv);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(px, plot.Top), new Point(px, plot.Bottom));
                var ft = MeasureText(DashboardFormat.FormatNumber(xv, fmt, axis: true), 10.5, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(px - ft.Width / 2, plot.Bottom + 4));
            }

            if (baseline.HasValue)
            {
                var bx = MapX(baseline.Value);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.InkSecondary), 1.2, DashStyle.Dash), new Point(bx, plot.Top - 4), new Point(bx, plot.Bottom));
                var bFt = MeasureText(baselineLbl, 10.5, FontWeight.Medium, p.InkMuted);
                context.DrawText(bFt, new Point(Math.Clamp(bx - bFt.Width / 2, plot.Left, plot.Right - bFt.Width), 2));
            }

            var rowH = plot.Height / count;
            var bVal = baseline ?? 0;
            for (var i = 0; i < count; i++)
            {
                var cy = plot.Top + i * rowH + rowH / 2;
                var lblFt = MeasureText(labels[i], 12, FontWeight.Normal, p.Ink);
                context.DrawText(lblFt, new Point(Math.Max(0, padL - lblFt.Width - 10), cy - lblFt.Height / 2));

                var clearsBaseline = lows[i] > bVal || highs[i] < bVal;
                var dir = estimates[i] > bVal ? "up" : estimates[i] < bVal ? "down" : "flat";
                var col = clearsBaseline ? p.DeltaColor(dir, goodWhen) : p.InkMuted;

                var xLo = MapX(lows[i]);
                var xHi = MapX(highs[i]);
                var xEst = MapX(estimates[i]);
                context.DrawLine(new Pen(OpenUITheme.Brush(col), 2), new Point(xLo, cy), new Point(xHi, cy));
                context.DrawLine(new Pen(OpenUITheme.Brush(col), 1.5), new Point(xLo, cy - 4), new Point(xLo, cy + 4));
                context.DrawLine(new Pen(OpenUITheme.Brush(col), 1.5), new Point(xHi, cy - 4), new Point(xHi, cy + 4));
                context.DrawEllipse(OpenUITheme.Brush(col), new Pen(OpenUITheme.Brush(p.Surface), 1.5), new Point(xEst, cy), 4.5, 4.5);

                var eFt = MeasureText(DashboardFormat.FormatNumber(estimates[i], fmt), 11.5, FontWeight.Medium, p.Ink);
                context.DrawText(eFt, new Point(plot.Right + 8, cy - eFt.Height / 2));
            }
        }
    }

    // ── Leaderboard ──

    private static Control BuildLeaderboard(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");
        var previous = DashboardHelpers.ToNullableNumbers(el.GetProp("previous"));
        var goodWhen = el.GetString("goodWhen");
        var limit = el.GetProp("limit") is OpenUINumber ln ? Math.Max(1, (int)ln.Value) : labels.Count;

        var count = Math.Min(Math.Min(labels.Count, values.Count), limit);
        var max = Math.Max(1e-6, values.Take(count).Select(Math.Abs).DefaultIfEmpty(1).Max());
        var stack = new StackPanel { Spacing = 10 };

        for (var i = 0; i < count; i++)
        {
            var val = values[i];
            var ratio = Math.Clamp(Math.Abs(val) / max, 0, 1);

            var topDock = new DockPanel { LastChildFill = false };
            var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            left.Children.Add(new TextBlock { Text = $"{i + 1}.", FontSize = 12, Foreground = OpenUITheme.Brush(p.InkMuted), Width = 18 });
            left.Children.Add(new TextBlock { Text = labels[i], FontSize = 13, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink) });
            DockPanel.SetDock(left, Dock.Left);
            topDock.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (i < previous.Count && previous[i] is double pv)
            {
                var d = DashboardFormat.ComputeDelta(val, pv, fmt);
                if (d is not null)
                {
                    right.Children.Add(new TextBlock
                    {
                        Text = d.Value.Text,
                        FontSize = 11.5,
                        FontWeight = FontWeight.Medium,
                        Foreground = OpenUITheme.Brush(p.DeltaColor(d.Value.Direction, goodWhen)),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
            }
            right.Children.Add(new TextBlock
            {
                Text = DashboardFormat.FormatNumber(val, fmt),
                FontSize = 13,
                FontWeight = FontWeight.SemiBold,
                Foreground = OpenUITheme.Brush(p.Ink),
                VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(right, Dock.Right);
            topDock.Children.Add(right);

            var barHost = new DashboardGoalBarControl(ratio, null, p);
            stack.Children.Add(new StackPanel { Spacing = 4, Children = { topDock, barHost } });
        }

        return stack;
    }
}
