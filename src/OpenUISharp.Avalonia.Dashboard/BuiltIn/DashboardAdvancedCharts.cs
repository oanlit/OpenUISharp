using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Controls;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

public static partial class DashboardLibrary
{
    private static void RegisterCompositionFlowRelationshipAndMapComponents(AvaloniaOpenUILibrary lib)
    {
        // ── Composition (4) ──

        // 35. Donut(labels, values, format?, centerLabel?, previous?)
        lib.Register("Donut",
            "Donut ring chart with center total label and interactive legend.",
            [
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("centerLabel", "string"),
                new("previous", "number[]")
            ],
            (el, ctx) => BuildDonut(el, ctx),
            group: "Composition");

        // 36. SegmentedBar(labels, values, format?, previous?)
        lib.Register("SegmentedBar",
            "100% proportional horizontal segmented strip with breakdown legend.",
            [
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("previous", "number[]")
            ],
            (el, ctx) => BuildSegmentedBar(el, ctx),
            group: "Composition");

        // 37. Treemap(labels, values, format?, previous?, groups?)
        lib.Register("Treemap",
            "Hierarchical proportional tile treemap grouped by category.",
            [
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("previous", "number[]"),
                new("groups", "string[]")
            ],
            (el, ctx) => BuildTreemap(el, ctx),
            group: "Composition");

        // 38. Waterfall(labels, values, format?, endLabel?, goodWhen?, subtotals?)
        lib.Register("Waterfall",
            "Bridge chart from starting total through signed steps to end total.",
            [
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("endLabel", "string"),
                new("goodWhen", "GoodWhen"),
                new("subtotals", "string[]")
            ],
            (el, ctx) => BuildWaterfall(el, ctx),
            group: "Composition");

        // ── Flow (2) ──

        // 39. Funnel(labels, values, format?, previous?, shape?, segments?, basis?)
        lib.Register("Funnel",
            "Multi-stage conversion funnel showing drop-off rates.",
            [
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("previous", "number[]"),
                new("shape", "\"bars\" | \"funnel\""),
                new("segments", "Series[]"),
                new("basis", "\"step\" | \"start\"")
            ],
            (el, ctx) => BuildFunnel(el, ctx),
            group: "Flow");

        // 40. Flow(from, to, values, format?, previous?)
        lib.Register("Flow",
            "Multi-stage Sankey flow diagram connecting `from -> to` weighted links.",
            [
                new("from", "string[]", IsRequired: true),
                new("to", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("previous", "number[]")
            ],
            (el, ctx) => BuildFlowSankey(el, ctx),
            group: "Flow");

        // ── Relationships (3) ──

        // 41. Cohorts(cohorts, periods, values, sizes?, format?, view?, showValues?)
        lib.Register("Cohorts",
            "Cohort retention triangle/matrix with percent vs people toggle.",
            [
                new("cohorts", "string[]", IsRequired: true),
                new("periods", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("sizes", "number[]"),
                new("format", "Format"),
                new("view", "\"percent\" | \"people\""),
                new("showValues", "boolean")
            ],
            (el, ctx) => BuildCohorts(el, ctx),
            group: "Relationships");

        // 42. Heatmap(rows, columns, values, format?, showValues?, midpoint?, view?)
        lib.Register("Heatmap",
            "2D category magnitude matrix with sequential or diverging ramp.",
            [
                new("rows", "string[]", IsRequired: true),
                new("columns", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("showValues", "boolean"),
                new("midpoint", "number"),
                new("view", "\"count\" | \"total\" | \"row\"")
            ],
            (el, ctx) => BuildHeatmap(el, ctx),
            group: "Relationships");

        // 43. Scatter(labels, xs, ys, xLabel, yLabel, xFormat?, yFormat?, sizes?, groups?, references?, sizeLabel?, quadrants?)
        lib.Register("Scatter",
            "2D bubble scatter plot with size, groups, references, and quadrants.",
            [
                new("labels", "string[]", IsRequired: true),
                new("xs", "number[]", IsRequired: true),
                new("ys", "number[]", IsRequired: true),
                new("xLabel", "string", IsRequired: true),
                new("yLabel", "string", IsRequired: true),
                new("xFormat", "Format"),
                new("yFormat", "Format"),
                new("sizes", "number[]"),
                new("groups", "string[]"),
                new("references", "Reference[]"),
                new("sizeLabel", "string"),
                new("quadrants", "string[]")
            ],
            (el, ctx) => BuildScatter(el, ctx),
            group: "Relationships");

        // ── Maps (2) ──

        // 44. GeoMap(region, labels, values, format?, previous?, goodWhen?, limit?, view?)
        lib.Register("GeoMap",
            "Choropleth world or US state map with linked ranked leaderboard.",
            [
                new("region", "\"world\" | \"us\"", IsRequired: true),
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("previous", "number[]"),
                new("goodWhen", "GoodWhen"),
                new("limit", "number"),
                new("view", "\"count\" | \"total\"")
            ],
            (el, ctx) => BuildGeoMap(el, ctx),
            group: "Maps");

        // 45. PointMap(region, labels, lats, lons, values, format?, previous?, goodWhen?, groups?, valueLabel?)
        lib.Register("PointMap",
            "Proportional-area geographic coordinate scatter map with linked list.",
            [
                new("region", "\"world\" | \"us\"", IsRequired: true),
                new("labels", "string[]", IsRequired: true),
                new("lats", "number[]", IsRequired: true),
                new("lons", "number[]", IsRequired: true),
                new("values", "number[]", IsRequired: true),
                new("format", "Format"),
                new("previous", "number[]"),
                new("goodWhen", "GoodWhen"),
                new("groups", "string[]"),
                new("valueLabel", "string")
            ],
            (el, ctx) => BuildPointMap(el, ctx),
            group: "Maps");
    }

    // ── Donut ──

    private static Control BuildDonut(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var count = Math.Min(labels.Count, values.Count);
        var items = new List<SliceEntry>(count);
        for (var i = 0; i < count; i++)
            items.Add(new SliceEntry(labels[i], values[i]));

        return new Controls.DonutChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            CenterLabel = el.GetString("centerLabel") ?? "Total",
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderDonutCore(
        List<string> labels,
        List<double> values,
        OpenUIValue fmt,
        string centerLabel,
        DashboardPalette p)
    {
        var count = Math.Min(labels.Count, values.Count);
        var total = Math.Max(1e-6, values.Take(count).Sum());
        var slices = new List<(string Label, double Value, Color Color)>(count);
        for (var i = 0; i < count; i++)
            slices.Add((labels[i], Math.Max(0, values[i]), p.SeriesAt(i)));

        var ring = new DonutRingControl(slices, total, fmt, centerLabel, p);
        var stack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 14,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var tipWrap = WithFloatingTooltip(ring, pos => ring.HitTest(pos), p);
        tipWrap.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(tipWrap);

        stack.Children.Add(BuildPartsLegend(slices, total, fmt, p, idx => ring.SetExternalHover(idx)));
        return stack;
    }

    private static Control BuildPartsLegend(
        IReadOnlyList<(string Label, double Value, Color Color)> slices,
        double total,
        OpenUIValue fmt,
        DashboardPalette p,
        Action<int>? onHoverChanged = null)
    {
        var pctTexts = DashboardFormat.PadColumnDecimals(
            slices.Select(s => DashboardFormat.FormatNumber(s.Value / total * 100.0, OpenUIValue.FromString("percent"))).ToList());
        var valTexts = DashboardFormat.PadColumnDecimals(
            slices.Select(s => DashboardFormat.FormatNumber(s.Value, fmt)).ToList());

        var legend = new DashboardPartsLegendPanel();
        for (var i = 0; i < slices.Count; i++)
        {
            var (lbl, _, col) = slices[i];
            var rowGrid = new Grid
            {
                ColumnSpacing = 12,
                Background = Brushes.Transparent,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (onHoverChanged is not null)
            {
                var sliceIdx = i;
                rowGrid.PointerEntered += (_, _) => onHoverChanged(sliceIdx);
                rowGrid.PointerExited += (_, _) => onHoverChanged(-1);
            }
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            var leftGrid = new Grid { ColumnSpacing = 8, VerticalAlignment = VerticalAlignment.Center };
            leftGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            leftGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var swatch = new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(2),
                Background = OpenUITheme.Brush(col),
                VerticalAlignment = VerticalAlignment.Center
            };
            var lblTb = new TextBlock
            {
                Text = lbl,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkSecondary),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(swatch, 0);
            Grid.SetColumn(lblTb, 1);
            leftGrid.Children.Add(swatch);
            leftGrid.Children.Add(lblTb);
            Grid.SetColumn(leftGrid, 0);
            rowGrid.Children.Add(leftGrid);

            var right = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                VerticalAlignment = VerticalAlignment.Center
            };
            right.Children.Add(new TextBlock
            {
                Text = pctTexts[i],
                FontSize = 12.5,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                VerticalAlignment = VerticalAlignment.Center
            });
            right.Children.Add(new TextBlock
            {
                Text = valTexts[i],
                FontSize = 12.5,
                FontWeight = FontWeight.SemiBold,
                Foreground = OpenUITheme.Brush(p.Ink),
                MinWidth = 44,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(right, 1);
            rowGrid.Children.Add(right);
            legend.Children.Add(rowGrid);
        }

        var ruleLayer = new DashboardPartsLegendRuleLayer(legend, p);
        legend.OnLayoutChanged = () => ruleLayer.InvalidateVisual();
        var legendHost = new Grid { HorizontalAlignment = HorizontalAlignment.Stretch };
        legendHost.Children.Add(ruleLayer);
        legendHost.Children.Add(legend);
        return legendHost;
    }

    private sealed class DashboardPartsLegendPanel : Panel
    {
        private const double TwoColumnMinWidth = 480.0;
        public const double ColumnGap = 44.0;
        public int Columns { get; private set; } = 1;
        public double RowHeight { get; private set; }
        public Action? OnLayoutChanged { get; set; }
        private Size _lastArrangedSize;
        private int _lastArrangedCols;

        protected override Size MeasureOverride(Size availableSize)
        {
            var count = Children.Count;
            if (count == 0) return new Size(0, 0);

            Columns = !double.IsInfinity(availableSize.Width) && availableSize.Width >= TwoColumnMinWidth ? 2 : 1;
            var rows = (int)Math.Ceiling(count / (double)Columns);
            var colW = !double.IsInfinity(availableSize.Width)
                ? (Columns == 2 ? (availableSize.Width - ColumnGap) / 2.0 : availableSize.Width)
                : double.PositiveInfinity;

            var maxH = 0.0;
            var maxW = 0.0;
            foreach (var child in Children)
            {
                child.Measure(new Size(colW, double.PositiveInfinity));
                maxH = Math.Max(maxH, child.DesiredSize.Height + 6);
                maxW = Math.Max(maxW, child.DesiredSize.Width);
            }

            RowHeight = maxH;
            var totalW = !double.IsInfinity(availableSize.Width)
                ? availableSize.Width
                : (Columns == 2 ? maxW * 2 + ColumnGap : maxW);
            return new Size(totalW, rows * RowHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var count = Children.Count;
            if (count == 0) return finalSize;

            Columns = finalSize.Width >= TwoColumnMinWidth ? 2 : 1;
            var rows = (int)Math.Ceiling(count / (double)Columns);
            var colW = Columns == 2 ? Math.Max(0, (finalSize.Width - ColumnGap) / 2.0) : finalSize.Width;

            for (var i = 0; i < count; i++)
            {
                var c = Columns == 2 && i >= rows ? 1 : 0;
                var r = Columns == 2 ? (c == 0 ? i : i - rows) : i;
                var x = c * (colW + ColumnGap);
                Children[i].Arrange(new Rect(x, r * RowHeight, colW, RowHeight));
            }
            if (finalSize != _lastArrangedSize || Columns != _lastArrangedCols)
            {
                _lastArrangedSize = finalSize;
                _lastArrangedCols = Columns;
                OnLayoutChanged?.Invoke();
            }
            return finalSize;
        }
    }

    private sealed class DashboardPartsLegendRuleLayer(DashboardPartsLegendPanel legend, DashboardPalette p) : Control
    {
        public override void Render(DrawingContext context)
        {
            if (legend.Columns < 2 || legend.Children.Count <= 1 || Bounds.Width <= 0) return;
            var colW = Math.Max(0, (Bounds.Width - DashboardPartsLegendPanel.ColumnGap) / 2.0);
            var rx = Math.Round(colW + DashboardPartsLegendPanel.ColumnGap / 2.0) + 0.5;
            var pen = new Pen(OpenUITheme.Brush(p.BorderStrong), 1, new DashStyle([2, 3], 0));
            context.DrawLine(pen, new Point(rx, 4), new Point(rx, Math.Max(4, Bounds.Height - 4)));
        }
    }

    private sealed class DonutRingControl(
        List<(string Label, double Value, Color Color)> slices,
        double total, OpenUIValue fmt, string centerLabel, DashboardPalette p) : Control
    {
        private int _hover = -1;

        public void SetExternalHover(int index)
        {
            if (_hover == index) return;
            _hover = index;
            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var k = double.IsInfinity(availableSize.Width)
                ? 1.0
                : Math.Clamp(availableSize.Width / 280.0, 0.72, 1.2);
            return new Size(Math.Round(280.0 * k), Math.Round(152.0 * k));
        }

        private (Point Center, double RBandInner, double ROuterArcTop, double ROuterArcBot, double RBandOuter, double Scale) GetGeometryParams(double w, double h)
        {
            var k = Math.Min(w / 280.0, h / 152.0);
            var center = new Point(w / 2.0, h - 6.0);
            var rOuterArcTop = 132.0 * k;
            var rOuterArcBot = 127.0 * k;
            var rBandOuter = 124.0 * k;
            var rBandInner = 94.0 * k;
            return (center, rBandInner, rOuterArcTop, rOuterArcBot, rBandOuter, k);
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            var (center, rBandInner, rOuterArcTop, _, _, _) = GetGeometryParams(Bounds.Width, Bounds.Height);
            if (rOuterArcTop <= 24) return null;

            var dx = pos.X - center.X;
            var dy = pos.Y - center.Y;
            var dist = Math.Sqrt(dx * dx + dy * dy);
            if (pos.X < 0 || pos.Y < 0 || dy > 6 || dist < rBandInner - 4 || dist > rOuterArcTop + 6)
            {
                if (_hover != -1) { _hover = -1; InvalidateVisual(); }
                return null;
            }

            var deg = Math.Atan2(dy, dx) * 180.0 / Math.PI;
            if (deg < 0) deg += 360.0;
            else if (deg <= 15) deg = 360.0;
            var semiDeg = Math.Clamp(deg - 180.0, 0.0, 180.0);

            var cur = 0.0;
            for (var i = 0; i < slices.Count; i++)
            {
                var sweep = (slices[i].Value / total) * 180.0;
                if (semiDeg >= cur && semiDeg <= cur + sweep)
                {
                    if (_hover != i) { _hover = i; InvalidateVisual(); }
                    return ($"{slices[i].Label} · {DashboardFormat.FormatNumber(slices[i].Value, fmt)}",
                    [
                        ("Share", $"{(slices[i].Value / total * 100):0.1}%", slices[i].Color)
                    ]);
                }
                cur += sweep;
            }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            var (center, rBandInner, rOuterArcTop, rOuterArcBot, rBandOuter, k) = GetGeometryParams(Bounds.Width, Bounds.Height);
            if (rOuterArcTop <= 24) return;

            var innerStop = Math.Clamp(rBandInner / Math.Max(1.0, rBandOuter), 0.1, 0.96);
            var radialMask = new RadialGradientBrush
            {
                Center = new RelativePoint(center, RelativeUnit.Absolute),
                GradientOrigin = new RelativePoint(center, RelativeUnit.Absolute),
                RadiusX = new RelativeScalar(rBandOuter, RelativeUnit.Absolute),
                RadiusY = new RelativeScalar(rBandOuter, RelativeUnit.Absolute),
                GradientStops =
                {
                    new GradientStop(Colors.Transparent, innerStop),
                    new GradientStop(Colors.White, 1.0)
                }
            };
            var outerThick = rOuterArcTop - rOuterArcBot;
            var outerMidR = (rOuterArcTop + rOuterArcBot) / 2.0;

            var startDeg = 180.0;
            for (var i = 0; i < slices.Count; i++)
            {
                var sweep = (slices[i].Value / total) * 180.0;
                if (sweep <= 0.2)
                {
                    startDeg += sweep;
                    continue;
                }

                var padDeg = slices.Count > 1 ? Math.Min(1.2, sweep * 0.14) : 0.0;
                var segStart = startDeg + padDeg;
                var segSweep = Math.Max(0.2, sweep - 2.0 * padDeg);
                var col = slices[i].Color;
                var sliceOpacity = (_hover < 0 || _hover == i) ? 1.0 : 0.35;

                using (context.PushOpacity(sliceOpacity))
                {
                    var bandGeo = CreateDonutSliceGeometry(center, rBandInner, rBandOuter, segStart, segSweep);
                    var tileBrush = GetTiledTextureBrush(col, i, 92);
                    using (context.PushOpacityMask(radialMask, bandGeo.Bounds))
                    {
                        context.DrawGeometry(OpenUITheme.Brush(Color.FromArgb(24, col.R, col.G, col.B)), null, bandGeo);
                        context.DrawGeometry(tileBrush, null, bandGeo);
                    }

                    var arcGeo = CreateArcStrokeGeometry(center, outerMidR, segStart, segSweep);
                    context.DrawGeometry(null, new Pen(OpenUITheme.Brush(col), outerThick, lineCap: PenLineCap.Round), arcGeo);
                }

                startDeg += sweep;
            }

            var valSize = Math.Round(20.0 * Math.Clamp(k, 0.9, 1.15));
            var valFt = MeasureText(DashboardFormat.FormatNumber(total, fmt, axis: true), valSize, FontWeight.SemiBold, p.Ink);
            var lblFt = MeasureText(centerLabel, 12, FontWeight.Normal, p.InkMuted);
            var lblY = center.Y - lblFt.Height;
            var valY = lblY - valFt.Height - 2;
            context.DrawText(valFt, new Point(center.X - valFt.Width / 2, valY));
            context.DrawText(lblFt, new Point(center.X - lblFt.Width / 2, lblY));
        }

        private static Geometry CreateArcStrokeGeometry(Point c, double r, double startDeg, double sweepDeg)
        {
            var rad0 = startDeg * Math.PI / 180.0;
            var rad1 = (startDeg + sweepDeg) * Math.PI / 180.0;
            var p0 = new Point(c.X + r * Math.Cos(rad0), c.Y + r * Math.Sin(rad0));
            var p1 = new Point(c.X + r * Math.Cos(rad1), c.Y + r * Math.Sin(rad1));
            var geo = new StreamGeometry();
            using var g = geo.Open();
            g.BeginFigure(p0, false);
            g.ArcTo(p1, new Size(r, r), 0, sweepDeg > 180.0, SweepDirection.Clockwise);
            g.EndFigure(false);
            return geo;
        }

        private static Geometry CreateDonutSliceGeometry(Point c, double rIn, double rOut, double startDeg, double sweepDeg)
        {
            var rad0 = startDeg * Math.PI / 180.0;
            var rad1 = (startDeg + sweepDeg) * Math.PI / 180.0;
            var large = sweepDeg > 180.0;

            var p0 = new Point(c.X + rOut * Math.Cos(rad0), c.Y + rOut * Math.Sin(rad0));
            var p1 = new Point(c.X + rOut * Math.Cos(rad1), c.Y + rOut * Math.Sin(rad1));
            var p2 = new Point(c.X + rIn * Math.Cos(rad1), c.Y + rIn * Math.Sin(rad1));
            var p3 = new Point(c.X + rIn * Math.Cos(rad0), c.Y + rIn * Math.Sin(rad0));

            var geo = new StreamGeometry();
            using var g = geo.Open();
            g.BeginFigure(p0, true);
            g.ArcTo(p1, new Size(rOut, rOut), 0, large, SweepDirection.Clockwise);
            g.LineTo(p2);
            g.ArcTo(p3, new Size(rIn, rIn), 0, large, SweepDirection.CounterClockwise);
            g.EndFigure(true);
            return geo;
        }
    }

    // ── SegmentedBar ──

    private static Control BuildSegmentedBar(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var count = Math.Min(labels.Count, values.Count);
        var items = new List<SegmentEntry>(count);
        for (var i = 0; i < count; i++)
            items.Add(new SegmentEntry(labels[i], values[i]));

        return new Controls.SegmentedBarChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderSegmentedBarCore(
        List<string> labels,
        List<double> values,
        OpenUIValue fmt,
        DashboardPalette p)
    {
        var count = Math.Min(labels.Count, values.Count);
        var slices = new List<(string Label, double Value, Color Color)>(count);
        for (var i = 0; i < count; i++)
        {
            if (values[i] > 0)
                slices.Add((labels[i], values[i], p.SeriesAt(i)));
        }
        var total = Math.Max(1e-6, slices.Sum(s => s.Value));

        var strip = new SegmentedBarStripControl(slices, total, fmt);
        var stack = new StackPanel { Spacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        stack.Children.Add(WithFloatingTooltip(strip, pos => strip.HitTest(pos), p));
        stack.Children.Add(BuildPartsLegend(slices, total, fmt, p, idx => strip.SetExternalHover(idx)));
        return stack;
    }

    private sealed class SegmentedBarStripControl(
        List<(string Label, double Value, Color Color)> slices,
        double total,
        OpenUIValue fmt) : Control
    {
        private readonly List<(double X0, double X1, int Index)> _segments = [];
        private int _hover = -1;

        public void SetExternalHover(int index)
        {
            if (_hover == index) return;
            _hover = index;
            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 420 : availableSize.Width, 36);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            if (pos.Y < 0 || pos.Y > Bounds.Height)
            {
                if (_hover != -1) { _hover = -1; InvalidateVisual(); }
                return null;
            }
            foreach (var (x0, x1, idx) in _segments)
            {
                if (pos.X >= x0 && pos.X <= x1)
                {
                    if (_hover != idx) { _hover = idx; InvalidateVisual(); }
                    var s = slices[idx];
                    return ($"{s.Label} · {DashboardFormat.FormatNumber(s.Value, fmt)}",
                    [
                        ("Share", $"{(s.Value / total * 100):0.1}%", s.Color)
                    ]);
                }
            }
            if (_hover != -1) { _hover = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _segments.Clear();
            var w = Bounds.Width;
            if (w <= 4 || slices.Count == 0) return;

            const double barH = 8.0;
            const double bandTop = barH;
            const double bandH = 28.0;
            const double gap = 2.0;

            var usableW = Math.Max(0, w - gap * Math.Max(0, slices.Count - 1));
            var maskBrush = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(new Point(0, bandTop), RelativeUnit.Absolute),
                EndPoint = new RelativePoint(new Point(0, bandTop + bandH), RelativeUnit.Absolute),
                GradientStops =
                {
                    new GradientStop(Colors.White, 0.0),
                    new GradientStop(Colors.Transparent, 1.0)
                }
            };

            var x = 0.0;
            for (var i = 0; i < slices.Count; i++)
            {
                var sw = usableW * (slices[i].Value / total);
                var segW = Math.Max(2.0, sw);
                var col = slices[i].Color;
                var opacity = (_hover < 0 || _hover == i) ? 1.0 : 0.35;

                using (context.PushOpacity(opacity))
                {
                    var barRect = new global::Avalonia.Rect(x, 0, segW, barH);
                    var rLeft = i == 0 ? 4.0 : 0.0;
                    var rRight = i == slices.Count - 1 ? 4.0 : 0.0;
                    var rrect = new global::Avalonia.RoundedRect(barRect, rLeft, rRight, rRight, rLeft);
                    context.DrawRectangle(OpenUITheme.Brush(col), null, rrect);

                    var bandRect = new global::Avalonia.Rect(x, bandTop, segW, bandH);
                    using (context.PushOpacityMask(maskBrush, bandRect))
                    {
                        context.DrawRectangle(OpenUITheme.Brush(Color.FromArgb(24, col.R, col.G, col.B)), null, bandRect);
                        context.DrawRectangle(GetTiledTextureBrush(col, i, 92), null, bandRect);
                    }
                }

                _segments.Add((x, x + segW, i));
                x += sw + gap;
            }
        }
    }

    // ── Treemap (Hierarchical Group Squarified) ──

    internal sealed record TreemapLeafInput(string Label, double Value, string Group, double? PreviousShare);

    internal sealed record TreemapTileLayout(
        global::Avalonia.Rect Rect,
        string Label,
        double Value,
        string Group,
        Color Color,
        int Texture,
        double? PreviousShare);

    private static Control BuildTreemap(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var groups = DashboardHelpers.ToStrings(el.GetProp("groups"));
        var hasGroupsArg = el.GetProp("groups") is OpenUIArray && groups.Count > 0;
        var showCompare = DashboardHelpers.IsCompareEnabled(ctx);
        var prevNums = showCompare ? DashboardHelpers.ToNullableNumbers(el.GetProp("previous")) : [];
        var count = Math.Min(labels.Count, values.Count);
        var items = new List<TreemapEntry>(count);
        for (var i = 0; i < count; i++)
        {
            var grp = hasGroupsArg && i < groups.Count ? groups[i] : null;
            var prev = i < prevNums.Count ? prevNums[i] : null;
            items.Add(new TreemapEntry(labels[i], values[i], grp, prev));
        }

        return new Controls.TreemapChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            ShowCompare = showCompare,
            CompareLabel = DashboardHelpers.CompareLabel(ctx),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderTreemapCore(
        List<string> labels,
        List<double> values,
        OpenUIValue fmt,
        List<string> groups,
        bool hasGroupsArg,
        bool showCompare,
        List<double?> prevNums,
        string compareLabel,
        DashboardPalette p)
    {
        // Compute previous period share map mirroring previousShareOf(labels, previous, false)
        var prevByLabel = new Dictionary<string, double>(StringComparer.Ordinal);
        double prevTotal = 0;
        if (prevNums.Count > 0)
        {
            for (var i = 0; i < Math.Min(labels.Count, prevNums.Count); i++)
            {
                if (prevNums[i] is double pv && double.IsFinite(pv) && pv > 0)
                {
                    prevByLabel[labels[i]] = pv;
                    prevTotal += pv;
                }
            }
        }

        var items = new List<TreemapLeafInput>();
        var count = Math.Min(labels.Count, values.Count);
        for (var i = 0; i < count; i++)
        {
            if (values[i] <= 0) continue;
            var grp = hasGroupsArg && i < groups.Count ? groups[i] : string.Empty;
            double? prevShare = prevTotal > 0 && prevByLabel.TryGetValue(labels[i], out var rawPrev)
                ? (rawPrev / prevTotal) * 100.0
                : null;
            items.Add(new TreemapLeafInput(labels[i], values[i], grp, prevShare));
        }

        var hasGroups = hasGroupsArg && items.Any(x => !string.IsNullOrEmpty(x.Group));
        var groupNames = new List<string>();
        if (hasGroups)
        {
            var distinctGroups = new List<string>();
            var seenGroups = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (seenGroups.Add(item.Group))
                    distinctGroups.Add(item.Group);
            }

            // Mirror keepLargest(allGroups, ..., max = 8, keep = 7): fold smallest groups past 8 into "Other".
            if (distinctGroups.Count > 8)
            {
                var keepSet = distinctGroups
                    .OrderByDescending(g => items.Where(x => x.Group == g).Sum(x => x.Value))
                    .Take(7)
                    .ToHashSet(StringComparer.Ordinal);
                items = items
                    .Select(x => keepSet.Contains(x.Group) ? x : x with { Group = "Other" })
                    .ToList();
                seenGroups.Clear();
                distinctGroups.Clear();
                foreach (var item in items)
                {
                    if (seenGroups.Add(item.Group))
                        distinctGroups.Add(item.Group);
                }
            }

            groupNames = distinctGroups
                .OrderBy(g => string.Equals(g, "Other", StringComparison.Ordinal) ? 1 : 0)
                .ToList();
        }
        else
        {
            groupNames.Add(string.Empty);
        }

        var groupStyles = new Dictionary<string, (Color Color, int Texture)>(StringComparer.Ordinal);
        for (var gi = 0; gi < groupNames.Count; gi++)
        {
            var gName = groupNames[gi];
            var col = string.Equals(gName, "Other", StringComparison.Ordinal) ? p.MutedMark : p.SeriesAt(gi);
            groupStyles[gName] = (col, gi % 6);
        }

        var plot = new TreemapPlotControl(items, groupNames, groupStyles, hasGroups, fmt, compareLabel, p)
        {
            Margin = new Thickness(0, 4, 0, 0)
        };
        var stack = new StackPanel { Spacing = 8 };
        if (hasGroups && groupNames.Count > 0)
            stack.Children.Add(BuildLegendRow(groupNames.Select(g => (g, groupStyles[g].Color, false)), p));
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));

        // Official Treemap footer: swatch glyph + "Area is each part's share of the total" on left, "Total <value>" on right.
        var total = items.Sum(x => x.Value);
        var footer = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        footer.ColumnDefinitions.Add(new ColumnDefinition(12, GridUnitType.Pixel));
        footer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

        var keyGrid = new Grid();
        keyGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        keyGrid.ColumnDefinitions.Add(new ColumnDefinition(8, GridUnitType.Pixel));
        keyGrid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        var glyphOuter = new Border
        {
            Width = 12,
            Height = 12,
            CornerRadius = new CornerRadius(3),
            Background = OpenUITheme.Brush(Color.FromArgb(77, p.MutedMark.R, p.MutedMark.G, p.MutedMark.B)),
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new Border
            {
                Width = 6,
                Height = 6,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Background = OpenUITheme.Brush(p.MutedMark)
            }
        };
        Grid.SetColumn(glyphOuter, 0);
        keyGrid.Children.Add(glyphOuter);
        var noteTb = new TextBlock
        {
            Text = "Area is each part's share of the total",
            FontSize = 13,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(noteTb, 2);
        keyGrid.Children.Add(noteTb);
        Grid.SetColumn(keyGrid, 0);
        footer.Children.Add(keyGrid);

        var totalPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        totalPanel.Children.Add(new TextBlock
        {
            Text = "Total",
            FontSize = 13,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            VerticalAlignment = VerticalAlignment.Center
        });
        totalPanel.Children.Add(new TextBlock
        {
            Text = DashboardFormat.FormatNumber(total, fmt),
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(p.Ink),
            VerticalAlignment = VerticalAlignment.Center
        });
        Grid.SetColumn(totalPanel, 2);
        footer.Children.Add(totalPanel);

        stack.Children.Add(footer);
        return stack;
    }

    internal static List<TreemapTileLayout> ComputeTreemapLayout(
        IReadOnlyList<TreemapLeafInput> items,
        IReadOnlyList<string> groupNames,
        IReadOnlyDictionary<string, (Color Color, int Texture)> groupStyles,
        bool hasGroups,
        global::Avalonia.Rect bounds)
    {
        var tiles = new List<TreemapTileLayout>(items.Count);
        if (items.Count == 0 || bounds.Width <= 0 || bounds.Height <= 0)
            return tiles;

        if (hasGroups)
        {
            var grpNodes = groupNames
                .Select(g => (Group: g, Leaves: items.Where(x => x.Group == g).ToList()))
                .Where(g => g.Leaves.Count > 0)
                .ToList();
            var grpRects = SquarifyRecharts(grpNodes.Select(g => g.Leaves.Sum(x => x.Value)).ToList(), bounds);
            for (var gi = 0; gi < grpNodes.Count; gi++)
            {
                var grp = grpNodes[gi].Group;
                var (col, tex) = groupStyles[grp];
                var leaves = grpNodes[gi].Leaves;
                var leafRects = SquarifyRecharts(leaves.Select(x => x.Value).ToList(), grpRects[gi]);
                for (var li = 0; li < leaves.Count; li++)
                    tiles.Add(new TreemapTileLayout(leafRects[li], leaves[li].Label, leaves[li].Value, grp, col, tex, leaves[li].PreviousShare));
            }
        }
        else
        {
            var rects = SquarifyRecharts(items.Select(x => x.Value).ToList(), bounds);
            var (col, tex) = groupStyles.TryGetValue(string.Empty, out var st) ? st : groupStyles.Values.First();
            for (var i = 0; i < items.Count; i++)
                tiles.Add(new TreemapTileLayout(rects[i], items[i].Label, items[i].Value, string.Empty, col, tex, items[i].PreviousShare));
        }

        return tiles;
    }

    /// <summary>Recharts Treemap squarify algorithm using golden-ratio aspectRatio and exact insertion order.</summary>
    private static List<global::Avalonia.Rect> SquarifyRecharts(IReadOnlyList<double> values, global::Avalonia.Rect bounds)
    {
        var result = new global::Avalonia.Rect[values.Count];
        if (values.Count == 0) return [.. result];

        var total = values.Sum();
        if (total <= 0)
        {
            Array.Fill(result, bounds);
            return [.. result];
        }

        const double GoldenRatio = 0.5 * (1.0 + 2.2360679774997898); // 0.5 * (1 + Math.Sqrt(5))
        var scale = (bounds.Width * bounds.Height) / total;
        var scaled = new List<(int Index, double Area)>(values.Count);
        for (var i = 0; i < values.Count; i++)
            scaled.Add((i, Math.Max(0, values[i] * scale)));

        double GetWorstScore(List<(int Index, double Area)> row, double rowArea, double parentSize)
        {
            if (rowArea <= 0 || parentSize <= 0) return double.PositiveInfinity;
            var parentArea = parentSize * parentSize;
            var rowArea2 = rowArea * rowArea;
            var minArea = double.PositiveInfinity;
            var maxArea = 0.0;
            foreach (var (_, a) in row)
            {
                if (a < minArea) minArea = a;
                if (a > maxArea) maxArea = a;
            }
            if (minArea <= 0) return double.PositiveInfinity;
            return Math.Max((parentArea * maxArea * GoldenRatio) / rowArea2, rowArea2 / (parentArea * minArea * GoldenRatio));
        }

        global::Avalonia.Rect PositionRow(List<(int Index, double Area)> row, double rowArea, double parentSize, global::Avalonia.Rect rem, bool isFlush)
        {
            if (Math.Abs(parentSize - rem.Width) < 1e-6)
            {
                var rowH = parentSize > 0 ? Math.Round(rowArea / parentSize) : 0;
                if (isFlush || rowH > rem.Height) rowH = rem.Height;
                var curX = rem.Left;
                var lastIdx = -1;
                for (var i = 0; i < row.Count; i++)
                {
                    var (origIdx, area) = row[i];
                    var w = Math.Min(rowH > 0 ? Math.Round(area / rowH) : 0, rem.Right - curX);
                    result[origIdx] = new global::Avalonia.Rect(curX, rem.Top, Math.Max(0, w), Math.Max(0, rowH));
                    curX += w;
                    lastIdx = origIdx;
                }
                if (lastIdx >= 0 && curX < rem.Right)
                {
                    var prev = result[lastIdx];
                    result[lastIdx] = new global::Avalonia.Rect(prev.X, prev.Y, Math.Max(0, prev.Width + (rem.Right - curX)), prev.Height);
                }
                return new global::Avalonia.Rect(rem.Left, rem.Top + rowH, rem.Width, Math.Max(0, rem.Height - rowH));
            }
            else
            {
                var rowW = parentSize > 0 ? Math.Round(rowArea / parentSize) : 0;
                if (isFlush || rowW > rem.Width) rowW = rem.Width;
                var curY = rem.Top;
                var lastIdx = -1;
                for (var i = 0; i < row.Count; i++)
                {
                    var (origIdx, area) = row[i];
                    var h = Math.Min(rowW > 0 ? Math.Round(area / rowW) : 0, rem.Bottom - curY);
                    result[origIdx] = new global::Avalonia.Rect(rem.Left, curY, Math.Max(0, rowW), Math.Max(0, h));
                    curY += h;
                    lastIdx = origIdx;
                }
                if (lastIdx >= 0 && curY < rem.Bottom)
                {
                    var prev = result[lastIdx];
                    result[lastIdx] = new global::Avalonia.Rect(prev.X, prev.Y, prev.Width, Math.Max(0, prev.Height + (rem.Bottom - curY)));
                }
                return new global::Avalonia.Rect(rem.Left + rowW, rem.Top, Math.Max(0, rem.Width - rowW), rem.Height);
            }
        }

        var remRect = bounds;
        var currentRow = new List<(int Index, double Area)>();
        var currentArea = 0.0;
        var best = double.PositiveInfinity;
        var size = Math.Min(remRect.Width, remRect.Height);
        var idx = 0;

        while (idx < scaled.Count)
        {
            var candidate = scaled[idx];
            currentRow.Add(candidate);
            currentArea += candidate.Area;
            var score = GetWorstScore(currentRow, currentArea, size);
            if (score <= best)
            {
                idx++;
                best = score;
            }
            else
            {
                currentRow.RemoveAt(currentRow.Count - 1);
                currentArea -= candidate.Area;
                remRect = PositionRow(currentRow, currentArea, size, remRect, isFlush: false);
                size = Math.Min(remRect.Width, remRect.Height);
                currentRow.Clear();
                currentArea = 0.0;
                best = double.PositiveInfinity;
            }
        }

        if (currentRow.Count > 0)
            PositionRow(currentRow, currentArea, size, remRect, isFlush: true);

        return [.. result];
    }

    private sealed class TreemapPlotControl(
        List<TreemapLeafInput> items,
        List<string> groupNames,
        Dictionary<string, (Color Color, int Texture)> groupStyles,
        bool hasGroups,
        OpenUIValue fmt,
        string compareLabel,
        DashboardPalette p) : Control
    {
        private List<TreemapTileLayout> _tiles = [];
        private readonly double _total = Math.Max(1e-6, items.Sum(x => x.Value));
        private int _hoverIdx = -1;

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 480 : availableSize.Width, 240);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            for (var i = 0; i < _tiles.Count; i++)
            {
                var tile = _tiles[i];
                if (!tile.Rect.Contains(pos)) continue;
                if (_hoverIdx != i) { _hoverIdx = i; InvalidateVisual(); }
                var title = hasGroups && !string.IsNullOrEmpty(tile.Group) ? $"{tile.Group} · {tile.Label}" : tile.Label;
                var rows = new List<(string, string, Color)>
                {
                    ("Value", DashboardFormat.FormatNumber(tile.Value, fmt), tile.Color),
                    ("Share", $"{(tile.Value / _total * 100):0.1}%", p.InkMuted)
                };
                if (tile.PreviousShare is double prevShare)
                    rows.Add((compareLabel, $"{prevShare:0.1}%", p.MutedMark));
                return (title, rows);
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            if (items.Count == 0 || Bounds.Width < 40 || Bounds.Height < 40)
            {
                _tiles = [];
                return;
            }

            _tiles = ComputeTreemapLayout(items, groupNames, groupStyles, hasGroups, new global::Avalonia.Rect(0, 0, Bounds.Width, Bounds.Height));

            for (var i = 0; i < _tiles.Count; i++)
            {
                var tile = _tiles[i];
                var inset = tile.Rect.Deflate(1.5);
                if (inset.Width <= 2 || inset.Height <= 2) continue;

                var col = tile.Color;
                var opacity = (_hoverIdx < 0 || _hoverIdx == i) ? 1.0 : 0.35;
                using (context.PushOpacity(opacity))
                {
                    var tint = Color.FromArgb(46, col.R, col.G, col.B);
                    context.DrawRectangle(OpenUITheme.Brush(tint), null, inset, 6, 6);

                    var fadeMask = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(new Point(0, inset.Top), RelativeUnit.Absolute),
                        EndPoint = new RelativePoint(new Point(0, inset.Bottom), RelativeUnit.Absolute),
                        GradientStops =
                        {
                            new GradientStop(Colors.Transparent, 0.0),
                            new GradientStop(Colors.White, 0.72)
                        }
                    };
                    using (context.PushOpacityMask(fadeMask, inset))
                        context.DrawRectangle(GetTiledTextureBrush(col, tile.Texture, 78), null, inset, 6, 6);

                    var barW = Math.Max(0, Math.Min(18, inset.Width - 12));
                    if (barW > 1 && inset.Height >= 14)
                        context.DrawRectangle(OpenUITheme.Brush(col), null, new global::Avalonia.Rect(inset.Left + 6, inset.Top + 6, barW, 3), 1.5, 1.5);

                    // Match React's outer width > 64 && height > 34 threshold (after 3px gap inset -> > 61).
                    if (tile.Rect.Width > 64 && tile.Rect.Height > 34)
                    {
                        var nameFt = MeasureText(tile.Label, 12, FontWeight.Medium, p.Ink);
                        nameFt.MaxTextWidth = Math.Max(10, inset.Width - 16);
                        nameFt.MaxLineCount = 1;
                        nameFt.Trimming = TextTrimming.CharacterEllipsis;
                        context.DrawText(nameFt, new Point(inset.Left + 8, inset.Top + 13));

                        if (tile.Rect.Height > 48)
                        {
                            var valFt = MeasureText(DashboardFormat.FormatNumber(tile.Value, fmt), 11, FontWeight.Normal, p.InkSecondary);
                            context.DrawText(valFt, new Point(inset.Left + 8, inset.Top + 30));
                        }
                    }
                }
            }
        }
    }

    // ── Waterfall ──

    private static Control BuildWaterfall(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var subtotals = DashboardHelpers.ToStrings(el.GetProp("subtotals")).ToHashSet(StringComparer.Ordinal);
        var count = Math.Min(labels.Count, values.Count);
        var items = new List<WaterfallEntry>(count);
        for (var i = 0; i < count; i++)
            items.Add(new WaterfallEntry(labels[i], values[i], subtotals.Contains(labels[i])));

        return new Controls.WaterfallChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            EndLabel = el.GetString("endLabel") ?? "End",
            GoodWhen = (el.GetString("goodWhen") ?? "up").ToLowerInvariant(),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderWaterfallCore(
        List<string> labels,
        List<double> values,
        OpenUIValue fmt,
        string endLabel,
        string goodWhen,
        HashSet<string> subtotals,
        DashboardPalette p)
    {
        var totalColor = p.Series[0];
        var upColor = goodWhen == "neutral" ? p.MutedMark : (goodWhen == "down" ? p.BadMark : p.GoodMark);
        var downColor = goodWhen == "neutral" ? p.MutedMark : (goodWhen == "down" ? p.GoodMark : p.BadMark);

        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(BuildLegendRow(
        [
            ("Total", totalColor, DashboardLegendKind.Swatch),
            ("Increase", upColor, DashboardLegendKind.Swatch),
            ("Decrease", downColor, DashboardLegendKind.Swatch)
        ], p));

        var plot = new WaterfallPlotControl(labels, values, fmt, endLabel, subtotals, totalColor, upColor, downColor, p);
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));
        return stack;
    }

    /// <summary>Computes zoomed Waterfall domain matching @openuidev/dashboard-library Waterfall scale rules.</summary>
    public static (double YMin, double YMax, double YStep, bool HasNegative) ComputeWaterfallScale(
        IReadOnlyList<(string Label, double From, double To, double Step, string Kind)> entries)
    {
        if (entries.Count == 0) return (0, 100, 25, false);
        var levels = new List<double>(entries.Count * 2);
        foreach (var (_, from, to, _, kind) in entries)
        {
            if (kind == "total")
                levels.Add(to);
            else
            {
                levels.Add(Math.Min(from, to));
                levels.Add(Math.Max(from, to));
            }
        }
        var low = levels.Min();
        var high = levels.Max();
        var span = Math.Abs(high - low) > 1e-9 ? high - low : (Math.Abs(high) > 1e-6 ? Math.Abs(high) : 1.0);
        var pad = span * 1.5;
        var domainMin = low < 0 ? low - span * 0.1 : Math.Max(0, low - pad);
        var (yMin, yMax, yStep) = ComputeNiceScale(domainMin, high, 4);
        return (yMin, yMax, yStep, low < 0);
    }

    private sealed class WaterfallPlotControl(
        List<string> labels, List<double> values, OpenUIValue fmt,
        string endLabel, HashSet<string> subtotals,
        Color totalColor, Color upColor, Color downColor, DashboardPalette p) : Control
    {
        private readonly List<(global::Avalonia.Rect HitRect, string Label, double Step, double Total, string Kind, Color Col)> _bars = [];
        private int _hoverIdx = -1;

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 420 : availableSize.Width, 250);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            for (var i = 0; i < _bars.Count; i++)
            {
                var (r, lbl, step, tot, kind, col) = _bars[i];
                if (!r.Contains(pos)) continue;
                if (_hoverIdx != i) { _hoverIdx = i; InvalidateVisual(); }
                var text = kind == "total"
                    ? DashboardFormat.FormatNumber(tot, fmt)
                    : (step >= 0 ? "+" : "") + DashboardFormat.FormatNumber(step, fmt);
                return (lbl,
                [
                    (kind == "total" ? "Total" : "Change", text, col)
                ]);
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _bars.Clear();
            var count = Math.Min(labels.Count, values.Count);
            if (count == 0 || Bounds.Width < 80) return;

            var entries = new List<(string Label, double From, double To, double Step, string Kind)>(count + 1);
            var running = 0.0;
            for (var i = 0; i < count; i++)
            {
                if (i == 0 || subtotals.Contains(labels[i]))
                {
                    var totalAt = i == 0 ? values[0] : running;
                    running = totalAt;
                    entries.Add((labels[i], 0, totalAt, totalAt, "total"));
                }
                else
                {
                    var next = running + values[i];
                    entries.Add((labels[i], running, next, values[i], "step"));
                    running = next;
                }
            }
            entries.Add((endLabel, 0, running, running, "total"));

            var entriesList = entries;
            var (yMin, yMax, yStep, hasNegative) = ComputeWaterfallScale(entriesList);
            var ySpan = Math.Max(1e-6, yMax - yMin);
            var lblFts = entriesList.Select(e => MeasureText(e.Label, 11, FontWeight.Normal, p.InkMuted)).ToList();
            var maxLblW = lblFts.Count > 0 ? lblFts.Max(ft => ft.Width) : 0.0;
            const double padL = 54;
            const double padR = 12;
            const double padT = 22;
            var prelimPlotW = Math.Max(20, Bounds.Width - padL - padR);
            var prelimSlotW = prelimPlotW / entriesList.Count;
            var rotateLabels = maxLblW > prelimSlotW - 4.0;
            const double angleRad = -40.0 * Math.PI / 180.0;
            var padB = rotateLabels
                ? Math.Clamp(maxLblW * Math.Sin(40.0 * Math.PI / 180.0) + 18.0, 28.0, 72.0)
                : 28.0;
            var plot = new global::Avalonia.Rect(padL, padT, prelimPlotW, Math.Max(20, Bounds.Height - padT - padB));
            double MapY(double v) => Math.Clamp(plot.Bottom - ((v - yMin) / ySpan) * plot.Height, plot.Top, plot.Bottom);

            for (var tickIdx = 0; tickIdx < 64; tickIdx++)
            {
                var yv = yMin + tickIdx * yStep;
                if (yv > yMax + yStep * 0.01) break;
                var py = plot.Bottom - ((yv - yMin) / ySpan) * plot.Height;
                if (py < plot.Top - 4 || py > plot.Bottom + 4) continue;
                context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(plot.Left, py), new Point(plot.Right, py));
                var ft = MeasureText(DashboardFormat.FormatNumber(yv, fmt, axis: true), 11, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(Math.Max(0, plot.Left - ft.Width - 8), py - ft.Height / 2));
            }

            var slotW = plot.Width / entries.Count;
            var barW = Math.Clamp(slotW * 0.42, 8.0, 16.0);
            var connPen = new Pen(OpenUITheme.Brush(p.InkMuted), 1.2, new DashStyle([0.6, 3.0], 0), PenLineCap.Round);
            var totalBaseVal = hasNegative ? 0.0 : yMin;

            // Draw hover column hairline behind bars
            if (_hoverIdx >= 0 && _hoverIdx < entries.Count)
            {
                var hx = plot.Left + _hoverIdx * slotW + slotW / 2.0;
                context.DrawLine(new Pen(OpenUITheme.Brush(p.BorderStrong), 1), new Point(hx, plot.Top), new Point(hx, plot.Bottom));
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var (lbl, from, to, step, kind) = entries[i];
                var x = plot.Left + i * slotW + (slotW - barW) / 2.0;
                var y1 = MapY(kind == "total" ? totalBaseVal : from);
                var y2 = MapY(to);
                var top = Math.Min(y1, y2);
                var h = Math.Max(3.0, Math.Abs(y1 - y2));
                var rect = new global::Avalonia.Rect(x, top, barW, h);

                var col = kind == "total" ? totalColor : (step >= 0 ? upColor : downColor);
                var patternIdx = kind == "total" ? 0 : (step >= 0 ? 1 : 2);
                context.DrawRectangle(OpenUITheme.Brush(col), null, rect, 4, 4);
                context.DrawRectangle(GetTiledTextureBrush(Colors.White, patternIdx, 42), null, rect, 4, 4);

                _bars.Add((new global::Avalonia.Rect(plot.Left + i * slotW, plot.Top, slotW, plot.Height), lbl, step, to, kind, col));

                if (i < entries.Count - 1)
                {
                    var connY = MapY(to);
                    var nextX = plot.Left + (i + 1) * slotW + (slotW - barW) / 2.0;
                    if (nextX - (x + barW) > 6)
                        context.DrawLine(connPen, new Point(x + barW + 2, connY), new Point(nextX - 2, connY));
                }

                var valTxt = kind == "total"
                    ? DashboardFormat.FormatNumber(to, fmt, axis: true)
                    : (step >= 0 ? "+" : "") + DashboardFormat.FormatNumber(step, fmt, axis: true);
                var valFt = MeasureText(valTxt, 11, FontWeight.Normal, p.InkSecondary);
                context.DrawText(valFt, new Point(x + (barW - valFt.Width) / 2.0, top - valFt.Height - 4));

                var lblFt = lblFts[i];
                if (rotateLabels)
                {
                    var cx = x + barW / 2.0;
                    var transform = Matrix.CreateRotation(angleRad) * Matrix.CreateTranslation(cx, plot.Bottom + 8);
                    using (context.PushTransform(transform))
                    {
                        context.DrawText(lblFt, new Point(-lblFt.Width, 0));
                    }
                }
                else
                {
                    context.DrawText(lblFt, new Point(x + (barW - lblFt.Width) / 2.0, plot.Bottom + 6));
                }
            }
        }
    }

    // ── Funnel ──

    internal static int? ComputeFunnelBiggestDropIndex(IReadOnlyList<double> values)
    {
        if (values.Count < 3) return null;
        int? worst = null;
        var rate = double.PositiveInfinity;
        for (var i = 1; i < values.Count; i++)
        {
            if (values[i - 1] <= 0 || values[i] > values[i - 1]) continue;
            var r = values[i] / values[i - 1];
            if (r < rate)
            {
                rate = r;
                worst = i;
            }
        }
        return worst;
    }

    internal static List<string> FormatFunnelPercentColumn(IReadOnlyList<double> percents)
    {
        if (percents.Count == 0) return [];
        var pctFmt = OpenUIValue.FromString("percent");
        var formatted = percents.Select(v => DashboardFormat.FormatNumber(v, pctFmt)).ToList();
        return DashboardFormat.PadColumnDecimals(formatted);
    }

    internal static string FormatFunnelDelta(double change, OpenUIValue? fmt)
    {
        var effectiveFmt = fmt is null or OpenUINull ? OpenUIValue.FromString("number") : fmt;
        return change <= 0
            ? $"\u2212{DashboardFormat.FormatNumber(-change, effectiveFmt)}"
            : $"+{DashboardFormat.FormatNumber(change, effectiveFmt)}";
    }

    private static Control BuildFunnel(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var previous = DashboardHelpers.ToNullableNumbers(el.GetProp("previous"));
        var count = Math.Min(labels.Count, values.Count);
        var items = new List<FunnelEntry>(count);
        for (var i = 0; i < count; i++)
            items.Add(new FunnelEntry(labels[i], values[i], i < previous.Count ? previous[i] : null));

        var segs = ParseSeriesList(el.GetProp("segments")).Take(8)
            .Select(s => new TimeSeriesItem(s.Name, s.Values, s.Previous, s.Mark, s.Lows, s.Highs))
            .ToList();

        return new Controls.FunnelChart
        {
            ThemeOverride = ctx.Theme,
            Items = items,
            Shape = (el.GetString("shape") ?? "bars").ToLowerInvariant(),
            Basis = (el.GetString("basis") ?? "step").ToLowerInvariant() == "start" ? "start" : "step",
            Segments = segs,
            ShowCompare = DashboardHelpers.IsCompareEnabled(ctx),
            CompareLabel = DashboardHelpers.CompareLabel(ctx),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderFunnelCore(
        List<string> labels,
        List<double> values,
        OpenUIValue? fmt,
        List<double?> previous,
        string shape,
        List<SeriesSpec> segments,
        string initialBasis,
        bool showCompare,
        string compareLabel,
        DashboardPalette p)
    {
        var effectiveFmt = fmt is null or OpenUINull ? OpenUIValue.FromString("number") : fmt;
        segments = segments.Take(8).ToList();
        initialBasis = initialBasis == "start" ? "start" : "step";

        var count = Math.Min(labels.Count, values.Count);
        var cleanLabels = labels.Take(count).ToList();
        var cleanValues = values.Take(count).Select(v => Math.Max(0, v)).ToList();
        var top = count > 0 ? cleanValues[0] : 0;

        if (count == 0 || top <= 0)
        {
            return new TextBlock
            {
                Text = "No funnel data available",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24)
            };
        }

        var prevTop = previous.Count > 0 && previous[0] is double pt ? pt : 0;
        var showPrevious = showCompare && prevTop > 0 && segments.Count == 0;

        var plot = new FunnelPlotControl(
            cleanLabels,
            cleanValues,
            effectiveFmt,
            previous,
            showPrevious,
            compareLabel,
            shape,
            segments,
            initialBasis,
            p);

        var stack = new StackPanel { Spacing = 8 };
        var localSwitchFallback = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            IsVisible = false
        };
        if (count > 2)
        {
            var viewSwitch = BuildViewSwitchControl(
                "Rates",
                [("step", "Step to step"), ("start", "From start")],
                initialBasis,
                nextBasis => plot.SetBasis(nextBasis),
                p);
            stack.Children.Add(localSwitchFallback);
            AttachViewSwitchToCardOrFallback(stack, viewSwitch, localSwitchFallback);
        }

        if (segments.Count > 0 || showPrevious)
        {
            var leg = new List<(string Label, Color Color, bool Dashed)>();
            for (var k = 0; k < segments.Count; k++)
                leg.Add((segments[k].Name, p.SeriesAt(k), false));
            if (showPrevious)
                leg.Add((compareLabel, p.InkSecondary, true));
            stack.Children.Add(BuildLegendRow(leg, p));
        }

        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));
        return stack;
    }

    private sealed class FunnelPlotControl(
        List<string> steps,
        List<double> values,
        OpenUIValue fmt,
        List<double?> previous,
        bool showPrevious,
        string compareLabel,
        string shape,
        List<SeriesSpec> segments,
        string initialBasis,
        DashboardPalette p) : Control
    {
        private const double FunnelMinStepWidth = 104.0;
        private const double FunnelPlotMinHeight = 340.0;
        private const double FunnelRateRoom = 56.0;
        private readonly List<global::Avalonia.Rect> _hitRects = [];
        private string _basis = initialBasis;
        private int _hoverIdx = -1;

        public void SetBasis(string basis)
        {
            var normalized = string.Equals(basis, "start", StringComparison.OrdinalIgnoreCase) ? "start" : "step";
            if (string.Equals(_basis, normalized, StringComparison.Ordinal)) return;
            _basis = normalized;
            InvalidateMeasure();
            InvalidateVisual();
        }

        private bool ShouldRenderVerticalFunnel(double width) =>
            string.Equals(shape, "funnel", StringComparison.OrdinalIgnoreCase)
            && width >= steps.Count * FunnelMinStepWidth;

        protected override Size MeasureOverride(Size availableSize)
        {
            var w = double.IsInfinity(availableSize.Width) ? Math.Max(460, steps.Count * FunnelMinStepWidth) : availableSize.Width;
            var baseH = ShouldRenderVerticalFunnel(w)
                ? 44.0 + FunnelPlotMinHeight + 28.0
                : steps.Count * 22.0 + Math.Max(0, steps.Count - 1) * 32.0;
            var h = !double.IsInfinity(availableSize.Height) && availableSize.Height > baseH
                ? availableSize.Height
                : baseH;
            return new Size(w, Math.Max(120, h));
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            for (var i = 0; i < _hitRects.Count && i < steps.Count; i++)
            {
                if (!_hitRects[i].Contains(pos)) continue;
                if (_hoverIdx != i) { _hoverIdx = i; InvalidateVisual(); }

                var rows = new List<(string, string, Color)>
                {
                    ("Count", DashboardFormat.FormatNumber(values[i], fmt), p.SeriesAt(0))
                };
                if (showPrevious && i < previous.Count && previous[i] is double pv)
                    rows.Add((compareLabel, DashboardFormat.FormatNumber(pv, fmt), p.InkSecondary));
                if (values[0] > 0)
                    rows.Add(($"Share of {steps[0]}", $"{(values[i] / values[0] * 100.0):0.1}%", p.InkMuted));
                if (i > 0 && values[i - 1] > 0)
                    rows.Add(("Converted from the step before", $"{(values[i] / values[i - 1] * 100.0):0.1}%", p.InkMuted));
                for (var k = 0; k < segments.Count; k++)
                {
                    var segVal = i < segments[k].Values.Count ? segments[k].Values[i] : null;
                    rows.Add((segments[k].Name, segVal is double sv ? DashboardFormat.FormatNumber(sv, fmt) : "—", p.SeriesAt(k)));
                }
                return (steps[i], rows);
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _hitRects.Clear();
            var n = steps.Count;
            if (n == 0 || values[0] <= 0 || Bounds.Width < 80 || Bounds.Height < 60) return;

            if (ShouldRenderVerticalFunnel(Bounds.Width))
                RenderVerticalFunnel(context);
            else
                RenderHorizontalBars(context);
        }

        private (double Rate, double Change) StepRate(int i)
        {
            var baseVal = _basis == "start" ? values[0] : values[i - 1];
            return (baseVal > 0 ? values[i] / baseVal : 0, values[i] - baseVal);
        }

        private List<string> StepRateLabels()
        {
            var raw = new List<double>(Math.Max(0, steps.Count - 1));
            for (var i = 1; i < steps.Count; i++)
                raw.Add(StepRate(i).Rate * 100.0);
            return FormatFunnelPercentColumn(raw);
        }

        private static void DrawBiggestDropBadge(DrawingContext context, double x, double y, DashboardPalette pal)
        {
            var ft = MeasureText("Biggest drop", 11, FontWeight.Medium, pal.Surface);
            var w = 7 + 6 + 5 + ft.Width + 7;
            const double h = 18;
            var rect = new global::Avalonia.Rect(x, y, w, h);
            context.DrawRectangle(OpenUITheme.Brush(pal.Ink), null, rect, 5, 5);
            context.DrawEllipse(OpenUITheme.Brush(pal.BadMark), null, new Point(x + 10, y + h / 2.0), 3, 3);
            context.DrawText(ft, new Point(x + 18, y + (h - ft.Height) / 2.0));
        }

        private void RenderVerticalFunnel(DrawingContext context)
        {
            var n = steps.Count;
            var w = Bounds.Width;
            var col = w / n;
            var flat = col * 0.58;
            const double headH = 44.0;
            const double footH = 26.0;
            var plotH = Math.Max(FunnelPlotMinHeight, Bounds.Height - headH - footH);
            var yPlotTop = headH;
            var yPlotBottom = yPlotTop + plotH;
            var top = values[0];
            var prevTop = showPrevious && previous.Count > 0 && previous[0] is double pt ? pt : 0;

            double BlockHeight(double v) => Math.Max(6.0, (v / top) * Math.Max(20.0, plotH - 18.0));

            // Header row: step name + formatted count per column
            for (var i = 0; i < n; i++)
            {
                var hx = i * col;
                var nameFt = MeasureText(steps[i], 13, FontWeight.Medium, p.Ink);
                nameFt.MaxTextWidth = Math.Max(16, col - 8);
                nameFt.MaxLineCount = 1;
                nameFt.Trimming = TextTrimming.CharacterEllipsis;
                context.DrawText(nameFt, new Point(hx, 0));

                var cntFt = MeasureText(DashboardFormat.FormatNumber(values[i], fmt), 12, FontWeight.Normal, p.InkMuted);
                context.DrawText(cntFt, new Point(hx, 18));
            }

            var dotBrush = GetTiledTextureBrush(Colors.Black, 0, p.IsDark ? (byte)38 : (byte)22);
            var dividerPen = new Pen(OpenUITheme.Brush(p.Surface), 2.0);
            var seriesCol = p.SeriesAt(0);
            var prevPen = new Pen(OpenUITheme.Brush(Color.FromArgb(178, p.InkSecondary.R, p.InkSecondary.G, p.InkSecondary.B)), 1.5)
            {
                DashStyle = new DashStyle([3, 3], 0)
            };
            var rateLabels = StepRateLabels();
            var worst = _basis == "step" ? ComputeFunnelBiggestDropIndex(values) : null;

            for (var i = 0; i < n; i++)
            {
                var x0 = i * col;
                var x1 = i == n - 1 ? w : x0 + flat;
                var h = BlockHeight(values[i]);
                var y0 = yPlotBottom - h;
                var colOpacity = 1.0 - i * (0.5 / Math.Max(n - 1, 1));
                var hoverDim = (_hoverIdx >= 0 && _hoverIdx != i) ? 0.55 : 1.0;

                using (context.PushOpacity(hoverDim))
                {
                    if (segments.Count > 0)
                    {
                        var segTotal = Math.Max(1e-6, segments.Sum(s => i < s.Values.Count ? (s.Values[i] ?? 0) : 0));
                        var at = y0;
                        for (var k = 0; k < segments.Count; k++)
                        {
                            var sv = i < segments[k].Values.Count ? (segments[k].Values[i] ?? 0) : 0;
                            var sh = (sv / segTotal) * h;
                            var drawH = Math.Max(0, sh - (k < segments.Count - 1 ? 1.0 : 0.0));
                            var segRect = new global::Avalonia.Rect(x0, at, Math.Max(0, x1 - x0), drawH);
                            context.FillRectangle(OpenUITheme.Brush(p.SeriesAt(k)), segRect);
                            context.FillRectangle(dotBrush, segRect);
                            at += sh;
                        }
                    }
                    else
                    {
                        var blockRect = new global::Avalonia.Rect(x0, y0, Math.Max(0, x1 - x0), h);
                        var fillCol = Color.FromArgb((byte)Math.Round(colOpacity * 255), seriesCol.R, seriesCol.G, seriesCol.B);
                        context.FillRectangle(OpenUITheme.Brush(fillCol), blockRect);
                        context.FillRectangle(dotBrush, blockRect);
                    }

                    // Smooth S-curve taper into next step
                    if (i < n - 1)
                    {
                        var nh = BlockHeight(values[i + 1]);
                        var ny0 = yPlotBottom - nh;
                        var x2 = (i + 1) * col;
                        var mid = (x1 + x2) / 2.0;

                        var taperGeo = new StreamGeometry();
                        using (var gc = taperGeo.Open())
                        {
                            gc.BeginFigure(new Point(x1, y0), true);
                            gc.CubicBezierTo(new Point(mid, y0), new Point(mid, ny0), new Point(x2, ny0));
                            gc.LineTo(new Point(x2, yPlotBottom));
                            gc.LineTo(new Point(x1, yPlotBottom));
                            gc.EndFigure(true);
                        }

                        var taperCol = segments.Count > 0
                            ? Color.FromArgb(15, p.Ink.R, p.Ink.G, p.Ink.B)
                            : Color.FromArgb((byte)Math.Round(colOpacity * 0.32 * 255), seriesCol.R, seriesCol.G, seriesCol.B);
                        context.DrawGeometry(OpenUITheme.Brush(taperCol), null, taperGeo);
                    }

                    if (showPrevious && prevTop > 0 && i < previous.Count && previous[i] is double pv)
                    {
                        var ph = BlockHeight(pv * (top / prevTop));
                        var py0 = yPlotBottom - ph;
                        if (x1 - x0 > 6)
                        {
                            context.DrawLine(prevPen, new Point(x0 + 2, py0), new Point(x1 - 2, py0));
                            context.DrawLine(prevPen, new Point(x0 + 2, yPlotBottom), new Point(x1 - 2, yPlotBottom));
                        }
                    }
                }

                _hitRects.Add(new global::Avalonia.Rect(x0, yPlotTop, col, plotH));
            }

            // Draw crisp 2px vertical surface dividers BEFORE rate labels and Biggest drop badge so overlay chips stay intact.
            for (var i = 1; i < n; i++)
            {
                var gx = i * col;
                context.DrawLine(dividerPen, new Point(gx, yPlotTop), new Point(gx, yPlotBottom));
            }

            // Step conversion rate labels and Biggest drop chip rendered on top of dividers.
            for (var i = 1; i < n; i++)
            {
                var x0 = i * col;
                var y0 = yPlotBottom - BlockHeight(values[i]);
                var rateStr = rateLabels[i - 1];
                var rateFt = MeasureText(rateStr, 12, FontWeight.SemiBold, p.InkSecondary);
                context.DrawText(rateFt, new Point(x0 + 2, y0 - 20));
                if (worst == i)
                    DrawBiggestDropBadge(context, x0 + 2 + rateFt.Width + 6, y0 - 21, p);
            }

            // Bottom drop-off counts under each taper
            for (var i = 1; i < n; i++)
            {
                var (_, change) = StepRate(i);
                var deltaText = FormatFunnelDelta(change, fmt);
                var deltaColor = change <= 0 ? p.Bad : p.InkSecondary;
                var deltaFt = MeasureText(deltaText, 12, FontWeight.Medium, deltaColor);
                var dx = Math.Max(0, (i - 0.42) * col + 8);
                context.DrawText(deltaFt, new Point(dx, yPlotBottom + 8));
            }
        }

        private void RenderHorizontalBars(DrawingContext context)
        {
            var n = steps.Count;
            var w = Bounds.Width;
            var leftW = Math.Clamp(w * 0.25, 110, 175);
            const double colGap = 12.0;
            var barX = leftW + colGap;
            var trackW = Math.Max(40.0, w - barX - FunnelRateRoom);
            const double rowH = 22.0;
            const double linkH = 32.0;
            var top = values[0];
            var prevTop = showPrevious && previous.Count > 0 && previous[0] is double pt ? pt : 0;

            var rateLabels = StepRateLabels();
            var worst = _basis == "step" ? ComputeFunnelBiggestDropIndex(values) : null;
            var dotBrush = GetTiledTextureBrush(Colors.Black, 0, p.IsDark ? (byte)38 : (byte)22);
            var seriesCol = p.SeriesAt(0);
            var prevPen = new Pen(OpenUITheme.Brush(Color.FromArgb(140, p.InkSecondary.R, p.InkSecondary.G, p.InkSecondary.B)), 2.0)
            {
                DashStyle = new DashStyle([3, 3], 0)
            };

            var y = 0.0;
            for (var i = 0; i < n; i++)
            {
                var share = Math.Clamp(values[i] / top, 0.006, 1.0);
                var colOpacity = 1.0 - i * (0.5 / Math.Max(n - 1, 1));

                // Connector gap from previous bar to current bar
                if (i > 0)
                {
                    var prevShare = Math.Clamp(values[i - 1] / top, 0.006, 1.0);
                    var a = Math.Max(prevShare * trackW, 2.0);
                    var b = Math.Max(share * trackW, 2.0);

                    var linkGeo = new StreamGeometry();
                    using (var gc = linkGeo.Open())
                    {
                        gc.BeginFigure(new Point(barX, y), true);
                        gc.LineTo(new Point(barX + a, y));
                        gc.CubicBezierTo(new Point(barX + a, y + linkH * 0.5), new Point(barX + b, y + linkH * 0.5), new Point(barX + b, y + linkH));
                        gc.LineTo(new Point(barX, y + linkH));
                        gc.EndFigure(true);
                    }

                    var endCol = segments.Count > 0 ? p.SeriesAt(segments.Count - 1) : seriesCol;
                    var endAlpha = segments.Count > 0
                        ? (byte)41
                        : (byte)Math.Round((1.0 - (i - 1) * (0.5 / Math.Max(n - 1, 1))) * 0.18 * 255);
                    var gradBrush = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(new Point(barX, y), RelativeUnit.Absolute),
                        EndPoint = new RelativePoint(new Point(barX + Math.Max(a, b), y), RelativeUnit.Absolute),
                        GradientStops =
                        {
                            new GradientStop(Color.FromArgb(13, p.Ink.R, p.Ink.G, p.Ink.B), 0.0),
                            new GradientStop(Color.FromArgb(endAlpha, endCol.R, endCol.G, endCol.B), 1.0)
                        }
                    };
                    context.DrawGeometry(gradBrush, null, linkGeo);

                    var (_, change) = StepRate(i);
                    var deltaText = FormatFunnelDelta(change, fmt);
                    var deltaColor = change <= 0 ? p.Bad : p.InkSecondary;
                    var deltaFt = MeasureText(deltaText, 12, FontWeight.Medium, deltaColor);
                    var textY = y + (linkH - deltaFt.Height) / 2.0;
                    context.DrawText(deltaFt, new Point(barX + 10, textY));
                    if (worst == i)
                        DrawBiggestDropBadge(context, barX + 10 + deltaFt.Width + 6, y + (linkH - 18) / 2.0, p);

                    y += linkH;
                }

                // Row labels: Name left, formatted count right
                var valFt = MeasureText(DashboardFormat.FormatNumber(values[i], fmt), 12, FontWeight.Normal, p.InkMuted);
                var nameFt = MeasureText(steps[i], 13, FontWeight.Medium, p.Ink);
                nameFt.MaxTextWidth = Math.Max(20, leftW - valFt.Width - 12);
                nameFt.MaxLineCount = 1;
                nameFt.Trimming = TextTrimming.CharacterEllipsis;
                context.DrawText(nameFt, new Point(0, y + (rowH - nameFt.Height) / 2.0));
                context.DrawText(valFt, new Point(Math.Max(0, leftW - valFt.Width), y + (rowH - valFt.Height) / 2.0));

                // Background track + filled bar + texture + rate
                var barRectBg = new global::Avalonia.Rect(barX, y + 1, trackW, 20);
                context.FillRectangle(OpenUITheme.Brush(p.SurfaceSubtle), barRectBg);

                var fillW = Math.Max(share * trackW, 2.0);
                var hoverDim = (_hoverIdx >= 0 && _hoverIdx != i) ? 0.55 : 1.0;
                using (context.PushOpacity(hoverDim))
                {
                    if (segments.Count > 0)
                    {
                        var segTotal = Math.Max(1e-6, segments.Sum(s => i < s.Values.Count ? (s.Values[i] ?? 0) : 0));
                        var sx = barX;
                        for (var k = 0; k < segments.Count; k++)
                        {
                            var sv = i < segments[k].Values.Count ? (segments[k].Values[i] ?? 0) : 0;
                            var sw = Math.Max(2.0, (sv / segTotal) * fillW);
                            var segRect = new global::Avalonia.Rect(sx, y + 1, sw, 20);
                            context.FillRectangle(OpenUITheme.Brush(p.SeriesAt(k)), segRect);
                            context.FillRectangle(dotBrush, segRect);
                            sx += sw + 2.0;
                        }
                    }
                    else
                    {
                        var fillCol = Color.FromArgb((byte)Math.Round(colOpacity * 255), seriesCol.R, seriesCol.G, seriesCol.B);
                        var fillRect = new global::Avalonia.Rect(barX, y + 1, fillW, 20);
                        context.FillRectangle(OpenUITheme.Brush(fillCol), fillRect);
                        context.FillRectangle(dotBrush, fillRect);
                    }

                    if (showPrevious && prevTop > 0 && i < previous.Count && previous[i] is double pv)
                    {
                        var px = barX + Math.Clamp(pv / prevTop, 0, 1) * trackW;
                        context.DrawLine(prevPen, new Point(px, y + 4), new Point(px, y + 18));
                    }
                }

                if (i > 0)
                {
                    var rateFt = MeasureText(rateLabels[i - 1], 12, FontWeight.SemiBold, p.InkSecondary);
                    context.DrawText(rateFt, new Point(barX + fillW + 8, y + (rowH - rateFt.Height) / 2.0));
                }

                _hitRects.Add(new global::Avalonia.Rect(0, y, w, rowH));
                y += rowH;
            }
        }
    }

    // ── Flow (Sankey Diagram) ──

    private static readonly global::System.Text.RegularExpressions.Regex s_flowLossRegex =
        new(@"\b(drop|dropped|exit|exited|lost|churn|churned|bounce|bounced|abandon)", global::System.Text.RegularExpressions.RegexOptions.IgnoreCase | global::System.Text.RegularExpressions.RegexOptions.Compiled);

    internal sealed record SankeyLinkInput(string From, string To, double Value, double? Previous);

    internal sealed record SankeyNodeLayout(
        string Name,
        int Index,
        int Layer,
        bool IsEntry,
        bool IsExit,
        bool IsLoss,
        double Total,
        double? PreviousTotal,
        double ShareOfEntered,
        Color Color,
        int Texture,
        global::Avalonia.Rect Rect);

    internal sealed record SankeyLinkLayout(
        int Index,
        int FromIndex,
        int ToIndex,
        double Value,
        double? Previous,
        Point P0,
        Point P1,
        double Thickness,
        Color Color,
        int Texture);

    private static Control BuildFlowSankey(OpenUINode el, OpenUIRenderContext ctx)
    {
        var fromList = DashboardHelpers.ToStrings(el.GetProp("from"));
        var toList = DashboardHelpers.ToStrings(el.GetProp("to"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var prevList = DashboardHelpers.ToNullableNumbers(el.GetProp("previous"));
        var n = Math.Min(fromList.Count, Math.Min(toList.Count, values.Count));
        var links = new List<FlowLinkEntry>(n);
        for (var i = 0; i < n; i++)
            links.Add(new FlowLinkEntry(fromList[i], toList[i], values[i], i < prevList.Count ? prevList[i] : null));

        return new Controls.FlowChart
        {
            ThemeOverride = ctx.Theme,
            Links = links,
            ShowCompare = DashboardHelpers.IsCompareEnabled(ctx),
            CompareLabel = DashboardHelpers.CompareLabel(ctx),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderFlowSankeyCore(
        List<string> fromList,
        List<string> toList,
        List<double> values,
        List<double?> prevList,
        OpenUIValue? fmt,
        bool showCompare,
        string compareLabel,
        DashboardPalette p)
    {
        var effectiveFmt = fmt is null or OpenUINull ? OpenUIValue.FromString("number") : fmt;

        // Guard against invalid numbers, self-loops, and cycles (matches official Flow.tsx reaches check).
        var adj = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        bool Reaches(string from, string to, HashSet<string> seen)
        {
            if (string.Equals(from, to, StringComparison.Ordinal)) return true;
            if (!seen.Add(from) || !adj.TryGetValue(from, out var nexts)) return false;
            foreach (var step in nexts)
                if (Reaches(step, to, seen)) return true;
            return false;
        }

        var links = new List<SankeyLinkInput>();
        var n = Math.Min(fromList.Count, Math.Min(toList.Count, values.Count));
        for (var i = 0; i < n; i++)
        {
            var f = fromList[i];
            var t = toList[i];
            var v = values[i];
            if (string.IsNullOrWhiteSpace(f) || string.IsNullOrWhiteSpace(t) || !double.IsFinite(v) || v <= 0)
                continue;
            if (Reaches(t, f, new HashSet<string>(StringComparer.Ordinal)))
                continue;
            if (!adj.TryGetValue(f, out var set)) adj[f] = set = new HashSet<string>(StringComparer.Ordinal);
            set.Add(t);
            double? prevVal = i < prevList.Count && prevList[i] is double pv && double.IsFinite(pv) ? pv : null;
            links.Add(new SankeyLinkInput(f, t, v, prevVal));
        }

        if (links.Count == 0)
        {
            return new TextBlock
            {
                Text = "No flow data available",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24)
            };
        }

        var showPrevious = showCompare && links.All(l => l.Previous.HasValue);
        var plot = new SankeyFlowControl(links, effectiveFmt, showPrevious, compareLabel, p);
        return WithFloatingTooltip(plot, pos => plot.HitTest(pos), p);
    }

    internal static (List<SankeyNodeLayout> Nodes, List<SankeyLinkLayout> Links, double Entered) ComputeSankeyLayout(
        IReadOnlyList<SankeyLinkInput> links,
        DashboardPalette p,
        double width,
        double height)
    {
        if (links.Count == 0 || width < 80 || height < 60)
            return ([], [], 0);

        var names = new List<string>();
        var nameToIdx = new Dictionary<string, int>(StringComparer.Ordinal);
        int IndexOf(string name)
        {
            if (nameToIdx.TryGetValue(name, out var idx)) return idx;
            idx = names.Count;
            names.Add(name);
            nameToIdx[name] = idx;
            return idx;
        }

        var indexedLinks = new List<(int LinkIdx, int Src, int Dst, double Val, double? Prev)>(links.Count);
        for (var i = 0; i < links.Count; i++)
        {
            var l = links[i];
            indexedLinks.Add((i, IndexOf(l.From), IndexOf(l.To), l.Value, l.Previous));
        }

        var nodeCount = names.Count;
        var inbound = new double[nodeCount];
        var outbound = new double[nodeCount];
        var inboundPrev = new double[nodeCount];
        var outboundPrev = new double[nodeCount];
        var hasPrevAll = links.All(l => l.Previous.HasValue);

        foreach (var (_, s, d, v, pv) in indexedLinks)
        {
            outbound[s] += v;
            inbound[d] += v;
            if (hasPrevAll && pv is double pval)
            {
                outboundPrev[s] += pval;
                inboundPrev[d] += pval;
            }
        }

        // Longest path depth, with all terminal nodes (outbound == 0) pinned to the rightmost column.
        var depth = new int[nodeCount];
        for (var pass = 0; pass < nodeCount; pass++)
        {
            foreach (var (_, s, d, _, _) in indexedLinks)
                depth[d] = Math.Max(depth[d], depth[s] + 1);
        }
        var maxLayer = Math.Max(1, depth.Max());
        for (var i = 0; i < nodeCount; i++)
        {
            if (outbound[i] <= 0)
                depth[i] = maxLayer;
        }

        var byLayer = Enumerable.Range(0, maxLayer + 1)
            .Select(l => Enumerable.Range(0, nodeCount).Where(i => depth[i] == l).ToList())
            .Where(list => list.Count > 0)
            .ToList();
        var colCount = byLayer.Count;

        // Entry colors: categorical seriesColor(entry + 1); downstream steps: seriesColor(0); loss nodes: MUTED_COLOR.
        var entryIndices = Enumerable.Range(0, nodeCount).Where(i => inbound[i] <= 0).ToList();
        var entered = Math.Max(1e-6, entryIndices.Sum(i => outbound[i]));
        var nodeColors = new Color[nodeCount];
        var nodeTextures = new int[nodeCount];
        for (var i = 0; i < nodeCount; i++)
        {
            if (s_flowLossRegex.IsMatch(names[i]))
            {
                nodeColors[i] = p.MutedMark;
                nodeTextures[i] = 5;
            }
            else
            {
                var eIdx = entryIndices.IndexOf(i);
                if (eIdx == -1)
                {
                    nodeColors[i] = p.SeriesAt(0);
                    nodeTextures[i] = 0;
                }
                else
                {
                    nodeColors[i] = p.SeriesAt(eIdx + 1);
                    nodeTextures[i] = (eIdx + 1) % 6;
                }
            }
        }

        const double padX = 8.0;
        const double padY = 12.0;
        const double nodeW = 6.0;
        const double nodePadding = 24.0;
        var usableW = Math.Max(40.0, width - padX * 2 - nodeW);
        var usableH = Math.Max(40.0, height - padY * 2);

        double ValueOf(int i) => Math.Max(inbound[i], outbound[i]);

        var scaleY = double.PositiveInfinity;
        foreach (var layerNodes in byLayer)
        {
            var sumVal = layerNodes.Sum(ValueOf);
            if (sumVal <= 0) continue;
            var room = Math.Max(20.0, usableH - Math.Max(0, layerNodes.Count - 1) * nodePadding);
            scaleY = Math.Min(scaleY, room / sumVal);
        }
        if (double.IsInfinity(scaleY) || scaleY <= 0) scaleY = 1.0;

        var nodeX = new double[nodeCount];
        var nodeY = new double[nodeCount];
        var nodeH = new double[nodeCount];
        for (var c = 0; c < colCount; c++)
        {
            var col = byLayer[c];
            var x = padX + (colCount <= 1 ? 0 : usableW * c / (colCount - 1));
            for (var r = 0; r < col.Count; r++)
            {
                var idx = col[r];
                nodeX[idx] = x;
                nodeH[idx] = Math.Max(4.0, ValueOf(idx) * scaleY);
                nodeY[idx] = padY + r;
            }
        }

        // Exact Recharts Sankey vertical relaxation: ResolveCollisions + 64 iterations of RelaxRightToLeft / RelaxLeftToRight.
        void ResolveCollisions()
        {
            for (var c = 0; c < colCount; c++)
            {
                var col = byLayer[c];
                col.Sort((a, b) => nodeY[a].CompareTo(nodeY[b]));
                var y0 = padY;
                foreach (var idx in col)
                {
                    if (y0 > nodeY[idx]) nodeY[idx] = y0;
                    y0 = nodeY[idx] + nodeH[idx] + nodePadding;
                }
                y0 = padY + usableH + nodePadding;
                for (var k = col.Count - 1; k >= 0; k--)
                {
                    var cur = col[k];
                    var dy = nodeY[cur] + nodeH[cur] + nodePadding - y0;
                    if (dy > 0)
                    {
                        nodeY[cur] -= dy;
                        y0 = nodeY[cur];
                    }
                    else
                    {
                        break;
                    }
                }
            }
        }

        void RelaxRightToLeft(double alpha)
        {
            for (var c = colCount - 1; c >= 0; c--)
            {
                foreach (var idx in byLayer[c])
                {
                    var weightedSum = 0.0;
                    var weightTotal = 0.0;
                    foreach (var (_, s, d, v, _) in indexedLinks)
                    {
                        if (s != idx) continue;
                        var dyCenter = nodeY[d] + nodeH[d] / 2.0;
                        weightedSum += dyCenter * v;
                        weightTotal += v;
                    }
                    if (weightTotal > 0)
                    {
                        var curCenter = nodeY[idx] + nodeH[idx] / 2.0;
                        nodeY[idx] += (weightedSum / weightTotal - curCenter) * alpha;
                    }
                }
            }
        }

        void RelaxLeftToRight(double alpha)
        {
            for (var c = 0; c < colCount; c++)
            {
                foreach (var idx in byLayer[c])
                {
                    var weightedSum = 0.0;
                    var weightTotal = 0.0;
                    foreach (var (_, s, d, v, _) in indexedLinks)
                    {
                        if (d != idx) continue;
                        var syCenter = nodeY[s] + nodeH[s] / 2.0;
                        weightedSum += syCenter * v;
                        weightTotal += v;
                    }
                    if (weightTotal > 0)
                    {
                        var curCenter = nodeY[idx] + nodeH[idx] / 2.0;
                        nodeY[idx] += (weightedSum / weightTotal - curCenter) * alpha;
                    }
                }
            }
        }

        ResolveCollisions();
        var alpha = 1.0;
        for (var iter = 1; iter <= 64; iter++)
        {
            alpha *= 0.99;
            RelaxRightToLeft(alpha);
            ResolveCollisions();
            RelaxLeftToRight(alpha);
            ResolveCollisions();
        }

        var nodeLayouts = new List<SankeyNodeLayout>(nodeCount);
        for (var i = 0; i < nodeCount; i++)
        {
            var val = ValueOf(i);
            double? prevTot = hasPrevAll ? Math.Max(inboundPrev[i], outboundPrev[i]) : null;
            nodeLayouts.Add(new SankeyNodeLayout(
                names[i],
                i,
                depth[i],
                inbound[i] <= 0,
                outbound[i] <= 0,
                s_flowLossRegex.IsMatch(names[i]),
                val,
                prevTot,
                (val / entered) * 100.0,
                nodeColors[i],
                nodeTextures[i],
                new global::Avalonia.Rect(nodeX[i], nodeY[i], nodeW, nodeH[i])));
        }

        // Order each node's outgoing links by target Y and incoming links by source Y to eliminate ribbon twists.
        var outCursor = new double[nodeCount];
        var inCursor = new double[nodeCount];
        var outY0 = new double[indexedLinks.Count];
        var inY1 = new double[indexedLinks.Count];

        for (var s = 0; s < nodeCount; s++)
        {
            var outgoingOrder = indexedLinks
                .Where(l => l.Src == s)
                .OrderBy(l => nodeY[l.Dst] + nodeH[l.Dst] / 2.0);
            foreach (var l in outgoingOrder)
            {
                var thick = l.Val * scaleY;
                outY0[l.LinkIdx] = nodeY[s] + outCursor[s] + thick / 2.0;
                outCursor[s] += thick;
            }
        }
        for (var d = 0; d < nodeCount; d++)
        {
            var incomingOrder = indexedLinks
                .Where(l => l.Dst == d)
                .OrderBy(l => nodeY[l.Src] + nodeH[l.Src] / 2.0);
            foreach (var l in incomingOrder)
            {
                var thick = l.Val * scaleY;
                inY1[l.LinkIdx] = nodeY[d] + inCursor[d] + thick / 2.0;
                inCursor[d] += thick;
            }
        }

        var linkLayouts = new List<SankeyLinkLayout>(indexedLinks.Count);
        foreach (var (linkIdx, s, d, v, pv) in indexedLinks)
        {
            var srcNode = nodeLayouts[s];
            var dstNode = nodeLayouts[d];
            var thick = Math.Max(1.0, v * scaleY);
            var isLossTarget = s_flowLossRegex.IsMatch(dstNode.Name);
            var linkColor = isLossTarget ? p.MutedMark : srcNode.Color;
            var linkTex = isLossTarget ? 5 : srcNode.Texture;
            linkLayouts.Add(new SankeyLinkLayout(
                linkIdx,
                s,
                d,
                v,
                pv,
                new Point(srcNode.Rect.Right, outY0[linkIdx]),
                new Point(dstNode.Rect.Left, inY1[linkIdx]),
                thick,
                linkColor,
                linkTex));
        }

        return (nodeLayouts, linkLayouts, entered);
    }

    private sealed class SankeyFlowControl(
        List<SankeyLinkInput> links,
        OpenUIValue fmt,
        bool showPrevious,
        string compareLabel,
        DashboardPalette p) : Control
    {
        private List<SankeyNodeLayout> _nodes = [];
        private List<SankeyLinkLayout> _links = [];
        private double _entered = 1.0;
        private int _hoverNode = -1;
        private int _hoverLink = -1;

        protected override Size MeasureOverride(Size availableSize)
        {
            var w = double.IsInfinity(availableSize.Width) ? 480 : availableSize.Width;
            // Match Funnel / Flow paired row height so Sankey stays tall and proportional.
            var baseH = 412.0;
            var h = !double.IsInfinity(availableSize.Height) && availableSize.Height > baseH
                ? availableSize.Height
                : baseH;
            return new Size(w, h);
        }

        private static bool IsPointNearBezier(Point pos, Point p0, Point p1, double halfWidth)
        {
            if (pos.X < p0.X - 2 || pos.X > p1.X + 2) return false;
            var c1X = p0.X + (p1.X - p0.X) * 0.5;
            var c2X = c1X;
            var tol = Math.Max(halfWidth + 3.0, 6.0);
            for (var s = 0; s <= 24; s++)
            {
                var t = s / 24.0;
                var u = 1.0 - t;
                var bx = u * u * u * p0.X + 3 * u * u * t * c1X + 3 * u * t * t * c2X + t * t * t * p1.X;
                var by = u * u * u * p0.Y + 3 * u * u * t * p0.Y + 3 * u * t * t * p1.Y + t * t * t * p1.Y;
                if (Math.Abs(pos.X - bx) <= Math.Max(8.0, (p1.X - p0.X) / 20.0) && Math.Abs(pos.Y - by) <= tol)
                    return true;
            }
            return false;
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            for (var i = 0; i < _nodes.Count; i++)
            {
                var nd = _nodes[i];
                if (!nd.Rect.Inflate(6).Contains(pos)) continue;
                if (_hoverNode != nd.Index || _hoverLink != -1)
                {
                    _hoverNode = nd.Index;
                    _hoverLink = -1;
                    InvalidateVisual();
                }

                var lost = _links.Where(l => l.FromIndex == nd.Index && _nodes[l.ToIndex].IsLoss).Sum(l => l.Value);
                var outbound = _links.Where(l => l.FromIndex == nd.Index).Sum(l => l.Value);
                var onward = outbound - lost;
                var rows = new List<(string, string, Color)>
                {
                    (nd.IsEntry ? "Entered" : "In", DashboardFormat.FormatNumber(nd.Total, fmt), nd.Color)
                };
                if (onward > 0 && nd.Total > 0)
                    rows.Add(("Moved on", $"{(onward / nd.Total * 100):0.1}%  {DashboardFormat.FormatNumber(onward, fmt)}", p.SeriesAt(0)));
                if (lost > 0 && nd.Total > 0)
                    rows.Add(("Lost", $"{(lost / nd.Total * 100):0.1}%  {DashboardFormat.FormatNumber(lost, fmt)}", p.MutedMark));
                if (showPrevious && nd.PreviousTotal is double pt)
                    rows.Add((compareLabel, DashboardFormat.FormatNumber(pt, fmt), p.InkSecondary));
                return (nd.Name, rows);
            }

            for (var i = 0; i < _links.Count; i++)
            {
                var lk = _links[i];
                if (!IsPointNearBezier(pos, lk.P0, lk.P1, lk.Thickness / 2.0)) continue;
                if (_hoverLink != lk.Index || _hoverNode != -1)
                {
                    _hoverLink = lk.Index;
                    _hoverNode = -1;
                    InvalidateVisual();
                }

                var src = _nodes[lk.FromIndex];
                var dst = _nodes[lk.ToIndex];
                var share = src.Total > 0 ? (lk.Value / src.Total) * 100.0 : 0.0;
                var rows = new List<(string, string, Color)>
                {
                    (src.Name, DashboardFormat.FormatNumber(src.Total, fmt), src.Color),
                    ($"To {dst.Name}", $"{share:0.1}%  {DashboardFormat.FormatNumber(lk.Value, fmt)}", dst.Color)
                };
                if (showPrevious && lk.Previous is double lp)
                    rows.Add((compareLabel, DashboardFormat.FormatNumber(lp, fmt), p.InkSecondary));
                return ($"{src.Name} → {dst.Name}", rows);
            }

            if (_hoverNode != -1 || _hoverLink != -1)
            {
                _hoverNode = -1;
                _hoverLink = -1;
                InvalidateVisual();
            }
            return null;
        }

        private bool IsLinkLit(SankeyLinkLayout lk)
        {
            if (_hoverNode >= 0) return lk.FromIndex == _hoverNode || lk.ToIndex == _hoverNode;
            return _hoverLink < 0 || _hoverLink == lk.Index;
        }

        private bool IsNodeLit(SankeyNodeLayout nd)
        {
            if (_hoverNode >= 0)
            {
                return nd.Index == _hoverNode || _links.Any(l =>
                    (l.FromIndex == _hoverNode && l.ToIndex == nd.Index) ||
                    (l.ToIndex == _hoverNode && l.FromIndex == nd.Index));
            }
            if (_hoverLink >= 0)
            {
                var active = _links.FirstOrDefault(l => l.Index == _hoverLink);
                return active is not null && (active.FromIndex == nd.Index || active.ToIndex == nd.Index);
            }
            return true;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            if (links.Count == 0 || Bounds.Width < 120 || Bounds.Height < 80)
            {
                _nodes = [];
                _links = [];
                return;
            }

            (_nodes, _links, _entered) = ComputeSankeyLayout(links, p, Bounds.Width, Bounds.Height);
            var anyHover = _hoverNode >= 0 || _hoverLink >= 0;

            // Render links first: base fill (0.28 rest / 0.50 lit / 0.10 dim) + 30% fading source texture.
            foreach (var lk in _links)
            {
                var lit = IsLinkLit(lk);
                var strokeOp = !anyHover ? 0.28 : (lit ? 0.50 : 0.10);
                var baseAlpha = (byte)Math.Round(strokeOp * 255);
                var c1 = new Point(lk.P0.X + (lk.P1.X - lk.P0.X) * 0.5, lk.P0.Y);
                var c2 = new Point(lk.P0.X + (lk.P1.X - lk.P0.X) * 0.5, lk.P1.Y);
                var path = new StreamGeometry();
                using (var gc = path.Open())
                {
                    gc.BeginFigure(lk.P0, false);
                    gc.CubicBezierTo(c1, c2, lk.P1);
                }

                var col = lk.Color;
                context.DrawGeometry(null, new Pen(OpenUITheme.Brush(Color.FromArgb(baseAlpha, col.R, col.G, col.B)), lk.Thickness), path);

                var spanX = lk.P1.X - lk.P0.X;
                if (spanX > 6)
                {
                    var texOp = !anyHover || lit ? 1.0 : 0.35;
                    var texBrush = GetTiledTextureBrush(col, lk.Texture, p.IsDark ? (byte)96 : (byte)84);
                    var fadeMask = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(new Point(lk.P0.X, 0), RelativeUnit.Absolute),
                        EndPoint = new RelativePoint(new Point(lk.P1.X, 0), RelativeUnit.Absolute),
                        GradientStops =
                        {
                            new GradientStop(Color.FromArgb((byte)Math.Round(texOp * 255), 255, 255, 255), 0.0),
                            new GradientStop(Colors.Transparent, 0.30)
                        }
                    };
                    var maskBounds = new global::Avalonia.Rect(
                        lk.P0.X,
                        Math.Min(lk.P0.Y, lk.P1.Y) - lk.Thickness / 2.0 - 2.0,
                        spanX,
                        Math.Abs(lk.P1.Y - lk.P0.Y) + lk.Thickness + 4.0);
                    using (context.PushOpacityMask(fadeMask, maskBounds))
                        context.DrawGeometry(null, new Pen(texBrush, lk.Thickness), path);
                }
            }

            // Format node share percentages uniformly down all nodes using FormatFunnelPercentColumn.
            var pctTexts = FormatFunnelPercentColumn(_nodes.Select(nd => nd.ShareOfEntered).ToList());
            var haloPen = new Pen(OpenUITheme.Brush(p.Surface), 4.0) { LineJoin = PenLineJoin.Round };

            for (var i = 0; i < _nodes.Count; i++)
            {
                var nd = _nodes[i];
                var nodeOp = anyHover && !IsNodeLit(nd) ? 0.35 : 1.0;
                using (context.PushOpacity(nodeOp))
                {
                    context.DrawRectangle(OpenUITheme.Brush(nd.Color), null, nd.Rect, 3, 3);

                    var numStr = $"{DashboardFormat.FormatNumber(nd.Total, fmt)} · {pctTexts[i]}";
                    var nameFt = MeasureText(nd.Name, 12, FontWeight.Medium, p.Ink);
                    var numFt = MeasureText(numStr, 11, FontWeight.Normal, p.InkMuted);
                    const double gap = 6.0;
                    var totalW = nameFt.Width + gap + numFt.Width;
                    var tx = nd.IsExit ? nd.Rect.Left - 8.0 - totalW : nd.Rect.Right + 8.0;
                    tx = Math.Clamp(tx, 2.0, Math.Max(2.0, Bounds.Width - totalW - 2.0));
                    var nameY = nd.Rect.Top + (nd.Rect.Height - nameFt.Height) / 2.0;
                    var numY = nd.Rect.Top + (nd.Rect.Height - numFt.Height) / 2.0 + 0.5;

                    var namePos = new Point(tx, nameY);
                    var numPos = new Point(tx + nameFt.Width + gap, numY);
                    if (nameFt.BuildGeometry(namePos) is Geometry ng)
                        context.DrawGeometry(null, haloPen, ng);
                    if (numFt.BuildGeometry(numPos) is Geometry mg)
                        context.DrawGeometry(null, haloPen, mg);
                    context.DrawText(nameFt, namePos);
                    context.DrawText(numFt, numPos);
                }
            }
        }
    }

    // ── Cohorts & Heatmap ──

    internal static Control BuildRampKeyControl(string low, string high, Color[] stops, DashboardPalette p)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(new TextBlock
        {
            Text = low,
            FontSize = 12,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            VerticalAlignment = VerticalAlignment.Center
        });
        var swatches = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var col in stops)
        {
            swatches.Children.Add(new Border
            {
                Width = 18,
                Height = 8,
                CornerRadius = new CornerRadius(2),
                Background = OpenUITheme.Brush(col)
            });
        }
        row.Children.Add(swatches);
        row.Children.Add(new TextBlock
        {
            Text = high,
            FontSize = 12,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            VerticalAlignment = VerticalAlignment.Center
        });
        return row;
    }

    internal static (
        bool Sized,
        double TotalSize,
        double?[] AllAverages,
        double[] ReachedSizes,
        double MinAfterPeriod0,
        double MaxAfterPeriod0,
        string[,] PaddedPercentTexts,
        string?[] AllPaddedPercentTexts) ComputeCohortsSummary(
        IReadOnlyList<string> rows,
        IReadOnlyList<string> cols,
        double?[,] grid,
        IReadOnlyList<double?> sizes,
        OpenUIValue fmt)
    {
        var rowCount = rows.Count;
        var colCount = cols.Count;
        var isPct = string.Equals(DashboardFormat.Parse(fmt).Type, "percent", StringComparison.OrdinalIgnoreCase);
        var isSized = isPct && sizes.Any(s => s.HasValue);
        var totalSize = sizes.Sum(s => s ?? 0);

        var postZeroVals = new List<double>();
        for (var r = 0; r < rowCount; r++)
        {
            for (var c = 1; c < colCount; c++)
            {
                if (grid[r, c] is double v)
                    postZeroVals.Add(v);
            }
        }
        var minAfter0 = postZeroVals.Count > 0 ? postZeroVals.Min() : 0.0;
        var maxAfter0 = postZeroVals.Count > 0 ? postZeroVals.Max() : 100.0;

        var allAvgs = new double?[colCount];
        var reachedSizes = new double[colCount];
        if (isSized)
        {
            for (var c = 0; c < colCount; c++)
            {
                var weightSum = 0.0;
                var weightedVal = 0.0;
                for (var r = 0; r < rowCount; r++)
                {
                    if (sizes[r] is double sz && grid[r, c] is double v)
                    {
                        weightSum += sz;
                        weightedVal += sz * v;
                    }
                }
                reachedSizes[c] = weightSum;
                allAvgs[c] = weightSum > 0 ? Math.Round((weightedVal / weightSum) * 10.0) / 10.0 : null;
            }
        }

        // Pad decimals consistently down each period column (combining cohort rows + All cohorts summary row).
        var paddedGrid = new string[rowCount, colCount];
        var paddedAll = new string?[colCount];
        for (var c = 0; c < colCount; c++)
        {
            var colRawTexts = new List<string>();
            var rowSlots = new int[rowCount];
            for (var r = 0; r < rowCount; r++)
            {
                if (grid[r, c] is double v)
                {
                    rowSlots[r] = colRawTexts.Count;
                    colRawTexts.Add(DashboardFormat.FormatNumber(Math.Round(v * 10.0) / 10.0, fmt));
                }
                else
                {
                    rowSlots[r] = -1;
                }
            }
            var allSlot = -1;
            if (isSized && allAvgs[c] is double av)
            {
                allSlot = colRawTexts.Count;
                colRawTexts.Add(DashboardFormat.FormatNumber(av, fmt));
            }
            var padded = DashboardFormat.PadColumnDecimals(colRawTexts);
            for (var r = 0; r < rowCount; r++)
                paddedGrid[r, c] = rowSlots[r] >= 0 ? padded[rowSlots[r]] : string.Empty;
            if (allSlot >= 0)
                paddedAll[c] = padded[allSlot];
        }

        return (isSized, totalSize, allAvgs, reachedSizes, minAfter0, maxAfter0, paddedGrid, paddedAll);
    }

    private static Control BuildCohorts(OpenUINode el, OpenUIRenderContext ctx)
    {
        var showValues = el.GetBool("showValues");
        return new Controls.CohortsChart
        {
            ThemeOverride = ctx.Theme,
            Cohorts = DashboardHelpers.ToStrings(el.GetProp("cohorts")),
            Periods = DashboardHelpers.ToStrings(el.GetProp("periods")),
            Values = DashboardHelpers.ToNullableNumbers(el.GetProp("values")),
            Sizes = DashboardHelpers.ToNullableNumbers(el.GetProp("sizes")),
            ShowValues = showValues,
            ViewMode = (el.GetString("view") ?? "percent").ToLowerInvariant(),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderCohortsCore(
        List<string> cohortsRaw,
        List<string> periodsRaw,
        List<double?> valuesRaw,
        List<double?> sizesRaw,
        OpenUIValue? fmt,
        bool showValues,
        string view,
        DashboardPalette p)
    {
        var effectiveFmt = fmt is null or OpenUINull ? OpenUIValue.FromString("percent") : fmt;
        var initialView = showValues ? (string.IsNullOrWhiteSpace(view) ? "percent" : view.ToLowerInvariant()) : "none";

        var (rows, cols, grid) = DashboardHelpers.ToGrid(cohortsRaw, periodsRaw, valuesRaw);
        if (rows.Count == 0 || cols.Count == 0)
        {
            return new TextBlock
            {
                Text = "No cohort data available",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24)
            };
        }

        var sizes = rows.Select(r =>
        {
            var idx = cohortsRaw.IndexOf(r);
            return idx >= 0 && idx < sizesRaw.Count ? sizesRaw[idx] : null;
        }).ToList();

        var (isSized, totalSize, allAvgs, reachedSizes, minV, maxV, paddedGrid, paddedAll) =
            ComputeCohortsSummary(rows, cols, grid, sizes, effectiveFmt);

        var numFmt = OpenUIValue.FromString("number");
        var viewMode = !isSized && initialView == "people" ? "percent" : initialView;
        var host = new StackPanel { Spacing = 10 };

        // Header ViewSwitch ("Show: None | Percent | Count") portalled to Card top-right slot when inside a Card.
        var switchOpts = isSized
            ? new (string Value, string Label)[] { ("none", "None"), ("percent", "Percent"), ("people", "Count") }
            : new (string Value, string Label)[] { ("none", "None"), ("percent", "Percent") };
        var localSwitchFallback = new Border { HorizontalAlignment = HorizontalAlignment.Right, IsVisible = false };
        host.Children.Add(localSwitchFallback);

        var labelColW = Math.Clamp(Math.Max(11, rows.Max(r => r.Length)) * 7.0 + 20.0, 72.0, 180.0);
        var sizeColW = Math.Max(56.0, DashboardFormat.FormatNumber(totalSize, numFmt).Length * 7.5 + 18.0);
        var tGrid = new Grid { ClipToBounds = false, Margin = new Thickness(0, 4, 6, 6) };
        tGrid.ColumnDefinitions.Add(new ColumnDefinition(labelColW, GridUnitType.Pixel));
        if (isSized) tGrid.ColumnDefinitions.Add(new ColumnDefinition(sizeColW, GridUnitType.Pixel));
        for (var c = 0; c < cols.Count; c++) tGrid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star) { MinWidth = 52 });

        var colOffset = isSized ? 2 : 1;
        var rowIdx = 0;
        tGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        tGrid.Children.Add(new TextBlock
        {
            Text = "Cohort",
            FontSize = 12,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            Margin = new Thickness(0, 0, 6, 6)
        });
        if (isSized)
        {
            var szHdr = new TextBlock
            {
                Text = "Size",
                FontSize = 12,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(6, 0, 6, 6)
            };
            Grid.SetColumn(szHdr, 1);
            tGrid.Children.Add(szHdr);
        }
        for (var c = 0; c < cols.Count; c++)
        {
            var ch = new TextBlock
            {
                Text = cols[c],
                FontSize = 12,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 6)
            };
            Grid.SetColumn(ch, colOffset + c);
            tGrid.Children.Add(ch);
        }
        rowIdx++;

        var cellEntries = new List<(Border Border, TextBlock Text, string RowLabel, string PeriodLabel, double Value, Color Bg, int? People, double? Size, string PctText, string PeopleText)>();
        var emptyBg = Color.FromArgb(5, p.Ink.R, p.Ink.G, p.Ink.B);

        void AddDataRow(string rowLabel, double? sizeVal, bool isAllRow, Func<int, double?> getVal, Func<int, string> getPctText, int cohortRowPos)
        {
            const double cellH = 60.0;
            tGrid.RowDefinitions.Add(new RowDefinition(new GridLength(cellH)));

            var rLbl = new TextBlock
            {
                Text = rowLabel,
                FontSize = 12,
                FontWeight = isAllRow ? FontWeight.SemiBold : FontWeight.Medium,
                Foreground = OpenUITheme.Brush(p.Ink),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            Grid.SetRow(rLbl, rowIdx);
            tGrid.Children.Add(rLbl);

            if (isSized)
            {
                var sTb = new TextBlock
                {
                    Text = sizeVal.HasValue ? DashboardFormat.FormatNumber(sizeVal.Value, numFmt) : "—",
                    FontSize = 12,
                    FontWeight = isAllRow ? FontWeight.SemiBold : FontWeight.Normal,
                    Foreground = OpenUITheme.Brush(isAllRow ? p.Ink : p.InkMuted),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(6, 0)
                };
                Grid.SetRow(sTb, rowIdx);
                Grid.SetColumn(sTb, 1);
                tGrid.Children.Add(sTb);
            }

            var lastCol = cols.Count - 1;
            var lastCohortRow = rows.Count - 1;
            for (var c = 0; c < cols.Count; c++)
            {
                var firstCol = c == 0;
                var endCol = c == lastCol;
                var cr = isAllRow
                    ? new CornerRadius(firstCol ? 4 : 2, endCol ? 4 : 2, endCol ? 4 : 2, firstCol ? 4 : 2)
                    : new CornerRadius(
                        cohortRowPos == 0 && firstCol ? 4 : 2,
                        cohortRowPos == 0 && endCol ? 4 : 2,
                        cohortRowPos == lastCohortRow && endCol ? 4 : 2,
                        cohortRowPos == lastCohortRow && firstCol ? 4 : 2);

                var v = getVal(c);
                if (!v.HasValue)
                {
                    var emptyCell = new Border
                    {
                        Background = OpenUITheme.Brush(emptyBg),
                        CornerRadius = cr,
                        Margin = new Thickness(1.5)
                    };
                    Grid.SetRow(emptyCell, rowIdx);
                    Grid.SetColumn(emptyCell, colOffset + c);
                    tGrid.Children.Add(emptyCell);
                    continue;
                }

                var (cellBg, textCol) = c == 0
                    ? (p.SurfaceSubtle, p.Ink)
                    : p.SeqColors(v.Value, minV, maxV);
                var rowSize = isAllRow ? reachedSizes[c] : sizeVal;
                int? people = rowSize is double rs && string.Equals(DashboardFormat.Parse(effectiveFmt).Type, "percent", StringComparison.OrdinalIgnoreCase)
                    ? (int)Math.Round(rs * v.Value / 100.0)
                    : null;
                var pctText = getPctText(c);
                var peopleText = people is int pp ? DashboardFormat.FormatNumber(pp, numFmt, axis: true) : pctText;

                var cellTextBlock = new TextBlock
                {
                    FontSize = 12,
                    FontWeight = FontWeight.Normal,
                    Foreground = OpenUITheme.Brush(textCol),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var cellBorder = new Border
                {
                    Background = OpenUITheme.Brush(cellBg),
                    BorderBrush = Brushes.Transparent,
                    BorderThickness = new Thickness(2),
                    CornerRadius = cr,
                    Margin = new Thickness(1.5),
                    RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                    RenderTransform = new ScaleTransform(1.0, 1.0),
                    Child = cellTextBlock
                };
                Grid.SetRow(cellBorder, rowIdx);
                Grid.SetColumn(cellBorder, colOffset + c);
                tGrid.Children.Add(cellBorder);
                cellEntries.Add((cellBorder, cellTextBlock, rowLabel, cols[c], v.Value, cellBg, people, rowSize, pctText, peopleText));
            }
            rowIdx++;
        }

        if (isSized)
        {
            AddDataRow(
                "All cohorts",
                totalSize,
                isAllRow: true,
                c => allAvgs[c],
                c => paddedAll[c] ?? string.Empty,
                cohortRowPos: -1);
            tGrid.RowDefinitions.Add(new RowDefinition(new GridLength(8)));
            rowIdx++;
        }

        for (var r = 0; r < rows.Count; r++)
        {
            var rCapture = r;
            AddDataRow(
                rows[r],
                sizes[r],
                isAllRow: false,
                c => grid[rCapture, c],
                c => paddedGrid[rCapture, c],
                cohortRowPos: r);
        }

        void RefreshCellTexts()
        {
            foreach (var entry in cellEntries)
            {
                entry.Text.Text = viewMode == "none"
                    ? string.Empty
                    : (viewMode == "people" && entry.People.HasValue ? entry.PeopleText : entry.PctText);
            }
        }
        RefreshCellTexts();

        var viewSwitch = BuildViewSwitchControl("Show", switchOpts, viewMode, next =>
        {
            viewMode = next;
            RefreshCellTexts();
        }, p);
        AttachViewSwitchToCardOrFallback(host, viewSwitch, localSwitchFallback);

        if (cols.Count > 1)
        {
            Color[] rampStops = [p.Seq[0], p.Seq[2], p.Seq[4], p.Seq[6], p.Seq[8]];
            host.Children.Add(BuildRampKeyControl(
                DashboardFormat.FormatNumber(minV, effectiveFmt),
                DashboardFormat.FormatNumber(maxV, effectiveFmt),
                rampStops,
                p));
        }

        var tipWrap = AttachMatrixCellHoverAndTooltip(
            host,
            tGrid,
            cellEntries.Select(entry => (
                entry.Border,
                (Func<(string Title, List<(string Name, string Value, Color Dot)> Rows)>)(() =>
                {
                    var tipRows = new List<(string, string, Color)>
                    {
                        ("Retained", DashboardFormat.FormatNumber(entry.Value, effectiveFmt), entry.Bg)
                    };
                    if (entry.People is int ppl)
                        tipRows.Add(("People", DashboardFormat.FormatNumber(ppl, numFmt), p.InkMuted));
                    if (entry.Size is double sz)
                        tipRows.Add(("Cohort size", DashboardFormat.FormatNumber(sz, numFmt), p.InkMuted));
                    return ($"{entry.RowLabel} · {entry.PeriodLabel}", tipRows);
                }))).ToList(),
            p);

        host.Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = tipWrap
        });
        return host;
    }

    private static Grid AttachMatrixCellHoverAndTooltip(
        Control lifecycleHost,
        Grid tGrid,
        IReadOnlyList<(Border Cell, Func<(string Title, List<(string Name, string Value, Color Dot)> Rows)> TooltipFactory)> cells,
        DashboardPalette p)
    {
        Border? hoveredBorder = null;
        var scales = new double[cells.Count];
        Array.Fill(scales, 1.0);
        global::Avalonia.Threading.DispatcherTimer? animTimer = null;
        var lastTickUtc = DateTime.UtcNow;

        void EnsureAnimating()
        {
            if (animTimer is not null) return;
            lastTickUtc = DateTime.UtcNow;
            animTimer = new global::Avalonia.Threading.DispatcherTimer(
                TimeSpan.FromMilliseconds(16),
                global::Avalonia.Threading.DispatcherPriority.Render,
                (_, _) =>
                {
                    var now = DateTime.UtcNow;
                    var dt = Math.Clamp((now - lastTickUtc).TotalSeconds, 0.001, 0.05);
                    lastTickUtc = now;
                    var factor = Math.Min(1.0, dt * 18.0);
                    var moving = false;

                    for (var i = 0; i < cells.Count; i++)
                    {
                        var cell = cells[i].Cell;
                        var target = cell == hoveredBorder ? 1.18 : 1.0;
                        var diff = target - scales[i];
                        if (Math.Abs(diff) < 0.002)
                        {
                            scales[i] = target;
                            if (cell != hoveredBorder)
                                cell.ZIndex = 0;
                        }
                        else
                        {
                            scales[i] += diff * factor;
                            moving = true;
                        }
                        if (cell.RenderTransform is ScaleTransform st)
                        {
                            st.ScaleX = scales[i];
                            st.ScaleY = scales[i];
                        }
                    }

                    if (!moving && animTimer is not null)
                    {
                        animTimer.Stop();
                        animTimer = null;
                    }
                });
            animTimer.Start();
        }

        lifecycleHost.DetachedFromVisualTree += (_, _) =>
        {
            animTimer?.Stop();
            animTimer = null;
        };

        void SetHovered(Border? next)
        {
            if (hoveredBorder == next) return;
            if (hoveredBorder is not null)
                hoveredBorder.BorderBrush = Brushes.Transparent;
            hoveredBorder = next;
            if (hoveredBorder is not null)
            {
                hoveredBorder.ZIndex = 5;
                hoveredBorder.BorderBrush = OpenUITheme.Brush(p.Surface);
            }
            EnsureAnimating();
        }

        return WithFloatingTooltip(tGrid, pos =>
        {
            for (var i = 0; i < cells.Count; i++)
            {
                var (cell, factory) = cells[i];
                var tl = cell.TranslatePoint(new Point(0, 0), tGrid);
                if (tl is null) continue;
                var rect = new global::Avalonia.Rect(tl.Value, cell.Bounds.Size);
                if (!rect.Contains(pos)) continue;
                SetHovered(cell);
                return factory();
            }
            SetHovered(null);
            return null;
        }, p);
    }

    internal static (
        bool Switchable,
        double MinReading,
        double MaxReading,
        double Spread,
        double GrandTotal,
        double[] RowTotals,
        double?[,] Readings,
        string[,] PaddedTexts) ComputeHeatmapModel(
        IReadOnlyList<string> rows,
        IReadOnlyList<string> cols,
        double?[,] grid,
        OpenUIValue fmt,
        bool hasMid,
        double midpoint,
        string viewMode)
    {
        var rowCount = rows.Count;
        var colCount = cols.Count;
        var flat = new List<double>();
        var rowTotals = new double[rowCount];
        for (var r = 0; r < rowCount; r++)
        {
            double rSum = 0;
            for (var c = 0; c < colCount; c++)
            {
                if (grid[r, c] is double v)
                {
                    flat.Add(v);
                    rSum += v;
                }
            }
            rowTotals[r] = rSum > 0 ? rSum : 1.0;
        }
        var grandTotal = flat.Count > 0 && flat.Sum() > 0 ? flat.Sum() : 1.0;
        var switchable = !hasMid && flat.All(v => v >= 0);
        var effectiveMode = switchable ? viewMode : "count";

        var readings = new double?[rowCount, colCount];
        var readingList = new List<double>();
        for (var r = 0; r < rowCount; r++)
        {
            for (var c = 0; c < colCount; c++)
            {
                if (grid[r, c] is not double v) continue;
                var reading = effectiveMode switch
                {
                    "total" => (v / grandTotal) * 100.0,
                    "row" => (v / rowTotals[r]) * 100.0,
                    _ => v
                };
                readings[r, c] = reading;
                readingList.Add(reading);
            }
        }

        var minR = readingList.Count > 0 ? readingList.Min() : 0.0;
        var maxR = readingList.Count > 0 ? readingList.Max() : 1.0;
        var spread = hasMid && flat.Count > 0 ? flat.Max(v => Math.Abs(v - midpoint)) : 0.0;

        var activeFmt = effectiveMode == "count" ? fmt : OpenUIValue.FromString("percent");
        var rawTexts = new List<string>(readingList.Count);
        var coords = new List<(int R, int C)>(readingList.Count);
        for (var r = 0; r < rowCount; r++)
        {
            for (var c = 0; c < colCount; c++)
            {
                if (readings[r, c] is not double rd) continue;
                coords.Add((r, c));
                rawTexts.Add(DashboardFormat.FormatNumber(rd, activeFmt, axis: effectiveMode == "count"));
            }
        }
        var padded = DashboardFormat.PadColumnDecimals(rawTexts);
        var paddedGrid = new string[rowCount, colCount];
        for (var i = 0; i < coords.Count; i++)
            paddedGrid[coords[i].R, coords[i].C] = padded[i];

        return (switchable, minR, maxR, spread, grandTotal, rowTotals, readings, paddedGrid);
    }

    private static Control BuildHeatmap(OpenUINode el, OpenUIRenderContext ctx)
    {
        return new Controls.HeatmapChart
        {
            ThemeOverride = ctx.Theme,
            Rows = DashboardHelpers.ToStrings(el.GetProp("rows")),
            Columns = DashboardHelpers.ToStrings(el.GetProp("columns")),
            Values = DashboardHelpers.ToNullableNumbers(el.GetProp("values")),
            Midpoint = el.GetProp("midpoint") is OpenUINumber mn ? mn.Value : null,
            ShowValues = el.GetBool("showValues"),
            ViewMode = (el.GetString("view") ?? "count").ToLowerInvariant(),
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderHeatmapCore(
        List<string> rowsRaw,
        List<string> colsRaw,
        List<double?> valsRaw,
        OpenUIValue? fmt,
        double? midpointVal,
        bool showValues,
        string view,
        DashboardPalette p)
    {
        var effectiveFmt = fmt is null or OpenUINull ? OpenUIValue.FromString("number") : fmt;
        var hasMid = midpointVal.HasValue;
        var midpoint = midpointVal ?? 0.0;
        var initialMode = showValues ? (string.IsNullOrWhiteSpace(view) ? "count" : view.ToLowerInvariant()) : "none";

        var (rows, cols, grid) = DashboardHelpers.ToGrid(rowsRaw, colsRaw, valsRaw);
        if (rows.Count == 0 || cols.Count == 0 || !valsRaw.Any(v => v.HasValue))
        {
            return new TextBlock
            {
                Text = "No heatmap data available",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24)
            };
        }

        var initialModel = ComputeHeatmapModel(rows, cols, grid, effectiveFmt, hasMid, midpoint, initialMode == "none" ? "count" : initialMode);
        var switchable = initialModel.Switchable;
        var viewMode = switchable ? initialMode : (initialMode == "none" ? "none" : "count");
        var host = new StackPanel { Spacing = 10 };

        var switchOpts = switchable
            ? new (string Value, string Label)[] { ("none", "None"), ("count", "Count"), ("total", "% of total"), ("row", "% of row") }
            : new (string Value, string Label)[] { ("none", "None"), ("count", "Values") };
        var localSwitchFallback = new Border { HorizontalAlignment = HorizontalAlignment.Right, IsVisible = false };
        host.Children.Add(localSwitchFallback);

        var rampSlot = new Border();
        host.Children.Add(rampSlot);

        var longestRow = rows.Max(r => r.Length);
        var labelColW = Math.Clamp(longestRow * 7.0 + 20.0, 48.0, 200.0);
        var minPeriodW = Math.Ceiling(cols.Max(c => c.Length) * 6.0) + 12.0;
        var tGrid = new Grid { ClipToBounds = false, Margin = new Thickness(0, 4, 6, 6) };
        tGrid.ColumnDefinitions.Add(new ColumnDefinition(labelColW, GridUnitType.Pixel));
        for (var c = 0; c < cols.Count; c++)
            tGrid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star) { MinWidth = Math.Max(36, minPeriodW) });

        tGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (var c = 0; c < cols.Count; c++)
        {
            var ch = new TextBlock
            {
                Text = cols[c],
                FontSize = 11.5,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 6)
            };
            Grid.SetColumn(ch, c + 1);
            tGrid.Children.Add(ch);
        }

        var cellEntries = new List<(int R, int C, Border Border, TextBlock Text, string RowLabel, string ColLabel, double Value)>();
        var emptyBg = Color.FromArgb(5, p.Ink.R, p.Ink.G, p.Ink.B);
        var lastR = rows.Count - 1;
        var lastC = cols.Count - 1;
        var currentBg = new Color[rows.Count, cols.Count];
        var currentRowTotals = initialModel.RowTotals;
        var currentGrandTotal = initialModel.GrandTotal;

        for (var r = 0; r < rows.Count; r++)
        {
            tGrid.RowDefinitions.Add(new RowDefinition(new GridLength(84)));
            var rLbl = new TextBlock
            {
                Text = rows[r],
                FontSize = 12,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(p.Ink),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetRow(rLbl, r + 1);
            tGrid.Children.Add(rLbl);

            for (var c = 0; c < cols.Count; c++)
            {
                var cr = new CornerRadius(
                    r == 0 && c == 0 ? 4 : 2,
                    r == 0 && c == lastC ? 4 : 2,
                    r == lastR && c == lastC ? 4 : 2,
                    r == lastR && c == 0 ? 4 : 2);

                if (grid[r, c] is not double v)
                {
                    var emptyCell = new Border
                    {
                        Background = OpenUITheme.Brush(emptyBg),
                        CornerRadius = cr,
                        Margin = new Thickness(1)
                    };
                    Grid.SetRow(emptyCell, r + 1);
                    Grid.SetColumn(emptyCell, c + 1);
                    tGrid.Children.Add(emptyCell);
                    continue;
                }

                var tb = new TextBlock
                {
                    FontSize = 11.5,
                    FontWeight = FontWeight.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var cell = new Border
                {
                    BorderBrush = Brushes.Transparent,
                    BorderThickness = new Thickness(2),
                    CornerRadius = cr,
                    Margin = new Thickness(1),
                    RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                    RenderTransform = new ScaleTransform(1.0, 1.0),
                    Child = tb
                };
                Grid.SetRow(cell, r + 1);
                Grid.SetColumn(cell, c + 1);
                tGrid.Children.Add(cell);
                cellEntries.Add((r, c, cell, tb, rows[r], cols[c], v));
            }
        }

        void RefreshVisuals()
        {
            var readingMode = viewMode == "none" ? "count" : viewMode;
            var model = ComputeHeatmapModel(rows, cols, grid, effectiveFmt, hasMid, midpoint, readingMode);
            currentRowTotals = model.RowTotals;
            currentGrandTotal = model.GrandTotal;

            var activeFmt = (switchable && readingMode != "count") ? OpenUIValue.FromString("percent") : effectiveFmt;
            var lowText = DashboardFormat.FormatNumber(hasMid ? midpoint - model.Spread : model.MinReading, activeFmt, axis: true);
            var highText = DashboardFormat.FormatNumber(hasMid ? midpoint + model.Spread : model.MaxReading, activeFmt, axis: true);
            Color[] rampStops = hasMid
                ? [p.Div[0], p.Div[2], p.Div[4], p.Div[6], p.Div[8]]
                : [p.Seq[0], p.Seq[2], p.Seq[4], p.Seq[6], p.Seq[8]];
            rampSlot.Child = BuildRampKeyControl(lowText, highText, rampStops, p);

            foreach (var entry in cellEntries)
            {
                var rd = model.Readings[entry.R, entry.C] ?? entry.Value;
                var (bg, fg) = hasMid
                    ? p.DivColors(rd, midpoint, model.Spread)
                    : p.SeqColors(rd, model.MinReading, model.MaxReading);
                currentBg[entry.R, entry.C] = bg;
                entry.Border.Background = OpenUITheme.Brush(bg);
                entry.Text.Foreground = OpenUITheme.Brush(fg);
                entry.Text.Text = viewMode == "none" ? string.Empty : model.PaddedTexts[entry.R, entry.C];
            }
        }

        RefreshVisuals();

        var viewSwitch = BuildViewSwitchControl("Show", switchOpts, viewMode, next =>
        {
            viewMode = next;
            RefreshVisuals();
        }, p);
        AttachViewSwitchToCardOrFallback(host, viewSwitch, localSwitchFallback);

        var tipWrap = AttachMatrixCellHoverAndTooltip(
            host,
            tGrid,
            cellEntries.Select(entry => (
                entry.Border,
                (Func<(string Title, List<(string Name, string Value, Color Dot)> Rows)>)(() =>
                {
                    var tipRows = new List<(string, string, Color)>
                    {
                        ("Value", DashboardFormat.FormatNumber(entry.Value, effectiveFmt), currentBg[entry.R, entry.C])
                    };
                    if (switchable)
                    {
                        tipRows.Add(("Share of total", $"{(entry.Value / currentGrandTotal * 100.0):0.1}%", p.InkMuted));
                        tipRows.Add(($"Share of {entry.RowLabel}", $"{(entry.Value / currentRowTotals[entry.R] * 100.0):0.1}%", p.InkMuted));
                    }
                    return ($"{entry.RowLabel} · {entry.ColLabel}", tipRows);
                }))).ToList(),
            p);

        host.Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = tipWrap
        });
        return host;
    }

    // ── Scatter ──

    private static readonly string[] s_scatterGroupShapes =
        ["circle", "square", "triangle", "diamond", "cross", "star", "wye", "circle"];

    internal static double ComputeScatterArea(double sizeVal, double sizeLo, double sizeHi) =>
        sizeHi <= sizeLo
            ? 520.0
            : 60.0 + ((sizeVal - sizeLo) / (sizeHi - sizeLo)) * (520.0 - 60.0);

    internal static double ComputeScatterDotFillOpacity(double area)
    {
        var t = Math.Clamp((area - 60.0) / (520.0 - 60.0), 0.0, 1.0);
        return 0.70 - 0.55 * t;
    }

    internal static Geometry BuildScatterShapeGeometry(string shape, Point center, double area)
    {
        var safeArea = Math.Max(4.0, area);
        switch (shape)
        {
            case "square":
            {
                var half = Math.Sqrt(safeArea) * 0.5;
                return new RectangleGeometry(new global::Avalonia.Rect(center.X - half, center.Y - half, half * 2, half * 2));
            }
            case "triangle":
            {
                var h = Math.Sqrt(safeArea * Math.Sqrt(3.0));
                var halfBase = h / Math.Sqrt(3.0);
                var g = new StreamGeometry();
                using var ctx = g.Open();
                ctx.BeginFigure(new Point(center.X, center.Y - h * 0.56), true);
                ctx.LineTo(new Point(center.X + halfBase, center.Y + h * 0.44));
                ctx.LineTo(new Point(center.X - halfBase, center.Y + h * 0.44));
                ctx.EndFigure(true);
                return g;
            }
            case "diamond":
            {
                var rx = Math.Sqrt(safeArea * 0.5) * 0.85;
                var ry = Math.Sqrt(safeArea * 0.5) * 1.15;
                var g = new StreamGeometry();
                using var ctx = g.Open();
                ctx.BeginFigure(new Point(center.X, center.Y - ry), true);
                ctx.LineTo(new Point(center.X + rx, center.Y));
                ctx.LineTo(new Point(center.X, center.Y + ry));
                ctx.LineTo(new Point(center.X - rx, center.Y));
                ctx.EndFigure(true);
                return g;
            }
            case "cross":
            {
                var r = Math.Sqrt(safeArea / 5.0) * 1.3;
                var w = r * 0.36;
                var g = new StreamGeometry();
                using var ctx = g.Open();
                ctx.BeginFigure(new Point(center.X - w, center.Y - r), true);
                ctx.LineTo(new Point(center.X + w, center.Y - r));
                ctx.LineTo(new Point(center.X + w, center.Y - w));
                ctx.LineTo(new Point(center.X + r, center.Y - w));
                ctx.LineTo(new Point(center.X + r, center.Y + w));
                ctx.LineTo(new Point(center.X + w, center.Y + w));
                ctx.LineTo(new Point(center.X + w, center.Y + r));
                ctx.LineTo(new Point(center.X - w, center.Y + r));
                ctx.LineTo(new Point(center.X - w, center.Y + w));
                ctx.LineTo(new Point(center.X - r, center.Y + w));
                ctx.LineTo(new Point(center.X - r, center.Y - w));
                ctx.LineTo(new Point(center.X - w, center.Y - w));
                ctx.EndFigure(true);
                return g;
            }
            case "star":
            {
                var rOuter = Math.Sqrt(safeArea / 1.12);
                var rInner = rOuter * 0.42;
                var g = new StreamGeometry();
                using var ctx = g.Open();
                for (var i = 0; i < 10; i++)
                {
                    var ang = -Math.PI / 2.0 + i * (Math.PI / 5.0);
                    var rad = (i % 2 == 0) ? rOuter : rInner;
                    var pt = new Point(center.X + Math.Cos(ang) * rad, center.Y + Math.Sin(ang) * rad);
                    if (i == 0) ctx.BeginFigure(pt, true);
                    else ctx.LineTo(pt);
                }
                ctx.EndFigure(true);
                return g;
            }
            case "wye":
            {
                var r = Math.Sqrt(safeArea / 1.2);
                var armW = r * 0.28;
                var g = new StreamGeometry();
                using var ctx = g.Open();
                for (var arm = 0; arm < 3; arm++)
                {
                    var a = -Math.PI / 2.0 + arm * (2.0 * Math.PI / 3.0);
                    var n = a + Math.PI / 2.0;
                    var p0 = new Point(center.X + Math.Cos(n) * armW, center.Y + Math.Sin(n) * armW);
                    var p1 = new Point(center.X + Math.Cos(a) * r + Math.Cos(n) * armW, center.Y + Math.Sin(a) * r + Math.Sin(n) * armW);
                    var p2 = new Point(center.X + Math.Cos(a) * r - Math.Cos(n) * armW, center.Y + Math.Sin(a) * r - Math.Sin(n) * armW);
                    var p3 = new Point(center.X - Math.Cos(n) * armW, center.Y - Math.Sin(n) * armW);
                    if (arm == 0) ctx.BeginFigure(p0, true);
                    else ctx.LineTo(p0);
                    ctx.LineTo(p1);
                    ctx.LineTo(p2);
                    ctx.LineTo(p3);
                }
                ctx.EndFigure(true);
                return g;
            }
            default:
            {
                var r = Math.Sqrt(safeArea / Math.PI);
                return new EllipseGeometry { Center = center, RadiusX = r, RadiusY = r };
            }
        }
    }

    private sealed class ScatterShapeGlyph(string shape, Color color, double area) : Control
    {
        protected override Size MeasureOverride(Size availableSize) => new(11, 11);
        public override void Render(DrawingContext context)
        {
            var geo = BuildScatterShapeGeometry(shape, new Point(5.5, 5.5), area);
            context.DrawGeometry(OpenUITheme.Brush(color), null, geo);
        }
    }

    internal static (
        List<(string Name, Color Color, string Shape)> Groups,
        List<double> SizeSteps,
        double SizeLo,
        double SizeHi) PrepareScatterModel(
        IReadOnlyList<string> labels,
        IReadOnlyList<double?> xs,
        IReadOnlyList<double?> ys,
        IReadOnlyList<double?> sizes,
        IReadOnlyList<string> rawGroups,
        DashboardPalette p,
        out List<(string Label, double X, double Y, double? Size, string Group)> points)
    {
        var count = Math.Min(labels.Count, Math.Min(xs.Count, ys.Count));
        points = new List<(string, double, double, double?, string)>(count);
        for (var i = 0; i < count; i++)
        {
            if (xs[i] is not double xv || ys[i] is not double yv) continue;
            var sz = i < sizes.Count ? sizes[i] : null;
            var grp = i < rawGroups.Count ? rawGroups[i] : string.Empty;
            points.Add((labels[i], xv, yv, sz, grp));
        }

        if (points.Count == 0)
            return ([], [], 0, 0);

        // Fold smallest groups past 8 into "Other" cleanly.
        var allGroups = points.Select(pt => pt.Group).Distinct(StringComparer.Ordinal).ToList();
        if (allGroups.Count > 8)
        {
            var ptsSnapshot = points;
            var keep = allGroups
                .OrderByDescending(g => ptsSnapshot.Count(pt => string.Equals(pt.Group, g, StringComparison.Ordinal)))
                .Take(7)
                .ToHashSet(StringComparer.Ordinal);
            points = ptsSnapshot
                .Select(pt => keep.Contains(pt.Group) ? pt : (pt.Label, pt.X, pt.Y, pt.Size, "Other"))
                .ToList();
        }

        var groupNames = points
            .Select(pt => pt.Group)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(g => string.Equals(g, "Other", StringComparison.Ordinal) ? 1 : 0)
            .ToList();

        var grouped = groupNames.Count > 1 || !string.IsNullOrEmpty(groupNames[0]);
        var groupSpecs = new List<(string Name, Color Color, string Shape)>(groupNames.Count);
        for (var i = 0; i < groupNames.Count; i++)
        {
            var g = groupNames[i];
            var col = string.Equals(g, "Other", StringComparison.Ordinal) ? p.MutedMark : p.SeriesAt(i);
            var shp = grouped ? s_scatterGroupShapes[i % s_scatterGroupShapes.Length] : "circle";
            groupSpecs.Add((g, col, shp));
        }

        var validSizes = points.Where(pt => pt.Size.HasValue).Select(pt => pt.Size!.Value).OrderBy(v => v).ToList();
        var lo = validSizes.Count > 0 ? validSizes[0] : 0.0;
        var hi = validSizes.Count > 0 ? validSizes[^1] : 0.0;
        var sizeSteps = new List<double>();
        if (validSizes.Count > 0)
        {
            foreach (var cand in new[] { lo, validSizes[validSizes.Count / 2], hi })
            {
                if (!sizeSteps.Any(s => Math.Abs(s - cand) < 1e-9))
                    sizeSteps.Add(cand);
            }
        }

        return (groupSpecs, sizeSteps, lo, hi);
    }

    private static Control BuildScatter(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var xs = DashboardHelpers.ToNullableNumbers(el.GetProp("xs"));
        var ys = DashboardHelpers.ToNullableNumbers(el.GetProp("ys"));
        var sizes = DashboardHelpers.ToNullableNumbers(el.GetProp("sizes"));
        var groups = DashboardHelpers.ToStrings(el.GetProp("groups"));
        var count = Math.Min(labels.Count, Math.Min(xs.Count, ys.Count));
        var points = new List<ScatterPointEntry>(count);
        for (var i = 0; i < count; i++)
        {
            if (xs[i] is double xv && ys[i] is double yv)
                points.Add(new ScatterPointEntry(
                    labels[i],
                    xv,
                    yv,
                    i < sizes.Count ? sizes[i] : null,
                    i < groups.Count ? groups[i] : null));
        }

        return new Controls.ScatterChart
        {
            ThemeOverride = ctx.Theme,
            Points = points,
            XLabel = el.GetString("xLabel") ?? "X",
            YLabel = el.GetString("yLabel") ?? "Y",
            SizeLabel = el.GetString("sizeLabel") ?? "Size",
            References = ParseReferences(el.GetProp("references")).Select(r => new TimeSeriesReference(r.Value, r.Label, r.Axis)).ToList(),
            Quadrants = DashboardHelpers.ToStrings(el.GetProp("quadrants")),
            RawXFormatSpec = el.GetProp("xFormat"),
            RawYFormatSpec = el.GetProp("yFormat")
        };
    }

    internal static Control RenderScatterCore(
        List<string> labels,
        List<double?> xs,
        List<double?> ys,
        string xLabel,
        string yLabel,
        OpenUIValue xFmt,
        OpenUIValue yFmt,
        List<double?> sizes,
        List<string> groups,
        List<ReferenceSpec> refs,
        string sizeLabel,
        List<string> quadrants,
        DashboardPalette p)
    {
        var (groupSpecs, sizeSteps, sizeLo, sizeHi) = PrepareScatterModel(labels, xs, ys, sizes, groups, p, out var points);
        if (points.Count == 0)
        {
            return new TextBlock
            {
                Text = "No scatter data available",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24)
            };
        }

        var grouped = groupSpecs.Count > 1 || !string.IsNullOrEmpty(groupSpecs[0].Name);
        var stack = new StackPanel { Spacing = 6 };

        // Top bar: Left shape/reference legend, right size key when sized points exist.
        var topDock = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 2) };
        if (sizeSteps.Count > 0)
        {
            var sizeFill = grouped ? p.MutedMark : p.SeriesAt(0);
            var sizeKey = BuildSizeKeyPanel(
                sizeLabel,
                sizeSteps,
                sv =>
                {
                    var area = ComputeScatterArea(sv, sizeLo, sizeHi);
                    return (Math.Sqrt(area / Math.PI) * 2.0, ComputeScatterDotFillOpacity(area));
                },
                OpenUIValue.FromString("number"),
                sizeFill,
                p,
                new Thickness(12, 0, 0, 2));
            DockPanel.SetDock(sizeKey, Dock.Right);
            topDock.Children.Add(sizeKey);
        }

        var legWrap = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (gName, gCol, gShape) in groupSpecs)
        {
            if (string.IsNullOrEmpty(gName)) continue;
            var item = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Margin = new Thickness(0, 0, 14, 2),
                VerticalAlignment = VerticalAlignment.Center
            };
            item.Children.Add(new ScatterShapeGlyph(gShape, gCol, gShape == "circle" ? 50 : 42)
            {
                VerticalAlignment = VerticalAlignment.Center
            });
            item.Children.Add(new TextBlock
            {
                Text = gName,
                FontSize = 12,
                Foreground = OpenUITheme.Brush(p.InkSecondary),
                VerticalAlignment = VerticalAlignment.Center
            });
            legWrap.Children.Add(item);
        }
        foreach (var rf in refs)
        {
            var rItem = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Margin = new Thickness(0, 0, 14, 2),
                VerticalAlignment = VerticalAlignment.Center
            };
            var dots = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
            for (var k = 0; k < 4; k++)
                dots.Children.Add(new Border { Width = 2.2, Height = 2.2, CornerRadius = new CornerRadius(99), Background = OpenUITheme.Brush(p.InkMuted) });
            rItem.Children.Add(dots);
            rItem.Children.Add(new TextBlock
            {
                Text = rf.Label,
                FontSize = 12,
                Foreground = OpenUITheme.Brush(p.InkSecondary),
                VerticalAlignment = VerticalAlignment.Center
            });
            legWrap.Children.Add(rItem);
        }
        topDock.Children.Add(legWrap);
        if (legWrap.Children.Count > 0 || sizeSteps.Count > 0)
            stack.Children.Add(topDock);

        // Horizontal Y-axis measure name above its axis (official React layout).
        stack.Children.Add(new TextBlock
        {
            Text = yLabel,
            FontSize = 12,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            Margin = new Thickness(0, 2, 0, 0)
        });

        var plot = new ScatterBubbleControl(
            points,
            groupSpecs,
            grouped,
            sizeLo,
            sizeHi,
            sizeSteps.Count > 0,
            xLabel,
            yLabel,
            xFmt,
            yFmt,
            refs,
            sizeLabel,
            quadrants,
            p);
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));
        return stack;
    }

    private sealed class ScatterBubbleControl(
        List<(string Label, double X, double Y, double? Size, string Group)> points,
        List<(string Name, Color Color, string Shape)> groupSpecs,
        bool grouped,
        double sizeLo,
        double sizeHi,
        bool isSized,
        string xLabel,
        string yLabel,
        OpenUIValue xFmt,
        OpenUIValue yFmt,
        List<ReferenceSpec> refs,
        string sizeLabel,
        List<string> quadrants,
        DashboardPalette p) : Control
    {
        private readonly List<(Point Center, double Radius, double Area, int Idx, Color Color, string Group)> _pts = [];
        private int _hoverIdx = -1;

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 440 : availableSize.Width, 256);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            for (var i = _pts.Count - 1; i >= 0; i--)
            {
                var (c, r, _, idx, col, grp) = _pts[i];
                var dx = pos.X - c.X;
                var dy = pos.Y - c.Y;
                if (dx * dx + dy * dy <= (r + 5) * (r + 5))
                {
                    if (_hoverIdx != idx) { _hoverIdx = idx; InvalidateVisual(); }
                    var pt = points[idx];
                    var title = !string.IsNullOrEmpty(grp) ? $"{pt.Label} · {grp}" : pt.Label;
                    var rows = new List<(string, string, Color)>
                    {
                        (xLabel, DashboardFormat.FormatNumber(pt.X, xFmt), col),
                        (yLabel, DashboardFormat.FormatNumber(pt.Y, yFmt), p.InkMuted)
                    };
                    if (pt.Size is double sv)
                        rows.Add((sizeLabel, DashboardFormat.FormatNumber(sv, OpenUIValue.FromString("number")), p.InkMuted));
                    return (title, rows);
                }
            }
            if (_hoverIdx != -1) { _hoverIdx = -1; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _pts.Clear();
            if (points.Count == 0 || Bounds.Width < 90 || Bounds.Height < 80) return;

            var xVals = points.Select(pt => pt.X).Concat(refs.Where(r => r.Axis == "x").Select(r => r.Value)).ToList();
            var yVals = points.Select(pt => pt.Y).Concat(refs.Where(r => r.Axis != "x").Select(r => r.Value)).ToList();
            var (xMin, xMax, xStep) = ComputeNiceScale(Math.Min(0, xVals.Min()), xVals.Max(), 4);
            var yRawMin = yVals.Min();
            var (yMin, yMax, yStep) = ComputeNiceScale(Math.Max(0, yRawMin > 0 ? Math.Max(0, yRawMin - (yVals.Max() - yRawMin) * 0.25) : yRawMin), yVals.Max(), 4);
            var xSpan = Math.Max(1e-6, xMax - xMin);
            var ySpan = Math.Max(1e-6, yMax - yMin);

            var hasXRef = refs.Any(r => r.Axis == "x");
            var padT = hasXRef ? 24.0 : 16.0;
            const double padL = 50.0;
            const double padR = 22.0;
            const double padB = 38.0;
            var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, Bounds.Width - padL - padR), Math.Max(20, Bounds.Height - padT - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / xSpan) * plot.Width;
            double MapY(double v) => plot.Bottom - ((v - yMin) / ySpan) * plot.Height;

            var gridPen = new Pen(OpenUITheme.Brush(p.GridLine), 1);
            for (var xIndex = 0; xIndex < 64; xIndex++)
            {
                var xv = xMin + xIndex * xStep;
                if (xv > xMax + xStep * 0.01) break;
                var px = MapX(xv);
                context.DrawLine(gridPen, new Point(px, plot.Top), new Point(px, plot.Bottom));
                var ft = MeasureText(DashboardFormat.FormatNumber(xv, xFmt, axis: true), 11.5, FontWeight.Normal, p.InkMuted);
                var tx = xIndex == 0 ? px : Math.Clamp(px - ft.Width / 2.0, 0, Math.Max(0, Bounds.Width - ft.Width));
                context.DrawText(ft, new Point(tx, plot.Bottom + 5));
            }
            for (var yIndex = 0; yIndex < 64; yIndex++)
            {
                var yv = yMin + yIndex * yStep;
                if (yv > yMax + yStep * 0.01) break;
                var py = MapY(yv);
                context.DrawLine(gridPen, new Point(plot.Left, py), new Point(plot.Right, py));
                var ft = MeasureText(DashboardFormat.FormatNumber(yv, yFmt, axis: true), 11.5, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(Math.Max(0, plot.Left - ft.Width - 8), py - ft.Height / 2.0));
            }

            var xAxisFt = MeasureText(xLabel, 12, FontWeight.Normal, p.InkMuted);
            context.DrawText(xAxisFt, new Point(plot.Left + (plot.Width - xAxisFt.Width) / 2.0, plot.Bottom + 22));

            // Optional quadrant labels when both x and y reference lines exist.
            var xRef = refs.FirstOrDefault(r => r.Axis == "x");
            var yRef = refs.FirstOrDefault(r => r.Axis != "x");
            if (quadrants.Count > 0 && xRef is not null && yRef is not null)
            {
                var rx = MapX(xRef.Value);
                var ry = MapY(yRef.Value);
                Point[] anchors =
                [
                    new(plot.Left + 8, plot.Top + 6),
                    new(Math.Max(rx + 8, plot.Right - 96), plot.Top + 6),
                    new(plot.Left + 8, Math.Min(plot.Bottom - 18, ry + 8)),
                    new(Math.Max(rx + 8, plot.Right - 96), Math.Min(plot.Bottom - 18, ry + 8))
                ];
                for (var q = 0; q < Math.Min(4, quadrants.Count); q++)
                {
                    if (string.IsNullOrWhiteSpace(quadrants[q])) continue;
                    var qFt = MeasureText(quadrants[q], 11, FontWeight.Normal, p.InkMuted);
                    context.DrawText(qFt, anchors[q]);
                }
            }

            // Dotted reference lines + dark ReferenceChipLabel matching ReferenceChipLabel.tsx.
            var refPen = new Pen(OpenUITheme.Brush(p.InkMuted), 1.5)
            {
                DashStyle = new DashStyle([0.5, 4.0], 0),
                LineCap = PenLineCap.Round
            };
            foreach (var rf in refs)
            {
                if (rf.Axis == "x")
                {
                    var rx = MapX(rf.Value);
                    context.DrawLine(refPen, new Point(rx, plot.Top), new Point(rx, plot.Bottom));
                    var chipText = $"{rf.Label} · {DashboardFormat.FormatNumber(rf.Value, xFmt)}";
                    var chipFt = MeasureText(chipText, 11, FontWeight.Medium, p.Surface);
                    var cw = chipFt.Width + 14;
                    const double ch = 18;
                    var cx = Math.Clamp(rx - cw / 2.0, plot.Left, Math.Max(plot.Left, plot.Right - cw));
                    var cy = Math.Max(0, plot.Top - ch - 3);
                    context.DrawRectangle(OpenUITheme.Brush(p.Ink), null, new global::Avalonia.Rect(cx, cy, cw, ch), 5, 5);
                    context.DrawText(chipFt, new Point(cx + 7, cy + (ch - chipFt.Height) / 2.0));
                }
                else
                {
                    var ry = MapY(rf.Value);
                    context.DrawLine(refPen, new Point(plot.Left, ry), new Point(plot.Right, ry));
                    var chipText = $"{rf.Label} · {DashboardFormat.FormatNumber(rf.Value, yFmt)}";
                    var chipFt = MeasureText(chipText, 11, FontWeight.Medium, p.Surface);
                    var cw = chipFt.Width + 14;
                    const double ch = 18;
                    var cx = Math.Max(plot.Left, plot.Right - cw - 6);
                    var cy = Math.Max(0, ry - ch - 4);
                    context.DrawRectangle(OpenUITheme.Brush(p.Ink), null, new global::Avalonia.Rect(cx, cy, cw, ch), 5, 5);
                    context.DrawText(chipFt, new Point(cx + 7, cy + (ch - chipFt.Height) / 2.0));
                }
            }

            var groupMap = new Dictionary<string, (Color Color, string Shape)>(StringComparer.Ordinal);
            foreach (var gs in groupSpecs)
                groupMap[gs.Name] = (gs.Color, gs.Shape);
            var activeGroup = (_hoverIdx >= 0 && _hoverIdx < points.Count) ? points[_hoverIdx].Group : null;

            // Hover crosshair guides + ring behind marks.
            if (_hoverIdx >= 0 && _hoverIdx < points.Count)
            {
                var hp = points[_hoverIdx];
                var hx = MapX(hp.X);
                var hy = MapY(hp.Y);
                var hArea = isSized && hp.Size is double hs ? ComputeScatterArea(hs, sizeLo, sizeHi) : 130.0;
                var hr = Math.Sqrt(hArea / Math.PI);
                var hCol = groupMap.TryGetValue(hp.Group, out var ghs) ? ghs.Color : p.SeriesAt(0);

                var guideBrush = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(new Point(plot.Left, hy), RelativeUnit.Absolute),
                    EndPoint = new RelativePoint(new Point(plot.Right, hy), RelativeUnit.Absolute),
                    GradientStops =
                    {
                        new GradientStop(Colors.Transparent, 0.0),
                        new GradientStop(Color.FromArgb(46, p.Ink.R, p.Ink.G, p.Ink.B), 0.5),
                        new GradientStop(Colors.Transparent, 1.0)
                    }
                };
                context.DrawLine(new Pen(guideBrush, 1), new Point(plot.Left, hy), new Point(plot.Right, hy));

                var vGuideBrush = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(new Point(hx, plot.Top), RelativeUnit.Absolute),
                    EndPoint = new RelativePoint(new Point(hx, plot.Bottom), RelativeUnit.Absolute),
                    GradientStops =
                    {
                        new GradientStop(Colors.Transparent, 0.0),
                        new GradientStop(Color.FromArgb(46, p.Ink.R, p.Ink.G, p.Ink.B), 0.5),
                        new GradientStop(Colors.Transparent, 1.0)
                    }
                };
                context.DrawLine(new Pen(vGuideBrush, 1), new Point(hx, plot.Top), new Point(hx, plot.Bottom));
                context.DrawEllipse(null, new Pen(OpenUITheme.Brush(Color.FromArgb(77, hCol.R, hCol.G, hCol.B)), 4.0), new Point(hx, hy), hr + 4.0, hr + 4.0);
            }

            // Draw two-layer ScatterMarks sorted smallest-last or in input order (matches Recharts Scatter).
            for (var i = 0; i < points.Count; i++)
            {
                var pt = points[i];
                var center = new Point(MapX(pt.X), MapY(pt.Y));
                var area = isSized && pt.Size is double sv ? ComputeScatterArea(sv, sizeLo, sizeHi) : 130.0;
                var rad = Math.Sqrt(area / Math.PI);
                var (col, shp) = groupMap.TryGetValue(pt.Group, out var gs) ? gs : (p.SeriesAt(0), "circle");
                var fade = (grouped && activeGroup is not null && !string.Equals(activeGroup, pt.Group, StringComparison.Ordinal)) ? 0.35 : 1.0;

                var outerFill = OpenUITheme.Brush(Color.FromArgb((byte)Math.Round(ComputeScatterDotFillOpacity(area) * fade * 255), col.R, col.G, col.B));
                var outerStroke = new Pen(OpenUITheme.Brush(Color.FromArgb((byte)Math.Round(0.50 * fade * 255), col.R, col.G, col.B)), 1.0);
                var outerGeo = BuildScatterShapeGeometry(shp, center, area);
                context.DrawGeometry(outerFill, outerStroke, outerGeo);

                var pinFill = OpenUITheme.Brush(Color.FromArgb((byte)Math.Round(fade * 255), col.R, col.G, col.B));
                var pinGeo = BuildScatterShapeGeometry(shp, center, 12.0);
                context.DrawGeometry(pinFill, null, pinGeo);

                _pts.Add((center, rad, area, i, col, pt.Group));
            }

            // Non-overlapping labels when <= 10 points (largest bubbles claim priority first, matching labels.ts).
            if (points.Count <= 10)
            {
                const double labelFont = 11.0;
                const double lineH = labelFont + 3.0;
                var placedBoxes = new List<global::Avalonia.Rect>();
                var ordered = _pts.OrderByDescending(x => x.Area).ToList();
                var leaderPen = new Pen(OpenUITheme.Brush(Color.FromArgb(110, p.InkMuted.R, p.InkMuted.G, p.InkMuted.B)), 1.0);

                foreach (var (center, rad, _, idx, _, grp) in ordered)
                {
                    var text = points[idx].Label;
                    var fade = (grouped && activeGroup is not null && !string.Equals(activeGroup, grp, StringComparison.Ordinal)) ? 0.35 : 1.0;
                    var col = Color.FromArgb((byte)Math.Round(fade * 255), p.InkSecondary.R, p.InkSecondary.G, p.InkSecondary.B);
                    var ft = MeasureText(text, labelFont, FontWeight.Normal, col);
                    var w = ft.Width;

                    var aboveTop = center.Y - rad - 5.0 - ft.Height;
                    var belowTop = center.Y + rad + 4.0;
                    double[] triesY = [aboveTop, belowTop, aboveTop - lineH, belowTop + lineH, aboveTop - 2 * lineH, belowTop + 2 * lineH];

                    for (var attempt = 0; attempt < triesY.Length; attempt++)
                    {
                        var topY = triesY[attempt];
                        var lx = Math.Clamp(center.X - w / 2.0, plot.Left, Math.Max(plot.Left, plot.Right - w));
                        var box = new global::Avalonia.Rect(lx, topY, w, ft.Height);
                        if (box.Top < plot.Top - 4 || box.Bottom > plot.Bottom + 4) continue;
                        if (placedBoxes.Any(b => box.Left < b.Right + 2 && b.Left < box.Right + 2 && box.Top < b.Bottom && b.Top < box.Bottom))
                            continue;

                        placedBoxes.Add(box);
                        if (attempt > 1)
                        {
                            var edgeY = box.Bottom < center.Y ? box.Bottom + 1 : box.Top - 1;
                            context.DrawLine(leaderPen, center, new Point(lx + w / 2.0, edgeY));
                        }
                        context.DrawText(ft, new Point(lx, topY));
                        break;
                    }
                }
            }
        }
    }

    // ── Maps (GeoMap & PointMap) ──

    private sealed record GeoMapEntry(string Label, string ShapeKey, double Value, double? Prev);

    private static Control BuildRankedSidePanel(
        string title,
        IReadOnlyList<RankedListEntry> rankedItems,
        OpenUIValue fmt,
        string goodWhen,
        double maxVal,
        bool desc,
        Action<bool> onDescChanged,
        Action<string?> onHoverLabel,
        Func<RankedListEntry, string?, (string Title, List<(string Name, string Value, Color Dot)> Rows)> customTooltip,
        DashboardPalette p,
        bool riseUnderLegend,
        out Func<LeaderboardPlotControl?> getActivePlot)
    {
        var sidePanelBorder = new Border
        {
            BorderBrush = OpenUITheme.Brush(p.Border),
            BorderThickness = new Thickness(1, 0, 0, 0),
            Padding = new Thickness(16, 0, 0, 0),
            Margin = riseUnderLegend ? new Thickness(0, -28, 0, 0) : new Thickness(0)
        };
        var sideStack = new StackPanel { Spacing = 10 };
        sidePanelBorder.Child = sideStack;

        var currentDesc = desc;
        LeaderboardPlotControl? plotRef = null;
        void RebuildSide()
        {
            sideStack.Children.Clear();
            var ordered = currentDesc ? rankedItems : Enumerable.Reverse(rankedItems).ToList();

            var hdrDock = new DockPanel { LastChildFill = false };
            var titleTb = new TextBlock
            {
                Text = title,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(titleTb, Dock.Left);
            hdrDock.Children.Add(titleTb);

            var sortBtn = CreateSortToggleButton(currentDesc, p, () =>
            {
                currentDesc = !currentDesc;
                onDescChanged(currentDesc);
                RebuildSide();
            });
            DockPanel.SetDock(sortBtn, Dock.Right);
            hdrDock.Children.Add(sortBtn);
            sideStack.Children.Add(hdrDock);

            plotRef = new LeaderboardPlotControl(
                ordered,
                fmt,
                goodWhen,
                p,
                maxValOverride: maxVal,
                onHoverLabel: onHoverLabel,
                customTooltip: customTooltip);

            var listTipHost = WithFloatingTooltip(plotRef, pos => plotRef.HitTest(pos), p, usePopupOverlay: true);
            if (ordered.Count * 46 > 340)
            {
                sideStack.Children.Add(BuildScrollAreaWithStepper(listTipHost, 340, p));
            }
            else
            {
                sideStack.Children.Add(listTipHost);
            }
        }

        RebuildSide();
        getActivePlot = () => plotRef;
        return sidePanelBorder;
    }

    private static Control BuildScrollAreaWithStepper(Control content, double maxHeight, DashboardPalette p)
    {
        var contentWrap = new Border { Child = content };
        var sv = new ScrollViewer
        {
            MaxHeight = maxHeight,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            Content = contentWrap
        };

        var fade = new Border
        {
            Height = 44,
            VerticalAlignment = VerticalAlignment.Bottom,
            IsHitTestVisible = false,
            IsVisible = false,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(0, p.Surface.R, p.Surface.G, p.Surface.B), 0),
                    new GradientStop(p.Surface, 1)
                }
            }
        };

        (Border Btn, Action<bool> SetEnabled) MakeStepButton(bool isUp, int dir)
        {
            var icon = new StepChevronGlyph(isUp, p.InkMuted)
            {
                Width = 11,
                Height = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var enabled = false;
            var btn = new Border
            {
                Width = 22,
                Height = 20,
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(4),
                Child = icon
            };
            btn.PointerEntered += (_, _) =>
            {
                if (enabled) btn.Background = OpenUITheme.Brush(p.SurfaceSubtle);
            };
            btn.PointerExited += (_, _) => btn.Background = Brushes.Transparent;
            btn.PointerPressed += (_, e) =>
            {
                if (!enabled || !e.GetCurrentPoint(btn).Properties.IsLeftButtonPressed) return;
                e.Handled = true;
                var step = Math.Max(60.0, sv.Viewport.Height * 0.6);
                var maxY = Math.Max(0.0, sv.Extent.Height - sv.Viewport.Height);
                var nextY = Math.Clamp(sv.Offset.Y + dir * step, 0.0, maxY);
                sv.Offset = new Vector(sv.Offset.X, nextY);
            };
            return (btn, next =>
            {
                enabled = next;
                btn.IsHitTestVisible = next;
                btn.Opacity = next ? 1.0 : 0.4;
                if (!next) btn.Background = Brushes.Transparent;
            });
        }

        var (upBtn, setUpEnabled) = MakeStepButton(isUp: true, -1);
        var (downBtn, setDownEnabled) = MakeStepButton(isUp: false, 1);

        var pill = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Padding = new Thickness(1),
            BorderThickness = new Thickness(1),
            BorderBrush = OpenUITheme.Brush(p.Border),
            CornerRadius = new CornerRadius(6),
            Background = OpenUITheme.Brush(p.Surface),
            IsVisible = false,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { upBtn, downBtn }
            }
        };

        void SyncState()
        {
            var overflow = sv.Extent.Height - sv.Viewport.Height > 8.0;
            var canUp = sv.Offset.Y > 8.0;
            var canDown = sv.Extent.Height - sv.Offset.Y - sv.Viewport.Height > 8.0;
            fade.IsVisible = canDown;
            pill.IsVisible = overflow;
            contentWrap.Padding = overflow ? new Thickness(0, 0, 0, 36) : default;
            setUpEnabled(canUp);
            setDownEnabled(canDown);
        }

        sv.PropertyChanged += (_, e) =>
        {
            if (e.Property == ScrollViewer.ExtentProperty ||
                e.Property == ScrollViewer.ViewportProperty ||
                e.Property == ScrollViewer.OffsetProperty)
            {
                SyncState();
            }
        };
        sv.LayoutUpdated += (_, _) => SyncState();

        var container = new Grid();
        container.Children.Add(sv);
        container.Children.Add(fade);
        container.Children.Add(pill);
        return container;
    }

    private static Control BuildGeoMap(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNullableNumbers(el.GetProp("values"));
        var previous = DashboardHelpers.ToNullableNumbers(el.GetProp("previous"));
        var count = Math.Min(labels.Count, values.Count);
        var items = new List<GeoMapItem>(count);
        for (var i = 0; i < count; i++)
        {
            if (values[i] is double v)
                items.Add(new GeoMapItem(labels[i], v, i < previous.Count ? previous[i] : null));
        }

        return new Controls.GeoMapControl
        {
            ThemeOverride = ctx.Theme,
            Region = string.Equals(el.GetString("region"), "us", StringComparison.OrdinalIgnoreCase) ? "us" : "world",
            Items = items,
            GoodWhen = (el.GetString("goodWhen") ?? "up").ToLowerInvariant(),
            Limit = el.GetProp("limit") is OpenUINumber ln ? Math.Max(1, (int)ln.Value) : null,
            ViewMode = string.Equals(el.GetString("view"), "total", StringComparison.OrdinalIgnoreCase) ? "total" : "count",
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderGeoMapCore(
        string region,
        List<string> labels,
        List<double?> values,
        List<double?> previous,
        OpenUIValue fmt,
        string goodWhen,
        int? explicitLimit,
        string initialView,
        DashboardPalette p)
    {
        region = string.Equals(region, "us", StringComparison.OrdinalIgnoreCase) ? "us" : "world";
        var hasExplicitLimit = explicitLimit.HasValue;
        var limit = explicitLimit.HasValue ? Math.Max(1, explicitLimit.Value) : labels.Count;
        initialView = string.Equals(initialView, "total", StringComparison.OrdinalIgnoreCase) ? "total" : "count";

        var atlas = DashboardHelpers.Atlas;
        var regionAtlas = atlas is null ? null : (region == "us" ? atlas.Us : atlas.World);

        var mappedShapes = regionAtlas?.Shapes
            .Select(s => DashboardHelpers.NormalizeGeo(s.Name))
            .ToHashSet(StringComparer.Ordinal);

        var mergedByShape = new Dictionary<string, int>(StringComparer.Ordinal);
        var entries = new List<GeoMapEntry>();
        var total = 0.0;
        var prevTotal = 0.0;
        for (var i = 0; i < Math.Min(labels.Count, values.Count); i++)
        {
            if (values[i] is double v)
            {
                var sk = DashboardHelpers.NormalizeGeo(DashboardHelpers.ShapeName(labels[i], region));
                var display = DashboardHelpers.DisplayGeoName(labels[i], region);
                var pv = i < previous.Count ? previous[i] : null;
                if (mergedByShape.TryGetValue(sk, out var existingIdx))
                {
                    var cur = entries[existingIdx];
                    double? mergedPrev = (cur.Prev.HasValue || pv.HasValue)
                        ? (cur.Prev ?? 0) + (pv ?? 0)
                        : null;
                    entries[existingIdx] = cur with { Value = cur.Value + v, Prev = mergedPrev };
                }
                else
                {
                    mergedByShape[sk] = entries.Count;
                    entries.Add(new GeoMapEntry(display, sk, v, pv));
                }
                total += v;
                if (pv.HasValue) prevTotal += pv.Value;
            }
        }

        var safeTotal = Math.Abs(total) < 1e-9 ? 1.0 : total;
        var safePrevTotal = Math.Abs(prevTotal) < 1e-9 ? 1.0 : prevTotal;
        var switchable = entries.Count > 0 && entries.All(e => e.Value >= 0);
        var sorted = entries.OrderByDescending(e => e.Value).Take(limit).ToList();
        var viewMode = initialView;
        var desc = true;

        var host = new StackPanel { Spacing = 8 };
        void Rebuild()
        {
            host.Children.Clear();
            var shown = switchable ? viewMode : "count";
            if (switchable)
            {
                var sw = BuildViewSwitchControl(
                    "Show",
                    [("count", "Count"), ("total", "% of total")],
                    shown,
                    k => { viewMode = k; Rebuild(); },
                    p);
                sw.HorizontalAlignment = HorizontalAlignment.Right;
                host.Children.Add(sw);
            }

            double ReadVal(GeoMapEntry e) => shown == "total" ? (e.Value / safeTotal) * 100.0 : e.Value;
            double? ReadPrev(GeoMapEntry e) => e.Prev is double pv ? (shown == "total" ? (pv / safePrevTotal) * 100.0 : pv) : null;
            var usedFmt = shown == "total" ? OpenUIValue.FromString("percent") : fmt;

            var byShape = entries.ToDictionary(e => e.ShapeKey, e => e, StringComparer.Ordinal);
            var minV = entries.Select(ReadVal).DefaultIfEmpty(0).Min();
            var maxV = entries.Select(ReadVal).DefaultIfEmpty(1).Max();

            Func<LeaderboardPlotControl?>? getPlot = null;
            var mapCanvas = new GeoChoroplethCanvas(
                regionAtlas,
                byShape,
                minV,
                maxV,
                safeTotal,
                safePrevTotal,
                shown,
                switchable,
                usedFmt,
                p,
                onHoverKey: key =>
                {
                    var lbl = key is not null && byShape.TryGetValue(key, out var e) ? e.Label : null;
                    getPlot?.Invoke()?.SetLinkedLabel(lbl);
                });

            var mapCol = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Stretch };
            mapCol.Children.Add(WithFloatingTooltip(mapCanvas, pos => mapCanvas.HitTest(pos), p, usePopupOverlay: true));

            var rampStops = new[] { p.Seq[0], p.Seq[2], p.Seq[4], p.Seq[6], p.Seq[8] };
            var rampKey = BuildRampKeyControl(
                DashboardFormat.FormatNumber(minV, usedFmt, axis: true),
                DashboardFormat.FormatNumber(maxV, usedFmt, axis: true),
                rampStops,
                p);
            rampKey.HorizontalAlignment = HorizontalAlignment.Center;
            rampKey.Margin = new Thickness(0, 6, 0, 2);
            mapCol.Children.Add(rampKey);

            var listTitle = hasExplicitLimit
                ? (region == "us" ? "Top states" : "Top countries")
                : (region == "us" ? "States" : "Countries");
            var byLabel = sorted.ToDictionary(e => e.Label, e => e, StringComparer.Ordinal);
            var rankedItems = sorted
                .Select(e =>
                {
                    var rowLabel = mappedShapes is not null && !mappedShapes.Contains(e.ShapeKey)
                        ? $"{e.Label} (not on map)"
                        : e.Label;
                    return new RankedListEntry(rowLabel, ReadVal(e), ReadPrev(e));
                })
                .ToList();

            var sidePanel = BuildRankedSidePanel(
                listTitle,
                rankedItems,
                usedFmt,
                goodWhen,
                maxV,
                desc,
                nextDesc => desc = nextDesc,
                onHoverLabel: lbl =>
                {
                    var cleanLbl = lbl is not null && lbl.EndsWith(" (not on map)", StringComparison.Ordinal)
                        ? lbl[..^" (not on map)".Length]
                        : lbl;
                    mapCanvas.SetLinkedKey(cleanLbl is not null && byLabel.TryGetValue(cleanLbl, out var e) ? e.ShapeKey : null);
                },
                customTooltip: (item, deltaTxt) =>
                {
                    var cleanLbl = item.Label.EndsWith(" (not on map)", StringComparison.Ordinal)
                        ? item.Label[..^" (not on map)".Length]
                        : item.Label;
                    return byLabel.TryGetValue(cleanLbl, out var e)
                        ? GeoChoroplethCanvas.BuildEntryTooltip(e, deltaTxt, safeTotal, safePrevTotal, shown, switchable, usedFmt, p)
                        : (cleanLbl, [("Value", DashboardFormat.FormatNumber(item.Value, usedFmt), p.Series[0])]);
                },
                p,
                riseUnderLegend: false,
                out getPlot);

            host.Children.Add(new GeoLayoutPanel(mapCol, (Border)sidePanel, riseUnderLegend: false));
        }

        Rebuild();
        return host;
    }

    private sealed class GeoChoroplethCanvas(
        DashboardHelpers.MapRegionAtlas? atlas,
        Dictionary<string, GeoMapEntry> byShape,
        double minV,
        double maxV,
        double total,
        double prevTotal,
        string viewMode,
        bool switchable,
        OpenUIValue fmt,
        DashboardPalette p,
        Action<string?>? onHoverKey = null) : Control
    {
        private List<(string Key, string RawName, Geometry Geo)>? _parsed;
        private string? _hoverKey;
        private string? _linkedKey;
        private double _lastScale;
        private double _lastOx;
        private double _lastOy;
        private static readonly Dictionary<string, List<(string Key, string RawName, Geometry Geo)>> GeoCache = new(StringComparer.Ordinal);

        public void SetLinkedKey(string? key)
        {
            if (string.Equals(_linkedKey, key, StringComparison.Ordinal)) return;
            _linkedKey = key;
            InvalidateVisual();
        }

        internal static (string Title, List<(string Name, string Value, Color Dot)> Rows) BuildEntryTooltip(
            GeoMapEntry e,
            string? precomputedDelta,
            double total,
            double prevTotal,
            string viewMode,
            bool switchable,
            OpenUIValue usedFmt,
            DashboardPalette p)
        {
            var cur = viewMode == "total" ? (e.Value / total) * 100.0 : e.Value;
            double? prev = e.Prev is double pv ? (viewMode == "total" ? (pv / prevTotal) * 100.0 : pv) : null;
            var valStr = DashboardFormat.FormatNumber(cur, usedFmt);
            var rows = new List<(string, string, Color)>();
            if (prev is double pVal)
            {
                var dTxt = precomputedDelta ?? DashboardFormat.ComputeDelta(cur, pVal, usedFmt)?.Text;
                var nowStr = string.IsNullOrEmpty(dTxt) ? valStr : $"{dTxt}  {valStr}";
                rows.Add(("Now", nowStr, p.Series[0]));
                rows.Add(("Previous", DashboardFormat.FormatNumber(pVal, usedFmt), p.MutedMark));
            }
            else
            {
                rows.Add(("Value", valStr, p.Series[0]));
            }
            if (viewMode == "count" && switchable)
            {
                var share = (e.Value / total) * 100.0;
                rows.Add(("Share of total", DashboardFormat.FormatNumber(share, OpenUIValue.FromString("percent")), p.BorderStrong));
            }
            return (e.Label, rows);
        }

        internal static List<(string Key, string RawName, Geometry Geo)> ParseGeometries(DashboardHelpers.MapRegionAtlas? a)
        {
            if (a is null) return [];
            var cacheKey = $"{a.Width}x{a.Height}:{a.Shapes.Length}";
            if (GeoCache.TryGetValue(cacheKey, out var cached)) return cached;
            var list = new List<(string, string, Geometry)>(a.Shapes.Length);
            foreach (var s in a.Shapes)
            {
                try
                {
                    list.Add((DashboardHelpers.NormalizeGeo(s.Name), s.Name, Geometry.Parse(s.D)));
                }
                catch { }
            }
            GeoCache[cacheKey] = list;
            return list;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var w = double.IsInfinity(availableSize.Width) ? 460 : availableSize.Width;
            var aspect = atlas is not null && atlas.Height > 0 ? atlas.Width / atlas.Height : 2.0;
            return new Size(w, Math.Clamp(w / aspect, 180, 340));
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            if (_parsed is null || _lastScale <= 0) return null;
            var modelPt = new Point((pos.X - _lastOx) / _lastScale, (pos.Y - _lastOy) / _lastScale);
            for (var i = _parsed.Count - 1; i >= 0; i--)
            {
                var (key, rawName, geo) = _parsed[i];
                if (!geo.FillContains(modelPt)) continue;

                if (!string.Equals(_hoverKey, key, StringComparison.Ordinal))
                {
                    _hoverKey = key;
                    InvalidateVisual();
                    onHoverKey?.Invoke(key);
                }
                if (byShape.TryGetValue(key, out var entry))
                    return BuildEntryTooltip(entry, null, total, prevTotal, viewMode, switchable, fmt, p);
                return (rawName, [("No data", string.Empty, p.MapLand)]);
            }

            if (_hoverKey is not null)
            {
                _hoverKey = null;
                InvalidateVisual();
                onHoverKey?.Invoke(null);
            }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _parsed ??= ParseGeometries(atlas);
            if (atlas is null || _parsed.Count == 0 || Bounds.Width < 20) return;
            var scale = Math.Min(Bounds.Width / atlas.Width, Bounds.Height / atlas.Height);
            var ox = (Bounds.Width - atlas.Width * scale) / 2;
            var oy = (Bounds.Height - atlas.Height * scale) / 2;
            _lastScale = scale;
            _lastOx = ox;
            _lastOy = oy;

            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(ox, oy)))
            {
                var active = _hoverKey ?? _linkedKey;
                var sepStroke = new Pen(OpenUITheme.Brush(p.Surface), 0.75 / Math.Max(0.2, scale));
                var dotTex = GetTiledTextureBrush(Colors.Black, 0, p.IsDark ? (byte)36 : (byte)24);
                var fadedTex = GetTiledTextureBrush(Colors.Black, 0, p.IsDark ? (byte)27 : (byte)18);

                // Pass 1: base fills + crisp surface boundary lines (inactive regions dim to 75%)
                foreach (var (key, _, geo) in _parsed)
                {
                    var fill = p.MapLand;
                    if (byShape.TryGetValue(key, out var entry))
                    {
                        var val = viewMode == "total" ? (entry.Value / total) * 100.0 : entry.Value;
                        fill = p.SeqColor(val, minV, maxV);
                    }
                    if (active is not null && !string.Equals(key, active, StringComparison.Ordinal))
                        fill = Color.FromArgb((byte)Math.Round(fill.A * 0.75), fill.R, fill.G, fill.B);
                    context.DrawGeometry(OpenUITheme.Brush(fill), sepStroke, geo);
                }

                // Pass 2: dot texture on regions with data (regions without data stay flat)
                foreach (var (key, _, geo) in _parsed)
                {
                    if (!byShape.ContainsKey(key)) continue;
                    var dimmed = active is not null && !string.Equals(key, active, StringComparison.Ordinal);
                    context.DrawGeometry(dimmed ? fadedTex : dotTex, null, geo);
                }

                // Pass 3: subtle 35% ink 0.75px outline drawn last on active shape only
                if (active is not null)
                {
                    var outlineCol = Color.FromArgb(89, p.Ink.R, p.Ink.G, p.Ink.B);
                    var activePen = new Pen(OpenUITheme.Brush(outlineCol), 0.75 / Math.Max(0.2, scale), lineJoin: PenLineJoin.Round);
                    foreach (var (key, _, geo) in _parsed)
                    {
                        if (string.Equals(key, active, StringComparison.Ordinal))
                            context.DrawGeometry(null, activePen, geo);
                    }
                }
            }
        }
    }

    private static StackPanel BuildSizeKeyPanel(
        string label,
        IReadOnlyList<double> steps,
        Func<double, (double Diameter, double FillOpacity)> metricsOf,
        OpenUIValue fmt,
        Color fill,
        DashboardPalette p,
        Thickness? margin = null)
    {
        var sizeKey = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = margin ?? new Thickness(0)
        };
        if (!string.IsNullOrWhiteSpace(label))
        {
            sizeKey.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        foreach (var sv in steps)
        {
            var (dia, fillOpacity) = metricsOf(sv);
            var stepRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center
            };
            var dotHost = new Grid
            {
                Width = dia,
                Height = dia,
                VerticalAlignment = VerticalAlignment.Center
            };
            dotHost.Children.Add(new Border
            {
                Width = dia,
                Height = dia,
                CornerRadius = new CornerRadius(999),
                Background = OpenUITheme.Brush(Color.FromArgb((byte)Math.Round(Math.Clamp(fillOpacity, 0, 1) * 255), fill.R, fill.G, fill.B)),
                BorderBrush = OpenUITheme.Brush(Color.FromArgb(128, fill.R, fill.G, fill.B)),
                BorderThickness = new Thickness(1)
            });
            dotHost.Children.Add(new Border
            {
                Width = 3.5,
                Height = 3.5,
                CornerRadius = new CornerRadius(999),
                Background = OpenUITheme.Brush(fill),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            stepRow.Children.Add(dotHost);
            stepRow.Children.Add(new TextBlock
            {
                Text = DashboardFormat.FormatNumber(sv, fmt, axis: true),
                FontSize = 12,
                Foreground = OpenUITheme.Brush(p.InkSecondary),
                VerticalAlignment = VerticalAlignment.Center
            });
            sizeKey.Children.Add(stepRow);
        }
        return sizeKey;
    }

    internal sealed record MapPointItem(
        string Label,
        double Lat,
        double Lon,
        double Value,
        double? Previous,
        string Group,
        Color Color,
        double ProjectedX,
        double ProjectedY);

    private static Control BuildPointMap(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var lats = DashboardHelpers.ToNullableNumbers(el.GetProp("lats"));
        var lons = DashboardHelpers.ToNullableNumbers(el.GetProp("lons"));
        var values = DashboardHelpers.ToNullableNumbers(el.GetProp("values"));
        var previous = DashboardHelpers.ToNullableNumbers(el.GetProp("previous"));
        var groupNamesRaw = el.GetProp("groups").Kind == OpenUIValueKind.Array ? DashboardHelpers.ToStrings(el.GetProp("groups")) : [];
        var count = new[] { labels.Count, lats.Count, lons.Count, values.Count }.Min();
        var points = new List<PointMapItem>(count);
        for (var i = 0; i < count; i++)
        {
            if (lats[i] is double lat && lons[i] is double lon && values[i] is double val)
                points.Add(new PointMapItem(
                    labels[i],
                    lat,
                    lon,
                    val,
                    i < previous.Count ? previous[i] : null,
                    i < groupNamesRaw.Count ? groupNamesRaw[i] : null));
        }

        return new Controls.PointMapControl
        {
            ThemeOverride = ctx.Theme,
            Region = string.Equals(el.GetString("region"), "us", StringComparison.OrdinalIgnoreCase) ? "us" : "world",
            Points = points,
            GoodWhen = (el.GetString("goodWhen") ?? "up").ToLowerInvariant(),
            ValueLabel = el.GetString("valueLabel") ?? "Value",
            RawFormatSpec = el.GetProp("format")
        };
    }

    internal static Control RenderPointMapCore(
        string region,
        List<string> labels,
        List<double?> lats,
        List<double?> lons,
        List<double?> values,
        List<double?> previous,
        string goodWhen,
        List<string> groupNamesRaw,
        OpenUIValue fmt,
        string valueLabel,
        DashboardPalette p)
    {
        region = string.Equals(region, "us", StringComparison.OrdinalIgnoreCase) ? "us" : "world";

        var atlas = DashboardHelpers.Atlas;
        var regionAtlas = atlas is null ? null : (region == "us" ? atlas.Us : atlas.World);

        var count = new[] { labels.Count, lats.Count, lons.Count, values.Count }.Min();
        var seenGroups = new List<string>();
        foreach (var g in groupNamesRaw)
            if (!string.IsNullOrEmpty(g) && !seenGroups.Contains(g, StringComparer.Ordinal))
                seenGroups.Add(g);
        var folded = seenGroups.Count > 8;
        var visibleGroups = folded ? seenGroups.Take(7).ToList() : seenGroups;

        var grpColors = new Dictionary<string, Color>(StringComparer.Ordinal);
        for (var gi = 0; gi < visibleGroups.Count; gi++)
            grpColors[visibleGroups[gi]] = p.SeriesAt(gi);

        Color ResolveGroupColor(string grp) =>
            visibleGroups.Count == 0
                ? p.SeriesAt(0)
                : (!string.IsNullOrEmpty(grp) && grpColors.TryGetValue(grp, out var c) ? c : p.MutedMark);

        var placed = new List<MapPointItem>(count);
        var unplaced = new List<string>();
        for (var i = 0; i < count; i++)
        {
            if (lats[i] is not double lat || lons[i] is not double lon || values[i] is not double val)
                continue;

            var rawGroup = i < groupNamesRaw.Count ? groupNamesRaw[i] : string.Empty;
            var group = visibleGroups.Count == 0
                ? string.Empty
                : (folded && !visibleGroups.Contains(rawGroup, StringComparer.Ordinal) ? "Other" : rawGroup);
            var col = ResolveGroupColor(rawGroup);
            var prev = i < previous.Count ? previous[i] : null;

            if (regionAtlas is null) continue;
            var proj = region == "us"
                ? DashboardHelpers.ProjectUsAlbers(lat, lon, regionAtlas.Scale, regionAtlas.Translate[0], regionAtlas.Translate[1])
                : DashboardHelpers.ProjectWorldNaturalEarth(lat, lon, regionAtlas.Scale, regionAtlas.Translate[0], regionAtlas.Translate[1]);
            if (proj is { } pt)
                placed.Add(new MapPointItem(labels[i], lat, lon, val, prev, group, col, pt.X, pt.Y));
            else
                unplaced.Add(labels[i]);
        }

        // Largest first so small circles draw last on top and remain hoverable.
        var points = placed.OrderByDescending(pt => pt.Value).ToList();
        var maxVal = Math.Max(1e-6, points.Where(pt => pt.Value > 0).Select(pt => pt.Value).DefaultIfEmpty(1).Max());

        Func<LeaderboardPlotControl?>? getListPlot = null;
        var canvas = new PointGeoCanvas(
            regionAtlas,
            points,
            maxVal,
            fmt,
            valueLabel,
            p,
            onHoverLabel: lbl => getListPlot?.Invoke()?.SetLinkedLabel(lbl));

        var wrap = new StackPanel { Spacing = 8 };
        var hasGroupLegend = visibleGroups.Count > 0;
        if (hasGroupLegend)
        {
            var legItems = visibleGroups.Select(g => (g, grpColors[g], false)).ToList();
            if (folded) legItems.Add(("Other", p.MutedMark, false));
            wrap.Children.Add(BuildLegendRow(legItems, p, onHover: grp => canvas.SetActiveGroup(grp)));
        }

        var mapCol = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Stretch };
        var tipHost = WithFloatingTooltip(canvas, pos => canvas.HitTest(pos), p, usePopupOverlay: true);
        mapCol.Children.Add(tipHost);

        var knownSorted = points.Where(pt => pt.Value > 0).Select(pt => pt.Value).OrderBy(v => v).ToList();
        if (knownSorted.Count > 0)
        {
            var steps = new[] { knownSorted[0], knownSorted[knownSorted.Count / 2], knownSorted[^1] }.Distinct().ToList();
            var sizeFill = hasGroupLegend ? p.MutedMark : p.SeriesAt(0);
            var sizeKey = BuildSizeKeyPanel(
                valueLabel,
                steps,
                sv =>
                {
                    var rawR = 3.0 + Math.Sqrt(sv / maxVal) * 18.0;
                    var svgArea = Math.PI * rawR * rawR;
                    return (rawR * 2.0 * 0.82, ComputeScatterDotFillOpacity(svgArea));
                },
                fmt,
                sizeFill,
                p,
                new Thickness(0, 6, 0, 2));
            sizeKey.HorizontalAlignment = HorizontalAlignment.Center;
            mapCol.Children.Add(sizeKey);
        }

        // Right ranked "Places" side panel (matches RankedList side with vertical divider, SortToggle, and bi-directional map hover)
        var desc = true;
        var rankedItems = points.Select(pt => new RankedListEntry(pt.Label, pt.Value, pt.Previous, pt.Color)).ToList();
        var pointByLabel = points.ToDictionary(pt => pt.Label, pt => pt, StringComparer.Ordinal);
        var sidePanel = BuildRankedSidePanel(
            "Places",
            rankedItems,
            fmt,
            goodWhen,
            maxVal,
            desc,
            nextDesc => desc = nextDesc,
            onHoverLabel: lbl => canvas.SetLinkedLabel(lbl),
            customTooltip: (item, deltaTxt) =>
            {
                if (!pointByLabel.TryGetValue(item.Label, out var pt))
                    return (item.Label, [(valueLabel, DashboardFormat.FormatNumber(item.Value, fmt), p.SeriesAt(0))]);
                var title = string.IsNullOrEmpty(pt.Group) ? pt.Label : $"{pt.Label} · {pt.Group}";
                var valStr = DashboardFormat.FormatNumber(pt.Value, fmt);
                var rows = new List<(string, string, Color)>();
                if (pt.Previous is double pv)
                {
                    var nowStr = string.IsNullOrEmpty(deltaTxt) ? valStr : $"{deltaTxt}  {valStr}";
                    rows.Add((valueLabel, nowStr, pt.Color));
                    rows.Add(("Previous", DashboardFormat.FormatNumber(pv, fmt), p.MutedMark));
                }
                else
                {
                    rows.Add((valueLabel, valStr, pt.Color));
                }
                return (title, rows);
            },
            p,
            riseUnderLegend: hasGroupLegend,
            out getListPlot);
        wrap.Children.Add(new GeoLayoutPanel(mapCol, (Border)sidePanel, riseUnderLegend: hasGroupLegend));

        if (unplaced.Count > 0)
        {
            wrap.Children.Add(new TextBlock
            {
                Text = unplaced.Count == 1
                    ? $"1 place not on the map: {unplaced[0]}"
                    : $"{unplaced.Count} places not on the map: {string.Join(", ", unplaced)}",
                FontSize = 11.5,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                TextWrapping = TextWrapping.Wrap
            });
        }

        return wrap;
    }

    private sealed class PointGeoCanvas(
        DashboardHelpers.MapRegionAtlas? atlas,
        List<MapPointItem> points,
        double maxVal,
        OpenUIValue fmt,
        string valueLabel,
        DashboardPalette p,
        Action<string?>? onHoverLabel = null) : Control
    {
        private readonly List<(Point Pos, double Radius, int Idx)> _renderedPts = [];
        private List<(string Key, string RawName, Geometry Geo)>? _parsed;
        private int _hoverIdx = -1;
        private string? _linkedLabel;
        private string? _activeGroup;

        public void SetLinkedLabel(string? label)
        {
            if (string.Equals(_linkedLabel, label, StringComparison.Ordinal)) return;
            _linkedLabel = label;
            InvalidateVisual();
        }

        public void SetActiveGroup(string? group)
        {
            if (string.Equals(_activeGroup, group, StringComparison.Ordinal)) return;
            _activeGroup = group;
            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var w = double.IsInfinity(availableSize.Width) ? 460 : availableSize.Width;
            var aspect = atlas is not null && atlas.Height > 0 ? atlas.Width / atlas.Height : 2.0;
            return new Size(w, Math.Clamp(w / aspect, 180, 340));
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            // Reverse iterate so smaller dots drawn last on top win hit-testing over larger bubbles.
            for (var k = _renderedPts.Count - 1; k >= 0; k--)
            {
                var (c, r, idx) = _renderedPts[k];
                var dx = pos.X - c.X;
                var dy = pos.Y - c.Y;
                if (dx * dx + dy * dy > (r + 5) * (r + 5)) continue;

                var pt = points[idx];
                if (_hoverIdx != idx)
                {
                    _hoverIdx = idx;
                    InvalidateVisual();
                    onHoverLabel?.Invoke(pt.Label);
                }

                var title = string.IsNullOrEmpty(pt.Group) ? pt.Label : $"{pt.Label} · {pt.Group}";
                var valStr = DashboardFormat.FormatNumber(pt.Value, fmt);
                var rows = new List<(string, string, Color)>();
                if (pt.Previous is double pv)
                {
                    var dInfo = DashboardFormat.ComputeDelta(pt.Value, pv, fmt);
                    var nowStr = dInfo is not null ? $"{dInfo.Value.Text}  {valStr}" : valStr;
                    rows.Add((valueLabel, nowStr, pt.Color));
                    rows.Add(("Previous", DashboardFormat.FormatNumber(pv, fmt), p.MutedMark));
                }
                else
                {
                    rows.Add((valueLabel, valStr, pt.Color));
                }
                return (title, rows);
            }

            if (_hoverIdx != -1)
            {
                _hoverIdx = -1;
                InvalidateVisual();
                onHoverLabel?.Invoke(null);
            }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Transparent, new global::Avalonia.Rect(Bounds.Size));
            _renderedPts.Clear();
            _parsed ??= GeoChoroplethCanvas.ParseGeometries(atlas);
            if (atlas is null || _parsed.Count == 0 || Bounds.Width < 20) return;
            var scale = Math.Min(Bounds.Width / atlas.Width, Bounds.Height / atlas.Height);
            var ox = (Bounds.Width - atlas.Width * scale) / 2;
            var oy = (Bounds.Height - atlas.Height * scale) / 2;

            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(ox, oy)))
            {
                var pen = new Pen(OpenUITheme.Brush(p.Surface), 0.75 / Math.Max(0.2, scale));
                foreach (var (_, _, geo) in _parsed)
                    context.DrawGeometry(OpenUITheme.Brush(p.MapLand), pen, geo);
            }

            var activeIdx = _hoverIdx >= 0
                ? _hoverIdx
                : (_linkedLabel is not null ? points.FindIndex(pt => string.Equals(pt.Label, _linkedLabel, StringComparison.Ordinal)) : -1);
            var anyActive = activeIdx >= 0 || _activeGroup is not null;
            bool IsLit(int i) => activeIdx >= 0 ? activeIdx == i : (_activeGroup is null || string.Equals(points[i].Group, _activeGroup, StringComparison.Ordinal));

            for (var i = 0; i < points.Count; i++)
            {
                var pt = points[i];
                var screenPt = new Point(ox + pt.ProjectedX * scale, oy + pt.ProjectedY * scale);
                var rawR = 3.0 + Math.Sqrt(Math.Max(0, pt.Value) / maxVal) * 18.0;
                var svgArea = Math.PI * rawR * rawR;
                var r = Math.Max(2.2, rawR * scale);
                var fade = anyActive && !IsLit(i) ? 0.35 : 1.0;

                // Two-layer ScatterMark: translucent size-faded body + subtle outline + crisp solid pin dot
                var outerFill = Color.FromArgb((byte)Math.Round(ComputeScatterDotFillOpacity(svgArea) * fade * 255), pt.Color.R, pt.Color.G, pt.Color.B);
                var outerStroke = Color.FromArgb((byte)Math.Round(0.50 * fade * 255), pt.Color.R, pt.Color.G, pt.Color.B);
                context.DrawEllipse(OpenUITheme.Brush(outerFill), new Pen(OpenUITheme.Brush(outerStroke), 1.0), screenPt, r, r);

                var pinR = Math.Clamp(Math.Sqrt(12.0 / Math.PI) * Math.Max(0.85, scale), 1.7, 2.4);
                var pinFill = Color.FromArgb((byte)Math.Round(fade * 255), pt.Color.R, pt.Color.G, pt.Color.B);
                context.DrawEllipse(OpenUITheme.Brush(pinFill), null, screenPt, pinR, pinR);

                if (activeIdx == i)
                {
                    var ringCol = Color.FromArgb((byte)Math.Round(0.30 * 255), pt.Color.R, pt.Color.G, pt.Color.B);
                    context.DrawEllipse(null, new Pen(OpenUITheme.Brush(ringCol), Math.Max(2.5, 4.0 * scale)), screenPt, r + 4.0 * scale, r + 4.0 * scale);
                }

                _renderedPts.Add((screenPt, r, i));
            }

            // Non-overlapping PointLabels for top 8 largest places (with surface halo + optional leader hairline)
            if (_renderedPts.Count > 0)
            {
                const double labelFont = 11.0;
                const double lineH = labelFont + 3.0;
                var stageBounds = new global::Avalonia.Rect(ox, oy, atlas.Width * scale, atlas.Height * scale);
                var placedBoxes = new List<global::Avalonia.Rect>();
                var leaderBase = Color.FromArgb(128, p.InkMuted.R, p.InkMuted.G, p.InkMuted.B);

                var labelCount = Math.Min(8, _renderedPts.Count);
                for (var k = 0; k < labelCount; k++)
                {
                    var (center, r, idx) = _renderedPts[k];
                    var fade = anyActive && !IsLit(idx) ? 0.35 : 1.0;
                    var text = points[idx].Label;
                    var col = Color.FromArgb((byte)Math.Round(fade * 255), p.InkSecondary.R, p.InkSecondary.G, p.InkSecondary.B);
                    var ft = MeasureText(text, labelFont, FontWeight.Normal, col);
                    var haloCol = Color.FromArgb((byte)Math.Round(fade * 235), p.Surface.R, p.Surface.G, p.Surface.B);
                    var haloFt = MeasureText(text, labelFont, FontWeight.Normal, haloCol);
                    var tw = ft.Width;

                    var aboveTop = center.Y - r - 4.0 - ft.Height;
                    var belowTop = center.Y + r + 3.0;
                    double[] triesY = [aboveTop, belowTop, aboveTop - lineH, belowTop + lineH, aboveTop - 2 * lineH, belowTop + 2 * lineH];

                    for (var attempt = 0; attempt < triesY.Length; attempt++)
                    {
                        var topY = triesY[attempt];
                        var lx = Math.Clamp(center.X - tw / 2.0, stageBounds.Left, Math.Max(stageBounds.Left, stageBounds.Right - tw));
                        var box = new global::Avalonia.Rect(lx, topY, tw, ft.Height);
                        if (box.Top < stageBounds.Top - 4 || box.Bottom > stageBounds.Bottom + 4) continue;
                        if (placedBoxes.Any(b => box.Left < b.Right + 2 && b.Left < box.Right + 2 && box.Top < b.Bottom && b.Top < box.Bottom))
                            continue;

                        placedBoxes.Add(box);
                        if (attempt > 1)
                        {
                            var up = topY + ft.Height * 0.5 < center.Y;
                            var edgeY = up ? box.Bottom + 1 : box.Top - 1;
                            var lCol = Color.FromArgb((byte)Math.Round(fade * leaderBase.A), leaderBase.R, leaderBase.G, leaderBase.B);
                            context.DrawLine(new Pen(OpenUITheme.Brush(lCol), 1.0), new Point(center.X, up ? center.Y - r : center.Y + r), new Point(lx + tw / 2.0, edgeY));
                        }
                        context.DrawText(haloFt, new Point(lx - 1, topY));
                        context.DrawText(haloFt, new Point(lx + 1, topY));
                        context.DrawText(haloFt, new Point(lx, topY - 1));
                        context.DrawText(haloFt, new Point(lx, topY + 1));
                        context.DrawText(ft, new Point(lx, topY));
                        break;
                    }
                }
            }
        }
    }

    private sealed class StepChevronGlyph : Control
    {
        private readonly bool _isUp;
        private readonly Color _color;

        public StepChevronGlyph(bool isUp, Color color)
        {
            _isUp = isUp;
            _color = color;
            IsHitTestVisible = false;
        }

        public override void Render(DrawingContext context)
        {
            var pen = new Pen(OpenUITheme.Brush(_color), 1.5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
            var yTip = _isUp ? 4.0 : 7.0;
            var yWing = _isUp ? 7.0 : 4.0;
            context.DrawLine(pen, new Point(2.5, yWing), new Point(5.5, yTip));
            context.DrawLine(pen, new Point(5.5, yTip), new Point(8.5, yWing));
        }
    }

    internal sealed class GeoLayoutPanel : Panel
    {
        private const double StackThreshold = 584.0;
        private const double Gap = 16.0;
        private readonly Control _mapCol;
        private readonly Border _sidePanel;
        private readonly bool _riseUnderLegend;
        private bool? _lastStacked;

        public GeoLayoutPanel(Control mapCol, Border sidePanel, bool riseUnderLegend)
        {
            _mapCol = mapCol;
            _sidePanel = sidePanel;
            _riseUnderLegend = riseUnderLegend;
            Children.Add(mapCol);
            Children.Add(sidePanel);
        }

        private void ApplySideStyle(bool stacked)
        {
            if (_lastStacked == stacked) return;
            _lastStacked = stacked;
            if (stacked)
            {
                _sidePanel.BorderThickness = new Thickness(0);
                _sidePanel.Padding = new Thickness(0);
                _sidePanel.Margin = new Thickness(0);
            }
            else
            {
                _sidePanel.BorderThickness = new Thickness(1, 0, 0, 0);
                _sidePanel.Padding = new Thickness(16, 0, 0, 0);
                _sidePanel.Margin = _riseUnderLegend ? new Thickness(0, -28, 0, 0) : new Thickness(0);
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var finiteW = !double.IsInfinity(availableSize.Width) && availableSize.Width > 0;
            var stacked = finiteW && availableSize.Width < StackThreshold;
            ApplySideStyle(stacked);

            if (stacked)
            {
                var w = availableSize.Width;
                _mapCol.Measure(new Size(w, double.PositiveInfinity));
                _sidePanel.Measure(new Size(w, double.PositiveInfinity));
                return new Size(w, _mapCol.DesiredSize.Height + Gap + _sidePanel.DesiredSize.Height);
            }

            if (finiteW)
            {
                var contentW = Math.Max(0, availableSize.Width - Gap);
                var mapW = contentW * (1.65 / 2.65);
                var sideW = contentW * (1.0 / 2.65);
                _mapCol.Measure(new Size(mapW, availableSize.Height));
                _sidePanel.Measure(new Size(sideW, availableSize.Height));
                return new Size(availableSize.Width, Math.Max(_mapCol.DesiredSize.Height, _sidePanel.DesiredSize.Height));
            }

            _mapCol.Measure(availableSize);
            _sidePanel.Measure(availableSize);
            return new Size(
                _mapCol.DesiredSize.Width + Gap + _sidePanel.DesiredSize.Width,
                Math.Max(_mapCol.DesiredSize.Height, _sidePanel.DesiredSize.Height));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var stacked = finalSize.Width < StackThreshold;
            ApplySideStyle(stacked);

            if (stacked)
            {
                var mapH = _mapCol.DesiredSize.Height;
                var sideH = _sidePanel.DesiredSize.Height;
                _mapCol.Arrange(new Rect(0, 0, finalSize.Width, mapH));
                _sidePanel.Arrange(new Rect(0, mapH + Gap, finalSize.Width, sideH));
                return new Size(finalSize.Width, Math.Max(finalSize.Height, mapH + Gap + sideH));
            }

            var contentW = Math.Max(0, finalSize.Width - Gap);
            var mapW = contentW * (1.65 / 2.65);
            var sideW = contentW * (1.0 / 2.65);
            var h = Math.Max(finalSize.Height, Math.Max(_mapCol.DesiredSize.Height, _sidePanel.DesiredSize.Height));
            _mapCol.Arrange(new Rect(0, 0, mapW, h));
            _sidePanel.Arrange(new Rect(mapW + Gap, 0, sideW, h));
            return new Size(finalSize.Width, h);
        }
    }
}
