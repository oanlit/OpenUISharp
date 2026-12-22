using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Built-in native Avalonia component library styled with OpenUI's official light/dark
/// neutral surface tokens, translucent borders, subtle shadows, and Intelligent UI accents.
/// </summary>
public static class StandardLibrary
{
    public static AvaloniaOpenUILibrary Create()
    {
        var lib = new AvaloniaOpenUILibrary(id: "openuisharp-avalonia-standard", rootComponent: "Col");

        // ── Layout ──────────────────────────────────────────────────────────
        lib.Register(
            "Col",
            "Vertical layout container stacking child components.",
            [
                new("children", "Component[]", IsRequired: true),
                new("spacing", "number")
            ],
            RenderCol,
            "Layout");

        lib.RegisterAlias(
            "Stack",
            "Col",
            "Alias for Col: vertical layout container.",
            [
                new("children", "Component[]", IsRequired: true),
                new("spacing", "number")
            ],
            "Layout");

        lib.Register(
            "Row",
            "Horizontal layout container placing children side by side.",
            [
                new("children", "Component[]", IsRequired: true),
                new("spacing", "number")
            ],
            RenderRow,
            "Layout");

        lib.Register(
            "Grid",
            "Multi-column equal-width responsive grid.",
            [
                new("children", "Component[]", IsRequired: true),
                new("columns", "number")
            ],
            RenderGrid,
            "Layout");

        lib.Register(
            "Card",
            "Elevated surface card grouping related components.",
            [
                new("children", "Component[]", IsRequired: true),
                new("title", "string")
            ],
            RenderCard,
            "Layout");

        lib.Register(
            "Divider",
            "Horizontal separator line.",
            [],
            (_, ctx) => new Border
            {
                Height = 1,
                Margin = new Thickness(0, 6),
                Background = OpenUITheme.Brush(ctx.Theme.BorderDefault)
            },
            "Layout");

        // ── Typography & Display ────────────────────────────────────────────
        lib.Register(
            "Header",
            "Section header with title and optional subtitle.",
            [
                new("title", "string", IsRequired: true),
                new("subtitle", "string")
            ],
            RenderHeader,
            "Display");

        lib.Register(
            "Title",
            "Heading text block.",
            [
                new("text", "string", IsRequired: true),
                new("size", "string", EnumValues: ["sm", "md", "lg"])
            ],
            RenderTitle,
            "Display");

        lib.Register(
            "Text",
            "Body text paragraph.",
            [
                new("text", "string", IsRequired: true),
                new("tone", "string", EnumValues: ["default", "muted", "accent", "success", "danger"])
            ],
            RenderText,
            "Display");

        lib.RegisterAlias(
            "TextContent",
            "Text",
            "Alias for Text body paragraph.",
            [
                new("text", "string", IsRequired: true),
                new("tone", "string", EnumValues: ["default", "muted", "accent", "success", "danger"])
            ],
            "Display");

        lib.Register(
            "Badge",
            "Compact pill tag for status or categories.",
            [
                new("label", "string", IsRequired: true),
                new("tone", "string", EnumValues: ["neutral", "info", "success", "warning", "danger", "purple"])
            ],
            RenderBadge,
            "Display");

        lib.Register(
            "Metric",
            "KPI metric tile showing label, prominent value, and optional delta/subtitle.",
            [
                new("label", "string", IsRequired: true),
                new("value", "string | number", IsRequired: true),
                new("subtitle", "string")
            ],
            RenderMetric,
            "Display");

        lib.Register(
            "Alert",
            "Callout banner for notices, warnings, or success feedback.",
            [
                new("title", "string", IsRequired: true),
                new("description", "string"),
                new("tone", "string", EnumValues: ["info", "success", "warning", "danger"])
            ],
            RenderAlert,
            "Display");

        lib.Register(
            "Progress",
            "Horizontal progress bar with optional label.",
            [
                new("value", "number", IsRequired: true),
                new("max", "number"),
                new("label", "string")
            ],
            RenderProgress,
            "Display");

        // ── Data Visualization ──────────────────────────────────────────────
        lib.Register(
            "Table",
            "Structured data table with column headers and row cells.",
            [
                new("headers", "string[]", IsRequired: true),
                new("rows", "any[][]", IsRequired: true),
                new("caption", "string")
            ],
            RenderTable,
            "Data");

        lib.Register(
            "Series",
            "Named numeric data series used inside BarChart.",
            [
                new("name", "string", IsRequired: true),
                new("values", "number[]", IsRequired: true)
            ],
            (_, _) => null,
            "Data");

        lib.Register(
            "BarChart",
            "Vertical grouped bar chart comparing numeric series across categories.",
            [
                new("labels", "string[]", IsRequired: true),
                new("series", "Series[]", IsRequired: true),
                new("title", "string")
            ],
            RenderBarChart,
            "Data");

        // ── Interactive & Form Controls ─────────────────────────────────────
        lib.Register(
            "Button",
            "Clickable button triggering an ActionPlan (`@Set`, `@Reset`, `@ToAssistant`, `@OpenUrl`, `Action([...])`).",
            [
                new("label", "string", IsRequired: true),
                new("action", "ActionExpression", IsAction: true),
                new("variant", "string", EnumValues: ["primary", "secondary", "outline"])
            ],
            RenderButton,
            "Interactive");

        lib.Register(
            "Input",
            "Text input with optional two-way `$var` binding and validation rules.",
            [
                new("name", "string", IsRequired: true),
                new("placeholder", "string"),
                new("type", "string", EnumValues: ["text", "email", "number", "url"]),
                new("rules", "object"),
                new("value", "string", IsBindable: true)
            ],
            RenderInput,
            "Interactive");

        lib.Register(
            "Slider",
            "Numeric range slider bound to a `$variable`.",
            [
                new("value", "number", IsRequired: true, IsBindable: true),
                new("min", "number"),
                new("max", "number"),
                new("label", "string"),
                new("step", "number")
            ],
            RenderSlider,
            "Interactive");

        lib.Register(
            "CheckBox",
            "Boolean checkbox bound to a `$variable`.",
            [
                new("checked", "boolean", IsRequired: true, IsBindable: true),
                new("label", "string", IsRequired: true)
            ],
            RenderCheckBox,
            "Interactive");

        lib.Register(
            "Select",
            "Dropdown selector bound to a `$variable`.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "string[]", IsRequired: true),
                new("label", "string")
            ],
            RenderSelect,
            "Interactive");

        lib.Register(
            "SegmentedControl",
            "Horizontal pill selector bound to a `$variable`.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "string[]", IsRequired: true),
                new("label", "string")
            ],
            RenderSegmentedControl,
            "Interactive");

        lib.Register(
            "Form",
            "Form container grouping named inputs with validation before submit.",
            [
                new("name", "string", IsRequired: true),
                new("children", "Component[]", IsRequired: true),
                new("footer", "Component[]")
            ],
            RenderForm,
            "Forms");

        lib.Register(
            "FormControl",
            "Labeled wrapper around an input control.",
            [
                new("label", "string", IsRequired: true),
                new("control", "Component", IsRequired: true),
                new("hint", "string")
            ],
            RenderFormControl,
            "Forms");

        return lib;
    }

    private static Control RenderCol(OpenUINode el, OpenUIRenderContext ctx)
    {
        var spacing = el.GetPropOrPositional("spacing", 1) is OpenUINumber n ? n.Value : 14d;
        var panel = new StackPanel { Orientation = Orientation.Vertical, Spacing = spacing };
        foreach (var child in ctx.RenderChildren(el.GetPropOrPositional("children", 0)))
            panel.Children.Add(child);
        return panel;
    }

    private static Control RenderRow(OpenUINode el, OpenUIRenderContext ctx)
    {
        var spacing = el.GetPropOrPositional("spacing", 1) is OpenUINumber n ? n.Value : 10d;
        var panel = new WrapPanel { Orientation = Orientation.Horizontal };
        var children = ctx.RenderChildren(el.GetPropOrPositional("children", 0)).ToList();
        for (var i = 0; i < children.Count; i++)
        {
            var c = children[i];
            if (i < children.Count - 1)
                c.Margin = new Thickness(c.Margin.Left, c.Margin.Top, c.Margin.Right + spacing, c.Margin.Bottom + 4);
            else
                c.Margin = new Thickness(c.Margin.Left, c.Margin.Top, c.Margin.Right, c.Margin.Bottom + 4);
            panel.Children.Add(c);
        }
        return panel;
    }

    private static Control RenderGrid(OpenUINode el, OpenUIRenderContext ctx)
    {
        var cols = el.GetPropOrPositional("columns", 1) is OpenUINumber n ? Math.Clamp((int)n.Value, 1, 6) : 2;
        var children = ctx.RenderChildren(el.GetPropOrPositional("children", 0)).ToList();
        var rows = Math.Max(1, (int)Math.Ceiling(children.Count / (double)cols));

        var grid = new Grid { ColumnSpacing = 12, RowSpacing = 12 };
        for (var c = 0; c < cols; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        for (var r = 0; r < rows; r++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var i = 0; i < children.Count; i++)
        {
            Grid.SetRow(children[i], i / cols);
            Grid.SetColumn(children[i], i % cols);
            grid.Children.Add(children[i]);
        }
        return grid;
    }

    private static Control RenderCard(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var stack = new StackPanel { Spacing = 12 };
        var title = el.GetPropOrPositional("title", 1).ToDisplayString();
        if (!string.IsNullOrWhiteSpace(title))
        {
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 15,
                FontWeight = FontWeight.SemiBold,
                Foreground = OpenUITheme.Brush(t.TextPrimary)
            });
        }
        foreach (var child in ctx.RenderChildren(el.GetPropOrPositional("children", 0)))
            stack.Children.Add(child);

        return new Border
        {
            CornerRadius = t.RadiusXl,
            Padding = new Thickness(18, 16),
            BorderThickness = new Thickness(1),
            BorderBrush = OpenUITheme.Brush(t.BorderDefault),
            Background = OpenUITheme.Brush(t.Surface),
            BoxShadow = t.CardShadow,
            Child = stack
        };
    }

    private static Control RenderHeader(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(new TextBlock
        {
            Text = el.GetPropOrPositional("title", 0).ToDisplayString(),
            FontSize = 21,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(t.TextPrimary),
            TextWrapping = TextWrapping.Wrap
        });
        var sub = el.GetPropOrPositional("subtitle", 1).ToDisplayString();
        if (!string.IsNullOrWhiteSpace(sub))
        {
            panel.Children.Add(new TextBlock
            {
                Text = sub,
                FontSize = 13.5,
                Foreground = OpenUITheme.Brush(t.TextSecondary),
                TextWrapping = TextWrapping.Wrap
            });
        }
        return panel;
    }

    private static Control RenderTitle(OpenUINode el, OpenUIRenderContext ctx)
    {
        var size = el.GetPropOrPositional("size", 1).ToDisplayString().ToLowerInvariant() switch
        {
            "sm" => 14d,
            "lg" => 22d,
            _ => 17d
        };
        return new TextBlock
        {
            Text = el.GetPropOrPositional("text", 0).ToDisplayString(),
            FontSize = size,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(ctx.Theme.TextPrimary),
            TextWrapping = TextWrapping.Wrap
        };
    }

    private static Control RenderText(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var tone = el.GetPropOrPositional("tone", 1).ToDisplayString().ToLowerInvariant();
        var color = tone switch
        {
            "muted" => t.TextSecondary,
            "accent" => t.Accent,
            "success" => t.SuccessFg,
            "danger" => t.DangerFg,
            _ => t.TextPrimary
        };

        return new TextBlock
        {
            Text = el.GetPropOrPositional("text", 0).ToDisplayString(),
            FontSize = 13.5,
            Foreground = OpenUITheme.Brush(color),
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 20
        };
    }

    private static Control RenderBadge(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var tone = el.GetPropOrPositional("tone", 1).ToDisplayString().ToLowerInvariant();
        var (bg, fg) = tone switch
        {
            "info" => (t.InfoBg, t.InfoFg),
            "success" => (t.SuccessBg, t.SuccessFg),
            "warning" => (t.WarningBg, t.WarningFg),
            "danger" => (t.DangerBg, t.DangerFg),
            "purple" => (t.PurpleBg, t.PurpleFg),
            _ => (t.SurfaceSunk, t.TextPrimary)
        };

        return new Border
        {
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(10, 3.5),
            Background = OpenUITheme.Brush(bg),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock
            {
                Text = el.GetPropOrPositional("label", 0).ToDisplayString(),
                FontSize = 11.5,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(fg)
            }
        };
    }

    private static Control RenderMetric(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(new TextBlock
        {
            Text = el.GetPropOrPositional("label", 0).ToDisplayString(),
            FontSize = 12,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(t.TextSecondary)
        });
        stack.Children.Add(new TextBlock
        {
            Text = el.GetPropOrPositional("value", 1).ToDisplayString(),
            FontSize = 24,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(t.TextPrimary)
        });
        var sub = el.GetPropOrPositional("subtitle", 2).ToDisplayString();
        if (!string.IsNullOrWhiteSpace(sub))
        {
            stack.Children.Add(new TextBlock
            {
                Text = sub,
                FontSize = 11.5,
                Foreground = OpenUITheme.Brush(t.TextSecondary)
            });
        }

        return new Border
        {
            CornerRadius = t.RadiusLg,
            Padding = new Thickness(15, 13),
            BorderThickness = new Thickness(1),
            BorderBrush = OpenUITheme.Brush(t.BorderDefault),
            Background = OpenUITheme.Brush(t.Surface),
            BoxShadow = t.CardShadow,
            Child = stack
        };
    }

    private static Control RenderAlert(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var tone = el.GetPropOrPositional("tone", 2).ToDisplayString().ToLowerInvariant();
        var (bg, border, fg) = tone switch
        {
            "success" => (t.SuccessBg, t.SuccessBorder, t.SuccessFg),
            "warning" => (t.WarningBg, t.WarningBorder, t.WarningFg),
            "danger" => (t.DangerBg, t.DangerBorder, t.DangerFg),
            _ => (t.InfoBg, t.InfoBorder, t.InfoFg)
        };

        var stack = new StackPanel { Spacing = 3 };
        stack.Children.Add(new TextBlock
        {
            Text = el.GetPropOrPositional("title", 0).ToDisplayString(),
            FontWeight = FontWeight.SemiBold,
            FontSize = 13.5,
            Foreground = OpenUITheme.Brush(fg)
        });
        var desc = el.GetPropOrPositional("description", 1).ToDisplayString();
        if (!string.IsNullOrWhiteSpace(desc))
        {
            stack.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Foreground = OpenUITheme.Brush(fg),
                Opacity = 0.92
            });
        }

        return new Border
        {
            CornerRadius = t.RadiusLg,
            Padding = new Thickness(14, 11),
            BorderThickness = new Thickness(1),
            BorderBrush = OpenUITheme.Brush(border),
            Background = OpenUITheme.Brush(bg),
            Child = stack
        };
    }

    private static Control RenderProgress(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var val = el.GetPropOrPositional("value", 0).ToNumber();
        var max = el.GetPropOrPositional("max", 1) is OpenUINumber m && m.Value > 0 ? m.Value : 100d;
        var label = el.GetPropOrPositional("label", 2).ToDisplayString();

        var stack = new StackPanel { Spacing = 5 };
        if (!string.IsNullOrWhiteSpace(label))
        {
            var header = new DockPanel();
            var pct = $"{Math.Clamp(val / max * 100d, 0, 100):0}%";
            var pctText = new TextBlock
            {
                Text = pct,
                FontSize = 12,
                Foreground = OpenUITheme.Brush(t.TextSecondary)
            };
            DockPanel.SetDock(pctText, Dock.Right);
            header.Children.Add(pctText);
            header.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(t.TextPrimary)
            });
            stack.Children.Add(header);
        }

        stack.Children.Add(new ProgressBar
        {
            Minimum = 0,
            Maximum = max,
            Value = Math.Clamp(val, 0, max),
            Height = 7,
            CornerRadius = new CornerRadius(999),
            Foreground = OpenUITheme.Brush(t.Accent),
            Background = OpenUITheme.Brush(t.SurfaceSunkDeep)
        });
        return stack;
    }

    private static Control RenderTable(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var headers = el.GetPropOrPositional("headers", 0) is OpenUIArray hArr
            ? hArr.Items.Select(x => x.ToDisplayString()).ToList()
            : [];
        var rows = el.GetPropOrPositional("rows", 1) is OpenUIArray rArr
            ? rArr.Items.Select(r => r is OpenUIArray cArr ? cArr.Items : (IReadOnlyList<OpenUIValue>)[r]).ToList()
            : [];
        var caption = el.GetPropOrPositional("caption", 2).ToDisplayString();

        var colCount = Math.Max(headers.Count, rows.Select(r => r.Count).DefaultIfEmpty(0).Max());
        if (colCount == 0)
        {
            return new TextBlock
            {
                Text = "Empty table",
                FontSize = 12,
                Foreground = OpenUITheme.Brush(t.TextSecondary)
            };
        }

        var grid = new Grid();
        for (var c = 0; c < colCount; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));

        var borderBrush = OpenUITheme.Brush(t.BorderDefault);
        var headerBg = OpenUITheme.Brush(t.SurfaceSunk);

        var rowIndex = 0;
        if (headers.Count > 0)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < colCount; c++)
            {
                var cell = new Border
                {
                    Background = headerBg,
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(12, 9),
                    Child = new TextBlock
                    {
                        Text = c < headers.Count ? headers[c] : string.Empty,
                        FontWeight = FontWeight.Medium,
                        FontSize = 12,
                        Foreground = OpenUITheme.Brush(t.TextSecondary)
                    }
                };
                Grid.SetRow(cell, rowIndex);
                Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
            rowIndex++;
        }

        for (var r = 0; r < rows.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var rowCells = rows[r];
            for (var c = 0; c < colCount; c++)
            {
                var val = c < rowCells.Count ? rowCells[c] : OpenUIValue.Null;
                Control content = val is OpenUINode elem
                    ? (ctx.RenderChild(elem) ?? new TextBlock { Text = string.Empty })
                    : new TextBlock
                    {
                        Text = val.ToDisplayString(),
                        FontSize = 13,
                        Foreground = OpenUITheme.Brush(t.TextPrimary),
                        TextWrapping = TextWrapping.Wrap
                    };

                var cell = new Border
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0, r < rows.Count - 1 ? 1 : 0),
                    Padding = new Thickness(12, 10),
                    Child = content
                };
                Grid.SetRow(cell, rowIndex);
                Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
            rowIndex++;
        }

        var container = new StackPanel { Spacing = 6 };
        if (!string.IsNullOrWhiteSpace(caption))
        {
            container.Children.Add(new TextBlock
            {
                Text = caption,
                FontSize = 12,
                Foreground = OpenUITheme.Brush(t.TextSecondary)
            });
        }

        container.Children.Add(new Border
        {
            CornerRadius = t.RadiusXl,
            BorderThickness = new Thickness(1),
            BorderBrush = borderBrush,
            Background = OpenUITheme.Brush(t.Surface),
            BoxShadow = t.CardShadow,
            ClipToBounds = true,
            Child = grid
        });
        return container;
    }

    private static Control RenderBarChart(OpenUINode el, OpenUIRenderContext ctx)
    {
        var labels = el.GetPropOrPositional("labels", 0) is OpenUIArray lArr
            ? lArr.Items.Select(x => x.ToDisplayString()).ToList()
            : [];
        var seriesList = new List<BarChartSeriesData>();
        if (el.GetPropOrPositional("series", 1) is OpenUIArray sArr)
        {
            foreach (var item in sArr.Items)
            {
                if (item is OpenUINode sEl && sEl.TypeName == "Series")
                {
                    var name = sEl.GetPropOrPositional("name", 0).ToDisplayString();
                    var vals = sEl.GetPropOrPositional("values", 1) is OpenUIArray vArr
                        ? vArr.Items.Select(v => v.ToNumber()).ToList()
                        : [];
                    seriesList.Add(new BarChartSeriesData(name, vals));
                }
                else if (item is OpenUIObject sObj)
                {
                    var name = sObj.Get("name").ToDisplayString();
                    var vals = sObj.Get("values") is OpenUIArray vArr
                        ? vArr.Items.Select(v => v.ToNumber()).ToList()
                        : [];
                    seriesList.Add(new BarChartSeriesData(name, vals));
                }
            }
        }
        var title = el.GetPropOrPositional("title", 2).ToDisplayString();
        return new SimpleBarChart(labels, seriesList, ctx.Theme, string.IsNullOrWhiteSpace(title) ? null : title);
    }

    private static Control RenderButton(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var label = el.GetPropOrPositional("label", 0).ToDisplayString();
        var actionPlan = el.GetPropOrPositional("action", 1) as OpenUIActionPlan;
        var variant = el.GetPropOrPositional("variant", 2).ToDisplayString().ToLowerInvariant();

        var btn = new Button
        {
            Content = label,
            Padding = new Thickness(15, 8),
            CornerRadius = t.RadiusMd,
            FontWeight = FontWeight.Medium,
            FontSize = 13,
            IsEnabled = !ctx.IsStreaming
        };

        if (variant == "primary")
        {
            // OpenUI iconic charcoal primary CTA in light mode, crisp off-white in dark mode
            btn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
            btn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);
            btn.BorderThickness = new Thickness(0);
        }
        else if (variant == "outline")
        {
            btn.Background = OpenUITheme.Brush(t.Surface);
            btn.Foreground = OpenUITheme.Brush(t.TextPrimary);
            btn.BorderThickness = new Thickness(1);
            btn.BorderBrush = OpenUITheme.Brush(t.BorderInteractive);
        }
        else
        {
            btn.Background = OpenUITheme.Brush(t.SurfaceSunk);
            btn.Foreground = OpenUITheme.Brush(t.TextPrimary);
            btn.BorderThickness = new Thickness(0);
        }

        btn.Click += (_, _) => _ = ctx.TriggerActionAsync(actionPlan, defaultMessage: label);
        return btn;
    }

    private static Control RenderInput(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var name = el.GetPropOrPositional("name", 0).ToDisplayString();
        var placeholder = el.GetPropOrPositional("placeholder", 1).ToDisplayString();
        var rules = el.GetPropOrPositional("rules", 3) as OpenUIObject;
        var valueArg = el.GetPropOrPositional("value", 4);

        var binding = valueArg as OpenUIBinding;
        var stateKey = binding?.StateName ?? $"__field_{ctx.CurrentForm?.FormName ?? "page"}_{name}";
        var initialText = binding is not null
            ? binding.CurrentValue.ToDisplayString()
            : ctx.Engine.State.Get(stateKey) is OpenUINull
                ? valueArg.ToDisplayString()
                : ctx.Engine.State.Get(stateKey).ToDisplayString();

        var tb = new TextBox
        {
            PlaceholderText = placeholder,
            Text = initialText,
            CornerRadius = t.RadiusMd,
            BorderBrush = OpenUITheme.Brush(t.BorderInteractive),
            Background = OpenUITheme.Brush(t.Surface),
            Foreground = OpenUITheme.Brush(t.TextPrimary),
            IsEnabled = !ctx.IsStreaming,
            Tag = $"openui-input:{stateKey}"
        };

        var errorLabel = new TextBlock
        {
            FontSize = 11.5,
            Foreground = OpenUITheme.Brush(t.DangerFg),
            IsVisible = false
        };

        bool ValidateNow()
        {
            var err = OpenUIValidator.Validate(OpenUIValue.FromString(tb.Text ?? string.Empty), rules);
            errorLabel.Text = err ?? string.Empty;
            errorLabel.IsVisible = err is not null;
            return err is null;
        }

        var wrap = new StackPanel { Spacing = 4 };
        wrap.Children.Add(tb);
        wrap.Children.Add(errorLabel);

        ctx.CurrentForm?.RegisterValidator(stateKey, wrap, ValidateNow);
        ctx.SetFormField(name, OpenUIValue.FromString(initialText), "Input");

        tb.TextChanged += (_, _) =>
        {
            var next = OpenUIValue.FromString(tb.Text ?? string.Empty);
            ctx.SetFormField(name, next, "Input");
            if (binding is not null)
                ctx.SetState(binding.StateName, next);
            else
                ctx.Engine.State.DeclareDefault(stateKey, next);

            if (errorLabel.IsVisible) ValidateNow();
        };

        return wrap;
    }

    private static Control RenderSlider(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var valueArg = el.GetPropOrPositional("value", 0);
        var binding = valueArg as OpenUIBinding;
        var min = el.GetPropOrPositional("min", 1) is OpenUINumber minN && double.IsFinite(minN.Value) ? minN.Value : 0d;
        var max = el.GetPropOrPositional("max", 2) is OpenUINumber maxN && double.IsFinite(maxN.Value) ? maxN.Value : Math.Max(100d, min);
        if (max < min) (min, max) = (max, min);
        var label = el.GetPropOrPositional("label", 3).ToDisplayString();
        var step = el.GetPropOrPositional("step", 4) is OpenUINumber stepN && double.IsFinite(stepN.Value) && stepN.Value > 0 ? stepN.Value : 1d;

        var rawVal = valueArg.ToNumber();
        var current = Math.Clamp(double.IsFinite(rawVal) ? rawVal : min, min, max);

        var valueDisplay = new TextBlock
        {
            Text = current.ToString("0.##", CultureInfo.InvariantCulture),
            FontWeight = FontWeight.SemiBold,
            FontSize = 13,
            Foreground = OpenUITheme.Brush(t.TextPrimary)
        };

        var header = new DockPanel();
        DockPanel.SetDock(valueDisplay, Dock.Right);
        header.Children.Add(valueDisplay);
        header.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(label) ? "Value" : label,
            FontSize = 13,
            Foreground = OpenUITheme.Brush(t.TextSecondary)
        });

        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = current,
            TickFrequency = step,
            IsSnapToTickEnabled = true,
            Foreground = OpenUITheme.Brush(t.PrimaryActionBg),
            IsEnabled = !ctx.IsStreaming,
            Tag = binding is not null ? $"openui-slider:{binding.StateName}" : null
        };

        slider.PropertyChanged += (_, args) =>
        {
            if (args.Property != RangeBase.ValueProperty) return;
            var snapped = Math.Clamp(min + Math.Round((slider.Value - min) / step) * step, min, max);
            valueDisplay.Text = snapped.ToString("0.##", CultureInfo.InvariantCulture);
            if (binding is not null)
                ctx.SetState(binding.StateName, OpenUIValue.FromNumber(snapped));
        };

        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(header);
        stack.Children.Add(slider);
        return stack;
    }

    private static Control RenderCheckBox(OpenUINode el, OpenUIRenderContext ctx)
    {
        var checkedArg = el.GetPropOrPositional("checked", 0);
        var binding = checkedArg as OpenUIBinding;
        var label = el.GetPropOrPositional("label", 1).ToDisplayString();

        var cb = new CheckBox
        {
            Content = label,
            IsChecked = checkedArg.ToBool(),
            Foreground = OpenUITheme.Brush(ctx.Theme.TextPrimary),
            IsEnabled = !ctx.IsStreaming,
            Tag = binding is not null ? $"openui-checkbox:{binding.StateName}" : null
        };

        cb.IsCheckedChanged += (_, _) =>
        {
            if (binding is not null)
                ctx.SetState(binding.StateName, OpenUIValue.FromBool(cb.IsChecked == true));
        };
        return cb;
    }

    private static Control RenderSelect(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var valueArg = el.GetPropOrPositional("value", 0);
        var binding = valueArg as OpenUIBinding;
        var options = el.GetPropOrPositional("options", 1) is OpenUIArray arr
            ? arr.Items.Select(x => x.ToDisplayString()).ToList()
            : [];
        var label = el.GetPropOrPositional("label", 2).ToDisplayString();
        var current = valueArg.ToDisplayString();

        var combo = new ComboBox
        {
            ItemsSource = options,
            SelectedItem = options.Contains(current) ? current : options.FirstOrDefault(),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            CornerRadius = t.RadiusMd,
            BorderBrush = OpenUITheme.Brush(t.BorderInteractive),
            Background = OpenUITheme.Brush(t.Surface),
            Foreground = OpenUITheme.Brush(t.TextPrimary),
            IsEnabled = !ctx.IsStreaming,
            Tag = binding is not null ? $"openui-select:{binding.StateName}" : null
        };

        combo.SelectionChanged += (_, _) =>
        {
            if (binding is not null && combo.SelectedItem is string selected)
                ctx.SetState(binding.StateName, OpenUIValue.FromString(selected));
        };

        if (string.IsNullOrWhiteSpace(label)) return combo;

        var stack = new StackPanel { Spacing = 5 };
        stack.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 12,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(t.TextSecondary)
        });
        stack.Children.Add(combo);
        return stack;
    }

    private static Control RenderSegmentedControl(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var valueArg = el.GetPropOrPositional("value", 0);
        var binding = valueArg as OpenUIBinding;
        var options = el.GetPropOrPositional("options", 1) is OpenUIArray arr
            ? arr.Items.Select(x => x.ToDisplayString()).ToList()
            : [];
        var label = el.GetPropOrPositional("label", 2).ToDisplayString();
        var current = valueArg.ToDisplayString();

        // OpenUI signature segmented control: subtle sunk neutral track + elevated white/surface selected pill
        var pills = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        foreach (var option in options)
        {
            var isSelected = string.Equals(option, current, StringComparison.Ordinal);
            var btn = new Button
            {
                Content = option,
                Padding = new Thickness(12, 5),
                CornerRadius = new CornerRadius(8),
                FontSize = 12.5,
                FontWeight = isSelected ? FontWeight.SemiBold : FontWeight.Normal,
                IsEnabled = !ctx.IsStreaming,
                BorderThickness = new Thickness(0),
                Background = isSelected ? OpenUITheme.Brush(t.SurfaceElevated) : Brushes.Transparent,
                Foreground = OpenUITheme.Brush(isSelected ? t.TextPrimary : t.TextSecondary)
            };

            Control itemControl = isSelected
                ? new Border
                {
                    CornerRadius = new CornerRadius(8),
                    BoxShadow = t.PillShadow,
                    Child = btn
                }
                : btn;

            var captured = option;
            btn.Click += (_, _) =>
            {
                if (binding is not null)
                    ctx.SetState(binding.StateName, OpenUIValue.FromString(captured));
            };
            pills.Children.Add(itemControl);
        }

        var container = new Border
        {
            CornerRadius = t.RadiusMd,
            Padding = new Thickness(3),
            Background = OpenUITheme.Brush(t.SurfaceSunk),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = pills
        };

        if (string.IsNullOrWhiteSpace(label)) return container;

        var stack = new StackPanel { Spacing = 5 };
        stack.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 12,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(t.TextSecondary)
        });
        stack.Children.Add(container);
        return stack;
    }

    private static Control RenderForm(OpenUINode el, OpenUIRenderContext ctx)
    {
        var formName = el.GetPropOrPositional("name", 0).ToDisplayString();
        var stack = new StackPanel { Spacing = 14 };
        var scope = new FormScope(string.IsNullOrWhiteSpace(formName) ? "form" : formName, stack);
        var scopedCtx = ctx.WithForm(scope);

        foreach (var child in scopedCtx.RenderChildren(el.GetPropOrPositional("children", 1)))
            stack.Children.Add(child);

        var footerControls = scopedCtx.RenderChildren(el.GetPropOrPositional("footer", 2)).ToList();
        if (footerControls.Count > 0)
        {
            var footerRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Margin = new Thickness(0, 4, 0, 0)
            };
            foreach (var fc in footerControls) footerRow.Children.Add(fc);
            stack.Children.Add(footerRow);
        }

        return stack;
    }

    private static Control RenderFormControl(OpenUINode el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var stack = new StackPanel { Spacing = 5 };
        stack.Children.Add(new TextBlock
        {
            Text = el.GetPropOrPositional("label", 0).ToDisplayString(),
            FontSize = 12.5,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(t.TextPrimary)
        });
        var ctrl = ctx.RenderChild(el.GetPropOrPositional("control", 1));
        if (ctrl is not null) stack.Children.Add(ctrl);

        var hint = el.GetPropOrPositional("hint", 2).ToDisplayString();
        if (!string.IsNullOrWhiteSpace(hint))
        {
            stack.Children.Add(new TextBlock
            {
                Text = hint,
                FontSize = 11.5,
                Foreground = OpenUITheme.Brush(t.TextSecondary)
            });
        }
        return stack;
    }
}
