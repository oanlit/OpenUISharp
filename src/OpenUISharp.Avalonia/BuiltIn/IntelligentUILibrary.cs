using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Full native Avalonia 12 implementation of the official `@openuidev/intelligent-ui-library`:
/// all 52 components with 1:1 positional signatures + all 59 Intelligent UI `@functions`.
/// </summary>
public static partial class IntelligentUILibrary
{
    public static AvaloniaOpenUILibrary Create()
    {
        var lib = new AvaloniaOpenUILibrary(id: "intelligent-ui", rootComponent: "Col");
        RegisterLayoutComponents(lib);
        RegisterTextComponents(lib);
        RegisterInputComponents(lib);
        RegisterMediaAndPlayComponents(lib);
        RegisterDrawingComponents(lib);
        IntelligentFunctions.RegisterMetadata(lib.Schema);
        return lib;
    }

    private static void RegisterLayoutComponents(AvaloniaOpenUILibrary lib)
    {
        // 1. Col(children, gap?, align?)
        lib.Register("Col",
            "Vertical stack layout.",
            [
                new("children", "Node[]", IsRequired: true),
                new("gap", "number"),
                new("align", "\"start\" | \"center\" | \"end\" | \"stretch\"")
            ],
            (el, ctx) =>
            {
                var panel = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Spacing = SpacePx(el.GetProp("gap"), 12)
                };
                void Configure(Control child, int _idx, int _cnt)
                {
                    var align = ResolveHorizontalAlignment(el.GetString("align"), HorizontalAlignment.Stretch);
                    if (align != HorizontalAlignment.Stretch) child.HorizontalAlignment = align;
                }
                ctx.ReconcilePanel(panel, el.GetProp("children"), Configure);

                return OpenUIRenderContext.WithPatcher(panel, (nextEl, nextCtx) =>
                {
                    panel.Spacing = SpacePx(nextEl.GetProp("gap"), 12);
                    var nextAlign = ResolveHorizontalAlignment(nextEl.GetString("align"), HorizontalAlignment.Stretch);
                    nextCtx.ReconcilePanel(panel, nextEl.GetProp("children"), (c, _, _) =>
                    {
                        if (nextAlign != HorizontalAlignment.Stretch) c.HorizontalAlignment = nextAlign;
                    });
                    return true;
                });
            },
            group: "Layout");

        // 2. Row(children, gap?, align?, justify?, wrap?)
        lib.Register("Row",
            "Horizontal flex/wrap layout.",
            [
                new("children", "Node[]", IsRequired: true),
                new("gap", "number"),
                new("align", "\"start\" | \"center\" | \"end\" | \"stretch\""),
                new("justify", "\"start\" | \"center\" | \"end\" | \"between\""),
                new("wrap", "boolean")
            ],
            (el, ctx) =>
            {
                var gap = SpacePx(el.GetProp("gap"), 8);
                var align = ResolveVerticalAlignment(el.GetString("align"), VerticalAlignment.Center);
                var justify = (el.GetString("justify") ?? "start").ToLowerInvariant();
                var wrap = el.GetProp("wrap") is OpenUINull ? false : el.GetBool("wrap");
                var container = CreateHorizontalContainer(el.GetProp("children"), gap, align, justify, wrap, ctx);

                return OpenUIRenderContext.WithPatcher(container, (nextEl, nextCtx) =>
                {
                    var nGap = SpacePx(nextEl.GetProp("gap"), 8);
                    var nAlign = ResolveVerticalAlignment(nextEl.GetString("align"), VerticalAlignment.Center);
                    var nJustify = (nextEl.GetString("justify") ?? "start").ToLowerInvariant();
                    var nWrap = nextEl.GetProp("wrap") is OpenUINull ? false : nextEl.GetBool("wrap");
                    return TryPatchHorizontalContainer(container, nextEl.GetProp("children"), nGap, nAlign, nJustify, nWrap, nextCtx);
                });
            },
            group: "Layout");

        // 3. Box(children?, direction?, gap?, padding?, background?, radius?, border?, width?, height?, flex?, align?, justify?, wrap?)
        lib.Register("Box",
            "General styled container with direction, padding, background, radius, border, and dimensions.",
            [
                new("children", "Node[]"),
                new("direction", "\"row\" | \"col\""),
                new("gap", "number"),
                new("padding", "number"),
                new("background", "Color"),
                new("radius", "Radius"),
                new("border", "boolean"),
                new("width", "Length"),
                new("height", "Length"),
                new("flex", "number"),
                new("align", "\"start\" | \"center\" | \"end\" | \"stretch\""),
                new("justify", "\"start\" | \"center\" | \"end\" | \"between\""),
                new("wrap", "boolean")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var dir = (el.GetString("direction") ?? "col").ToLowerInvariant();
                var gap = SpacePx(el.GetProp("gap"), 8);
                var padding = SpacePx(el.GetProp("padding"), 0);
                var bgStr = el.GetString("background");
                var radiusStr = el.GetString("radius");
                var hasBorder = el.GetBool("border");
                var wrap = el.GetBool("wrap");
                var justify = (el.GetString("justify") ?? "start").ToLowerInvariant();

                Control BuildInner(OpenUINode curEl, OpenUIRenderContext curCtx)
                {
                    var curDir = (curEl.GetString("direction") ?? "col").ToLowerInvariant();
                    var curGap = SpacePx(curEl.GetProp("gap"), 8);
                    var curWrap = curEl.GetBool("wrap");
                    var curJustify = (curEl.GetString("justify") ?? "start").ToLowerInvariant();

                    if (curDir == "row")
                    {
                        var vAlign = ResolveVerticalAlignment(curEl.GetString("align"), VerticalAlignment.Center);
                        return CreateHorizontalContainer(curEl.GetProp("children"), curGap, vAlign, curJustify, curWrap, curCtx);
                    }

                    var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = curGap };
                    var hAlign = ResolveHorizontalAlignment(curEl.GetString("align"), HorizontalAlignment.Stretch);
                    curCtx.ReconcilePanel(stack, curEl.GetProp("children"), (c, _, _) =>
                    {
                        if (hAlign != HorizontalAlignment.Stretch) c.HorizontalAlignment = hAlign;
                    });
                    return stack;
                }

                var inner = BuildInner(el, ctx);
                var border = new Border
                {
                    Padding = new Thickness(Math.Max(0, padding)),
                    CornerRadius = t.ResolveRadius(radiusStr, new CornerRadius(0)),
                    Background = string.IsNullOrWhiteSpace(bgStr)
                        ? Brushes.Transparent
                        : OpenUITheme.Brush(t.ResolveBackgroundColor(bgStr, Colors.Transparent)),
                    BorderBrush = hasBorder ? OpenUITheme.Brush(t.BorderDefault) : Brushes.Transparent,
                    BorderThickness = hasBorder ? new Thickness(1) : new Thickness(0),
                    Child = inner
                };

                ApplyLength(el.GetProp("width"), v => border.Width = v, isStretch =>
                {
                    if (isStretch) border.HorizontalAlignment = HorizontalAlignment.Stretch;
                });
                ApplyLength(el.GetProp("height"), v => border.Height = v, _ => { });

                return OpenUIRenderContext.WithPatcher(border, (nextEl, nextCtx) =>
                {
                    var nt = nextCtx.Theme;
                    var nDir = (nextEl.GetString("direction") ?? "col").ToLowerInvariant();
                    var nGap = SpacePx(nextEl.GetProp("gap"), 8);
                    var nPad = SpacePx(nextEl.GetProp("padding"), 0);
                    var nBg = nextEl.GetString("background");
                    var nRad = nextEl.GetString("radius");
                    var nBorder = nextEl.GetBool("border");
                    var nWrap = nextEl.GetBool("wrap");
                    var nJustify = (nextEl.GetString("justify") ?? "start").ToLowerInvariant();

                    border.Padding = new Thickness(Math.Max(0, nPad));
                    border.CornerRadius = nt.ResolveRadius(nRad, new CornerRadius(0));
                    border.Background = string.IsNullOrWhiteSpace(nBg)
                        ? Brushes.Transparent
                        : OpenUITheme.Brush(nt.ResolveBackgroundColor(nBg, Colors.Transparent));
                    border.BorderBrush = nBorder ? OpenUITheme.Brush(nt.BorderDefault) : Brushes.Transparent;
                    border.BorderThickness = nBorder ? new Thickness(1) : new Thickness(0);

                    if (nDir == "row" && border.Child is Panel rowPanel)
                    {
                        var vAlign = ResolveVerticalAlignment(nextEl.GetString("align"), VerticalAlignment.Center);
                        if (TryPatchHorizontalContainer(rowPanel, nextEl.GetProp("children"), nGap, vAlign, nJustify, nWrap, nextCtx))
                            return true;
                    }
                    else if (nDir != "row" && border.Child is StackPanel colStack && colStack.Orientation == Orientation.Vertical)
                    {
                        colStack.Spacing = nGap;
                        var hAlign = ResolveHorizontalAlignment(nextEl.GetString("align"), HorizontalAlignment.Stretch);
                        nextCtx.ReconcilePanel(colStack, nextEl.GetProp("children"), (c, _, _) =>
                        {
                            if (hAlign != HorizontalAlignment.Stretch) c.HorizontalAlignment = hAlign;
                        });
                        return true;
                    }
                    return false;
                });
            },
            group: "Layout");

        // 4. Grid(children, columns?, minChildWidth?, gap?)
        lib.Register("Grid",
            "Multi-column responsive grid layout.",
            [
                new("children", "Node[]", IsRequired: true),
                new("columns", "number"),
                new("minChildWidth", "number"),
                new("gap", "number")
            ],
            (el, ctx) =>
            {
                var gap = SpacePx(el.GetProp("gap"), 12);
                var colsProp = el.GetProp("columns");
                var minChildWidth = el.GetNumber("minChildWidth", 0);

                if (colsProp is OpenUINull && minChildWidth > 0)
                {
                    var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
                    ctx.ReconcilePanel(wrap, el.GetProp("children"), (child, _, _) =>
                    {
                        child.MinWidth = minChildWidth;
                        child.Margin = new Thickness(0, 0, gap, gap);
                    });
                    return wrap;
                }

                var rawCount = OpenUIRenderContext.FlattenValues(el.GetProp("children")).Count;
                var cols = Math.Max(1, (int)el.GetNumber("columns", Math.Clamp(rawCount, 1, 3)));
                var grid = new Grid();
                ConfigureGridDefinitions(grid, cols, rawCount);
                ctx.ReconcilePanel(grid, el.GetProp("children"), (cell, i, total) =>
                {
                    var rows = Math.Max(1, (int)Math.Ceiling(total / (double)cols));
                    var r = i / cols;
                    var c = i % cols;
                    cell.Margin = new Thickness(c == 0 ? 0 : gap / 2, r == 0 ? 0 : gap / 2, c == cols - 1 ? 0 : gap / 2, r == rows - 1 ? 0 : gap / 2);
                    Grid.SetRow(cell, r);
                    Grid.SetColumn(cell, c);
                });

                return OpenUIRenderContext.WithPatcher(grid, (nextEl, nextCtx) =>
                {
                    if (nextEl.GetProp("columns") is OpenUINull && nextEl.GetNumber("minChildWidth", 0) > 0)
                        return false;
                    var nRawCount = OpenUIRenderContext.FlattenValues(nextEl.GetProp("children")).Count;
                    var nCols = Math.Max(1, (int)nextEl.GetNumber("columns", Math.Clamp(nRawCount, 1, 3)));
                    var nGap = SpacePx(nextEl.GetProp("gap"), 12);
                    ConfigureGridDefinitions(grid, nCols, nRawCount);
                    nextCtx.ReconcilePanel(grid, nextEl.GetProp("children"), (cell, i, total) =>
                    {
                        var rows = Math.Max(1, (int)Math.Ceiling(total / (double)nCols));
                        var r = i / nCols;
                        var c = i % nCols;
                        cell.Margin = new Thickness(c == 0 ? 0 : nGap / 2, r == 0 ? 0 : nGap / 2, c == nCols - 1 ? 0 : nGap / 2, r == rows - 1 ? 0 : nGap / 2);
                        Grid.SetRow(cell, r);
                        Grid.SetColumn(cell, c);
                    });
                    return true;
                });
            },
            group: "Layout");

        // 5. Card(children, variant?, gap?, padding?)
        lib.Register("Card",
            "Elevated or soft surface container card.",
            [
                new("children", "Node[]", IsRequired: true),
                new("variant", "\"outline\" | \"soft\""),
                new("gap", "number"),
                new("padding", "number")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var variant = (el.GetString("variant") ?? "outline").ToLowerInvariant();
                var gap = SpacePx(el.GetProp("gap"), 12);
                var padding = SpacePx(el.GetProp("padding"), 16);

                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = gap };
                ctx.ReconcilePanel(stack, el.GetProp("children"));

                var isSoft = variant == "soft";
                var border = new Border
                {
                    Background = OpenUITheme.Brush(isSoft ? t.SurfaceSunk : t.Surface),
                    BorderBrush = OpenUITheme.Brush(isSoft ? Colors.Transparent : t.BorderDefault),
                    BorderThickness = new Thickness(isSoft ? 0 : 1),
                    CornerRadius = t.RadiusLg,
                    Padding = new Thickness(Math.Max(0, padding)),
                    BoxShadow = isSoft ? default : t.CardShadow,
                    Child = stack
                };

                return OpenUIRenderContext.WithPatcher(border, (nextEl, nextCtx) =>
                {
                    var nt = nextCtx.Theme;
                    var nVariant = (nextEl.GetString("variant") ?? "outline").ToLowerInvariant();
                    var nGap = SpacePx(nextEl.GetProp("gap"), 12);
                    var nPad = SpacePx(nextEl.GetProp("padding"), 16);
                    var nSoft = nVariant == "soft";

                    stack.Spacing = nGap;
                    border.Background = OpenUITheme.Brush(nSoft ? nt.SurfaceSunk : nt.Surface);
                    border.BorderBrush = OpenUITheme.Brush(nSoft ? Colors.Transparent : nt.BorderDefault);
                    border.BorderThickness = new Thickness(nSoft ? 0 : 1);
                    border.Padding = new Thickness(Math.Max(0, nPad));
                    border.BoxShadow = nSoft ? default : nt.CardShadow;
                    nextCtx.ReconcilePanel(stack, nextEl.GetProp("children"));
                    return true;
                });
            },
            group: "Layout");

        // 6. Carousel(children, itemWidth?, gap?)
        lib.Register("Carousel",
            "Horizontally scrollable strip of items.",
            [
                new("children", "Node[]", IsRequired: true),
                new("itemWidth", "number"),
                new("gap", "number")
            ],
            (el, ctx) =>
            {
                var itemWidth = el.GetNumber("itemWidth", 260);
                var gap = SpacePx(el.GetProp("gap"), 12);
                var strip = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = gap,
                    Margin = new Thickness(0, 2, 0, 6)
                };
                ctx.ReconcilePanel(strip, el.GetProp("children"), (child, _, _) =>
                {
                    if (itemWidth > 0) child.Width = itemWidth;
                });

                var scroller = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    AllowAutoHide = false,
                    Content = strip
                };
                return OpenUIRenderContext.WithPatcher(scroller, (nextEl, nextCtx) =>
                {
                    var nWidth = nextEl.GetNumber("itemWidth", 260);
                    strip.Spacing = SpacePx(nextEl.GetProp("gap"), 12);
                    nextCtx.ReconcilePanel(strip, nextEl.GetProp("children"), (child, _, _) =>
                    {
                        if (nWidth > 0) child.Width = nWidth;
                    });
                    return true;
                });
            },
            group: "Layout");

        // 7. Popover(trigger, content)
        lib.Register("Popover",
            "Trigger element that opens floating popover content on click.",
            [
                new("trigger", "string | Node[]", IsRequired: true),
                new("content", "string | Node[]", IsRequired: true)
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var triggerControl = RenderStringOrNodes(el.GetProp("trigger"), ctx, isSubtle: false);
                var contentControl = RenderStringOrNodes(el.GetProp("content"), ctx, isSubtle: false);

                var flyout = new Flyout
                {
                    Content = new Border
                    {
                        MaxWidth = 280,
                        Background = OpenUITheme.Brush(t.SurfaceElevated),
                        BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                        BorderThickness = new Thickness(1),
                        CornerRadius = t.RadiusLg,
                        Padding = new Thickness(14, 12),
                        BoxShadow = t.CardShadow,
                        Child = contentControl
                    }
                };

                var btn = OpenUIControlChrome.CreateStyledButton(
                    triggerControl,
                    normalBg: Colors.Transparent,
                    hoverBg: Colors.Transparent,
                    pressedBg: Colors.Transparent,
                    fg: t.TextPrimary,
                    hoverFg: t.TextSecondary,
                    border: Colors.Transparent,
                    cornerRadius: new CornerRadius(0),
                    borderThickness: new Thickness(0),
                    padding: new Thickness(0),
                    minHeight: 0);
                btn.Flyout = flyout;
                return btn;
            },
            group: "Layout");

        // 8. Divider()
        lib.Register("Divider",
            "Thin horizontal separator line.",
            [],
            (_, ctx) => new Border
            {
                Height = 1,
                Background = OpenUITheme.Brush(ctx.Theme.BorderDefault),
                Margin = new Thickness(0, 4)
            },
            group: "Layout");

        // 9. Spacer()
        lib.Register("Spacer",
            "Flexible whitespace spacer.",
            [],
            (_, _) =>
            {
                var spacer = new Border { MinWidth = 12, MinHeight = 12, Background = Brushes.Transparent };
                Flex.SetGrow(spacer, 1);
                return spacer;
            },
            group: "Layout");
    }

    private static void RegisterTextComponents(AvaloniaOpenUILibrary lib)
    {
        // 10. Title(text, size?, color?)
        lib.Register("Title",
            "Heading text with scale sizes (`sm`, `md`, `lg`, `xl`, `2xl`, `3xl`).",
            [
                new("text", "string", IsRequired: true),
                new("size", "\"sm\" | \"md\" | \"lg\" | \"xl\" | \"2xl\" | \"3xl\""),
                new("color", "Color")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var (size, spacing) = (el.GetString("size") ?? "md").ToLowerInvariant() switch
                {
                    "sm" => (15.0, 0.0),
                    "md" => (17.0, -0.2),
                    "lg" => (21.0, -0.55),
                    "xl" => (25.0, -0.8),
                    "2xl" => (32.0, -1.0),
                    "3xl" => (40.0, -1.4),
                    _ => (17.0, -0.2)
                };
                var tb = new TextBlock
                {
                    Text = el.GetString("text") ?? string.Empty,
                    FontSize = size,
                    LetterSpacing = spacing,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(t.ResolveColor(el.GetString("color"), t.TextPrimary)),
                    TextWrapping = TextWrapping.Wrap
                };
                return OpenUIRenderContext.WithPatcher(tb, (nextEl, nextCtx) =>
                {
                    var nt = nextCtx.Theme;
                    var (nSize, nSpacing) = (nextEl.GetString("size") ?? "md").ToLowerInvariant() switch
                    {
                        "sm" => (15.0, 0.0),
                        "md" => (17.0, -0.2),
                        "lg" => (21.0, -0.55),
                        "xl" => (25.0, -0.8),
                        "2xl" => (32.0, -1.0),
                        "3xl" => (40.0, -1.4),
                        _ => (17.0, -0.2)
                    };
                    tb.Text = nextEl.GetString("text") ?? string.Empty;
                    tb.FontSize = nSize;
                    tb.LetterSpacing = nSpacing;
                    tb.Foreground = OpenUITheme.Brush(nt.ResolveColor(nextEl.GetString("color"), nt.TextPrimary));
                    return true;
                });
            },
            group: "Text");

        // 11. Text(text, size?, color?, weight?, italic?, lineThrough?, tabularNums?, maxLines?)
        lib.Register("Text",
            "Body text or inline node composition with typography styling.",
            [
                new("text", "string | Node[]", IsRequired: true),
                new("size", "\"xs\" | \"sm\" | \"md\" | \"lg\""),
                new("color", "Color"),
                new("weight", "\"normal\" | \"medium\" | \"semibold\""),
                new("italic", "boolean"),
                new("lineThrough", "boolean"),
                new("tabularNums", "boolean"),
                new("maxLines", "number")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var raw = el.GetProp("text");
                if (raw is OpenUIArray or OpenUINode)
                {
                    var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
                    foreach (var child in ctx.RenderChildren(raw))
                    {
                        child.Margin = new Thickness(0, 0, 4, 0);
                        child.VerticalAlignment = VerticalAlignment.Center;
                        wrap.Children.Add(child);
                    }
                    return wrap;
                }

                var size = (el.GetString("size") ?? "md").ToLowerInvariant() switch
                {
                    "xs" => 11.5,
                    "sm" => 13.0,
                    "lg" => 16.5,
                    _ => 14.0
                };
                var weight = (el.GetString("weight") ?? "normal").ToLowerInvariant() switch
                {
                    "medium" => FontWeight.Medium,
                    "semibold" or "bold" => FontWeight.SemiBold,
                    _ => FontWeight.Normal
                };
                var tb = new TextBlock
                {
                    Text = raw.ToDisplayString(),
                    FontSize = size,
                    FontWeight = weight,
                    FontStyle = el.GetBool("italic") ? FontStyle.Italic : FontStyle.Normal,
                    TextDecorations = el.GetBool("lineThrough") ? TextDecorations.Strikethrough : null,
                    Foreground = OpenUITheme.Brush(t.ResolveColor(el.GetString("color"), t.TextPrimary)),
                    TextWrapping = TextWrapping.Wrap
                };
                if (el.GetProp("maxLines") is not OpenUINull)
                {
                    var maxLines = (int)el.GetNumber("maxLines");
                    if (maxLines > 0)
                    {
                        tb.MaxLines = maxLines;
                        tb.TextTrimming = TextTrimming.CharacterEllipsis;
                    }
                }
                return OpenUIRenderContext.WithPatcher(tb, (nextEl, nextCtx) =>
                {
                    var nRaw = nextEl.GetProp("text");
                    if (nRaw is OpenUIArray or OpenUINode) return false;
                    var nt = nextCtx.Theme;
                    var nSize = (nextEl.GetString("size") ?? "md").ToLowerInvariant() switch
                    {
                        "xs" => 11.5,
                        "sm" => 13.0,
                        "lg" => 16.5,
                        _ => 14.0
                    };
                    var nWeight = (nextEl.GetString("weight") ?? "normal").ToLowerInvariant() switch
                    {
                        "medium" => FontWeight.Medium,
                        "semibold" or "bold" => FontWeight.SemiBold,
                        _ => FontWeight.Normal
                    };
                    tb.Text = nRaw.ToDisplayString();
                    tb.FontSize = nSize;
                    tb.FontWeight = nWeight;
                    tb.FontStyle = nextEl.GetBool("italic") ? FontStyle.Italic : FontStyle.Normal;
                    tb.TextDecorations = nextEl.GetBool("lineThrough") ? TextDecorations.Strikethrough : null;
                    tb.Foreground = OpenUITheme.Brush(nt.ResolveColor(nextEl.GetString("color"), nt.TextPrimary));
                    if (nextEl.GetProp("maxLines") is not OpenUINull && (int)nextEl.GetNumber("maxLines") is > 0 and var nextMaxLines)
                    {
                        tb.MaxLines = nextMaxLines;
                        tb.TextTrimming = TextTrimming.CharacterEllipsis;
                    }
                    else
                    {
                        tb.MaxLines = 0;
                        tb.TextTrimming = TextTrimming.None;
                    }
                    return true;
                });
            },
            group: "Text");

        // 12. Caption(text, color?)
        lib.Register("Caption",
            "Small secondary muted caption text.",
            [
                new("text", "string", IsRequired: true),
                new("color", "Color")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var tb = new TextBlock
                {
                    Text = el.GetString("text") ?? string.Empty,
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(t.ResolveColor(el.GetString("color"), t.TextSecondary)),
                    TextWrapping = TextWrapping.Wrap
                };
                return OpenUIRenderContext.WithPatcher(tb, (nextEl, nextCtx) =>
                {
                    var nt = nextCtx.Theme;
                    tb.Text = nextEl.GetString("text") ?? string.Empty;
                    tb.Foreground = OpenUITheme.Brush(nt.ResolveColor(nextEl.GetString("color"), nt.TextSecondary));
                    return true;
                });
            },
            group: "Text");

        // 13. Label(text)
        lib.Register("Label",
            "Compact uppercase-style or bold field/section label.",
            [new("text", "string", IsRequired: true)],
            (el, ctx) =>
            {
                var tb = new TextBlock
                {
                    Text = el.GetString("text") ?? string.Empty,
                    FontSize = 15,
                    FontWeight = FontWeight.Normal,
                    Foreground = OpenUITheme.Brush(ctx.Theme.TextPrimary),
                    TextWrapping = TextWrapping.Wrap
                };
                return OpenUIRenderContext.WithPatcher(tb, (nextEl, nextCtx) =>
                {
                    tb.Text = nextEl.GetString("text") ?? string.Empty;
                    tb.Foreground = OpenUITheme.Brush(nextCtx.Theme.TextPrimary);
                    return true;
                });
            },
            group: "Text");

        // 14. Badge(text, color?, icon?)
        lib.Register("Badge",
            "Status pill badge with semantic tint and optional icon.",
            [
                new("text", "string", IsRequired: true),
                new("color", "\"neutral\" | \"info\" | \"success\" | \"warning\" | \"danger\" | \"purple\" | \"pink\""),
                new("icon", "string")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var tone = (el.GetString("color") ?? "neutral").ToLowerInvariant();
                var neutralSoft = Color.FromArgb(t.IsDark ? (byte)32 : (byte)15, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var (bg, fg) = tone switch
                {
                    "success" => (t.SuccessBg, t.SuccessFg),
                    "warning" => (t.WarningBg, t.WarningFg),
                    "danger" => (t.DangerBg, t.DangerFg),
                    "purple" => (t.PurpleBg, t.PurpleFg),
                    "pink" => (t.PinkBg, t.PinkFg),
                    _ => (neutralSoft, t.TextPrimary)
                };

                var icon = el.GetString("icon");
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
                if (!string.IsNullOrWhiteSpace(icon))
                {
                    row.Children.Add(OpenUIControlChrome.CreateLucideIcon(icon, 13, fg, LookupIconGlyph));
                }
                var labelTb = new TextBlock
                {
                    Text = el.GetString("text") ?? string.Empty,
                    FontSize = 13,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(fg),
                    VerticalAlignment = VerticalAlignment.Center
                };
                row.Children.Add(labelTb);

                var badgeBorder = new Border
                {
                    Background = OpenUITheme.Brush(bg),
                    CornerRadius = new CornerRadius(999),
                    Padding = new Thickness(10, 4),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = row
                };
                return OpenUIRenderContext.WithPatcher(badgeBorder, (nextEl, nextCtx) =>
                {
                    if (!string.Equals(nextEl.GetString("color"), el.GetString("color"), StringComparison.Ordinal) ||
                        !string.Equals(nextEl.GetString("icon"), el.GetString("icon"), StringComparison.Ordinal))
                        return false;
                    labelTb.Text = nextEl.GetString("text") ?? string.Empty;
                    return true;
                });
            },
            group: "Text");

        // 15. Link(text, url)
        lib.Register("Link",
            "Clickable hyperlink that opens an `http`/`https` URL.",
            [
                new("text", "string", IsRequired: true),
                new("url", "string", IsRequired: true)
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var text = el.GetString("text") ?? string.Empty;
                var url = el.GetString("url") ?? string.Empty;
                var textBorder = new Border
                {
                    BorderBrush = OpenUITheme.Brush(t.BorderInteractive),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 0, 0, 1),
                    Child = new TextBlock
                    {
                        Text = text,
                        FontSize = 14,
                        Foreground = OpenUITheme.Brush(t.TextPrimary)
                    }
                };
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 3,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        textBorder,
                        OpenUIControlChrome.CreateLucideIcon("arrow-up-right", 12, t.TextPrimary, LookupIconGlyph)
                    }
                };
                var btn = OpenUIControlChrome.CreateStyledButton(
                    row,
                    normalBg: Colors.Transparent,
                    hoverBg: Colors.Transparent,
                    pressedBg: Colors.Transparent,
                    fg: t.TextPrimary,
                    hoverFg: t.TextPrimary,
                    border: Colors.Transparent,
                    cornerRadius: new CornerRadius(4),
                    borderThickness: new Thickness(0),
                    padding: new Thickness(2, 1),
                    minHeight: 24);
                btn.PointerEntered += (_, _) => textBorder.BorderBrush = OpenUITheme.Brush(t.TextPrimary);
                btn.PointerExited += (_, _) => textBorder.BorderBrush = OpenUITheme.Brush(t.BorderInteractive);
                btn.Click += (_, _) => OpenSafeUrl(url, btn);
                return btn;
            },
            group: "Text");

        // 16. List(items, marker?, timeline?)
        lib.Register("List",
            "Bulleted, numbered, plain, or vertical timeline list.",
            [
                new("items", "(string | ListItem)[]", IsRequired: true),
                new("marker", "\"bullet\" | \"number\" | \"none\""),
                new("timeline", "boolean")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var marker = (el.GetString("marker") ?? "bullet").ToLowerInvariant();
                var timeline = el.GetBool("timeline");
                var items = el.GetProp("items") is OpenUIArray arr ? arr.Items : [];

                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = timeline ? 0 : 8 };
                for (var i = 0; i < items.Count; i++)
                {
                    var itemVal = items[i];
                    var customMarker = itemVal is OpenUINode liEl && liEl.TypeName == "ListItem"
                        ? liEl.GetString("marker")
                        : null;

                    var rowGrid = new Grid
                    {
                        ColumnDefinitions = marker == "none" && !timeline && string.IsNullOrWhiteSpace(customMarker)
                            ? new ColumnDefinitions("*")
                            : new ColumnDefinitions("Auto,*")
                    };

                    var hasMarkerCol = rowGrid.ColumnDefinitions.Count == 2;
                    if (hasMarkerCol)
                    {
                        if (timeline)
                        {
                            var rail = new Grid
                            {
                                Width = 24,
                                RowDefinitions = new RowDefinitions("Auto,*"),
                                Margin = new Thickness(0, 0, 12, 0)
                            };
                            Control markerNode = marker == "number"
                                ? new Border
                                {
                                    Width = 24,
                                    Height = 24,
                                    CornerRadius = new CornerRadius(12),
                                    Background = OpenUITheme.Brush(t.PrimaryActionBg),
                                    Child = new TextBlock
                                    {
                                        Text = $"{i + 1}",
                                        FontSize = 12,
                                        FontWeight = FontWeight.Medium,
                                        Foreground = OpenUITheme.Brush(t.PrimaryActionFg),
                                        HorizontalAlignment = HorizontalAlignment.Center,
                                        VerticalAlignment = VerticalAlignment.Center
                                    }
                                }
                                : new Border
                                {
                                    Width = 9,
                                    Height = 9,
                                    CornerRadius = new CornerRadius(4.5),
                                    Background = OpenUITheme.Brush(t.Background),
                                    BorderBrush = OpenUITheme.Brush(t.PrimaryActionBg),
                                    BorderThickness = new Thickness(2),
                                    Margin = new Thickness(0, 6, 0, 0),
                                    HorizontalAlignment = HorizontalAlignment.Center
                                };
                            rail.Children.Add(markerNode);
                            if (i < items.Count - 1)
                            {
                                var line = new Border
                                {
                                    Width = 1,
                                    MinHeight = 16,
                                    Background = OpenUITheme.Brush(t.BorderInteractive),
                                    HorizontalAlignment = HorizontalAlignment.Center,
                                    Margin = new Thickness(0, 4, 0, 2)
                                };
                                Grid.SetRow(line, 1);
                                rail.Children.Add(line);
                            }
                            rowGrid.Children.Add(rail);
                        }
                        else
                        {
                            var glyph = !string.IsNullOrWhiteSpace(customMarker)
                                ? LookupIconGlyph(customMarker)
                                : marker == "number"
                                    ? $"{i + 1}."
                                    : "•";
                            rowGrid.Children.Add(new TextBlock
                            {
                                Text = glyph,
                                FontSize = 13,
                                FontWeight = FontWeight.Medium,
                                Foreground = OpenUITheme.Brush(t.TextMuted),
                                Margin = new Thickness(0, 0, 10, 0),
                                MinWidth = marker == "number" ? 20 : 12
                            });
                        }
                    }

                    Control body = itemVal switch
                    {
                        OpenUINode itemEl => ctx.RenderChild(itemEl) ?? new TextBlock { Text = string.Empty },
                        _ => new TextBlock
                        {
                            Text = itemVal.ToDisplayString(),
                            FontSize = 13.5,
                            Foreground = OpenUITheme.Brush(t.TextPrimary),
                            TextWrapping = TextWrapping.Wrap
                        }
                    };
                    if (timeline && i < items.Count - 1) body.Margin = new Thickness(0, 0, 0, 16);
                    if (hasMarkerCol) Grid.SetColumn(body, 1);
                    rowGrid.Children.Add(body);
                    stack.Children.Add(rowGrid);
                }
                return stack;
            },
            group: "Text");

        // 17. ListItem(title, description?, marker?, children?)
        lib.Register("ListItem",
            "Structured list item with title, optional description, marker, and nested children.",
            [
                new("title", "string", IsRequired: true),
                new("description", "string"),
                new("marker", "string"),
                new("children", "Node[]")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 3 };
                stack.Children.Add(new TextBlock
                {
                    Text = el.GetString("title") ?? string.Empty,
                    FontSize = 14,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(t.TextPrimary),
                    TextWrapping = TextWrapping.Wrap
                });

                var desc = el.GetString("description");
                if (!string.IsNullOrWhiteSpace(desc))
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = desc,
                        FontSize = 12.5,
                        Foreground = OpenUITheme.Brush(t.TextSecondary),
                        TextWrapping = TextWrapping.Wrap
                    });
                }

                foreach (var child in ctx.RenderChildren(el.GetProp("children")))
                    stack.Children.Add(child);

                return stack;
            },
            group: "Text");

        // 18. Markdown(text)
        lib.Register("Markdown",
            "Renders Markdown text (headings, lists, code, bold, italic) natively.",
            [new("text", "string", IsRequired: true)],
            (el, ctx) => RenderMarkdownBlocks(el.GetString("text") ?? string.Empty, ctx.Theme),
            group: "Text");

        // 19. Quote(text, cite?)
        lib.Register("Quote",
            "Styled blockquote with optional citation.",
            [
                new("text", "string", IsRequired: true),
                new("cite", "string")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var quoteText = new TextBlock
                {
                    Text = el.GetString("text") ?? string.Empty,
                    FontSize = 16,
                    LineHeight = 25.6,
                    Foreground = OpenUITheme.Brush(t.TextPrimary),
                    TextWrapping = TextWrapping.Wrap
                };
                var cite = el.GetString("cite");
                var citeText = new TextBlock
                {
                    Text = cite ?? string.Empty,
                    FontSize = 13,
                    Foreground = OpenUITheme.Brush(t.TextSecondary),
                    TextWrapping = TextWrapping.Wrap,
                    IsVisible = !string.IsNullOrWhiteSpace(cite)
                };
                var stack = new StackPanel { Spacing = 4, Children = { quoteText, citeText } };

                var container = new Border
                {
                    BorderBrush = OpenUITheme.Brush(t.TextPrimary),
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Background = OpenUITheme.Brush(t.SurfaceSunk),
                    CornerRadius = new CornerRadius(0, 12, 12, 0),
                    Padding = new Thickness(16, 14),
                    Child = stack
                };
                return OpenUIRenderContext.WithPatcher(container, (nextEl, _) =>
                {
                    quoteText.Text = nextEl.GetString("text") ?? string.Empty;
                    var nextCite = nextEl.GetString("cite");
                    citeText.Text = nextCite ?? string.Empty;
                    citeText.IsVisible = !string.IsNullOrWhiteSpace(nextCite);
                    return true;
                });
            },
            group: "Text");

        // 20. Code(code, language?)
        lib.Register("Code",
            "Monospace code block with language badge and copy button.",
            [
                new("code", "string", IsRequired: true),
                new("language", "string")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var code = el.GetString("code") ?? string.Empty;
                var lang = el.GetString("language");
                var ink = t.TextPrimary;
                var copyHover = Color.FromArgb(t.IsDark ? (byte)16 : (byte)13, ink.R, ink.G, ink.B);

                var langLabel = new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(lang) ? "code" : lang,
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(t.TextSecondary),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(langLabel, Dock.Left);

                var copyContent = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5,
                    VerticalAlignment = VerticalAlignment.Center
                };
                void SetCopyVisual(string iconName, string labelText, Color fg)
                {
                    copyContent.Children.Clear();
                    copyContent.Children.Add(OpenUIControlChrome.CreateLucideIcon(iconName, 13, fg, LookupIconGlyph));
                    copyContent.Children.Add(new TextBlock
                    {
                        Text = labelText,
                        FontSize = 12,
                        Foreground = OpenUITheme.Brush(fg),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                SetCopyVisual("copy", "Copy", t.TextSecondary);

                var copyBtn = OpenUIControlChrome.CreateStyledButton(
                    copyContent,
                    normalBg: Colors.Transparent,
                    hoverBg: copyHover,
                    pressedBg: copyHover,
                    fg: t.TextSecondary,
                    hoverFg: t.TextPrimary,
                    border: Colors.Transparent,
                    cornerRadius: new CornerRadius(6),
                    borderThickness: new Thickness(0),
                    padding: new Thickness(8, 4),
                    minHeight: 24);
                DockPanel.SetDock(copyBtn, Dock.Right);

                global::Avalonia.Threading.DispatcherTimer? resetTimer = null;
                copyBtn.PointerEntered += (_, _) =>
                {
                    if (copyContent.Children.Count > 1 && copyContent.Children[1] is TextBlock tb)
                    {
                        var labelNow = tb.Text ?? "Copy";
                        SetCopyVisual(labelNow == "Copied" ? "check" : "copy", labelNow, t.TextPrimary);
                    }
                };
                copyBtn.PointerExited += (_, _) =>
                {
                    if (copyContent.Children.Count > 1 && copyContent.Children[1] is TextBlock tb)
                    {
                        var labelNow = tb.Text ?? "Copy";
                        SetCopyVisual(labelNow == "Copied" ? "check" : "copy", labelNow, t.TextSecondary);
                    }
                };
                copyBtn.Click += async (_, _) =>
                {
                    resetTimer?.Stop();
                    var cb = TopLevel.GetTopLevel(copyBtn)?.Clipboard;
                    if (cb is not null)
                    {
                        await cb.SetTextAsync(code);
                        SetCopyVisual("check", "Copied", t.TextPrimary);
                    }
                    else
                    {
                        SetCopyVisual("x", "Couldn't copy", t.DangerFg);
                    }
                    resetTimer = new global::Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
                    resetTimer.Tick += (_, _) =>
                    {
                        resetTimer.Stop();
                        SetCopyVisual("copy", "Copy", copyBtn.IsPointerOver ? t.TextPrimary : t.TextSecondary);
                    };
                    resetTimer.Start();
                };

                var headerDock = new DockPanel { LastChildFill = false };
                headerDock.Children.Add(langLabel);
                headerDock.Children.Add(copyBtn);

                var headerBar = new Border
                {
                    Padding = new Thickness(14, 6, 8, 6),
                    BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = headerDock
                };

                var codeBlock = new SelectableTextBlock
                {
                    Text = code,
                    FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
                    FontSize = 13,
                    LineHeight = 20.8,
                    Foreground = OpenUITheme.Brush(t.TextPrimary)
                };

                var preScroll = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    Padding = new Thickness(16, 14),
                    Content = codeBlock
                };

                var outer = new Border
                {
                    Background = OpenUITheme.Brush(t.SurfaceSunk),
                    BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    ClipToBounds = true,
                    Child = new StackPanel
                    {
                        Orientation = Orientation.Vertical,
                        Children = { headerBar, preScroll }
                    }
                };
                return OpenUIRenderContext.WithPatcher(outer, (nextEl, _) =>
                {
                    code = nextEl.GetString("code") ?? string.Empty;
                    var nLang = nextEl.GetString("language");
                    langLabel.Text = string.IsNullOrWhiteSpace(nLang) ? "code" : nLang;
                    codeBlock.Text = code;
                    return true;
                });
            },
            group: "Text");

        // 21. Math(tex, inline?)
        lib.Register("Math",
            "Formatted mathematical expression display (TeX).",
            [
                new("tex", "string", IsRequired: true),
                new("inline", "boolean")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var tex = PrettyFormatTex(el.GetString("tex") ?? string.Empty);
                var inline = el.GetBool("inline");
                var text = new SelectableTextBlock
                {
                    Text = tex,
                    FontFamily = new FontFamily("Cambria Math, Georgia, Times New Roman, serif"),
                    FontSize = inline ? 14 : 16,
                    FontStyle = FontStyle.Italic,
                    Foreground = OpenUITheme.Brush(t.TextPrimary),
                    TextWrapping = TextWrapping.Wrap,
                    HorizontalAlignment = inline ? HorizontalAlignment.Left : HorizontalAlignment.Center
                };

                if (inline) return text;

                return new Border
                {
                    Background = OpenUITheme.Brush(t.SurfaceSunk),
                    BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                    BorderThickness = new Thickness(1),
                    CornerRadius = t.RadiusMd,
                    Padding = new Thickness(14, 10),
                    Child = text
                };
            },
            group: "Text");
    }

    internal static Panel CreateHorizontalContainer(
        OpenUIValue? rawChildren,
        double gap,
        VerticalAlignment align,
        string justify,
        bool wrap,
        OpenUIRenderContext ctx)
    {
        if (wrap)
        {
            var fp = new FlexPanel();
            ConfigureFlexRow(fp, gap, align, justify, wrap: true);
            ctx.ReconcilePanel(fp, rawChildren);
            return fp;
        }

        var row = new OpenUIRowPanel();
        ConfigureRowPanel(row, gap, align, justify);
        ctx.ReconcilePanel(row, rawChildren);
        return row;
    }

    private sealed class OpenUIRowPanel : Panel
    {
        private readonly Dictionary<Control, double> _shrunkWidths = [];
        private bool _wrapped;

        public double Spacing { get; set; }
        public VerticalAlignment Align { get; set; } = VerticalAlignment.Center;
        public string Justify { get; set; } = "start";

        private static bool IsShrinkable(Control c) =>
            c is StackPanel { Orientation: Orientation.Vertical }
            || c is Grid
            || (c is Border b && b.Child is StackPanel { Orientation: Orientation.Vertical } or Grid or OpenUIRowPanel or TextBlock { TextWrapping: not TextWrapping.NoWrap })
            || (c is TextBlock tb && tb.TextWrapping != TextWrapping.NoWrap);

        protected override Size MeasureOverride(Size availableSize)
        {
            _shrunkWidths.Clear();
            var visible = new List<Control>();
            foreach (var child in Children)
            {
                if (child.IsVisible) visible.Add(child);
            }
            if (visible.Count == 0) return new Size(0, 0);

            var spacing = Math.Max(0, Spacing);
            var gapTotal = visible.Count > 1 ? spacing * (visible.Count - 1) : 0;
            var fixedTotal = 0.0;
            var shrinkableTotal = 0.0;
            var shrinkable = new List<(Control Control, double Width)>();
            var hasGrow = false;

            foreach (var child in visible)
            {
                if (Flex.GetGrow(child) > 0) hasGrow = true;
                child.Measure(new Size(availableSize.Width, availableSize.Height));
                var w = child.DesiredSize.Width;
                if (Flex.GetGrow(child) <= 0 && !double.IsInfinity(availableSize.Width) && IsShrinkable(child) && w > 24)
                {
                    shrinkable.Add((child, w));
                    shrinkableTotal += w;
                }
                else
                {
                    fixedTotal += w;
                }
            }

            if (!double.IsInfinity(availableSize.Width))
            {
                var budgetForShrinkable = Math.Max(0, availableSize.Width - fixedTotal - gapTotal);
                if (shrinkable.Count > 0 && shrinkableTotal > budgetForShrinkable + 0.5)
                {
                    var minReadable = Math.Min(200.0, availableSize.Width * 0.58);
                    if (hasGrow || visible.Count <= 1 || budgetForShrinkable >= minReadable)
                    {
                        foreach (var (child, w) in shrinkable)
                        {
                            var share = shrinkableTotal > 0 ? budgetForShrinkable * (w / shrinkableTotal) : 0;
                            _shrunkWidths[child] = share;
                            child.Measure(new Size(share, availableSize.Height));
                        }
                    }
                }
            }

            var totalW = gapTotal;
            var maxH = 0.0;
            foreach (var child in visible)
            {
                totalW += Math.Min(child.DesiredSize.Width, _shrunkWidths.TryGetValue(child, out var cap) ? cap : double.PositiveInfinity);
                if (child.DesiredSize.Height > maxH) maxH = child.DesiredSize.Height;
            }

            if (!double.IsInfinity(availableSize.Width) && !hasGrow && visible.Count > 1 && totalW > availableSize.Width + 0.5)
            {
                _wrapped = true;
                var lineW = 0.0;
                var lineH = 0.0;
                var totalH = 0.0;
                var maxLineW = 0.0;
                foreach (var child in visible)
                {
                    var cw = Math.Min(availableSize.Width, child.DesiredSize.Width);
                    var ch = child.DesiredSize.Height;
                    if (lineW > 0 && lineW + spacing + cw > availableSize.Width + 0.5)
                    {
                        totalH += lineH + spacing;
                        maxLineW = Math.Max(maxLineW, lineW);
                        lineW = cw;
                        lineH = ch;
                    }
                    else
                    {
                        lineW = lineW > 0 ? lineW + spacing + cw : cw;
                        lineH = Math.Max(lineH, ch);
                    }
                }
                totalH += lineH;
                maxLineW = Math.Max(maxLineW, lineW);
                return new Size(Math.Min(availableSize.Width, maxLineW), totalH);
            }

            _wrapped = false;
            var finalW = !double.IsInfinity(availableSize.Width) && hasGrow
                ? Math.Max(Math.Min(availableSize.Width, totalW), availableSize.Width)
                : double.IsInfinity(availableSize.Width) ? totalW : Math.Min(availableSize.Width, totalW);
            return new Size(finalW, maxH);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var visible = new List<Control>();
            foreach (var child in Children)
            {
                if (child.IsVisible) visible.Add(child);
            }
            if (visible.Count == 0) return finalSize;

            var spacing = Math.Max(0, Spacing);
            var gapTotal = visible.Count > 1 ? spacing * (visible.Count - 1) : 0;
            var totalGrow = 0.0;
            var usedW = gapTotal;

            foreach (var child in visible)
            {
                var g = Math.Max(0, Flex.GetGrow(child));
                totalGrow += g;
                var w = _shrunkWidths.TryGetValue(child, out var cap) ? Math.Min(child.DesiredSize.Width, cap) : child.DesiredSize.Width;
                usedW += w;
            }

            if (_wrapped && totalGrow <= 0 && visible.Count > 1)
            {
                var curY = 0.0;
                var line = new List<(Control Child, double W, double H)>();
                var lineW = 0.0;
                var lineH = 0.0;

                void FlushLine()
                {
                    if (line.Count == 0) return;
                    var lx = Justify switch
                    {
                        "center" => Math.Max(0, (finalSize.Width - lineW) / 2),
                        "end" => Math.Max(0, finalSize.Width - lineW),
                        _ => 0.0
                    };
                    foreach (var (c, cw, ch) in line)
                    {
                        var cy = Align switch
                        {
                            VerticalAlignment.Top => curY,
                            VerticalAlignment.Bottom => curY + (lineH - ch),
                            VerticalAlignment.Stretch => curY,
                            _ => curY + (lineH - ch) / 2
                        };
                        c.Arrange(new Rect(lx, cy, cw, Align == VerticalAlignment.Stretch ? lineH : ch));
                        lx += cw + spacing;
                    }
                    curY += lineH + spacing;
                    line.Clear();
                    lineW = 0;
                    lineH = 0;
                }

                foreach (var child in visible)
                {
                    var cw = Math.Min(finalSize.Width, child.DesiredSize.Width);
                    var ch = child.DesiredSize.Height;
                    if (line.Count > 0 && lineW + spacing + cw > finalSize.Width + 0.5)
                        FlushLine();
                    line.Add((child, cw, ch));
                    lineW = line.Count > 1 ? lineW + spacing + cw : cw;
                    lineH = Math.Max(lineH, ch);
                }
                FlushLine();
                return finalSize;
            }

            var free = Math.Max(0, finalSize.Width - usedW);
            var x = 0.0;
            var betweenGap = spacing;

            if (totalGrow <= 0)
            {
                switch (Justify)
                {
                    case "center":
                        x = free / 2;
                        break;
                    case "end":
                        x = free;
                        break;
                    case "between" when visible.Count > 1:
                        betweenGap = spacing + free / (visible.Count - 1);
                        break;
                    case "around":
                        var padAround = free / visible.Count;
                        x = padAround / 2;
                        betweenGap = spacing + padAround;
                        break;
                    case "evenly":
                        var padEven = free / (visible.Count + 1);
                        x = padEven;
                        betweenGap = spacing + padEven;
                        break;
                }
            }

            for (var i = 0; i < visible.Count; i++)
            {
                var child = visible[i];
                var baseW = _shrunkWidths.TryGetValue(child, out var cap) ? Math.Min(child.DesiredSize.Width, cap) : child.DesiredSize.Width;
                var grow = Math.Max(0, Flex.GetGrow(child));
                var cw = baseW + (totalGrow > 0 ? free * (grow / totalGrow) : 0);

                double y, ch;
                if (Align == VerticalAlignment.Stretch)
                {
                    y = 0;
                    ch = finalSize.Height;
                }
                else
                {
                    ch = Math.Min(finalSize.Height, child.DesiredSize.Height);
                    y = Align switch
                    {
                        VerticalAlignment.Top => 0,
                        VerticalAlignment.Bottom => finalSize.Height - ch,
                        _ => (finalSize.Height - ch) / 2
                    };
                }

                child.Arrange(new Rect(x, y, cw, ch));
                x += cw + betweenGap;
            }

            return finalSize;
        }
    }

    internal static bool TryPatchHorizontalContainer(
        Panel existingPanel,
        OpenUIValue? rawChildren,
        double gap,
        VerticalAlignment align,
        string justify,
        bool wrap,
        OpenUIRenderContext ctx)
    {
        if (wrap)
        {
            if (existingPanel is not FlexPanel fp) return false;
            ConfigureFlexRow(fp, gap, align, justify, wrap: true);
            ctx.ReconcilePanel(fp, rawChildren);
            return true;
        }

        if (existingPanel is not OpenUIRowPanel row) return false;
        ConfigureRowPanel(row, gap, align, justify);
        ctx.ReconcilePanel(row, rawChildren);
        return true;
    }

    private static void ConfigureRowPanel(OpenUIRowPanel panel, double gap, VerticalAlignment align, string justify)
    {
        panel.Spacing = Math.Max(0, gap);
        panel.Align = align;
        panel.Justify = justify;
        panel.InvalidateMeasure();
    }

    private static void ConfigureFlexRow(FlexPanel panel, double gap, VerticalAlignment align, string justify, bool wrap)
    {
        panel.Direction = FlexDirection.Row;
        panel.Wrap = wrap ? FlexWrap.Wrap : FlexWrap.NoWrap;
        panel.JustifyContent = justify switch
        {
            "between" => FlexJustifyContent.SpaceBetween,
            "around" => FlexJustifyContent.SpaceAround,
            "evenly" => FlexJustifyContent.SpaceEvenly,
            "center" => FlexJustifyContent.Center,
            "end" => FlexJustifyContent.FlexEnd,
            _ => FlexJustifyContent.FlexStart
        };
        panel.AlignItems = align switch
        {
            VerticalAlignment.Top => FlexAlignItems.FlexStart,
            VerticalAlignment.Bottom => FlexAlignItems.FlexEnd,
            VerticalAlignment.Stretch => FlexAlignItems.Stretch,
            _ => FlexAlignItems.Center
        };
        panel.AlignContent = FlexAlignContent.FlexStart;
        panel.ColumnSpacing = Math.Max(0, gap);
        panel.RowSpacing = Math.Max(0, gap);
    }

    private static void ConfigureGridDefinitions(Grid grid, int cols, int itemCount)
    {
        var desiredRows = Math.Max(1, (int)Math.Ceiling(Math.Max(1, itemCount) / (double)cols));
        if (grid.ColumnDefinitions.Count != cols)
        {
            grid.ColumnDefinitions.Clear();
            for (var c = 0; c < cols; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }
        if (grid.RowDefinitions.Count != desiredRows)
        {
            grid.RowDefinitions.Clear();
            for (var r = 0; r < desiredRows; r++)
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }
    }

    internal static Control RenderStringOrNodes(OpenUIValue value, OpenUIRenderContext ctx, bool isSubtle)
    {
        if (value is OpenUIArray or OpenUINode)
        {
            var children = ctx.RenderChildren(value).ToList();
            if (children.Count == 1) return children[0];
            var stack = new StackPanel { Spacing = 6 };
            foreach (var c in children) stack.Children.Add(c);
            return stack;
        }
        return new TextBlock
        {
            Text = value.ToDisplayString(),
            FontSize = isSubtle ? 12.5 : 14,
            Foreground = OpenUITheme.Brush(isSubtle ? ctx.Theme.TextSecondary : ctx.Theme.TextPrimary),
            TextWrapping = TextWrapping.Wrap
        };
    }

    internal static double SpacePx(OpenUIValue value, double fallbackPx) =>
        value is OpenUINull ? fallbackPx : Math.Max(0, value.ToNumber() * 4.0);

    internal static HorizontalAlignment ResolveHorizontalAlignment(string? value, HorizontalAlignment fallback) =>
        (value ?? string.Empty).ToLowerInvariant() switch
        {
            "start" or "left" => HorizontalAlignment.Left,
            "center" => HorizontalAlignment.Center,
            "end" or "right" => HorizontalAlignment.Right,
            "stretch" => HorizontalAlignment.Stretch,
            _ => fallback
        };

    internal static VerticalAlignment ResolveVerticalAlignment(string? value, VerticalAlignment fallback) =>
        (value ?? string.Empty).ToLowerInvariant() switch
        {
            "start" or "top" => VerticalAlignment.Top,
            "center" => VerticalAlignment.Center,
            "end" or "bottom" => VerticalAlignment.Bottom,
            "stretch" => VerticalAlignment.Stretch,
            _ => fallback
        };

    internal static void ApplyLength(OpenUIValue value, Action<double> setPixels, Action<bool> setFull)
    {
        switch (value)
        {
            case OpenUINumber n when n.Value > 0:
                setPixels(n.Value);
                break;
            case OpenUIString s:
                var raw = s.Value.Trim().ToLowerInvariant();
                if (raw is "100%" or "full")
                    setFull(true);
                else if (double.TryParse(raw.TrimEnd('p', 'x'), NumberStyles.Float, CultureInfo.InvariantCulture, out var px) && px > 0)
                    setPixels(px);
                break;
        }
    }

    internal static void OpenSafeUrl(string? url, Control? anchor = null)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return;

        var launcher = anchor is not null ? TopLevel.GetTopLevel(anchor)?.Launcher : null;
        if (launcher is not null)
        {
            _ = launcher.LaunchUriAsync(uri);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Ignore OS shell launch failure
        }
    }

    internal static string LookupIconGlyph(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "•";
        return name.Trim().ToLowerInvariant() switch
        {
            "check" or "check-circle" or "check-circle-2" => "✓",
            "x" or "close" or "x-circle" => "✕",
            "plus" or "add" => "+",
            "minus" => "−",
            "search" => "⌕",
            "star" => "★",
            "heart" => "♥",
            "info" => "ℹ",
            "alert-triangle" or "warning" => "⚠",
            "alert-circle" or "error" => "ⓘ",
            "bell" => "🔔",
            "calendar" => "📅",
            "clock" or "timer" => "⏱",
            "play" => "▶",
            "pause" => "⏸",
            "refresh" or "refresh-cw" or "rotate-ccw" => "↻",
            "arrow-right" or "chevron-right" => "→",
            "arrow-left" or "chevron-left" => "←",
            "arrow-up" or "trending-up" => "↗",
            "arrow-down" or "trending-down" => "↘",
            "external-link" => "↗",
            "link" => "🔗",
            "copy" => "⧉",
            "trash" or "trash-2" => "🗑",
            "edit" or "pencil" => "✎",
            "settings" or "sliders" => "⚙",
            "user" or "users" => "👤",
            "mail" => "✉",
            "home" => "⌂",
            "sparkles" or "zap" => "✦",
            "sun" => "☀",
            "moon" => "☾",
            "cloud" => "☁",
            "flame" => "🔥",
            "lock" => "🔒",
            "unlock" => "🔓",
            "download" => "⬇",
            "upload" => "⬆",
            "bookmark" => "🔖",
            "filter" => "⧩",
            "send" => "➤",
            "code" => "</>",
            "database" => "⛁",
            "chart" or "bar-chart" or "bar-chart-2" => "📊",
            _ => name.Length <= 2 ? name : "◆"
        };
    }

    [GeneratedRegex(@"(\*\*[^*]+\*\*|`[^`]+`|\*[^*]+\*)")]
    private static partial Regex InlineMarkdownRegex();

    private static Control RenderMarkdownBlocks(string markdown, OpenUITheme t)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 6 };
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var inCode = false;
        var codeBuf = new List<string>();

        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                if (!inCode)
                {
                    inCode = true;
                    codeBuf.Clear();
                }
                else
                {
                    inCode = false;
                    stack.Children.Add(new Border
                    {
                        Background = OpenUITheme.Brush(t.SurfaceSunk),
                        BorderBrush = OpenUITheme.Brush(t.BorderDefault),
                        BorderThickness = new Thickness(1),
                        CornerRadius = t.RadiusSm,
                        Padding = new Thickness(10, 8),
                        Child = new TextBlock
                        {
                            Text = string.Join('\n', codeBuf),
                            FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
                            FontSize = 12,
                            Foreground = OpenUITheme.Brush(t.TextPrimary),
                            TextWrapping = TextWrapping.Wrap
                        }
                    });
                }
                continue;
            }

            if (inCode)
            {
                codeBuf.Add(line);
                continue;
            }

            var trimmed = line.Trim();
            if (trimmed.Length == 0) continue;

            if (trimmed.StartsWith("### ", StringComparison.Ordinal))
            {
                stack.Children.Add(MakeInlineTextBlock(trimmed[4..], 16, FontWeight.SemiBold, t));
            }
            else if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                stack.Children.Add(MakeInlineTextBlock(trimmed[3..], 19, FontWeight.SemiBold, t));
            }
            else if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                stack.Children.Add(MakeInlineTextBlock(trimmed[2..], 22, FontWeight.SemiBold, t));
            }
            else if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
                row.Children.Add(new TextBlock
                {
                    Text = "•",
                    FontSize = 14,
                    Foreground = OpenUITheme.Brush(t.TextSecondary),
                    Margin = new Thickness(4, 0, 8, 0)
                });
                var body = MakeInlineTextBlock(trimmed[2..], 14, FontWeight.Normal, t);
                Grid.SetColumn(body, 1);
                row.Children.Add(body);
                stack.Children.Add(row);
            }
            else if (trimmed.StartsWith("> ", StringComparison.Ordinal))
            {
                stack.Children.Add(new Border
                {
                    BorderBrush = OpenUITheme.Brush(t.TextPrimary),
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Padding = new Thickness(10, 4),
                    Child = MakeInlineTextBlock(trimmed[2..], 14, FontWeight.Normal, t)
                });
            }
            else
            {
                stack.Children.Add(MakeInlineTextBlock(trimmed, 14, FontWeight.Normal, t));
            }
        }

        return stack;
    }

    private static TextBlock MakeInlineTextBlock(string text, double fontSize, FontWeight baseWeight, OpenUITheme t)
    {
        var tb = new TextBlock
        {
            FontSize = fontSize,
            FontWeight = baseWeight,
            Foreground = OpenUITheme.Brush(t.TextPrimary),
            TextWrapping = TextWrapping.Wrap
        };
        var inlines = tb.Inlines ??= new InlineCollection();
        var pos = 0;
        foreach (Match m in InlineMarkdownRegex().Matches(text))
        {
            if (m.Index > pos)
                inlines.Add(new Run(text[pos..m.Index]));
            var tok = m.Value;
            if (tok.StartsWith("**", StringComparison.Ordinal) && tok.Length > 4)
            {
                inlines.Add(new Run(tok[2..^2]) { FontWeight = FontWeight.SemiBold });
            }
            else if (tok.StartsWith('`') && tok.Length > 2)
            {
                var codeChip = new Border
                {
                    Background = OpenUITheme.Brush(t.SurfaceSunk),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(5, 1),
                    Margin = new Thickness(1, 0),
                    Child = new TextBlock
                    {
                        Text = tok[1..^1],
                        FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
                        FontSize = Math.Round(fontSize * 0.88, 1),
                        Foreground = OpenUITheme.Brush(t.TextPrimary),
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                inlines.Add(new InlineUIContainer(codeChip) { BaselineAlignment = BaselineAlignment.Center });
            }
            else if (tok.StartsWith('*') && tok.Length > 2)
            {
                inlines.Add(new Run(tok[1..^1]) { FontStyle = FontStyle.Italic });
            }
            else
            {
                inlines.Add(new Run(tok));
            }
            pos = m.Index + m.Length;
        }
        if (pos < text.Length)
            inlines.Add(new Run(text[pos..]));
        return tb;
    }

    private static string PrettyFormatTex(string tex) => tex
        .Replace(@"\times", "×")
        .Replace(@"\cdot", "·")
        .Replace(@"\pm", "±")
        .Replace(@"\leq", "≤")
        .Replace(@"\geq", "≥")
        .Replace(@"\neq", "≠")
        .Replace(@"\approx", "≈")
        .Replace(@"\infty", "∞")
        .Replace(@"\pi", "π")
        .Replace(@"\alpha", "α")
        .Replace(@"\beta", "β")
        .Replace(@"\gamma", "γ")
        .Replace(@"\theta", "θ")
        .Replace(@"\lambda", "λ")
        .Replace(@"\sigma", "σ")
        .Replace(@"\Sigma", "Σ")
        .Replace(@"\Delta", "Δ")
        .Replace(@"\sum", "∑")
        .Replace(@"\int", "∫")
        .Replace(@"\sqrt", "√")
        .Replace(@"\to", "→")
        .Replace(@"\rightarrow", "→");
}
