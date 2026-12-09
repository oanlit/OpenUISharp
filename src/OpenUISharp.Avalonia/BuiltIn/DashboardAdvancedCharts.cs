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

    private static Control BuildDonut(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");
        var centerLabel = el.GetString("centerLabel") ?? "Total";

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

    private static Control BuildSegmentedBar(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");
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

    private static Control BuildTreemap(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");
        var groups = DashboardHelpers.ToStrings(el.GetProp("groups"));
        var hasGroupsArg = el.GetProp("groups") is OpenUIArray && groups.Count > 0;
        var showCompare = DashboardHelpers.IsCompareEnabled(ctx);
        var prevNums = showCompare ? DashboardHelpers.ToNullableNumbers(el.GetProp("previous")) : [];
        var compareLabel = DashboardHelpers.CompareLabel(ctx);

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
        var footer = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 4, 0, 0) };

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
        DockPanel.SetDock(totalPanel, Dock.Right);
        footer.Children.Add(totalPanel);

        var keyPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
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
        keyPanel.Children.Add(glyphOuter);
        keyPanel.Children.Add(new TextBlock
        {
            Text = "Area is each part's share of the total",
            FontSize = 13,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        });
        footer.Children.Add(keyPanel);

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

    private static Control BuildWaterfall(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");
        var endLabel = el.GetString("endLabel") ?? "End";
        var goodWhen = (el.GetString("goodWhen") ?? "up").ToLowerInvariant();
        var subtotals = DashboardHelpers.ToStrings(el.GetProp("subtotals")).ToHashSet(StringComparer.Ordinal);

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

            var (yMin, yMax, yStep, hasNegative) = ComputeWaterfallScale(entries);
            var ySpan = Math.Max(1e-6, yMax - yMin);
            const double padL = 54;
            const double padR = 12;
            const double padT = 22;
            const double padB = 28;
            var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, Bounds.Width - padL - padR), Math.Max(20, Bounds.Height - padT - padB));
            double MapY(double v) => Math.Clamp(plot.Bottom - ((v - yMin) / ySpan) * plot.Height, plot.Top, plot.Bottom);

            for (var yv = yMin; yv <= yMax + yStep * 0.01; yv += yStep)
            {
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

                var lblFt = MeasureText(lbl, 11, FontWeight.Normal, p.InkMuted);
                context.DrawText(lblFt, new Point(x + (barW - lblFt.Width) / 2.0, plot.Bottom + 6));
            }
        }
    }

    // ── Funnel ──

    private static Control BuildFunnel(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");
        var basis = (el.GetString("basis") ?? "step").ToLowerInvariant();
        var count = Math.Min(labels.Count, values.Count);
        var maxVal = Math.Max(1e-6, values.Take(count).DefaultIfEmpty(1).Max());

        var biggestDropIdx = -1;
        var biggestDropPct = 0.0;
        for (var i = 1; i < count; i++)
        {
            if (values[i - 1] > 0)
            {
                var drop = (values[i - 1] - values[i]) / values[i - 1];
                if (drop > biggestDropPct) { biggestDropPct = drop; biggestDropIdx = i; }
            }
        }

        var stack = new StackPanel { Spacing = 8 };
        if (count >= 2 && values[0] > 0)
        {
            var overall = (values[count - 1] / values[0]) * 100.0;
            stack.Children.Add(new TextBlock
            {
                Text = $"Overall conversion: {overall:0.#}% ({DashboardFormat.FormatNumber(values[0], fmt)} → {DashboardFormat.FormatNumber(values[count - 1], fmt)})",
                FontSize = 12,
                Foreground = OpenUITheme.Brush(p.InkSecondary)
            });
        }

        for (var i = 0; i < count; i++)
        {
            var ratio = Math.Clamp(values[i] / maxVal, 0.04, 1.0);
            var denom = basis == "start" || i == 0 ? values[0] : values[i - 1];
            var convPct = denom > 0 ? (values[i] / denom) * 100.0 : 0;

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition(108, GridUnitType.Pixel));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(116, GridUnitType.Pixel));

            var lblTb = new TextBlock { Text = labels[i], FontSize = 12.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(lblTb, 0);
            row.Children.Add(lblTb);

            var barHost = new DashboardGoalBarControl(ratio, null, p) { VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(barHost, 1);
            row.Children.Add(barHost);

            var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(new TextBlock { Text = DashboardFormat.FormatNumber(values[i], fmt), FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = OpenUITheme.Brush(p.Ink) });
            if (i > 0)
            {
                var isWorst = i == biggestDropIdx;
                right.Children.Add(new Border
                {
                    Background = OpenUITheme.Brush(isWorst ? Color.FromArgb(26, p.Bad.R, p.Bad.G, p.Bad.B) : p.SurfaceSubtle),
                    CornerRadius = new CornerRadius(999),
                    Padding = new Thickness(6, 1),
                    Child = new TextBlock
                    {
                        Text = $"{convPct:0.#}%",
                        FontSize = 11,
                        FontWeight = FontWeight.Medium,
                        Foreground = OpenUITheme.Brush(isWorst ? p.Bad : p.InkMuted)
                    }
                });
            }
            Grid.SetColumn(right, 2);
            row.Children.Add(right);
            stack.Children.Add(row);
        }

        return stack;
    }

    // ── Flow (Sankey Diagram) ──

    private static Control BuildFlowSankey(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var fromList = DashboardHelpers.ToStrings(el.GetProp("from"));
        var toList = DashboardHelpers.ToStrings(el.GetProp("to"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");

        var links = new List<(string From, string To, double Value)>();
        var n = Math.Min(fromList.Count, Math.Min(toList.Count, values.Count));
        for (var i = 0; i < n; i++)
        {
            if (values[i] > 0 && !string.Equals(fromList[i], toList[i], StringComparison.Ordinal))
                links.Add((fromList[i], toList[i], values[i]));
        }

        var plot = new SankeyFlowControl(links, fmt, p);
        return WithFloatingTooltip(plot, pos => plot.HitTest(pos), p);
    }

    private sealed class SankeyFlowControl(List<(string From, string To, double Value)> links, OpenUIValue fmt, DashboardPalette p) : Control
    {
        private readonly List<(global::Avalonia.Rect Bounds, string Label, double Total, Color Color)> _nodeBoxes = [];
        private readonly List<(Point P0, Point P1, double Width, string From, string To, double Value, Color Color)> _ribbons = [];
        private string? _hoverNode;

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 440 : availableSize.Width, 230);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var nb in _nodeBoxes)
            {
                if (!nb.Bounds.Inflate(6).Contains(pos)) continue;
                if (_hoverNode != nb.Label) { _hoverNode = nb.Label; InvalidateVisual(); }
                return (nb.Label, [("Total flow", DashboardFormat.FormatNumber(nb.Total, fmt), nb.Color)]);
            }
            if (_hoverNode != null) { _hoverNode = null; InvalidateVisual(); }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            _nodeBoxes.Clear();
            _ribbons.Clear();
            if (links.Count == 0 || Bounds.Width < 120 || Bounds.Height < 80) return;

            var nodes = new Dictionary<string, int>(StringComparer.Ordinal);
            var incoming = new Dictionary<string, double>(StringComparer.Ordinal);
            var outgoing = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var (f, t, v) in links)
            {
                nodes.TryAdd(f, 0);
                nodes.TryAdd(t, 0);
                outgoing[f] = outgoing.GetValueOrDefault(f) + v;
                incoming[t] = incoming.GetValueOrDefault(t) + v;
            }

            // Assign topological column layers
            for (var pass = 0; pass < nodes.Count; pass++)
            {
                foreach (var (f, t, _) in links)
                    nodes[t] = Math.Max(nodes[t], nodes[f] + 1);
            }
            var maxLayer = Math.Max(1, nodes.Values.Max());
            var byLayer = Enumerable.Range(0, maxLayer + 1)
                .Select(layer => nodes.Where(kv => kv.Value == layer).Select(kv => kv.Key).ToList())
                .ToList();

            const double padX = 10;
            const double padY = 12;
            const double nodeW = 12;
            var usableW = Math.Max(60, Bounds.Width - padX * 2 - nodeW);
            var usableH = Math.Max(40, Bounds.Height - padY * 2);

            var maxLayerSum = Math.Max(1e-6, byLayer.Select(l => l.Sum(k => Math.Max(incoming.GetValueOrDefault(k), outgoing.GetValueOrDefault(k)))).Max());
            var scaleY = (usableH * 0.78) / maxLayerSum;
            var colorMap = new Dictionary<string, Color>(StringComparer.Ordinal);
            var nodeRects = new Dictionary<string, global::Avalonia.Rect>(StringComparer.Ordinal);

            var colorIdx = 0;
            for (var layer = 0; layer <= maxLayer; layer++)
            {
                var list = byLayer[layer];
                var x = padX + (maxLayer == 0 ? 0 : usableW * layer / maxLayer);
                var sumH = list.Sum(k => Math.Max(10, Math.Max(incoming.GetValueOrDefault(k), outgoing.GetValueOrDefault(k)) * scaleY));
                var gap = list.Count > 1 ? Math.Min(18, (usableH - sumH) / (list.Count - 1)) : 0;
                var y = padY + Math.Max(0, (usableH - sumH - gap * Math.Max(0, list.Count - 1)) / 2);

                foreach (var k in list)
                {
                    var tot = Math.Max(incoming.GetValueOrDefault(k), outgoing.GetValueOrDefault(k));
                    var nh = Math.Max(10, tot * scaleY);
                    var col = p.SeriesAt(colorIdx++);
                    colorMap[k] = col;
                    var rect = new global::Avalonia.Rect(x, y, nodeW, nh);
                    nodeRects[k] = rect;
                    _nodeBoxes.Add((rect, k, tot, col));
                    y += nh + Math.Max(6, gap);
                }
            }

            var outOffsets = nodes.Keys.ToDictionary(k => k, _ => 0.0, StringComparer.Ordinal);
            var inOffsets = nodes.Keys.ToDictionary(k => k, _ => 0.0, StringComparer.Ordinal);
            foreach (var (f, t, v) in links)
            {
                var fr = nodeRects[f];
                var tr = nodeRects[t];
                var thickness = Math.Max(2, v * scaleY);
                var y0 = fr.Top + outOffsets[f] + thickness / 2;
                var y1 = tr.Top + inOffsets[t] + thickness / 2;
                outOffsets[f] += thickness;
                inOffsets[t] += thickness;

                var active = _hoverNode is null || _hoverNode == f || _hoverNode == t;
                var col = colorMap[f];
                var alpha = (byte)(active ? 84 : 24);
                var c1 = new Point(fr.Right + (tr.Left - fr.Right) * 0.5, y0);
                var c2 = new Point(fr.Right + (tr.Left - fr.Right) * 0.5, y1);
                var path = new StreamGeometry();
                using (var gc = path.Open())
                {
                    gc.BeginFigure(new Point(fr.Right, y0), false);
                    gc.CubicBezierTo(c1, c2, new Point(tr.Left, y1));
                }
                context.DrawGeometry(null, new Pen(OpenUITheme.Brush(Color.FromArgb(alpha, col.R, col.G, col.B)), thickness), path);
            }

            foreach (var (rect, lbl, tot, col) in _nodeBoxes)
            {
                context.DrawRectangle(OpenUITheme.Brush(col), null, rect, 3, 3);
                var ft = MeasureText($"{lbl} ({DashboardFormat.FormatNumber(tot, fmt, axis: true)})", 11, FontWeight.Medium, p.Ink);
                var tx = rect.Right + 6 + ft.Width > Bounds.Width ? Math.Max(4, rect.Left - ft.Width - 6) : rect.Right + 6;
                context.DrawText(ft, new Point(tx, rect.Top + (rect.Height - ft.Height) / 2));
            }
        }
    }

    // ── Cohorts & Heatmap ──

    private static Control BuildCohorts(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var cohortsRaw = DashboardHelpers.ToStrings(el.GetProp("cohorts"));
        var periodsRaw = DashboardHelpers.ToStrings(el.GetProp("periods"));
        var valuesRaw = DashboardHelpers.ToNullableNumbers(el.GetProp("values"));
        var sizesRaw = DashboardHelpers.ToNullableNumbers(el.GetProp("sizes"));
        var fmt = el.GetProp("format");
        var initialView = el.GetBool("showValues") ? (el.GetString("view") ?? "percent") : "none";

        var (rows, cols, grid) = DashboardHelpers.ToGrid(cohortsRaw, periodsRaw, valuesRaw);
        var sizes = rows.Select(r =>
        {
            var idx = cohortsRaw.IndexOf(r);
            return idx >= 0 && idx < sizesRaw.Count ? sizesRaw[idx] : null;
        }).ToList();

        var viewMode = initialView;
        var host = new StackPanel { Spacing = 8 };

        void Rebuild()
        {
            host.Children.Clear();

            var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
            foreach (var (k, lbl) in new[] { ("none", "Hide"), ("percent", "Percent"), ("people", "People") })
            {
                var isAct = viewMode == k;
                var btn = OpenUIControlChrome.CreateStyledButton(
                    new TextBlock { Text = lbl, FontSize = 11.5, Foreground = OpenUITheme.Brush(isAct ? p.Ink : p.InkMuted) },
                    isAct ? p.SurfaceSubtle : Colors.Transparent, p.SurfaceSubtle, p.NeutralSoft, p.Ink,
                    isAct ? p.BorderStrong : Colors.Transparent, new CornerRadius(6), new Thickness(1), new Thickness(8, 3), minHeight: 24);
                btn.Click += (_, _) => { viewMode = k; Rebuild(); };
                bar.Children.Add(btn);
            }
            host.Children.Add(bar);

            var tGrid = new Grid();
            tGrid.ColumnDefinitions.Add(new ColumnDefinition(84, GridUnitType.Pixel));
            if (sizes.Any(s => s.HasValue)) tGrid.ColumnDefinitions.Add(new ColumnDefinition(56, GridUnitType.Pixel));
            for (var c = 0; c < cols.Count; c++) tGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            var colOffset = sizes.Any(s => s.HasValue) ? 2 : 1;
            tGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            tGrid.Children.Add(new TextBlock { Text = "Cohort", FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.InkMuted), Margin = new Thickness(4) });
            if (colOffset == 2)
            {
                var szHdr = new TextBlock { Text = "Size", FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.InkMuted), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(4) };
                Grid.SetColumn(szHdr, 1);
                tGrid.Children.Add(szHdr);
            }
            for (var c = 0; c < cols.Count; c++)
            {
                var ch = new TextBlock { Text = cols[c], FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.InkMuted), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(4) };
                Grid.SetColumn(ch, colOffset + c);
                tGrid.Children.Add(ch);
            }

            var flatVals = valuesRaw.Where(v => v.HasValue).Select(v => v!.Value).ToList();
            var minV = flatVals.DefaultIfEmpty(0).Min();
            var maxV = flatVals.DefaultIfEmpty(100).Max();

            for (var r = 0; r < rows.Count; r++)
            {
                tGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var rLbl = new TextBlock { Text = rows[r], FontSize = 12, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) };
                Grid.SetRow(rLbl, r + 1);
                tGrid.Children.Add(rLbl);

                if (colOffset == 2)
                {
                    var sTb = new TextBlock
                    {
                        Text = sizes[r].HasValue ? DashboardFormat.FormatNumber(sizes[r]!.Value, OpenUIValue.FromString("compact")) : "—",
                        FontSize = 12,
                        Foreground = OpenUITheme.Brush(p.InkSecondary),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(4)
                    };
                    Grid.SetRow(sTb, r + 1);
                    Grid.SetColumn(sTb, 1);
                    tGrid.Children.Add(sTb);
                }

                for (var c = 0; c < cols.Count; c++)
                {
                    var v = grid[r, c];
                    var cellBg = v.HasValue ? p.SeqColor(v.Value, minV, maxV) : p.SurfaceSubtle;
                    var textCol = v.HasValue && (v.Value - minV) / Math.Max(1e-6, maxV - minV) > 0.65 ? p.SeqInk[7] : p.Ink;
                    var cellTxt = !v.HasValue || viewMode == "none"
                        ? ""
                        : viewMode == "people" && sizes[r].HasValue
                            ? DashboardFormat.FormatNumber(Math.Round(sizes[r]!.Value * v.Value / 100.0), OpenUIValue.FromString("compact"))
                            : DashboardFormat.FormatNumber(v.Value, fmt);

                    var cell = new Border
                    {
                        Background = OpenUITheme.Brush(cellBg),
                        CornerRadius = new CornerRadius(5),
                        Margin = new Thickness(2),
                        Padding = new Thickness(6, 7),
                        Child = new TextBlock { Text = cellTxt, FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(textCol), HorizontalAlignment = HorizontalAlignment.Center }
                    };
                    if (v.HasValue) ToolTip.SetTip(cell, $"{rows[r]} · {cols[c]}: {DashboardFormat.FormatNumber(v.Value, fmt)}");
                    Grid.SetRow(cell, r + 1);
                    Grid.SetColumn(cell, colOffset + c);
                    tGrid.Children.Add(cell);
                }
            }
            host.Children.Add(tGrid);
        }

        Rebuild();
        return host;
    }

    private static Control BuildHeatmap(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var rowsRaw = DashboardHelpers.ToStrings(el.GetProp("rows"));
        var colsRaw = DashboardHelpers.ToStrings(el.GetProp("columns"));
        var valsRaw = DashboardHelpers.ToNullableNumbers(el.GetProp("values"));
        var fmt = el.GetProp("format");
        var hasMid = el.GetProp("midpoint") is OpenUINumber;
        var midpoint = el.GetNumber("midpoint", 0);
        var viewMode = el.GetBool("showValues") ? (el.GetString("view") ?? "count") : "none";

        var (rows, cols, grid) = DashboardHelpers.ToGrid(rowsRaw, colsRaw, valsRaw);
        var flat = valsRaw.Where(v => v.HasValue).Select(v => v!.Value).ToList();
        var minV = flat.DefaultIfEmpty(0).Min();
        var maxV = flat.DefaultIfEmpty(1).Max();
        var grandTotal = Math.Max(1e-6, flat.Sum());
        var maxAbsDiv = Math.Max(1e-6, flat.Select(v => Math.Abs(v - midpoint)).DefaultIfEmpty(1).Max());

        var host = new StackPanel { Spacing = 8 };
        void Rebuild()
        {
            host.Children.Clear();
            var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
            foreach (var (k, lbl) in new[] { ("none", "Hide"), ("count", "Count"), ("total", "% Total"), ("row", "% Row") })
            {
                var isAct = viewMode == k;
                var btn = OpenUIControlChrome.CreateStyledButton(
                    new TextBlock { Text = lbl, FontSize = 11.5, Foreground = OpenUITheme.Brush(isAct ? p.Ink : p.InkMuted) },
                    isAct ? p.SurfaceSubtle : Colors.Transparent, p.SurfaceSubtle, p.NeutralSoft, p.Ink,
                    isAct ? p.BorderStrong : Colors.Transparent, new CornerRadius(6), new Thickness(1), new Thickness(8, 3), minHeight: 24);
                btn.Click += (_, _) => { viewMode = k; Rebuild(); };
                bar.Children.Add(btn);
            }
            host.Children.Add(bar);

            var tGrid = new Grid();
            tGrid.ColumnDefinitions.Add(new ColumnDefinition(72, GridUnitType.Pixel));
            for (var c = 0; c < cols.Count; c++) tGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            tGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < cols.Count; c++)
            {
                var ch = new TextBlock { Text = cols[c], FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.InkMuted), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(4) };
                Grid.SetColumn(ch, c + 1);
                tGrid.Children.Add(ch);
            }

            for (var r = 0; r < rows.Count; r++)
            {
                tGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var rowSum = Math.Max(1e-6, Enumerable.Range(0, cols.Count).Sum(c => grid[r, c] ?? 0));
                var rLbl = new TextBlock { Text = rows[r], FontSize = 12, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) };
                Grid.SetRow(rLbl, r + 1);
                tGrid.Children.Add(rLbl);

                for (var c = 0; c < cols.Count; c++)
                {
                    var v = grid[r, c];
                    var cellBg = !v.HasValue
                        ? p.SurfaceSubtle
                        : hasMid ? p.DivColor(v.Value, midpoint, maxAbsDiv) : p.SeqColor(v.Value, minV, maxV);
                    var lightText = v.HasValue && !hasMid && (v.Value - minV) / Math.Max(1e-6, maxV - minV) > 0.65;
                    var cellTxt = !v.HasValue || viewMode == "none"
                        ? ""
                        : viewMode == "total" ? $"{(v.Value / grandTotal * 100):0.#}%"
                        : viewMode == "row" ? $"{(v.Value / rowSum * 100):0.#}%"
                        : DashboardFormat.FormatNumber(v.Value, fmt);

                    var cell = new Border
                    {
                        Background = OpenUITheme.Brush(cellBg),
                        CornerRadius = new CornerRadius(5),
                        Margin = new Thickness(2),
                        Padding = new Thickness(6, 8),
                        Child = new TextBlock { Text = cellTxt, FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(lightText ? p.SeqInk[7] : p.Ink), HorizontalAlignment = HorizontalAlignment.Center }
                    };
                    if (v.HasValue) ToolTip.SetTip(cell, $"{rows[r]} × {cols[c]}: {DashboardFormat.FormatNumber(v.Value, fmt)}");
                    Grid.SetRow(cell, r + 1);
                    Grid.SetColumn(cell, c + 1);
                    tGrid.Children.Add(cell);
                }
            }
            host.Children.Add(tGrid);
        }

        Rebuild();
        return host;
    }

    // ── Scatter ──

    private static Control BuildScatter(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var xs = DashboardHelpers.ToNullableNumbers(el.GetProp("xs"));
        var ys = DashboardHelpers.ToNullableNumbers(el.GetProp("ys"));
        var xLabel = el.GetString("xLabel") ?? "X";
        var yLabel = el.GetString("yLabel") ?? "Y";
        var xFmt = el.GetProp("xFormat");
        var yFmt = el.GetProp("yFormat");
        var sizes = DashboardHelpers.ToNullableNumbers(el.GetProp("sizes"));
        var groups = DashboardHelpers.ToStrings(el.GetProp("groups"));
        var refs = ParseReferences(el.GetProp("references"));
        var sizeLabel = el.GetString("sizeLabel") ?? "Size";

        var plot = new ScatterBubbleControl(labels, xs, ys, xLabel, yLabel, xFmt, yFmt, sizes, groups, refs, sizeLabel, p);
        var groupNames = groups.Distinct(StringComparer.Ordinal).ToList();
        var stack = new StackPanel { Spacing = 8 };
        if (groupNames.Count > 1)
            stack.Children.Add(BuildLegendRow(groupNames.Select((g, i) => (g, p.SeriesAt(i), false)), p));
        stack.Children.Add(WithFloatingTooltip(plot, pos => plot.HitTest(pos), p));
        return stack;
    }

    private sealed class ScatterBubbleControl(
        List<string> labels, List<double?> xs, List<double?> ys, string xLabel, string yLabel,
        OpenUIValue xFmt, OpenUIValue yFmt, List<double?> sizes, List<string> groups,
        List<ReferenceSpec> refs, string sizeLabel, DashboardPalette p) : Control
    {
        private readonly List<(Point Center, double Radius, int Idx, Color Color)> _pts = [];

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? 380 : availableSize.Width, 235);

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos)
        {
            foreach (var (c, r, idx, col) in _pts)
            {
                var dx = pos.X - c.X;
                var dy = pos.Y - c.Y;
                if (dx * dx + dy * dy <= (r + 5) * (r + 5))
                {
                    var rows = new List<(string, string, Color)>
                    {
                        (xLabel, DashboardFormat.FormatNumber(xs[idx]!.Value, xFmt), col),
                        (yLabel, DashboardFormat.FormatNumber(ys[idx]!.Value, yFmt), col)
                    };
                    if (idx < sizes.Count && sizes[idx].HasValue)
                        rows.Add((sizeLabel, DashboardFormat.FormatNumber(sizes[idx]!.Value, OpenUIValue.FromString("compact")), p.InkMuted));
                    return (labels[idx], rows);
                }
            }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            _pts.Clear();
            var count = Math.Min(labels.Count, Math.Min(xs.Count, ys.Count));
            var valid = Enumerable.Range(0, count).Where(i => xs[i].HasValue && ys[i].HasValue).ToList();
            if (valid.Count == 0 || Bounds.Width < 90) return;

            var xVals = valid.Select(i => xs[i]!.Value).Concat(refs.Where(r => r.Axis == "x").Select(r => r.Value));
            var yVals = valid.Select(i => ys[i]!.Value).Concat(refs.Where(r => r.Axis == "y").Select(r => r.Value));
            var (xMin, xMax, xStep) = ComputeNiceScale(xVals.Min(), xVals.Max(), 4);
            var (yMin, yMax, yStep) = ComputeNiceScale(yVals.Min(), yVals.Max(), 4);
            var xSpan = Math.Max(1e-6, xMax - xMin);
            var ySpan = Math.Max(1e-6, yMax - yMin);

            const double padL = 52;
            const double padR = 16;
            const double padT = 16;
            const double padB = 34;
            var plot = new global::Avalonia.Rect(padL, padT, Math.Max(20, Bounds.Width - padL - padR), Math.Max(20, Bounds.Height - padT - padB));
            double MapX(double v) => plot.Left + ((v - xMin) / xSpan) * plot.Width;
            double MapY(double v) => plot.Bottom - ((v - yMin) / ySpan) * plot.Height;

            for (var xv = xMin; xv <= xMax + xStep * 0.01; xv += xStep)
            {
                var px = MapX(xv);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(px, plot.Top), new Point(px, plot.Bottom));
                var ft = MeasureText(DashboardFormat.FormatNumber(xv, xFmt, axis: true), 10.5, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(px - ft.Width / 2, plot.Bottom + 3));
            }
            for (var yv = yMin; yv <= yMax + yStep * 0.01; yv += yStep)
            {
                var py = MapY(yv);
                context.DrawLine(new Pen(OpenUITheme.Brush(p.GridLine), 1), new Point(plot.Left, py), new Point(plot.Right, py));
                var ft = MeasureText(DashboardFormat.FormatNumber(yv, yFmt, axis: true), 10.5, FontWeight.Normal, p.InkMuted);
                context.DrawText(ft, new Point(Math.Max(0, plot.Left - ft.Width - 6), py - ft.Height / 2));
            }

            var xAxisFt = MeasureText(xLabel, 10.5, FontWeight.Medium, p.InkMuted);
            context.DrawText(xAxisFt, new Point(plot.Left + (plot.Width - xAxisFt.Width) / 2, plot.Bottom + 18));

            foreach (var rf in refs)
            {
                if (rf.Axis == "x")
                {
                    var rx = MapX(rf.Value);
                    context.DrawLine(new Pen(OpenUITheme.Brush(p.InkSecondary), 1, DashStyle.Dash), new Point(rx, plot.Top), new Point(rx, plot.Bottom));
                    var rFt = MeasureText(rf.Label, 10, FontWeight.Medium, p.InkMuted);
                    context.DrawText(rFt, new Point(rx + 4, plot.Top + 2));
                }
                else
                {
                    var ry = MapY(rf.Value);
                    context.DrawLine(new Pen(OpenUITheme.Brush(p.InkSecondary), 1, DashStyle.Dash), new Point(plot.Left, ry), new Point(plot.Right, ry));
                }
            }

            var maxSize = sizes.Where(s => s.HasValue).Select(s => s!.Value).DefaultIfEmpty(1).Max();
            var groupOrder = groups.Distinct(StringComparer.Ordinal).ToList();

            foreach (var i in valid)
            {
                var pt = new Point(MapX(xs[i]!.Value), MapY(ys[i]!.Value));
                var rad = i < sizes.Count && sizes[i].HasValue && maxSize > 0
                    ? 5 + 11 * Math.Sqrt(Math.Max(0, sizes[i]!.Value) / maxSize)
                    : 6.5;
                var grpIdx = i < groups.Count ? Math.Max(0, groupOrder.IndexOf(groups[i])) : 0;
                var col = p.SeriesAt(grpIdx);
                var fill = Color.FromArgb(190, col.R, col.G, col.B);
                context.DrawEllipse(OpenUITheme.Brush(fill), new Pen(OpenUITheme.Brush(p.Surface), 1.5), pt, rad, rad);
                _pts.Add((pt, rad, i, col));

                var lblFt = MeasureText(labels[i], 10.5, FontWeight.Normal, p.InkSecondary);
                context.DrawText(lblFt, new Point(Math.Min(plot.Right - lblFt.Width, pt.X + rad + 4), pt.Y - lblFt.Height / 2));
            }
        }
    }

    // ── Maps (GeoMap & PointMap) ──

    private static Control BuildGeoMap(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var region = string.Equals(el.GetString("region"), "us", StringComparison.OrdinalIgnoreCase) ? "us" : "world";
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var values = DashboardHelpers.ToNullableNumbers(el.GetProp("values"));
        var previous = DashboardHelpers.ToNullableNumbers(el.GetProp("previous"));
        var fmt = el.GetProp("format");
        var goodWhen = el.GetString("goodWhen");
        var limit = el.GetProp("limit") is OpenUINumber ln ? Math.Max(1, (int)ln.Value) : labels.Count;
        var initialView = string.Equals(el.GetString("view"), "total", StringComparison.OrdinalIgnoreCase) ? "total" : "count";

        var atlas = DashboardHelpers.Atlas;
        var regionAtlas = atlas is null ? null : (region == "us" ? atlas.Us : atlas.World);

        var entries = new List<(string Label, string ShapeKey, double Value, double? Prev)>();
        var total = 0.0;
        for (var i = 0; i < Math.Min(labels.Count, values.Count); i++)
        {
            if (values[i] is double v)
            {
                var sk = DashboardHelpers.NormalizeGeo(DashboardHelpers.ShapeName(labels[i], region));
                entries.Add((DashboardHelpers.DisplayGeoName(labels[i], region), sk, v, i < previous.Count ? previous[i] : null));
                total += v;
            }
        }
        var sorted = entries.OrderByDescending(e => e.Value).Take(limit).ToList();
        var viewMode = initialView;
        string? hoveredShape = null;

        var host = new StackPanel { Spacing = 8 };
        void Rebuild()
        {
            host.Children.Clear();
            var switchBar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
            foreach (var (k, lbl) in new[] { ("count", "Count"), ("total", "% of total") })
            {
                var isAct = viewMode == k;
                var btn = OpenUIControlChrome.CreateStyledButton(
                    new TextBlock { Text = lbl, FontSize = 11.5, Foreground = OpenUITheme.Brush(isAct ? p.Ink : p.InkMuted) },
                    isAct ? p.SurfaceSubtle : Colors.Transparent, p.SurfaceSubtle, p.NeutralSoft, p.Ink,
                    isAct ? p.BorderStrong : Colors.Transparent, new CornerRadius(6), new Thickness(1), new Thickness(8, 3), minHeight: 24);
                btn.Click += (_, _) => { viewMode = k; Rebuild(); };
                switchBar.Children.Add(btn);
            }
            host.Children.Add(switchBar);

            var layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition(1.55, GridUnitType.Star));
            layout.ColumnDefinitions.Add(new ColumnDefinition(14, GridUnitType.Pixel));
            layout.ColumnDefinitions.Add(new ColumnDefinition(1.0, GridUnitType.Star));

            var byShape = entries.ToDictionary(e => e.ShapeKey, e => e, StringComparer.Ordinal);
            var minV = entries.Select(e => viewMode == "total" && total > 0 ? e.Value / total * 100 : e.Value).DefaultIfEmpty(0).Min();
            var maxV = entries.Select(e => viewMode == "total" && total > 0 ? e.Value / total * 100 : e.Value).DefaultIfEmpty(1).Max();

            var mapCanvas = new GeoChoroplethCanvas(regionAtlas, byShape, () => hoveredShape, minV, maxV, total, viewMode, p);
            Grid.SetColumn(mapCanvas, 0);
            layout.Children.Add(mapCanvas);

            var listStack = new StackPanel { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
            foreach (var item in sorted)
            {
                var shownVal = viewMode == "total" && total > 0 ? item.Value / total * 100 : item.Value;
                var usedFmt = viewMode == "total" ? OpenUIValue.FromString("percent") : fmt;
                var rowBorder = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(6, 4),
                    Background = OpenUITheme.Brush(Colors.Transparent),
                    Child = new DockPanel
                    {
                        LastChildFill = false,
                        Children =
                        {
                            new TextBlock { Text = item.Label, FontSize = 12, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink) },
                            new TextBlock { Text = DashboardFormat.FormatNumber(shownVal, usedFmt), FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = OpenUITheme.Brush(p.Ink), [DockPanel.DockProperty] = Dock.Right }
                        }
                    }
                };
                rowBorder.PointerEntered += (_, _) => { hoveredShape = item.ShapeKey; rowBorder.Background = OpenUITheme.Brush(p.SurfaceSubtle); mapCanvas.InvalidateVisual(); };
                rowBorder.PointerExited += (_, _) => { hoveredShape = null; rowBorder.Background = OpenUITheme.Brush(Colors.Transparent); mapCanvas.InvalidateVisual(); };
                listStack.Children.Add(rowBorder);
            }
            Grid.SetColumn(listStack, 2);
            layout.Children.Add(listStack);
            host.Children.Add(layout);
        }

        Rebuild();
        return host;
    }

    private sealed class GeoChoroplethCanvas(
        DashboardHelpers.MapRegionAtlas? atlas,
        Dictionary<string, (string Label, string ShapeKey, double Value, double? Prev)> byShape,
        Func<string?> getHover,
        double minV, double maxV, double total, string viewMode, DashboardPalette p) : Control
    {
        private List<(string Key, Geometry Geo)>? _parsed;
        private static readonly Dictionary<string, List<(string Key, Geometry Geo)>> GeoCache = new(StringComparer.Ordinal);

        internal static List<(string Key, Geometry Geo)> ParseGeometries(DashboardHelpers.MapRegionAtlas? a)
        {
            if (a is null) return [];
            var cacheKey = $"{a.Width}x{a.Height}:{a.Shapes.Length}";
            if (GeoCache.TryGetValue(cacheKey, out var cached)) return cached;
            var list = new List<(string, Geometry)>(a.Shapes.Length);
            foreach (var s in a.Shapes)
            {
                try
                {
                    list.Add((DashboardHelpers.NormalizeGeo(s.Name), Geometry.Parse(s.D)));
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
            return new Size(w, Math.Clamp(w / aspect, 160, 320));
        }

        public override void Render(DrawingContext context)
        {
            _parsed ??= ParseGeometries(atlas);
            if (atlas is null || _parsed.Count == 0 || Bounds.Width < 20) return;
            var scale = Math.Min(Bounds.Width / atlas.Width, Bounds.Height / atlas.Height);
            var ox = (Bounds.Width - atlas.Width * scale) / 2;
            var oy = (Bounds.Height - atlas.Height * scale) / 2;

            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(ox, oy)))
            {
                var active = getHover();
                var strokePen = new Pen(OpenUITheme.Brush(p.Surface), 0.7 / Math.Max(0.2, scale));
                var hiPen = new Pen(OpenUITheme.Brush(p.Ink), 1.6 / Math.Max(0.2, scale));

                foreach (var (key, geo) in _parsed)
                {
                    var fill = p.MapLand;
                    if (byShape.TryGetValue(key, out var entry))
                    {
                        var val = viewMode == "total" && total > 0 ? entry.Value / total * 100 : entry.Value;
                        fill = p.SeqColor(val, minV, maxV);
                    }
                    context.DrawGeometry(OpenUITheme.Brush(fill), key == active ? hiPen : strokePen, geo);
                }
            }
        }
    }

    private static Control BuildPointMap(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var region = string.Equals(el.GetString("region"), "us", StringComparison.OrdinalIgnoreCase) ? "us" : "world";
        var labels = DashboardHelpers.ToStrings(el.GetProp("labels"));
        var lats = DashboardHelpers.ToNumbers(el.GetProp("lats"));
        var lons = DashboardHelpers.ToNumbers(el.GetProp("lons"));
        var values = DashboardHelpers.ToNumbers(el.GetProp("values"));
        var groups = DashboardHelpers.ToStrings(el.GetProp("groups"));
        var fmt = el.GetProp("format");
        var valueLabel = el.GetString("valueLabel") ?? "Value";

        var atlas = DashboardHelpers.Atlas;
        var regionAtlas = atlas is null ? null : (region == "us" ? atlas.Us : atlas.World);

        var count = new[] { labels.Count, lats.Count, lons.Count, values.Count }.Min();
        var points = new List<(string Label, double Lat, double Lon, double Value, string Group)>(count);
        for (var i = 0; i < count; i++)
            points.Add((labels[i], lats[i], lons[i], values[i], i < groups.Count ? groups[i] : "Default"));

        var grpColors = new Dictionary<string, Color>(StringComparer.Ordinal);
        foreach (var pt in points)
            if (!grpColors.ContainsKey(pt.Group)) grpColors[pt.Group] = p.SeriesAt(grpColors.Count);

        var canvas = new PointGeoCanvas(region, regionAtlas, points, grpColors, fmt, p);
        var wrap = new StackPanel { Spacing = 8 };
        if (grpColors.Count > 1)
            wrap.Children.Add(BuildLegendRow(grpColors.Select(kv => (kv.Key, kv.Value, false)), p));

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(1.55, GridUnitType.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(14, GridUnitType.Pixel));
        grid.ColumnDefinitions.Add(new ColumnDefinition(1.0, GridUnitType.Star));

        var tipHost = WithFloatingTooltip(canvas, pos => canvas.HitTest(pos, valueLabel), p);
        Grid.SetColumn(tipHost, 0);
        grid.Children.Add(tipHost);

        var ranked = points.OrderByDescending(pt => pt.Value).Take(8).ToList();
        var list = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        foreach (var pt in ranked)
        {
            var dock = new DockPanel { LastChildFill = false };
            var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            left.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(999), Background = OpenUITheme.Brush(grpColors[pt.Group]), VerticalAlignment = VerticalAlignment.Center });
            left.Children.Add(new TextBlock { Text = pt.Label, FontSize = 12, Foreground = OpenUITheme.Brush(p.Ink) });
            DockPanel.SetDock(left, Dock.Left);
            dock.Children.Add(left);
            var valTb = new TextBlock { Text = DashboardFormat.FormatNumber(pt.Value, fmt), FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = OpenUITheme.Brush(p.Ink) };
            DockPanel.SetDock(valTb, Dock.Right);
            dock.Children.Add(valTb);
            list.Children.Add(dock);
        }
        Grid.SetColumn(list, 2);
        grid.Children.Add(list);
        wrap.Children.Add(grid);
        return wrap;
    }

    private sealed class PointGeoCanvas(
        string region,
        DashboardHelpers.MapRegionAtlas? atlas,
        List<(string Label, double Lat, double Lon, double Value, string Group)> points,
        Dictionary<string, Color> grpColors,
        OpenUIValue fmt,
        DashboardPalette p) : Control
    {
        private readonly List<(Point Pos, double Radius, int Idx)> _renderedPts = [];
        private List<(string Key, Geometry Geo)>? _parsed;

        protected override Size MeasureOverride(Size availableSize)
        {
            var w = double.IsInfinity(availableSize.Width) ? 460 : availableSize.Width;
            var aspect = atlas is not null && atlas.Height > 0 ? atlas.Width / atlas.Height : 2.0;
            return new Size(w, Math.Clamp(w / aspect, 160, 320));
        }

        public (string Title, List<(string Name, string Value, Color Dot)> Rows)? HitTest(Point pos, string valueLabel)
        {
            foreach (var (c, r, idx) in _renderedPts)
            {
                var dx = pos.X - c.X;
                var dy = pos.Y - c.Y;
                if (dx * dx + dy * dy <= (r + 5) * (r + 5))
                {
                    var pt = points[idx];
                    return (pt.Label, [(valueLabel, DashboardFormat.FormatNumber(pt.Value, fmt), grpColors[pt.Group])]);
                }
            }
            return null;
        }

        public override void Render(DrawingContext context)
        {
            _renderedPts.Clear();
            _parsed ??= GeoChoroplethCanvas.ParseGeometries(atlas);
            if (atlas is null || _parsed.Count == 0 || Bounds.Width < 20) return;
            var scale = Math.Min(Bounds.Width / atlas.Width, Bounds.Height / atlas.Height);
            var ox = (Bounds.Width - atlas.Width * scale) / 2;
            var oy = (Bounds.Height - atlas.Height * scale) / 2;

            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(ox, oy)))
            {
                var pen = new Pen(OpenUITheme.Brush(p.Surface), 0.7 / Math.Max(0.2, scale));
                foreach (var (_, geo) in _parsed)
                    context.DrawGeometry(OpenUITheme.Brush(p.MapLand), pen, geo);
            }

            var maxVal = Math.Max(1e-6, points.Select(pt => pt.Value).DefaultIfEmpty(1).Max());
            for (var i = 0; i < points.Count; i++)
            {
                var pt = points[i];
                var proj = region == "us"
                    ? DashboardHelpers.ProjectUsAlbers(pt.Lat, pt.Lon, atlas.Scale, atlas.Translate[0], atlas.Translate[1])
                    : DashboardHelpers.ProjectWorldNaturalEarth(pt.Lat, pt.Lon, atlas.Scale, atlas.Translate[0], atlas.Translate[1]);
                if (!proj.HasValue) continue;

                var screenPt = new Point(ox + proj.Value.X * scale, oy + proj.Value.Y * scale);
                var rad = 4 + 9 * Math.Sqrt(Math.Max(0, pt.Value) / maxVal);
                var col = grpColors[pt.Group];
                context.DrawEllipse(OpenUITheme.Brush(Color.FromArgb(200, col.R, col.G, col.B)), new Pen(OpenUITheme.Brush(p.Surface), 1.5), screenPt, rad, rad);
                _renderedPts.Add((screenPt, rad, i));
            }
        }
    }
}
