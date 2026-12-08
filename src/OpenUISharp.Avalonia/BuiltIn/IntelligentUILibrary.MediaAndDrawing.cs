using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

public static partial class IntelligentUILibrary
{
    private static void RegisterMediaAndPlayComponents(AvaloniaOpenUILibrary lib)
    {
        // 35. Image(src, alt, aspectRatio?, radius?, fit?)
        lib.Register("Image",
            "Displays a remote or local image with aspect ratio and corner radius.",
            [
                new("src", "string", IsRequired: true),
                new("alt", "string", IsRequired: true),
                new("aspectRatio", "number"),
                new("radius", "Radius"),
                new("fit", "\"cover\" | \"contain\"")
            ],
            (el, ctx) =>
            {
                var src = el.GetString("src") ?? string.Empty;
                var alt = el.GetString("alt") ?? string.Empty;
                var ratio = el.GetProp("aspectRatio") is OpenUINull ? (double?)null : el.GetNumber("aspectRatio");
                var radius = ctx.Theme.ResolveRadius(el.GetString("radius"), ctx.Theme.RadiusLg);
                var fit = el.GetString("fit") ?? "cover";
                return new AsyncImageControl(src, alt, ratio, radius, fit, ctx.Theme);
            },
            group: "Media and data");

        // 36. Icon(name, size?, color?)
        lib.Register("Icon",
            "Symbolic icon glyph with size and semantic color.",
            [
                new("name", "string", IsRequired: true),
                new("size", "\"sm\" | \"md\" | \"lg\" | \"xl\""),
                new("color", "Color")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var size = (el.GetString("size") ?? "md").ToLowerInvariant() switch
                {
                    "sm" => 14.0,
                    "lg" => 22.0,
                    "xl" => 28.0,
                    _ => 18.0
                };
                var fg = t.ResolveColor(el.GetString("color"), t.TextPrimary);
                return OpenUIControlChrome.CreateLucideIcon(el.GetString("name"), size, fg, LookupIconGlyph);
            },
            group: "Media and data");

        // 37. Table(columns, rows)
        lib.Register("Table",
            "Structured data table with header row and horizontal scrolling.",
            [
                new("columns", "string[]", IsRequired: true),
                new("rows", "any[][]", IsRequired: true)
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var cols = el.GetProp("columns") is OpenUIArray cArr
                    ? cArr.Items.Select(x => x.ToDisplayString()).ToList()
                    : [];
                var rows = el.GetProp("rows") is OpenUIArray rArr ? rArr.Items : [];

                var colCount = Math.Max(1, cols.Count);

                // Official Table: a column of numbers / amounts ("$1.2k", "45%") aligns right.
                var numericCols = new bool[colCount];
                for (var c = 0; c < colCount; c++)
                {
                    var cells = rows
                        .Select(r => (r is OpenUIArray ra ? (c < ra.Items.Count ? ra.Items[c] : OpenUIValue.Null) : OpenUIValue.Null))
                        .Where(v => v is not OpenUINull &&
                                    !(v is OpenUIString s0 && (s0.Value.Length == 0 || NaCellRegex().IsMatch(s0.Value.Trim()))))
                        .ToList();
                    numericCols[c] = cells.Count > 0 && cells.All(v =>
                        v is OpenUINumber ||
                        (v is OpenUIString s1 && NumericCellRegex().IsMatch(s1.Value.Trim())));
                }

                var grid = new Grid();
                for (var c = 0; c < colCount; c++)
                    grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                for (var c = 0; c < cols.Count; c++)
                {
                    var hdr = new Border
                    {
                        BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Padding = new Thickness(12),
                        Child = new TextBlock
                        {
                            Text = cols[c],
                            FontSize = 14,
                            Foreground = OpenUITheme.Brush(t.TextSecondary),
                            HorizontalAlignment = numericCols[c] ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                            TextAlignment = numericCols[c] ? TextAlignment.Right : TextAlignment.Left
                        }
                    };
                    Grid.SetRow(hdr, 0);
                    Grid.SetColumn(hdr, c);
                    grid.Children.Add(hdr);
                }

                var stripe = Color.FromArgb(t.IsDark ? (byte)8 : (byte)5, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                for (var r = 0; r < rows.Count; r++)
                {
                    grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                    var cells = rows[r] is OpenUIArray rowArr ? rowArr.Items : [rows[r]];
                    for (var c = 0; c < colCount; c++)
                    {
                        var val = c < cells.Count ? cells[c] : OpenUIValue.Null;
                        var alignRight = numericCols[c];
                        Control content;
                        if (val is OpenUIElement or OpenUIArray)
                        {
                            content = ctx.RenderChild(val) ?? new TextBlock { Text = string.Empty };
                            if (alignRight) content.HorizontalAlignment = HorizontalAlignment.Right;
                        }
                        else
                        {
                            var text = val is OpenUINumber num
                                ? num.Value.ToString("#,##0.##", CultureInfo.InvariantCulture)
                                : val.ToDisplayString();
                            content = new TextBlock
                            {
                                Text = text,
                                FontSize = 14,
                                Foreground = OpenUITheme.Brush(t.TextPrimary),
                                TextWrapping = TextWrapping.NoWrap,
                                HorizontalAlignment = alignRight ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                                TextAlignment = alignRight ? TextAlignment.Right : TextAlignment.Left
                            };
                        }

                        var cellBorder = new Border
                        {
                            Background = r % 2 == 1 ? new SolidColorBrush(stripe) : Brushes.Transparent,
                            BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                            BorderThickness = new Thickness(0, 0, 0, r == rows.Count - 1 ? 0 : 1),
                            Padding = new Thickness(12),
                            Child = content
                        };
                        Grid.SetRow(cellBorder, r + 1);
                        Grid.SetColumn(cellBorder, c);
                        grid.Children.Add(cellBorder);
                    }
                }

                return new Border
                {
                    Background = Brushes.Transparent,
                    BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(14),
                    ClipToBounds = true,
                    Child = new ScrollViewer
                    {
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                        Content = grid
                    }
                };
            },
            group: "Media and data");

        // 38. Chart(type, data, x?, series?, format?, stacked?, height?)
        lib.Register("Chart",
            "Data visualization chart (`bar`, `line`, `area`, `pie`, `donut`, `scatter`).",
            [
                new("type", "\"bar\" | \"line\" | \"area\" | \"pie\" | \"donut\" | \"scatter\"", IsRequired: true),
                new("data", "Record<string, string | number>[]", IsRequired: true),
                new("x", "string"),
                new("series", "string[]"),
                new("format", "\"number\" | \"percent\""),
                new("stacked", "boolean"),
                new("height", "number")
            ],
            (el, ctx) =>
            {
                var type = (el.GetString("type") ?? "bar").ToLowerInvariant();
                var xKey = el.GetString("x");
                var explicitSeries = el.GetProp("series") is OpenUIArray sArr
                    ? sArr.Items.Select(x => x.ToDisplayString()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList()
                    : [];
                var format = el.GetString("format") ?? "number";
                var stacked = el.GetBool("stacked");
                var height = el.GetNumber("height", 240);

                var dataItems = el.GetProp("data") is OpenUIArray dArr ? dArr.Items : [];
                var objects = dataItems.OfType<OpenUIObject>().ToList();

                // Infer xKey and numeric series keys if omitted
                if (string.IsNullOrWhiteSpace(xKey) && objects.Count > 0)
                {
                    xKey = objects[0].Properties
                        .FirstOrDefault(kv => kv.Value is OpenUIString).Key
                        ?? objects[0].Properties.Keys.FirstOrDefault()
                        ?? "label";
                }

                var seriesKeys = explicitSeries.Count > 0
                    ? explicitSeries
                    : objects.Count > 0
                        ? objects[0].Properties
                            .Where(kv => !string.Equals(kv.Key, xKey, StringComparison.Ordinal) && kv.Value is OpenUINumber)
                            .Select(kv => kv.Key)
                            .ToList()
                        : [];

                var rows = new List<IntelligentChartRow>(objects.Count);
                foreach (var obj in objects)
                {
                    var xVal = xKey is not null ? obj.Get(xKey) : OpenUIValue.Null;
                    double? numericX = xVal is OpenUINumber xn ? xn.Value
                        : double.TryParse(xVal.ToDisplayString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var px) ? px
                        : null;

                    var vals = new Dictionary<string, double>(StringComparer.Ordinal);
                    foreach (var key in seriesKeys)
                        vals[key] = obj.Get(key).ToNumber();

                    rows.Add(new IntelligentChartRow(xVal.ToDisplayString(), numericX, vals));
                }

                return new IntelligentChartControl(type, rows, seriesKeys, format, stacked, height, ctx.Theme);
            },
            group: "Media and data");

        // 39. YouTube(video, title?)
        lib.Register("YouTube",
            "YouTube video preview card with direct external watch link.",
            [
                new("video", "string", IsRequired: true),
                new("title", "string")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var raw = el.GetString("video") ?? string.Empty;
                var title = el.GetString("title") ?? "Watch on YouTube";
                var watchUrl = raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                               raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    ? raw
                    : $"https://www.youtube.com/watch?v={raw}";

                var row = new DockPanel { LastChildFill = false };
                var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
                left.Children.Add(new Border
                {
                    Width = 42,
                    Height = 30,
                    CornerRadius = new CornerRadius(7),
                    Background = OpenUITheme.Brush(Color.Parse("#DC2626")),
                    Child = new TextBlock
                    {
                        Text = "▶",
                        FontSize = 13,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
                var meta = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
                meta.Children.Add(new TextBlock
                {
                    Text = title,
                    FontSize = 14,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(t.TextPrimary)
                });
                meta.Children.Add(new TextBlock
                {
                    Text = watchUrl,
                    FontSize = 11.5,
                    Foreground = OpenUITheme.Brush(t.TextMuted),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                left.Children.Add(meta);
                DockPanel.SetDock(left, Dock.Left);
                row.Children.Add(left);

                var openBtn = new Button
                {
                    Content = "Open Video ↗",
                    Padding = new Thickness(12, 6),
                    CornerRadius = t.RadiusSm,
                    Background = OpenUITheme.Brush(t.PrimaryActionBg),
                    Foreground = OpenUITheme.Brush(t.PrimaryActionFg),
                    BorderThickness = new Thickness(0),
                    FontSize = 12,
                    Cursor = new Cursor(StandardCursorType.Hand)
                };
                openBtn.Click += (_, _) => OpenSafeUrl(watchUrl);
                DockPanel.SetDock(openBtn, Dock.Right);
                row.Children.Add(openBtn);

                return new Border
                {
                    Background = OpenUITheme.Brush(t.Surface),
                    BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                    BorderThickness = new Thickness(1),
                    CornerRadius = t.RadiusLg,
                    Padding = new Thickness(14),
                    Child = row
                };
            },
            group: "Media and data");

        // 40. Flashcard(front, back, hint?)
        lib.Register("Flashcard",
            "Interactive click-to-flip study flashcard with optional hint.",
            [
                new("front", "string | Node[]", IsRequired: true),
                new("back", "string | Node[]", IsRequired: true),
                new("hint", "string")
            ],
            (el, ctx) =>
            {
                var frontVal = el.GetProp("front");
                var backVal = el.GetProp("back");
                var hint = el.GetString("hint");
                var key = $"{frontVal.ToDisplayString()}|{backVal.ToDisplayString()}|{hint}";
                return new FlashcardControl(
                    key,
                    RenderStringOrNodes(frontVal, ctx, isSubtle: false),
                    RenderStringOrNodes(backVal, ctx, isSubtle: false),
                    hint,
                    ctx.Theme);
            },
            group: "Play");

        // 41. Celebration(when)
        lib.Register("Celebration",
            "Bursts falling confetti ribbons across the viewport when `when` turns true.",
            [new("when", "boolean", IsRequired: true)],
            (el, ctx) => el.GetBool("when") ? new CelebrationControl(ctx.Theme, ctx.IsStreaming) : null,
            group: "Play");
    }

    private static void RegisterDrawingComponents(AvaloniaOpenUILibrary lib)
    {
        // 42. Svg(children, viewBox, label?, width?, height?)
        lib.Register("Svg",
            "Native vector graphics canvas (`Circle`, `Ellipse`, `Rect`, `Line`, `Path`, `Polyline`, `Polygon`, `SvgText`, `G`).",
            [
                new("children", "(Circle | Ellipse | Rect | Line | Path | Polyline | Polygon | SvgText | G)[]", IsRequired: true),
                new("viewBox", "string", IsRequired: true),
                new("label", "string"),
                new("width", "Length"),
                new("height", "Length")
            ],
            (el, ctx) =>
            {
                var children = el.GetProp("children") is OpenUIArray arr ? arr.Items : [];
                var viewBox = el.GetString("viewBox");
                var label = el.GetString("label");
                var w = TryParsePixelLength(el.GetProp("width"));
                var h = TryParsePixelLength(el.GetProp("height"));

                var svg = new IntelligentSvgControl(children, viewBox, w, h, ctx.Theme);
                if (string.IsNullOrWhiteSpace(label))
                {
                    return OpenUIRenderContext.WithPatcher(svg, (nextEl, _) =>
                    {
                        if (!string.IsNullOrWhiteSpace(nextEl.GetString("label")) ||
                            TryParsePixelLength(nextEl.GetProp("width")) != w ||
                            TryParsePixelLength(nextEl.GetProp("height")) != h)
                            return false;

                        var nChildren = nextEl.GetProp("children") is OpenUIArray nArr ? nArr.Items : [];
                        svg.UpdateScene(nChildren, nextEl.GetString("viewBox"));
                        return true;
                    });
                }

                var labelTb = new TextBlock
                {
                    Text = label,
                    FontSize = 11.5,
                    Foreground = OpenUITheme.Brush(ctx.Theme.TextMuted),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var wrap = new StackPanel { Spacing = 6 };
                wrap.Children.Add(svg);
                wrap.Children.Add(labelTb);
                return OpenUIRenderContext.WithPatcher(wrap, (nextEl, nextCtx) =>
                {
                    var nLabel = nextEl.GetString("label");
                    if (string.IsNullOrWhiteSpace(nLabel) ||
                        TryParsePixelLength(nextEl.GetProp("width")) != w ||
                        TryParsePixelLength(nextEl.GetProp("height")) != h)
                        return false;

                    var nChildren = nextEl.GetProp("children") is OpenUIArray nArr ? nArr.Items : [];
                    svg.UpdateScene(nChildren, nextEl.GetString("viewBox"));
                    labelTb.Text = nLabel;
                    labelTb.Foreground = OpenUITheme.Brush(nextCtx.Theme.TextMuted);
                    return true;
                });
            },
            group: "Drawing");

        // 43-51: SVG primitives (rendered by IntelligentSvgControl when nested inside Svg;
        // standalone fallback wraps in a default Svg canvas so individual previews still work).
        lib.Register("Circle",
            "SVG circle primitive.",
            [
                new("cx", "number", IsRequired: true),
                new("cy", "number", IsRequired: true),
                new("r", "number", IsRequired: true),
                new("fill", "Color"),
                new("stroke", "Color"),
                new("strokeWidth", "number"),
                new("opacity", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("Ellipse",
            "SVG ellipse primitive.",
            [
                new("cx", "number", IsRequired: true),
                new("cy", "number", IsRequired: true),
                new("rx", "number", IsRequired: true),
                new("ry", "number", IsRequired: true),
                new("fill", "Color"),
                new("stroke", "Color"),
                new("strokeWidth", "number"),
                new("opacity", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("Rect",
            "SVG rectangle primitive with optional corner radius `rx`.",
            [
                new("x", "number", IsRequired: true),
                new("y", "number", IsRequired: true),
                new("width", "number", IsRequired: true),
                new("height", "number", IsRequired: true),
                new("fill", "Color"),
                new("stroke", "Color"),
                new("strokeWidth", "number"),
                new("opacity", "number"),
                new("rx", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("Line",
            "SVG straight line segment primitive.",
            [
                new("x1", "number", IsRequired: true),
                new("y1", "number", IsRequired: true),
                new("x2", "number", IsRequired: true),
                new("y2", "number", IsRequired: true),
                new("stroke", "Color"),
                new("strokeWidth", "number"),
                new("opacity", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("Path",
            "SVG vector path primitive (`d` path geometry).",
            [
                new("d", "string", IsRequired: true),
                new("fill", "Color"),
                new("stroke", "Color"),
                new("strokeWidth", "number"),
                new("opacity", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("Polyline",
            "SVG open multi-segment polyline.",
            [
                new("points", "string", IsRequired: true),
                new("fill", "Color"),
                new("stroke", "Color"),
                new("strokeWidth", "number"),
                new("opacity", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("Polygon",
            "SVG closed polygon shape.",
            [
                new("points", "string", IsRequired: true),
                new("fill", "Color"),
                new("stroke", "Color"),
                new("strokeWidth", "number"),
                new("opacity", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("SvgText",
            "SVG text label primitive.",
            [
                new("text", "string", IsRequired: true),
                new("x", "number", IsRequired: true),
                new("y", "number", IsRequired: true),
                new("size", "number"),
                new("fill", "Color"),
                new("anchor", "\"start\" | \"middle\" | \"end\""),
                new("weight", "\"normal\" | \"medium\" | \"semibold\"")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        lib.Register("G",
            "SVG group container with optional CSS transform and opacity.",
            [
                new("children", "(Circle | Ellipse | Rect | Line | Path | Polyline | Polygon | SvgText)[]", IsRequired: true),
                new("transform", "string"),
                new("opacity", "number")
            ],
            (el, ctx) => new IntelligentSvgControl([el], "0 0 200 200", null, null, ctx.Theme),
            group: "Drawing");

        // 52. HtmlView(html, height?, title?)
        lib.Register("HtmlView",
            "Sandboxed HTML snippet viewer (native Avalonia source preview without WebView).",
            [
                new("html", "string", IsRequired: true),
                new("height", "number"),
                new("title", "string")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var html = el.GetString("html") ?? string.Empty;
                var title = el.GetString("title") ?? "HTML View";
                var height = Math.Clamp(el.GetNumber("height", 200), 100, 520);

                var stack = new StackPanel { Spacing = 8 };
                var header = new DockPanel { LastChildFill = false };
                var titleBlock = new TextBlock
                {
                    Text = $"{title}  ·  Sandboxed HTML (Native Avalonia Mode)",
                    FontSize = 12,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(t.TextSecondary),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(titleBlock, Dock.Left);
                header.Children.Add(titleBlock);
                stack.Children.Add(header);

                stack.Children.Add(new ScrollViewer
                {
                    MaxHeight = height,
                    Content = new SelectableTextBlock
                    {
                        Text = html,
                        FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
                        FontSize = 12,
                        Foreground = OpenUITheme.Brush(t.TextPrimary),
                        TextWrapping = TextWrapping.Wrap
                    }
                });

                return new Border
                {
                    Background = OpenUITheme.Brush(t.SurfaceSunk),
                    BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                    BorderThickness = new Thickness(1),
                    CornerRadius = t.RadiusMd,
                    Padding = new Thickness(12),
                    Child = stack
                };
            },
            group: "Drawing");
    }

    [GeneratedRegex(@"^[-+−]?[$€£¥₹]?\s?\d[\d,]*(\.\d+)?\s?(%|[kKmMbB]|bn)?$")]
    private static partial Regex NumericCellRegex();

    [GeneratedRegex(@"^(n/a|—|–|-)$", RegexOptions.IgnoreCase)]
    private static partial Regex NaCellRegex();

    private static double? TryParsePixelLength(OpenUIValue value) => value switch
    {
        OpenUINumber n when n.Value > 0 => n.Value,
        OpenUIString s when double.TryParse(s.Value.Trim().TrimEnd('p', 'x'), NumberStyles.Float, CultureInfo.InvariantCulture, out var px) && px > 0 => px,
        _ => null
    };
}
