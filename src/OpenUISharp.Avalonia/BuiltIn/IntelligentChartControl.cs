using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.BuiltIn;

public sealed record IntelligentChartRow(string Label, double? NumericX, IReadOnlyDictionary<string, double> Values);

/// <summary>
/// Pure native Avalonia multi-type chart renderer supporting all 6 official Intelligent UI chart types:
/// `bar` (grouped &amp; stacked), `line`, `area`, `pie`, `donut`, and `scatter`.
/// </summary>
public sealed class IntelligentChartControl : UserControl
{
    public IntelligentChartControl(
        string chartType,
        IReadOnlyList<IntelligentChartRow> rows,
        IReadOnlyList<string> seriesKeys,
        string format,
        bool stacked,
        double height,
        OpenUITheme theme)
    {
        var palette = theme.ChartPalette;
        var root = new StackPanel { Spacing = 10 };

        var canvas = new ChartCanvas(chartType, rows, seriesKeys, format, stacked, theme)
        {
            Height = Math.Clamp(height, 140, 640),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        root.Children.Add(canvas);

        // Legend (series for cartesian charts, categories for pie/donut)
        var isRadial = chartType is "pie" or "donut";
        var legendItems = isRadial
            ? rows.Select((r, i) => (Label: r.Label, Color: palette[i % palette.Count])).ToList()
            : seriesKeys.Select((s, i) => (Label: s, Color: palette[i % palette.Count])).ToList();

        if (legendItems.Count > 1 || isRadial)
        {
            var legend = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var item in legendItems)
            {
                var entry = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Margin = new Thickness(0, 0, 14, 4),
                    VerticalAlignment = VerticalAlignment.Center
                };
                entry.Children.Add(new Border
                {
                    Width = 9,
                    Height = 9,
                    CornerRadius = new CornerRadius(3),
                    Background = OpenUITheme.Brush(item.Color),
                    VerticalAlignment = VerticalAlignment.Center
                });
                entry.Children.Add(new TextBlock
                {
                    Text = item.Label,
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(theme.TextSecondary),
                    VerticalAlignment = VerticalAlignment.Center
                });
                legend.Children.Add(entry);
            }
            root.Children.Add(legend);
        }

        Content = new Border
        {
            Background = OpenUITheme.Brush(theme.Surface),
            BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
            BorderThickness = new Thickness(1),
            CornerRadius = theme.RadiusLg,
            Padding = new Thickness(14),
            Child = root
        };
    }

    private sealed class ChartCanvas(
        string chartType,
        IReadOnlyList<IntelligentChartRow> rows,
        IReadOnlyList<string> seriesKeys,
        string format,
        bool stacked,
        OpenUITheme theme) : Control
    {
        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 20 || h <= 20 || rows.Count == 0 || seriesKeys.Count == 0)
            {
                DrawEmptyState(context, w, h);
                return;
            }

            switch (chartType)
            {
                case "pie":
                    RenderPie(context, w, h, donut: false);
                    break;
                case "donut":
                    RenderPie(context, w, h, donut: true);
                    break;
                case "line":
                    RenderLineOrArea(context, w, h, fillArea: false);
                    break;
                case "area":
                    RenderLineOrArea(context, w, h, fillArea: true);
                    break;
                case "scatter":
                    RenderScatter(context, w, h);
                    break;
                default:
                    RenderBar(context, w, h);
                    break;
            }
        }

        private void DrawEmptyState(DrawingContext context, double w, double h)
        {
            var ft = MakeText("No chart data", 12, theme.TextMuted);
            context.DrawText(ft, new Point((w - ft.Width) / 2, (h - ft.Height) / 2));
        }

        private (Rect Plot, double MinY, double MaxY) ComputeCartesianBounds(double w, double h, bool allowStackedSum)
        {
            double minVal = 0;
            double maxVal = 0;

            if (allowStackedSum && stacked)
            {
                foreach (var row in rows)
                {
                    var posSum = 0d;
                    var negSum = 0d;
                    foreach (var key in seriesKeys)
                    {
                        var v = row.Values.GetValueOrDefault(key);
                        if (v >= 0) posSum += v;
                        else negSum += v;
                    }
                    maxVal = Math.Max(maxVal, posSum);
                    minVal = Math.Min(minVal, negSum);
                }
            }
            else
            {
                foreach (var row in rows)
                {
                    foreach (var key in seriesKeys)
                    {
                        var v = row.Values.GetValueOrDefault(key);
                        maxVal = Math.Max(maxVal, v);
                        minVal = Math.Min(minVal, v);
                    }
                }
            }

            if (Math.Abs(maxVal - minVal) < 1e-9)
                maxVal = minVal + 1;

            var padTop = (maxVal - minVal) * 0.1;
            maxVal += padTop;
            if (minVal < 0) minVal -= padTop;

            const double padLeft = 52;
            const double padRight = 14;
            const double padTopPx = 12;
            const double padBottomPx = 28;

            var plot = new Rect(
                padLeft,
                padTopPx,
                Math.Max(20, w - padLeft - padRight),
                Math.Max(20, h - padTopPx - padBottomPx));
            return (plot, minVal, maxVal);
        }

        private void DrawGridAndYAxis(DrawingContext context, Rect plot, double minY, double maxY)
        {
            var gridPen = new Pen(OpenUITheme.Brush(theme.BorderDefault), 1);
            const int ticks = 4;
            for (var i = 0; i <= ticks; i++)
            {
                var t = (double)i / ticks;
                var val = minY + (maxY - minY) * (1 - t);
                var y = plot.Top + plot.Height * t;
                context.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));

                var label = MakeText(FormatValue(val), 10.5, theme.TextMuted);
                context.DrawText(label, new Point(Math.Max(0, plot.Left - label.Width - 8), y - label.Height / 2));
            }
        }

        private void DrawXLabels(DrawingContext context, Rect plot)
        {
            var n = rows.Count;
            var maxLabels = Math.Max(2, (int)(plot.Width / 58));
            var step = Math.Max(1, (int)Math.Ceiling((double)n / maxLabels));

            for (var i = 0; i < n; i += step)
            {
                var cx = n == 1
                    ? plot.Left + plot.Width / 2
                    : plot.Left + plot.Width * (i + 0.5) / n;
                var raw = rows[i].Label;
                if (raw.Length > 12) raw = raw[..11] + "…";
                var ft = MakeText(raw, 10.5, theme.TextMuted);
                var x = Math.Clamp(cx - ft.Width / 2, plot.Left, Math.Max(plot.Left, plot.Right - ft.Width));
                context.DrawText(ft, new Point(x, plot.Bottom + 6));
            }
        }

        private void RenderBar(DrawingContext context, double w, double h)
        {
            var (plot, minY, maxY) = ComputeCartesianBounds(w, h, allowStackedSum: true);
            DrawGridAndYAxis(context, plot, minY, maxY);

            double ToY(double v) => plot.Bottom - (v - minY) / (maxY - minY) * plot.Height;
            var zeroY = ToY(0);
            var groupSlot = plot.Width / rows.Count;
            var groupWidth = groupSlot * 0.72;

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var groupLeft = plot.Left + i * groupSlot + (groupSlot - groupWidth) / 2;

                if (stacked)
                {
                    var posBase = 0d;
                    var negBase = 0d;
                    for (var s = 0; s < seriesKeys.Count; s++)
                    {
                        var val = row.Values.GetValueOrDefault(seriesKeys[s]);
                        var brush = OpenUITheme.Brush(theme.ChartPalette[s % theme.ChartPalette.Count]);
                        double yTop, yBot;
                        if (val >= 0)
                        {
                            yBot = ToY(posBase);
                            posBase += val;
                            yTop = ToY(posBase);
                        }
                        else
                        {
                            yTop = ToY(negBase);
                            negBase += val;
                            yBot = ToY(negBase);
                        }
                        var rect = new Rect(groupLeft, Math.Min(yTop, yBot), Math.Max(2, groupWidth), Math.Max(1, Math.Abs(yBot - yTop)));
                        var radius = s == seriesKeys.Count - 1 ? 4 : 1;
                        context.DrawRectangle(brush, null, rect, radius, radius);
                    }
                }
                else
                {
                    var barGap = seriesKeys.Count > 1 ? 3d : 0d;
                    var barWidth = Math.Max(3, (groupWidth - barGap * (seriesKeys.Count - 1)) / seriesKeys.Count);
                    for (var s = 0; s < seriesKeys.Count; s++)
                    {
                        var val = row.Values.GetValueOrDefault(seriesKeys[s]);
                        var brush = OpenUITheme.Brush(theme.ChartPalette[s % theme.ChartPalette.Count]);
                        var yVal = ToY(val);
                        var x = groupLeft + s * (barWidth + barGap);
                        var rect = new Rect(x, Math.Min(yVal, zeroY), barWidth, Math.Max(1, Math.Abs(zeroY - yVal)));
                        context.DrawRectangle(brush, null, rect, 4, 4);
                    }
                }
            }

            DrawXLabels(context, plot);
        }

        private void RenderLineOrArea(DrawingContext context, double w, double h, bool fillArea)
        {
            var (plot, minY, maxY) = ComputeCartesianBounds(w, h, allowStackedSum: false);
            DrawGridAndYAxis(context, plot, minY, maxY);

            double ToX(int idx) => rows.Count == 1
                ? plot.Left + plot.Width / 2
                : plot.Left + plot.Width * idx / (rows.Count - 1);
            double ToY(double v) => plot.Bottom - (v - minY) / (maxY - minY) * plot.Height;

            for (var s = 0; s < seriesKeys.Count; s++)
            {
                var key = seriesKeys[s];
                var color = theme.ChartPalette[s % theme.ChartPalette.Count];
                var points = new List<Point>(rows.Count);
                for (var i = 0; i < rows.Count; i++)
                    points.Add(new Point(ToX(i), ToY(rows[i].Values.GetValueOrDefault(key))));

                if (fillArea && points.Count >= 2)
                {
                    var areaGeo = new StreamGeometry();
                    using (var g = areaGeo.Open())
                    {
                        g.BeginFigure(new Point(points[0].X, plot.Bottom), isFilled: true);
                        foreach (var pt in points) g.LineTo(pt);
                        g.LineTo(new Point(points[^1].X, plot.Bottom));
                        g.EndFigure(true);
                    }
                    var fillColor = Color.FromArgb(48, color.R, color.G, color.B);
                    context.DrawGeometry(new SolidColorBrush(fillColor), null, areaGeo);
                }

                if (points.Count >= 2)
                {
                    var lineGeo = new StreamGeometry();
                    using (var g = lineGeo.Open())
                    {
                        g.BeginFigure(points[0], isFilled: false);
                        for (var i = 1; i < points.Count; i++) g.LineTo(points[i]);
                        g.EndFigure(false);
                    }
                    context.DrawGeometry(null, new Pen(new SolidColorBrush(color), 2.2, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), lineGeo);
                }

                var dotBrush = new SolidColorBrush(color);
                var dotRing = new Pen(OpenUITheme.Brush(theme.Surface), 1.5);
                foreach (var pt in points)
                    context.DrawEllipse(dotBrush, dotRing, pt, 3.5, 3.5);
            }

            DrawXLabels(context, plot);
        }

        private void RenderScatter(DrawingContext context, double w, double h)
        {
            var (plot, minY, maxY) = ComputeCartesianBounds(w, h, allowStackedSum: false);
            DrawGridAndYAxis(context, plot, minY, maxY);

            var xs = rows.Select((r, i) => r.NumericX ?? i).ToList();
            var minX = xs.Min();
            var maxX = xs.Max();
            if (Math.Abs(maxX - minX) < 1e-9) { minX -= 1; maxX += 1; }

            double ToX(double v) => plot.Left + (v - minX) / (maxX - minX) * plot.Width;
            double ToY(double v) => plot.Bottom - (v - minY) / (maxY - minY) * plot.Height;

            for (var s = 0; s < seriesKeys.Count; s++)
            {
                var key = seriesKeys[s];
                var color = theme.ChartPalette[s % theme.ChartPalette.Count];
                var fill = new SolidColorBrush(Color.FromArgb(200, color.R, color.G, color.B));
                var stroke = new Pen(new SolidColorBrush(color), 1.5);

                for (var i = 0; i < rows.Count; i++)
                {
                    var pt = new Point(ToX(xs[i]), ToY(rows[i].Values.GetValueOrDefault(key)));
                    context.DrawEllipse(fill, stroke, pt, 5, 5);
                }
            }

            DrawXLabels(context, plot);
        }

        private void RenderPie(DrawingContext context, double w, double h, bool donut)
        {
            var key = seriesKeys[0];
            var values = rows.Select(r => Math.Max(0, r.Values.GetValueOrDefault(key))).ToList();
            var total = values.Sum();
            if (total <= 0)
            {
                DrawEmptyState(context, w, h);
                return;
            }

            var cx = w / 2;
            var cy = h / 2;
            var outerR = Math.Max(24, Math.Min(w, h) * 0.44);
            var innerR = donut ? outerR * 0.56 : 0;

            var angle = -Math.PI / 2;
            var separatorPen = new Pen(OpenUITheme.Brush(theme.Surface), 2);

            for (var i = 0; i < values.Count; i++)
            {
                var val = values[i];
                if (val <= 0) continue;
                var sweep = val / total * Math.PI * 2;
                var color = theme.ChartPalette[i % theme.ChartPalette.Count];
                var brush = new SolidColorBrush(color);

                if (sweep >= Math.PI * 1.999)
                {
                    context.DrawEllipse(brush, null, new Point(cx, cy), outerR, outerR);
                    if (donut)
                        context.DrawEllipse(OpenUITheme.Brush(theme.Surface), null, new Point(cx, cy), innerR, innerR);
                }
                else
                {
                    var geo = BuildArcSlice(cx, cy, outerR, innerR, angle, angle + sweep);
                    context.DrawGeometry(brush, separatorPen, geo);
                }

                angle += sweep;
            }

            if (donut)
            {
                var totalText = MakeText(FormatValue(total), 15, theme.TextPrimary, FontWeight.SemiBold);
                context.DrawText(totalText, new Point(cx - totalText.Width / 2, cy - totalText.Height / 2));
            }
        }

        private static StreamGeometry BuildArcSlice(double cx, double cy, double outerR, double innerR, double startRad, double endRad)
        {
            var isLarge = (endRad - startRad) > Math.PI;
            var p1 = new Point(cx + outerR * Math.Cos(startRad), cy + outerR * Math.Sin(startRad));
            var p2 = new Point(cx + outerR * Math.Cos(endRad), cy + outerR * Math.Sin(endRad));

            var geo = new StreamGeometry();
            using var g = geo.Open();
            if (innerR <= 0.01)
            {
                g.BeginFigure(new Point(cx, cy), isFilled: true);
                g.LineTo(p1);
                g.ArcTo(p2, new Size(outerR, outerR), 0, isLarge, SweepDirection.Clockwise);
                g.LineTo(new Point(cx, cy));
                g.EndFigure(true);
            }
            else
            {
                var p3 = new Point(cx + innerR * Math.Cos(endRad), cy + innerR * Math.Sin(endRad));
                var p4 = new Point(cx + innerR * Math.Cos(startRad), cy + innerR * Math.Sin(startRad));
                g.BeginFigure(p1, isFilled: true);
                g.ArcTo(p2, new Size(outerR, outerR), 0, isLarge, SweepDirection.Clockwise);
                g.LineTo(p3);
                g.ArcTo(p4, new Size(innerR, innerR), 0, isLarge, SweepDirection.CounterClockwise);
                g.EndFigure(true);
            }
            return geo;
        }

        private string FormatValue(double val)
        {
            if (string.Equals(format, "percent", StringComparison.OrdinalIgnoreCase))
                return $"{Math.Round(val, 1).ToString("0.#", CultureInfo.InvariantCulture)}%";

            var abs = Math.Abs(val);
            if (abs >= 1_000_000) return $"{val / 1_000_000:0.#}M";
            if (abs >= 10_000) return $"{val / 1_000:0.#}K";
            return Math.Round(val, 2).ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static FormattedText MakeText(string text, double size, Color color, FontWeight weight = FontWeight.Normal) =>
            new(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default, FontStyle.Normal, weight),
                size,
                new SolidColorBrush(color));
    }
}
