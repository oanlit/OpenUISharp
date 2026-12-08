using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Pure native Avalonia Skia/DrawingContext renderer for OpenUI Intelligent UI `Svg` scenes:
/// supports `G`, `Circle`, `Ellipse`, `Rect`, `Line`, `Path`, `Polyline`, `Polygon`, and `SvgText`.
/// </summary>
public sealed partial class IntelligentSvgControl : Control
{
    private IReadOnlyList<OpenUIValue> _children;
    private Rect _viewBox;
    private readonly OpenUITheme _theme;

    public IntelligentSvgControl(
        IReadOnlyList<OpenUIValue> children,
        string? viewBox,
        double? width,
        double? height,
        OpenUITheme theme)
    {
        _children = children;
        _viewBox = ParseViewBox(viewBox);
        _theme = theme;
        ClipToBounds = true;

        if (width.HasValue && width.Value > 0) Width = width.Value;
        if (height.HasValue && height.Value > 0) Height = height.Value;
    }

    public void UpdateScene(IReadOnlyList<OpenUIValue> children, string? viewBox)
    {
        _children = children;
        _viewBox = ParseViewBox(viewBox);
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var aspect = _viewBox.Height > 0 ? _viewBox.Width / _viewBox.Height : 1.0;

        if (!double.IsNaN(Width) && !double.IsNaN(Height))
            return new Size(Width, Height);

        if (!double.IsNaN(Width))
            return new Size(Width, Math.Max(40, Width / aspect));

        if (!double.IsNaN(Height))
            return new Size(Math.Max(40, Height * aspect), Height);

        var maxW = double.IsInfinity(availableSize.Width) ? Math.Min(_viewBox.Width, 480) : availableSize.Width;
        var w = Math.Clamp(maxW, 80, 720);
        var h = Math.Clamp(w / aspect, 60, 460);
        return new Size(w, h);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width <= 0 || Bounds.Height <= 0 || _viewBox.Width <= 0 || _viewBox.Height <= 0)
            return;

        var scale = Math.Min(Bounds.Width / _viewBox.Width, Bounds.Height / _viewBox.Height);
        var scaledW = _viewBox.Width * scale;
        var scaledH = _viewBox.Height * scale;
        var offsetX = (Bounds.Width - scaledW) / 2 - _viewBox.X * scale;
        var offsetY = (Bounds.Height - scaledH) / 2 - _viewBox.Y * scale;

        var viewTransform = Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offsetX, offsetY);
        using (context.PushTransform(viewTransform))
        {
            RenderNodes(context, _children);
        }
    }

    private void RenderNodes(DrawingContext context, IReadOnlyList<OpenUIValue> nodes)
    {
        foreach (var node in nodes)
        {
            if (node is OpenUIArray arr)
            {
                RenderNodes(context, arr.Items);
                continue;
            }
            if (node is not OpenUIElement el) continue;
            RenderElement(context, el);
        }
    }

    private void RenderElement(DrawingContext context, OpenUIElement el)
    {
        switch (el.TypeName)
        {
            case "G":
                RenderGroup(context, el);
                break;
            case "Circle":
                RenderCircle(context, el);
                break;
            case "Ellipse":
                RenderEllipse(context, el);
                break;
            case "Rect":
                RenderRect(context, el);
                break;
            case "Line":
                RenderLine(context, el);
                break;
            case "Path":
                RenderPath(context, el);
                break;
            case "Polyline":
                RenderPoly(context, el, closed: false);
                break;
            case "Polygon":
                RenderPoly(context, el, closed: true);
                break;
            case "SvgText":
                RenderSvgText(context, el);
                break;
        }
    }

    private void RenderGroup(DrawingContext context, OpenUIElement el)
    {
        var children = el.GetProp("children") is OpenUIArray arr ? arr.Items : [];
        var transformStr = el.GetString("transform");
        var opacity = GetOpacity(el);

        using var opScope = opacity < 0.999 ? context.PushOpacity(opacity) : (DrawingContext.PushedState?)null;
        using var txScope = !string.IsNullOrWhiteSpace(transformStr)
            ? context.PushTransform(ParseSvgTransform(transformStr))
            : (DrawingContext.PushedState?)null;
        RenderNodes(context, children);
    }

    private void RenderCircle(DrawingContext context, OpenUIElement el)
    {
        var cx = el.GetNumber("cx");
        var cy = el.GetNumber("cy");
        var r = Math.Max(0, el.GetNumber("r"));
        var (fill, pen, opacity) = GetPaint(el, defaultFill: _theme.Accent);

        using var _ = opacity < 0.999 ? context.PushOpacity(opacity) : (DrawingContext.PushedState?)null;
        context.DrawEllipse(fill, pen, new Point(cx, cy), r, r);
    }

    private void RenderEllipse(DrawingContext context, OpenUIElement el)
    {
        var cx = el.GetNumber("cx");
        var cy = el.GetNumber("cy");
        var rx = Math.Max(0, el.GetNumber("rx"));
        var ry = Math.Max(0, el.GetNumber("ry"));
        var (fill, pen, opacity) = GetPaint(el, defaultFill: _theme.Accent);

        using var _ = opacity < 0.999 ? context.PushOpacity(opacity) : (DrawingContext.PushedState?)null;
        context.DrawEllipse(fill, pen, new Point(cx, cy), rx, ry);
    }

    private void RenderRect(DrawingContext context, OpenUIElement el)
    {
        var x = el.GetNumber("x");
        var y = el.GetNumber("y");
        var w = Math.Max(0, el.GetNumber("width"));
        var h = Math.Max(0, el.GetNumber("height"));
        var rx = Math.Max(0, el.GetNumber("rx"));
        var (fill, pen, opacity) = GetPaint(el, defaultFill: _theme.Accent);

        using var _ = opacity < 0.999 ? context.PushOpacity(opacity) : (DrawingContext.PushedState?)null;
        context.DrawRectangle(fill, pen, new Rect(x, y, w, h), rx, rx);
    }

    private void RenderLine(DrawingContext context, OpenUIElement el)
    {
        var x1 = el.GetNumber("x1");
        var y1 = el.GetNumber("y1");
        var x2 = el.GetNumber("x2");
        var y2 = el.GetNumber("y2");
        var strokeStr = el.GetString("stroke");
        var strokeColor = _theme.ResolveColor(strokeStr, _theme.TextPrimary);
        var strokeW = el.GetNumber("strokeWidth", 1.5);
        var opacity = GetOpacity(el);

        using var _ = opacity < 0.999 ? context.PushOpacity(opacity) : (DrawingContext.PushedState?)null;
        context.DrawLine(new Pen(new SolidColorBrush(strokeColor), Math.Max(0.5, strokeW), lineCap: PenLineCap.Round), new Point(x1, y1), new Point(x2, y2));
    }

    private void RenderPath(DrawingContext context, OpenUIElement el)
    {
        var d = el.GetString("d");
        if (string.IsNullOrWhiteSpace(d)) return;

        Geometry? geo;
        try
        {
            geo = Geometry.Parse(d);
        }
        catch
        {
            return;
        }

        var (fill, pen, opacity) = GetPaint(el, defaultFill: Colors.Transparent);
        using var _ = opacity < 0.999 ? context.PushOpacity(opacity) : (DrawingContext.PushedState?)null;
        context.DrawGeometry(fill, pen, geo);
    }

    private void RenderPoly(DrawingContext context, OpenUIElement el, bool closed)
    {
        var pts = ParsePoints(el.GetString("points"));
        if (pts.Count < 2) return;

        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(pts[0], isFilled: closed);
            for (var i = 1; i < pts.Count; i++) g.LineTo(pts[i]);
            g.EndFigure(closed);
        }

        var (fill, pen, opacity) = GetPaint(el, defaultFill: closed ? _theme.Accent : Colors.Transparent);
        using var _ = opacity < 0.999 ? context.PushOpacity(opacity) : (DrawingContext.PushedState?)null;
        context.DrawGeometry(fill, pen, geo);
    }

    private void RenderSvgText(DrawingContext context, OpenUIElement el)
    {
        var text = el.GetString("text") ?? string.Empty;
        if (string.IsNullOrEmpty(text)) return;

        var x = el.GetNumber("x");
        var y = el.GetNumber("y");
        var size = Math.Max(4, el.GetNumber("size", 14));
        var fillColor = _theme.ResolveColor(el.GetString("fill"), _theme.TextPrimary);
        var anchor = (el.GetString("anchor") ?? "start").ToLowerInvariant();
        var weight = (el.GetString("weight") ?? "normal").ToLowerInvariant() switch
        {
            "medium" => FontWeight.Medium,
            "semibold" or "bold" => FontWeight.SemiBold,
            _ => FontWeight.Normal
        };

        var ft = new FormattedText(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, weight),
            size,
            new SolidColorBrush(fillColor));

        var dx = anchor switch
        {
            "middle" or "center" => -ft.Width / 2,
            "end" or "right" => -ft.Width,
            _ => 0
        };
        // SVG y coordinate refers to the baseline; Avalonia DrawText uses top-left.
        var dy = -ft.Baseline;
        context.DrawText(ft, new Point(x + dx, y + dy));
    }

    private (IBrush? Fill, IPen? Pen, double Opacity) GetPaint(OpenUIElement el, Color defaultFill)
    {
        var fillStr = el.GetString("fill");
        var strokeStr = el.GetString("stroke");
        var strokeWidth = el.GetNumber("strokeWidth", string.IsNullOrWhiteSpace(strokeStr) ? 0 : 1.5);
        var opacity = GetOpacity(el);

        IBrush? fill = null;
        if (fillStr is null)
        {
            if (defaultFill.A > 0 && string.IsNullOrWhiteSpace(strokeStr))
                fill = new SolidColorBrush(defaultFill);
        }
        else if (!string.Equals(fillStr.Trim(), "none", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(fillStr.Trim(), "transparent", StringComparison.OrdinalIgnoreCase))
        {
            var c = _theme.ResolveColor(fillStr, defaultFill);
            if (c.A > 0) fill = new SolidColorBrush(c);
        }

        IPen? pen = null;
        if (!string.IsNullOrWhiteSpace(strokeStr) &&
            !string.Equals(strokeStr.Trim(), "none", StringComparison.OrdinalIgnoreCase) &&
            strokeWidth > 0)
        {
            var c = _theme.ResolveColor(strokeStr, _theme.TextPrimary);
            if (c.A > 0)
                pen = new Pen(new SolidColorBrush(c), strokeWidth, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        }

        return (fill, pen, opacity);
    }

    private static double GetOpacity(OpenUIElement el)
    {
        var v = el.GetProp("opacity");
        return v is OpenUINull ? 1.0 : Math.Clamp(v.ToNumber(), 0.0, 1.0);
    }

    private static Rect ParseViewBox(string? viewBox)
    {
        if (string.IsNullOrWhiteSpace(viewBox)) return new Rect(0, 0, 300, 200);
        var parts = viewBox.Split([' ', ',', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 4 &&
            double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
            double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var w) &&
            double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var h) &&
            w > 0 && h > 0)
        {
            return new Rect(x, y, w, h);
        }
        return new Rect(0, 0, 300, 200);
    }

    private static List<Point> ParsePoints(string? points)
    {
        var result = new List<Point>();
        if (string.IsNullOrWhiteSpace(points)) return result;
        var nums = points.Split([' ', ',', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i + 1 < nums.Length; i += 2)
        {
            if (double.TryParse(nums[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                double.TryParse(nums[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
            {
                result.Add(new Point(x, y));
            }
        }
        return result;
    }

    [GeneratedRegex(@"(translate|scale|rotate)\s*\(([^)]*)\)", RegexOptions.IgnoreCase)]
    private static partial Regex TransformRegex();

    private static Matrix ParseSvgTransform(string transform)
    {
        var matrix = Matrix.Identity;
        foreach (Match m in TransformRegex().Matches(transform))
        {
            var fn = m.Groups[1].Value.ToLowerInvariant();
            var args = m.Groups[2].Value
                .Split([' ', ','], StringSplitOptions.RemoveEmptyEntries)
                .Select(s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0)
                .ToArray();

            Matrix step = Matrix.Identity;
            switch (fn)
            {
                case "translate" when args.Length >= 1:
                    step = Matrix.CreateTranslation(args[0], args.Length >= 2 ? args[1] : 0);
                    break;
                case "scale" when args.Length >= 1:
                    step = Matrix.CreateScale(args[0], args.Length >= 2 ? args[1] : args[0]);
                    break;
                case "rotate" when args.Length >= 1:
                {
                    var rad = args[0] * Math.PI / 180.0;
                    if (args.Length >= 3)
                    {
                        step = Matrix.CreateTranslation(-args[1], -args[2])
                             * Matrix.CreateRotation(rad)
                             * Matrix.CreateTranslation(args[1], args[2]);
                    }
                    else
                    {
                        step = Matrix.CreateRotation(rad);
                    }
                    break;
                }
            }

            // SVG applies transforms left-to-right (outermost first)
            matrix = step * matrix;
        }
        return matrix;
    }
}
