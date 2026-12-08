using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Full native Avalonia 12 implementation of `@openuidev/dashboard-library`:
/// 45 analytics/BI dashboard components across 10 groups with exact positional signatures,
/// reactive FilterBar &amp; CompareToggle state, rich formatting, pure DrawingContext charts,
/// and embedded World &amp; US vector maps.
/// </summary>
public static partial class DashboardLibrary
{
    public static AvaloniaOpenUILibrary Create()
    {
        var lib = new AvaloniaOpenUILibrary(id: "dashboard", rootComponent: "Dashboard");
        RegisterStructureAndFilterComponents(lib);
        RegisterMetricAndTableComponents(lib);
        RegisterTrendAndComparisonComponents(lib);
        RegisterCompositionFlowRelationshipAndMapComponents(lib);
        IntelligentFunctions.RegisterMetadata(lib.Schema);
        return lib;
    }

    private static void RegisterStructureAndFilterComponents(AvaloniaOpenUILibrary lib)
    {
        // ── Structure (4) ──

        // 1. Dashboard(children)
        lib.Register("Dashboard",
            "Root container for dashboard FilterBar and Sections.",
            [new("children", "(FilterBar | Section)[]", IsRequired: true)],
            (el, ctx) =>
            {
                var panel = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Spacing = 22,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                ctx.ReconcilePanel(panel, el.GetProp("children"));
                return OpenUIRenderContext.WithPatcher(panel, (nextEl, nextCtx) =>
                {
                    nextCtx.ReconcilePanel(panel, nextEl.GetProp("children"));
                    return true;
                });
            },
            group: "Structure");

        // 2. Section(title, rows, description?)
        lib.Register("Section",
            "Titled dashboard section holding Kpis strips and card Rows.",
            [
                new("title", "string", IsRequired: true),
                new("rows", "(Kpis | Row)[]", IsRequired: true),
                new("description", "string")
            ],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var title = el.GetString("title") ?? string.Empty;
                var desc = el.GetString("description");

                var root = new StackPanel { Orientation = Orientation.Vertical, Spacing = 12 };

                if (!string.IsNullOrWhiteSpace(title) || !string.IsNullOrWhiteSpace(desc))
                {
                    var hdrBg = new Border
                    {
                        Background = OpenUITheme.Brush(p.SurfaceSubtle),
                        CornerRadius = new CornerRadius(10),
                        Padding = new Thickness(12, 8)
                    };
                    var hdrDock = new DockPanel { LastChildFill = false };
                    if (!string.IsNullOrWhiteSpace(title))
                    {
                        var tb = new TextBlock
                        {
                            Text = title,
                            FontSize = 15,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = OpenUITheme.Brush(p.Ink),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        DockPanel.SetDock(tb, Dock.Left);
                        hdrDock.Children.Add(tb);
                    }
                    if (!string.IsNullOrWhiteSpace(desc))
                    {
                        var dtb = new TextBlock
                        {
                            Text = desc,
                            FontSize = 12,
                            Foreground = OpenUITheme.Brush(p.InkMuted),
                            VerticalAlignment = VerticalAlignment.Center,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        };
                        DockPanel.SetDock(dtb, Dock.Right);
                        hdrDock.Children.Add(dtb);
                    }
                    hdrBg.Child = hdrDock;
                    root.Children.Add(hdrBg);
                }

                var rowsPanel = new StackPanel { Orientation = Orientation.Vertical, Spacing = 14 };
                ctx.ReconcilePanel(rowsPanel, el.GetProp("rows"));
                root.Children.Add(rowsPanel);
                return root;
            },
            group: "Structure");

        // 3. Row(items, height?)
        lib.Register("Row",
            "12-column responsive row layout placing Cards by width token.",
            [
                new("items", "Card[]", IsRequired: true),
                new("height", "240 | 320 | 400 | 480 | 560 | 640")
            ],
            (el, ctx) =>
            {
                var minH = el.GetProp("height") is OpenUINumber hn ? Math.Max(120, hn.Value) : 0;
                var itemsVal = el.GetProp("items") as OpenUIArray;
                var itemNodes = itemsVal?.Items ?? [];

                var grid = new Grid();
                for (var c = 0; c < 12; c++)
                    grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

                var rowIdx = 0;
                var colCursor = 0;
                const double gap = 14.0;
                var placements = new List<(Control Ctrl, int Row, int Col, int Span)>();

                for (var i = 0; i < itemNodes.Count; i++)
                {
                    var node = itemNodes[i];
                    var ctrl = ctx.RenderChild(node);
                    if (ctrl is null) continue;

                    var span = 6;
                    if (node is OpenUIElement cardEl)
                    {
                        span = (cardEl.GetString("width") ?? "half").ToLowerInvariant() switch
                        {
                            "quarter" => 3,
                            "third" => 4,
                            "two-thirds" => 8,
                            "three-quarters" => 9,
                            "full" => 12,
                            _ => 6
                        };
                    }

                    if (colCursor + span > 12)
                    {
                        rowIdx++;
                        colCursor = 0;
                    }

                    if (minH > 0) ctrl.MinHeight = minH;
                    placements.Add((ctrl, rowIdx, colCursor, span));
                    colCursor += span;
                }

                var totalRows = Math.Max(1, rowIdx + 1);
                for (var r = 0; r < totalRows; r++)
                    grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

                foreach (var (ctrl, r, c, span) in placements)
                {
                    var isFirstInRow = c == 0;
                    var isLastInRow = c + span >= 12;
                    ctrl.Margin = new Thickness(
                        isFirstInRow ? 0 : gap / 2,
                        r == 0 ? 0 : gap / 2,
                        isLastInRow ? 0 : gap / 2,
                        r == totalRows - 1 ? 0 : gap / 2);
                    Grid.SetRow(ctrl, r);
                    Grid.SetColumn(ctrl, c);
                    Grid.SetColumnSpan(ctrl, span);
                    grid.Children.Add(ctrl);
                }

                return grid;
            },
            group: "Structure");

        // 4. Card(title, content, width?, subtitle?, controls?)
        lib.Register("Card",
            "Dashboard card hosting charts, tables, stats, or maps.",
            [
                new("title", "string", IsRequired: true),
                new("content", "Node[]", IsRequired: true),
                new("width", "\"quarter\" | \"third\" | \"half\" | \"two-thirds\" | \"three-quarters\" | \"full\""),
                new("subtitle", "string"),
                new("controls", "(ChipFilter | SelectFilter)[]")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var p = DashboardPalette.Resolve(t);
                var title = el.GetString("title") ?? string.Empty;
                var subtitle = el.GetString("subtitle");

                var body = new StackPanel { Orientation = Orientation.Vertical, Spacing = 12 };

                var headerDock = new DockPanel { LastChildFill = true };
                if (el.GetProp("controls") is OpenUIArray ctrlArr && ctrlArr.Items.Count > 0)
                {
                    var ctrlsRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
                    foreach (var ctrl in ctx.RenderChildren(ctrlArr))
                        ctrlsRow.Children.Add(ctrl);
                    DockPanel.SetDock(ctrlsRow, Dock.Right);
                    headerDock.Children.Add(ctrlsRow);
                }

                var titleCol = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2 };
                titleCol.Children.Add(new TextBlock
                {
                    Text = title,
                    FontSize = 14.5,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(p.Ink),
                    TextWrapping = TextWrapping.Wrap
                });
                if (!string.IsNullOrWhiteSpace(subtitle))
                {
                    titleCol.Children.Add(new TextBlock
                    {
                        Text = subtitle,
                        FontSize = 12,
                        Foreground = OpenUITheme.Brush(p.InkMuted),
                        TextWrapping = TextWrapping.Wrap
                    });
                }
                headerDock.Children.Add(titleCol);
                body.Children.Add(headerDock);

                var contentStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 12 };
                ctx.ReconcilePanel(contentStack, el.GetProp("content"));
                body.Children.Add(contentStack);

                return new Border
                {
                    Background = OpenUITheme.Brush(p.Surface),
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(18),
                    BoxShadow = t.CardShadow,
                    Child = body
                };
            },
            group: "Structure");

        // ── Filters (7) ──

        // 5. FilterBar(filters)
        lib.Register("FilterBar",
            "Dashboard-wide filter toolbar.",
            [new("filters", "Filter[]", IsRequired: true)],
            (el, ctx) =>
            {
                var panel = new WrapPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                ctx.ReconcilePanel(panel, el.GetProp("filters"), (child, _, _) =>
                {
                    child.Margin = new Thickness(0, 0, 8, 8);
                    child.VerticalAlignment = VerticalAlignment.Center;
                });
                return panel;
            },
            group: "Filters");

        // 6. PeriodPicker(value, options)
        lib.Register("PeriodPicker",
            "Segmented pill selector for quick time periods.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "Option[]", IsRequired: true)
            ],
            (el, ctx) => BuildChipGroupControl(el, ctx, label: null, segmentedBorder: true),
            group: "Filters");

        // 7. DateRangeFilter(value, options?, label?)
        lib.Register("DateRangeFilter",
            "Date window dropdown picker.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "Option[]"),
                new("label", "string")
            ],
            (el, ctx) =>
            {
                var opts = DashboardHelpers.ParseOptions(el.GetProp("options"));
                if (opts.Count == 0)
                    opts = [("7d", "Last 7 days"), ("30d", "Last 30 days"), ("90d", "Last 90 days")];
                return BuildSelectFilterControl(el, ctx, opts, el.GetString("label") ?? "Range");
            },
            group: "Filters");

        // 8. ChipFilter(value, options, label?)
        lib.Register("ChipFilter",
            "Compact chip strip bound to `$variable`.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "Option[]", IsRequired: true),
                new("label", "string")
            ],
            (el, ctx) => BuildChipGroupControl(el, ctx, el.GetString("label"), segmentedBorder: false),
            group: "Filters");

        // 9. SelectFilter(value, options, label)
        lib.Register("SelectFilter",
            "Single-value dropdown filter.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "Option[]", IsRequired: true),
                new("label", "string", IsRequired: true)
            ],
            (el, ctx) =>
            {
                var opts = DashboardHelpers.ParseOptions(el.GetProp("options"));
                return BuildSelectFilterControl(el, ctx, opts, el.GetString("label") ?? "Filter");
            },
            group: "Filters");

        // 10. MultiSelectFilter(value, options, label)
        lib.Register("MultiSelectFilter",
            "Multi-choice filter menu bound to string array `$variable`.",
            [
                new("value", "string[]", IsRequired: true, IsBindable: true),
                new("options", "Option[]", IsRequired: true),
                new("label", "string", IsRequired: true)
            ],
            (el, ctx) => BuildMultiSelectFilterControl(el, ctx),
            group: "Filters");

        // 11. CompareToggle(label?, defaultOn?, value?, options?)
        lib.Register("CompareToggle",
            "Previous-period overlay selector for charts and KPIs.",
            [
                new("label", "string"),
                new("defaultOn", "boolean"),
                new("value", "string", IsBindable: true),
                new("options", "Option[]")
            ],
            (el, ctx) => BuildCompareToggleControl(el, ctx),
            group: "Filters");
    }

    private static Control BuildChipGroupControl(OpenUIElement el, OpenUIRenderContext ctx, string? label, bool segmentedBorder)
    {
        var t = ctx.Theme;
        var p = DashboardPalette.Resolve(t);
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var current = (binding is not null ? binding.CurrentValue : el.GetProp("value")).ToDisplayString();
        var opts = DashboardHelpers.ParseOptions(el.GetProp("options"));

        var outer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        if (!string.IsNullOrWhiteSpace(label))
        {
            outer.Children.Add(new TextBlock
            {
                Text = $"{label}:",
                FontSize = 12.5,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        var strip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (val, lbl) in opts)
        {
            var isSel = string.Equals(val, current, StringComparison.Ordinal);
            var btn = OpenUIControlChrome.CreateStyledButton(
                new TextBlock
                {
                    Text = lbl,
                    FontSize = 12.5,
                    FontWeight = isSel ? FontWeight.Medium : FontWeight.Normal,
                    Foreground = OpenUITheme.Brush(isSel ? p.Ink : p.InkSecondary)
                },
                normalBg: isSel ? p.Surface : Colors.Transparent,
                hoverBg: p.SurfaceSubtle,
                pressedBg: p.NeutralSoft,
                fg: isSel ? p.Ink : p.InkSecondary,
                border: isSel ? p.Ink : (segmentedBorder ? Colors.Transparent : p.BorderStrong),
                cornerRadius: new CornerRadius(999),
                borderThickness: new Thickness(1),
                padding: new Thickness(12, 5),
                minHeight: 30,
                isEnabled: !ctx.IsStreaming);

            btn.Click += (_, _) =>
            {
                if (stateKey is not null) ctx.SetState(stateKey, OpenUIValue.FromString(val));
            };
            strip.Children.Add(btn);
        }

        if (segmentedBorder)
        {
            outer.Children.Add(new Border
            {
                Background = OpenUITheme.Brush(p.SurfaceSubtle),
                BorderBrush = OpenUITheme.Brush(p.Border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(3),
                Child = strip
            });
        }
        else
        {
            outer.Children.Add(strip);
        }
        return outer;
    }

    private static Control BuildSelectFilterControl(
        OpenUIElement el,
        OpenUIRenderContext ctx,
        List<(string Value, string Label)> opts,
        string prefixLabel)
    {
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var rawVal = binding is not null ? binding.CurrentValue : el.GetProp("value");
        var current = rawVal is OpenUINull
            ? (opts.FirstOrDefault().Value ?? string.Empty)
            : rawVal.ToDisplayString();

        var items = opts.Select(o => (o.Value, $"{prefixLabel}: {o.Label}")).ToList();
        var selIdx = opts.FindIndex(o => string.Equals(o.Value, current, StringComparison.Ordinal));
        var labelText = selIdx >= 0 ? opts[selIdx].Label : current;

        var picker = new IntelligentSelectControl(
            items,
            current,
            $"{prefixLabel}: {labelText}",
            ctx.Theme,
            selectedVal =>
            {
                if (stateKey is not null) ctx.SetState(stateKey, OpenUIValue.FromString(selectedVal));
            });
        picker.IsEnabled = !ctx.IsStreaming;
        picker.MinWidth = 135;
        picker.MaxWidth = 240;
        return picker;
    }

    private static Control BuildMultiSelectFilterControl(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var t = ctx.Theme;
        var p = DashboardPalette.Resolve(t);
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var label = el.GetString("label") ?? "Filter";
        var opts = DashboardHelpers.ParseOptions(el.GetProp("options"));

        var rawVal = stateKey is not null ? ctx.Engine.State.Get(stateKey) : el.GetProp("value");
        var selected = rawVal is OpenUIArray arr
            ? arr.Items.Select(x => x.ToDisplayString()).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);

        var summaryText = selected.Count == 0 ? $"{label}: All" : $"{label} ({selected.Count})";
        var flyoutPanel = new StackPanel { Spacing = 4, Margin = new Thickness(6) };
        foreach (var (val, lbl) in opts)
        {
            var cb = new CheckBox
            {
                Content = lbl,
                IsChecked = selected.Contains(val),
                FontSize = 12.5
            };
            cb.IsCheckedChanged += (_, _) =>
            {
                if (cb.IsChecked == true) selected.Add(val);
                else selected.Remove(val);
                if (stateKey is not null)
                    ctx.SetState(stateKey, new OpenUIArray(selected.Select(OpenUIValue.FromString).ToList()));
            };
            flyoutPanel.Children.Add(cb);
        }

        var flyout = new Flyout
        {
            Content = new Border
            {
                Background = OpenUITheme.Brush(p.Surface),
                BorderBrush = OpenUITheme.Brush(p.BorderStrong),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(4),
                Child = flyoutPanel
            }
        };

        var btn = OpenUIControlChrome.CreateStyledButton(
            new TextBlock { Text = $"{summaryText}  ▾", FontSize = 12.5, Foreground = OpenUITheme.Brush(p.Ink) },
            normalBg: p.Surface,
            hoverBg: p.SurfaceSubtle,
            pressedBg: p.NeutralSoft,
            fg: p.Ink,
            border: selected.Count > 0 ? p.Ink : p.BorderStrong,
            cornerRadius: new CornerRadius(999),
            borderThickness: new Thickness(1),
            padding: new Thickness(12, 5),
            minHeight: 30,
            isEnabled: !ctx.IsStreaming);
        btn.Click += (_, _) => flyout.ShowAt(btn);
        return btn;
    }

    private static Control BuildCompareToggleControl(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var label = el.GetString("label") ?? "Previous period";
        var defaultOn = el.GetBool("defaultOn");
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var given = DashboardHelpers.ParseOptions(el.GetProp("options"));
        var list = given.Count > 0 ? given : [("previous", label)];

        var activeVal = stateKey is not null ? ctx.Engine.State.Get(stateKey) : ctx.Engine.State.Get(DashboardHelpers.CompareStateKey);
        var current = activeVal is OpenUINull
            ? (defaultOn ? list[0].Value : "off")
            : activeVal.ToDisplayString();

        // Sync compare flags silently if not initialized yet
        if (ctx.Engine.State.Get(DashboardHelpers.CompareStateKey) is OpenUINull)
        {
            ctx.Engine.State.Set(DashboardHelpers.CompareStateKey, OpenUIValue.FromString(current));
            ctx.Engine.State.Set("$__openui_dashboard_compare_label", OpenUIValue.FromString(list[0].Label));
        }

        var choices = new List<(string Value, string Label)> { ("off", "Compare: None") };
        foreach (var (val, lbl) in list)
            choices.Add((val, $"Compare: {lbl}"));

        var picker = new IntelligentSelectControl(
            choices,
            current,
            current == "off" ? "Compare" : $"Compare: {list.FirstOrDefault(x => x.Value == current).Label ?? current}",
            ctx.Theme,
            chosen =>
            {
                var chosenLbl = list.FirstOrDefault(x => x.Value == chosen).Label ?? label;
                ctx.Engine.State.Set("$__openui_dashboard_compare_label", OpenUIValue.FromString(chosenLbl));
                ctx.SetState(DashboardHelpers.CompareStateKey, OpenUIValue.FromString(chosen));
                if (stateKey is not null) ctx.SetState(stateKey, OpenUIValue.FromString(chosen));
            });
        picker.IsEnabled = !ctx.IsStreaming;
        picker.MinWidth = 175;
        picker.MaxWidth = 260;
        return picker;
    }

    private static void RegisterMetricAndTableComponents(AvaloniaOpenUILibrary lib)
    {
        // ── Metrics (10) ──

        // 12. Kpis(items)
        lib.Register("Kpis",
            "Equal-width row of Kpi tiles separated by hairline dividers.",
            [new("items", "Kpi[]", IsRequired: true)],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var items = ctx.RenderChildren(el.GetProp("items")).ToList();
                var grid = new Grid();
                if (items.Count == 0) return grid;

                for (var i = 0; i < items.Count; i++)
                {
                    if (i > 0)
                        grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Pixel));
                    grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

                    var tile = items[i];
                    Grid.SetColumn(tile, i * 2);
                    grid.Children.Add(tile);

                    if (i > 0)
                    {
                        var div = new Border
                        {
                            Background = OpenUITheme.Brush(p.Border),
                            Margin = new Thickness(0, 6),
                            Width = 1
                        };
                        Grid.SetColumn(div, i * 2 - 1);
                        grid.Children.Add(div);
                    }
                }

                return new Border
                {
                    Background = OpenUITheme.Brush(p.Surface),
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(16, 14),
                    BoxShadow = ctx.Theme.CardShadow,
                    Child = grid
                };
            },
            group: "Metrics");

        // 13. Kpi(label, value?, format?, previous?, goodWhen?, hint?, chart?, tone?)
        lib.Register("Kpi",
            "Headline KPI tile with formatted value, delta badge, hint, and optional mini chart.",
            [
                new("label", "string", IsRequired: true),
                new("value", "number | string"),
                new("format", "Format"),
                new("previous", "number"),
                new("goodWhen", "GoodWhen"),
                new("hint", "string"),
                new("chart", "Trend | Progress | Split | States"),
                new("tone", "\"good\" | \"bad\" | \"warning\" | \"info\" | \"neutral\"")
            ],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var label = el.GetString("label") ?? string.Empty;
                var valProp = el.GetProp("value");
                var fmtProp = el.GetProp("format");
                var prevVal = el.GetProp("previous");
                var goodWhen = el.GetString("goodWhen");
                var hint = el.GetString("hint");
                var tone = el.GetString("tone");
                var chartProp = el.GetProp("chart");

                var stack = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Spacing = 6,
                    Margin = new Thickness(12, 4)
                };

                stack.Children.Add(new TextBlock
                {
                    Text = label,
                    FontSize = 12.5,
                    Foreground = OpenUITheme.Brush(p.InkSecondary),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                var valRow = new DockPanel { LastChildFill = false };
                var formatted = DashboardFormat.FormatValue(valProp, fmtProp);
                var valueColor = !string.IsNullOrWhiteSpace(tone) ? p.ToneColor(tone) : p.Ink;
                var valTb = new TextBlock
                {
                    Text = formatted,
                    FontSize = 26,
                    FontWeight = FontWeight.Bold,
                    Foreground = OpenUITheme.Brush(valueColor),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(valTb, Dock.Left);
                valRow.Children.Add(valTb);

                // Sparkline Trend sits inline right beside the KPI value!
                if (chartProp is OpenUIElement chartEl && chartEl.TypeName == "Trend")
                {
                    var spark = BuildMiniTrendControl(chartEl, ctx, 78, 28);
                    spark.Margin = new Thickness(10, 0, 0, 0);
                    DockPanel.SetDock(spark, Dock.Right);
                    valRow.Children.Add(spark);
                }
                stack.Children.Add(valRow);

                // Progress / Split / States charts stack directly below KPI value
                if (chartProp is OpenUIElement belowChart && belowChart.TypeName != "Trend")
                {
                    stack.Children.Add(BuildMiniKpiSubChart(belowChart, valProp, fmtProp, p));
                }

                if (valProp is OpenUINumber curNum && prevVal is OpenUINumber prevNum)
                {
                    var delta = DashboardFormat.ComputeDelta(curNum.Value, prevNum.Value, fmtProp);
                    if (delta is not null)
                    {
                        var deltaRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
                        deltaRow.Children.Add(new TextBlock
                        {
                            Text = delta.Value.Text,
                            FontSize = 12,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = OpenUITheme.Brush(p.DeltaColor(delta.Value.Direction, goodWhen))
                        });
                        deltaRow.Children.Add(new TextBlock
                        {
                            Text = $"vs {DashboardFormat.FormatNumber(prevNum.Value, fmtProp)}",
                            FontSize = 12,
                            Foreground = OpenUITheme.Brush(p.InkMuted)
                        });
                        stack.Children.Add(deltaRow);
                    }
                }

                if (!string.IsNullOrWhiteSpace(hint))
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = hint,
                        FontSize = 11.5,
                        Foreground = OpenUITheme.Brush(p.InkMuted),
                        TextWrapping = TextWrapping.Wrap
                    });
                }

                return stack;
            },
            group: "Metrics");

        // 14. Trend(values, previous?)
        lib.Register("Trend",
            "Mini sparkline inside a Kpi.",
            [
                new("values", "number[]", IsRequired: true),
                new("previous", "number[]")
            ],
            (el, ctx) => BuildMiniTrendControl(el, ctx, 96, 30),
            group: "Metrics");

        // 15. Progress(target)
        lib.Register("Progress",
            "Target completion bar inside a Kpi.",
            [new("target", "number", IsRequired: true)],
            (el, ctx) => BuildMiniKpiSubChart(el, OpenUIValue.FromNumber(el.GetNumber("target", 0)), OpenUIValue.Null, DashboardPalette.Resolve(ctx.Theme)),
            group: "Metrics");

        // 16. Split(labels, values)
        lib.Register("Split",
            "Proportional breakdown strip inside a Kpi.",
            [
                new("labels", "string[]", IsRequired: true),
                new("values", "number[]", IsRequired: true)
            ],
            (el, ctx) => BuildMiniKpiSubChart(el, OpenUIValue.Null, OpenUIValue.Null, DashboardPalette.Resolve(ctx.Theme)),
            group: "Metrics");

        // 17. States(states)
        lib.Register("States",
            "Interval status dot strip inside a Kpi.",
            [new("states", "(\"good\" | \"warning\" | \"bad\" | null)[]", IsRequired: true)],
            (el, ctx) => BuildMiniKpiSubChart(el, OpenUIValue.Null, OpenUIValue.Null, DashboardPalette.Resolve(ctx.Theme)),
            group: "Metrics");

        // 18. Stat(value, format?, previous?, goodWhen?, label?)
        lib.Register("Stat",
            "Single headline number card with previous delta.",
            [
                new("value", "number", IsRequired: true),
                new("format", "Format"),
                new("previous", "number"),
                new("goodWhen", "GoodWhen"),
                new("label", "string")
            ],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var valProp = el.GetProp("value");
                var fmtProp = el.GetProp("format");
                var prevVal = el.GetProp("previous");
                var goodWhen = el.GetString("goodWhen");
                var lbl = el.GetString("label");

                var stack = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
                stack.Children.Add(new TextBlock
                {
                    Text = DashboardFormat.FormatValue(valProp, fmtProp),
                    FontSize = 32,
                    FontWeight = FontWeight.Bold,
                    Foreground = OpenUITheme.Brush(p.Ink)
                });
                if (valProp is OpenUINumber curN && prevVal is OpenUINumber prevN)
                {
                    var d = DashboardFormat.ComputeDelta(curN.Value, prevN.Value, fmtProp);
                    if (d is not null)
                    {
                        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                        row.Children.Add(new TextBlock
                        {
                            Text = d.Value.Text,
                            FontSize = 13,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = OpenUITheme.Brush(p.DeltaColor(d.Value.Direction, goodWhen))
                        });
                        row.Children.Add(new TextBlock
                        {
                            Text = !string.IsNullOrWhiteSpace(lbl) ? lbl : $"vs {DashboardFormat.FormatNumber(prevN.Value, fmtProp)}",
                            FontSize = 12.5,
                            Foreground = OpenUITheme.Brush(p.InkMuted)
                        });
                        stack.Children.Add(row);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(lbl))
                {
                    stack.Children.Add(new TextBlock { Text = lbl, FontSize = 12.5, Foreground = OpenUITheme.Brush(p.InkMuted) });
                }
                return stack;
            },
            group: "Metrics");

        // 19. KeyValues(rows)
        lib.Register("KeyValues",
            "Compact list of labelled KeyValue metrics.",
            [new("rows", "KeyValue[]", IsRequired: true)],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var stack = new StackPanel { Orientation = Orientation.Vertical };
                var children = ctx.RenderChildren(el.GetProp("rows")).ToList();
                for (var i = 0; i < children.Count; i++)
                {
                    if (i > 0)
                        stack.Children.Add(new Border { Height = 1, Background = OpenUITheme.Brush(p.Border), Margin = new Thickness(0, 6) });
                    stack.Children.Add(children[i]);
                }
                return stack;
            },
            group: "Metrics");

        // 20. KeyValue(label, value, format?, previous?, goodWhen?)
        lib.Register("KeyValue",
            "Single label-value row inside KeyValues.",
            [
                new("label", "string", IsRequired: true),
                new("value", "number | string", IsRequired: true),
                new("format", "Format"),
                new("previous", "number"),
                new("goodWhen", "GoodWhen")
            ],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var lbl = el.GetString("label") ?? string.Empty;
                var valProp = el.GetProp("value");
                var fmtProp = el.GetProp("format");
                var prevVal = el.GetProp("previous");
                var goodWhen = el.GetString("goodWhen");

                var dock = new DockPanel { LastChildFill = false };
                var leftTb = new TextBlock
                {
                    Text = lbl,
                    FontSize = 13,
                    Foreground = OpenUITheme.Brush(p.InkSecondary),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(leftTb, Dock.Left);
                dock.Children.Add(leftTb);

                var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
                if (valProp is OpenUINumber curN && prevVal is OpenUINumber prevN)
                {
                    var d = DashboardFormat.ComputeDelta(curN.Value, prevN.Value, fmtProp);
                    if (d is not null)
                    {
                        right.Children.Add(new TextBlock
                        {
                            Text = d.Value.Text,
                            FontSize = 12,
                            FontWeight = FontWeight.Medium,
                            Foreground = OpenUITheme.Brush(p.DeltaColor(d.Value.Direction, goodWhen)),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                    }
                }
                right.Children.Add(new TextBlock
                {
                    Text = DashboardFormat.FormatValue(valProp, fmtProp),
                    FontSize = 13.5,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(p.Ink),
                    VerticalAlignment = VerticalAlignment.Center
                });
                DockPanel.SetDock(right, Dock.Right);
                dock.Children.Add(right);
                return dock;
            },
            group: "Metrics");

        // 21. Goal(label, value, target, format?, pace?, goodWhen?, previous?)
        lib.Register("Goal",
            "Target attainment gauge bar with optional pace marker.",
            [
                new("label", "string", IsRequired: true),
                new("value", "number", IsRequired: true),
                new("target", "number", IsRequired: true),
                new("format", "Format"),
                new("pace", "number"),
                new("goodWhen", "GoodWhen"),
                new("previous", "number")
            ],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var lbl = el.GetString("label") ?? string.Empty;
                var value = el.GetNumber("value", 0);
                var target = Math.Max(1e-6, el.GetNumber("target", 100));
                var fmtProp = el.GetProp("format");
                var hasPace = el.GetProp("pace") is OpenUINumber;
                var pace = hasPace ? el.GetNumber("pace") : (double?)null;
                var goodWhen = el.GetString("goodWhen");
                var hasPrev = el.GetProp("previous") is OpenUINumber;
                var prev = el.GetNumber("previous");

                var pct = Math.Clamp(value / target, 0, 1.25);
                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 8 };

                var topRow = new DockPanel { LastChildFill = false };
                var titleTb = new TextBlock { Text = lbl, FontSize = 13, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink) };
                DockPanel.SetDock(titleTb, Dock.Left);
                topRow.Children.Add(titleTb);
                var pctTb = new TextBlock
                {
                    Text = $"{Math.Round((value / target) * 100)}%",
                    FontSize = 13,
                    FontWeight = FontWeight.Bold,
                    Foreground = OpenUITheme.Brush(value >= target ? p.Good : p.Series[0])
                };
                DockPanel.SetDock(pctTb, Dock.Right);
                topRow.Children.Add(pctTb);
                stack.Children.Add(topRow);

                stack.Children.Add(new DashboardGoalBarControl(pct, pace.HasValue ? Math.Clamp(pace.Value / target, 0, 1) : null, p));

                var subRow = new DockPanel { LastChildFill = false };
                var actualTb = new TextBlock
                {
                    Text = $"{DashboardFormat.FormatNumber(value, fmtProp)} of {DashboardFormat.FormatNumber(target, fmtProp)}",
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(p.InkSecondary)
                };
                DockPanel.SetDock(actualTb, Dock.Left);
                subRow.Children.Add(actualTb);

                if (hasPrev)
                {
                    var d = DashboardFormat.ComputeDelta(value, prev, fmtProp);
                    if (d is not null)
                    {
                        var dTb = new TextBlock
                        {
                            Text = $"{d.Value.Text} vs {DashboardFormat.FormatNumber(prev, fmtProp)}",
                            FontSize = 12,
                            Foreground = OpenUITheme.Brush(p.DeltaColor(d.Value.Direction, goodWhen))
                        };
                        DockPanel.SetDock(dTb, Dock.Right);
                        subRow.Children.Add(dTb);
                    }
                }
                stack.Children.Add(subRow);
                return stack;
            },
            group: "Metrics");

        // ── Tables (2) ──

        // 22. Table(columns, pageSize?, totals?, search?, groupBy?)
        lib.Register("Table",
            "Column-oriented sortable, paginated, filterable dashboard data table.",
            [
                new("columns", "Column[]", IsRequired: true),
                new("pageSize", "number"),
                new("totals", "boolean"),
                new("search", "string"),
                new("groupBy", "string")
            ],
            (el, ctx) => BuildDashboardTable(el, ctx),
            group: "Tables");

        // 23. Column(label, values, kind?, format?, tones?, goodWhen?, total?)
        lib.Register("Column",
            "Typed column definition for Dashboard Table.",
            [
                new("label", "string", IsRequired: true),
                new("values", "any[]", IsRequired: true),
                new("kind", "\"text\" | \"primary\" | \"number\" | \"bar\" | \"delta\" | \"badge\" | \"sparkline\" | \"chip\" | \"date\" | \"progress\" | \"states\" | \"link\" | \"person\""),
                new("format", "Format"),
                new("tones", "Record<string, Tone>"),
                new("goodWhen", "GoodWhen"),
                new("total", "\"sum\" | \"average\"")
            ],
            (el, ctx) => new TextBlock { Text = el.GetString("label") ?? "Column", Foreground = OpenUITheme.Brush(ctx.Theme.TextMuted) },
            group: "Tables");
    }

    private static Control BuildMiniKpiSubChart(OpenUIElement chartEl, OpenUIValue valProp, OpenUIValue? fmtProp, DashboardPalette p)
    {
        switch (chartEl.TypeName)
        {
            case "Progress":
            {
                var target = Math.Max(1e-6, chartEl.GetNumber("target", 100));
                var current = valProp is OpenUINumber n ? n.Value : 0;
                var pct = Math.Clamp(current / target, 0, 1);
                var col = new StackPanel { Spacing = 4, Margin = new Thickness(0, 2) };
                col.Children.Add(new DashboardGoalBarControl(pct, null, p));
                var labels = new DockPanel { LastChildFill = false };
                var l = new TextBlock { Text = $"{Math.Round((current / target) * 100)}% of target", FontSize = 11, Foreground = OpenUITheme.Brush(p.InkMuted) };
                var r = new TextBlock { Text = fmtProp is not null && fmtProp is not OpenUINull ? DashboardFormat.FormatNumber(target, fmtProp) : $"{target:0.#}%", FontSize = 11, Foreground = OpenUITheme.Brush(p.InkMuted) };
                DockPanel.SetDock(l, Dock.Left);
                DockPanel.SetDock(r, Dock.Right);
                labels.Children.Add(l);
                labels.Children.Add(r);
                col.Children.Add(labels);
                return col;
            }
            case "Split":
            {
                var labels = DashboardHelpers.ToStrings(chartEl.GetProp("labels"));
                var values = DashboardHelpers.ToNumbers(chartEl.GetProp("values"));
                var total = Math.Max(1e-6, values.Sum());
                var col = new StackPanel { Spacing = 5, Margin = new Thickness(0, 2) };

                var barGrid = new Grid { Height = 8, ClipToBounds = true };
                for (var i = 0; i < values.Count; i++)
                    barGrid.ColumnDefinitions.Add(new ColumnDefinition(Math.Max(0.01, values[i]), GridUnitType.Star));
                for (var i = 0; i < values.Count; i++)
                {
                    var seg = new Border
                    {
                        Background = OpenUITheme.Brush(p.SeriesAt(i)),
                        CornerRadius = new CornerRadius(i == 0 ? 4 : 0, i == values.Count - 1 ? 4 : 0, i == values.Count - 1 ? 4 : 0, i == 0 ? 4 : 0),
                        Margin = new Thickness(i > 0 ? 1.5 : 0, 0, 0, 0)
                    };
                    Grid.SetColumn(seg, i);
                    barGrid.Children.Add(seg);
                }
                col.Children.Add(barGrid);

                var legend = new StackPanel { Spacing = 2 };
                for (var i = 0; i < Math.Min(labels.Count, values.Count); i++)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
                    row.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(2), Background = OpenUITheme.Brush(p.SeriesAt(i)), VerticalAlignment = VerticalAlignment.Center });
                    row.Children.Add(new TextBlock { Text = $"{labels[i]} {Math.Round(values[i] / total * 100)}%", FontSize = 11, Foreground = OpenUITheme.Brush(p.InkSecondary) });
                    legend.Children.Add(row);
                }
                col.Children.Add(legend);
                return col;
            }
            case "States":
            {
                var states = chartEl.GetProp("states") is OpenUIArray arr
                    ? arr.Items.Select(x => x is OpenUINull ? null : x.ToDisplayString()).ToList()
                    : new List<string?>();
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 4) };
                var goodCount = 0;
                foreach (var st in states.Take(16))
                {
                    if (string.Equals(st, "good", StringComparison.OrdinalIgnoreCase)) goodCount++;
                    row.Children.Add(new Border
                    {
                        Width = 7,
                        Height = 7,
                        CornerRadius = new CornerRadius(999),
                        Background = OpenUITheme.Brush(p.ToneMarkColor(st)),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                if (states.Count > 0)
                {
                    row.Children.Add(new TextBlock
                    {
                        Text = $"{goodCount} of {states.Count} good",
                        FontSize = 11,
                        Foreground = OpenUITheme.Brush(p.InkMuted),
                        Margin = new Thickness(4, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                return row;
            }
            default:
                return new Border();
        }
    }

    private static Control BuildMiniTrendControl(OpenUIElement el, OpenUIRenderContext ctx, double width, double height)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var values = DashboardHelpers.ToNullableNumbers(el.GetProp("values"));
        var prev = DashboardHelpers.IsCompareEnabled(ctx)
            ? DashboardHelpers.ToNullableNumbers(el.GetProp("previous"))
            : [];
        return new DashboardSparklineControl(values, prev, p.Series[0], p.MutedMark)
        {
            Width = width,
            Height = height
        };
    }

    private sealed class DashboardGoalBarControl(double progress, double? pace, DashboardPalette palette) : Control
    {
        protected override Size MeasureOverride(Size availableSize) => new(double.IsInfinity(availableSize.Width) ? 200 : availableSize.Width, 12);

        public override void Render(DrawingContext context)
        {
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 0) return;

            var trackRect = new global::Avalonia.Rect(0, 2, w, 8);
            context.DrawRectangle(OpenUITheme.Brush(palette.SurfaceSubtle), null, trackRect, 4, 4);

            var fillW = Math.Clamp(progress, 0, 1) * w;
            if (fillW > 0)
            {
                var fillColor = progress >= 1.0 ? palette.GoodMark : palette.Series[0];
                context.DrawRectangle(OpenUITheme.Brush(fillColor), null, new global::Avalonia.Rect(0, 2, fillW, 8), 4, 4);
            }

            if (pace.HasValue)
            {
                var px = Math.Clamp(pace.Value, 0, 1) * w;
                context.DrawLine(new Pen(OpenUITheme.Brush(palette.Ink), 1.5), new Point(px, 0), new Point(px, h));
            }
        }
    }

    internal sealed class DashboardSparklineControl(
        IReadOnlyList<double?> values,
        IReadOnlyList<double?> previous,
        Color strokeColor,
        Color prevColor) : Control
    {
        public override void Render(DrawingContext context)
        {
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 2 || h <= 2 || values.Count == 0) return;

            var all = values.Concat(previous).Where(v => v.HasValue).Select(v => v!.Value).ToList();
            if (all.Count == 0) return;
            var min = all.Min();
            var max = all.Max();
            var span = Math.Max(1e-6, max - min);

            Point MapPoint(int idx, int count, double v)
            {
                var x = count <= 1 ? w / 2 : 1 + (w - 2) * idx / (count - 1.0);
                var y = h - 2 - ((v - min) / span) * (h - 4);
                return new Point(x, y);
            }

            if (previous.Count > 1)
            {
                var prevGeo = new StreamGeometry();
                using (var gc = prevGeo.Open())
                {
                    var started = false;
                    for (var i = 0; i < previous.Count; i++)
                    {
                        if (!previous[i].HasValue) { started = false; continue; }
                        var pt = MapPoint(i, previous.Count, previous[i]!.Value);
                        if (!started) { gc.BeginFigure(pt, false); started = true; }
                        else gc.LineTo(pt);
                    }
                }
                context.DrawGeometry(null, new Pen(OpenUITheme.Brush(prevColor), 1.25, DashStyle.Dash), prevGeo);
            }

            var lineGeo = new StreamGeometry();
            var areaGeo = new StreamGeometry();
            Point? firstPt = null;
            Point? lastPt = null;
            using (var lc = lineGeo.Open())
            using (var ac = areaGeo.Open())
            {
                var started = false;
                for (var i = 0; i < values.Count; i++)
                {
                    if (!values[i].HasValue) { started = false; continue; }
                    var pt = MapPoint(i, values.Count, values[i]!.Value);
                    lastPt = pt;
                    if (!started)
                    {
                        firstPt = pt;
                        lc.BeginFigure(pt, false);
                        ac.BeginFigure(new Point(pt.X, h), true);
                        ac.LineTo(pt);
                        started = true;
                    }
                    else
                    {
                        lc.LineTo(pt);
                        ac.LineTo(pt);
                    }
                }
                if (firstPt.HasValue && lastPt.HasValue)
                    ac.LineTo(new Point(lastPt.Value.X, h));
            }
            var wash = Color.FromArgb(24, strokeColor.R, strokeColor.G, strokeColor.B);
            context.DrawGeometry(OpenUITheme.Brush(wash), null, areaGeo);
            context.DrawGeometry(null, new Pen(OpenUITheme.Brush(strokeColor), 1.6, lineCap: PenLineCap.Round), lineGeo);
        }
    }

    private sealed record ColumnSpec(
        string Label,
        List<OpenUIValue> Values,
        string Kind,
        OpenUIValue FormatProp,
        OpenUIObject? Tones,
        string? GoodWhen,
        string? TotalMode,
        double MaxBar);

    private static Control BuildDashboardTable(OpenUIElement el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var colsRaw = el.GetProp("columns") as OpenUIArray;
        var colNodes = colsRaw?.Items.OfType<OpenUIElement>().ToList() ?? [];
        var pageSize = Math.Max(1, (int)el.GetNumber("pageSize", 10));
        var showTotals = el.GetBool("totals");
        var initialSearch = el.GetString("search") ?? string.Empty;

        var cols = new List<ColumnSpec>(colNodes.Count);
        var rowCount = 0;
        foreach (var c in colNodes)
        {
            var lbl = c.GetString("label") ?? string.Empty;
            var vals = c.GetProp("values") is OpenUIArray vArr ? vArr.Items.ToList() : [];
            rowCount = Math.Max(rowCount, vals.Count);
            var kind = (c.GetString("kind") ?? "text").ToLowerInvariant();
            var fmt = c.GetProp("format");
            var tones = c.GetProp("tones") as OpenUIObject;
            var goodWhen = c.GetString("goodWhen");
            var totalMode = c.GetString("total")?.ToLowerInvariant();
            var maxBar = vals.OfType<OpenUINumber>().Select(n => Math.Abs(n.Value)).DefaultIfEmpty(1).Max();
            cols.Add(new ColumnSpec(lbl, vals, kind, fmt, tones, goodWhen, totalMode, Math.Max(1e-6, maxBar)));
        }

        var state = new TableViewState(rowCount, initialSearch);
        var container = new StackPanel { Orientation = Orientation.Vertical, Spacing = 10 };

        void Rebuild()
        {
            container.Children.Clear();

            var filteredIndices = state.GetFilteredSortedRows(cols);
            var pageCount = Math.Max(1, (int)Math.Ceiling(filteredIndices.Count / (double)pageSize));
            state.Page = Math.Clamp(state.Page, 0, pageCount - 1);
            var pageRows = filteredIndices.Skip(state.Page * pageSize).Take(pageSize).ToList();

            var tableGrid = new Grid();
            for (var c = 0; c < cols.Count; c++)
                tableGrid.ColumnDefinitions.Add(new ColumnDefinition(cols[c].Kind == "primary" ? new GridLength(1.4, GridUnitType.Star) : GridLength.Star));

            // Header row
            tableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < cols.Count; c++)
            {
                var colSpec = cols[c];
                var colIdx = c;
                var isNum = colSpec.Kind is "number" or "delta" or "bar" or "progress";
                var sortArrow = state.SortColumn == colIdx ? (state.SortDescending ? " ↓" : " ↑") : "";

                var hdrBtn = OpenUIControlChrome.CreateStyledButton(
                    new TextBlock
                    {
                        Text = colSpec.Label + sortArrow,
                        FontSize = 12,
                        FontWeight = FontWeight.Medium,
                        Foreground = OpenUITheme.Brush(state.SortColumn == colIdx ? p.Ink : p.InkSecondary),
                        HorizontalAlignment = isNum ? HorizontalAlignment.Right : HorizontalAlignment.Left
                    },
                    normalBg: Colors.Transparent,
                    hoverBg: p.SurfaceSubtle,
                    pressedBg: p.NeutralSoft,
                    fg: p.InkSecondary,
                    border: Colors.Transparent,
                    cornerRadius: new CornerRadius(4),
                    borderThickness: new Thickness(0),
                    padding: new Thickness(8, 6),
                    minHeight: 28,
                    horizontalAlignment: HorizontalAlignment.Stretch);
                hdrBtn.Click += (_, _) =>
                {
                    if (state.SortColumn == colIdx) state.SortDescending = !state.SortDescending;
                    else { state.SortColumn = colIdx; state.SortDescending = isNum; }
                    Rebuild();
                };

                var hdrCell = new Border
                {
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = hdrBtn
                };
                Grid.SetRow(hdrCell, 0);
                Grid.SetColumn(hdrCell, c);
                tableGrid.Children.Add(hdrCell);
            }

            // Data rows
            for (var r = 0; r < pageRows.Count; r++)
            {
                var srcRow = pageRows[r];
                var gridRow = r + 1;
                tableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

                for (var c = 0; c < cols.Count; c++)
                {
                    var spec = cols[c];
                    var val = srcRow < spec.Values.Count ? spec.Values[srcRow] : OpenUIValue.Null;
                    var cell = new Border
                    {
                        BorderBrush = OpenUITheme.Brush(p.Border),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Padding = new Thickness(8, 9),
                        Child = RenderTableCell(val, spec, p)
                    };
                    Grid.SetRow(cell, gridRow);
                    Grid.SetColumn(cell, c);
                    tableGrid.Children.Add(cell);
                }
            }

            // Optional Totals footer
            if (showTotals && filteredIndices.Count > 0)
            {
                var totalRowIdx = pageRows.Count + 1;
                tableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                for (var c = 0; c < cols.Count; c++)
                {
                    var spec = cols[c];
                    string text = string.Empty;
                    if (c == 0 && string.IsNullOrWhiteSpace(spec.TotalMode))
                    {
                        text = "Total";
                    }
                    else if (!string.IsNullOrWhiteSpace(spec.TotalMode))
                    {
                        var nums = filteredIndices
                            .Select(idx => idx < spec.Values.Count && spec.Values[idx] is OpenUINumber n ? (double?)n.Value : null)
                            .Where(v => v.HasValue)
                            .Select(v => v!.Value)
                            .ToList();
                        if (nums.Count > 0)
                        {
                            var agg = spec.TotalMode == "average" ? nums.Average() : nums.Sum();
                            text = DashboardFormat.FormatNumber(agg, spec.FormatProp);
                        }
                    }

                    var isRight = spec.Kind is "number" or "delta" or "bar" or "progress";
                    var totalCell = new Border
                    {
                        Background = OpenUITheme.Brush(p.SurfaceSubtle),
                        Padding = new Thickness(8, 8),
                        Child = new TextBlock
                        {
                            Text = text,
                            FontSize = 12.5,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = OpenUITheme.Brush(p.Ink),
                            HorizontalAlignment = isRight ? HorizontalAlignment.Right : HorizontalAlignment.Left
                        }
                    };
                    Grid.SetRow(totalCell, totalRowIdx);
                    Grid.SetColumn(totalCell, c);
                    tableGrid.Children.Add(totalCell);
                }
            }

            container.Children.Add(tableGrid);

            if (pageCount > 1)
            {
                var pager = new DockPanel { LastChildFill = false };
                var info = new TextBlock
                {
                    Text = $"Page {state.Page + 1} of {pageCount} ({filteredIndices.Count} rows)",
                    FontSize = 12,
                    Foreground = OpenUITheme.Brush(p.InkMuted),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(info, Dock.Left);
                pager.Children.Add(info);

                var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                var prevBtn = OpenUIControlChrome.CreateStyledButton(
                    new TextBlock { Text = "Previous", FontSize = 12 },
                    p.Surface, p.SurfaceSubtle, p.NeutralSoft, p.Ink, p.BorderStrong,
                    new CornerRadius(6), new Thickness(1), new Thickness(10, 4), minHeight: 26, isEnabled: state.Page > 0);
                prevBtn.Click += (_, _) => { state.Page--; Rebuild(); };
                var nextBtn = OpenUIControlChrome.CreateStyledButton(
                    new TextBlock { Text = "Next", FontSize = 12 },
                    p.Surface, p.SurfaceSubtle, p.NeutralSoft, p.Ink, p.BorderStrong,
                    new CornerRadius(6), new Thickness(1), new Thickness(10, 4), minHeight: 26, isEnabled: state.Page < pageCount - 1);
                nextBtn.Click += (_, _) => { state.Page++; Rebuild(); };
                btns.Children.Add(prevBtn);
                btns.Children.Add(nextBtn);
                DockPanel.SetDock(btns, Dock.Right);
                pager.Children.Add(btns);
                container.Children.Add(pager);
            }
        }

        Rebuild();
        return container;
    }

    private static Control RenderTableCell(OpenUIValue val, ColumnSpec spec, DashboardPalette p)
    {
        if (val is OpenUINull)
            return new TextBlock { Text = "—", FontSize = 12.5, Foreground = OpenUITheme.Brush(p.InkMuted) };

        switch (spec.Kind)
        {
            case "sparkline" when val is OpenUIArray arr:
                return new DashboardSparklineControl(
                    DashboardHelpers.ToNullableNumbers(arr),
                    [],
                    p.Series[0],
                    p.MutedMark)
                { Width = 84, Height = 22, HorizontalAlignment = HorizontalAlignment.Left };

            case "states" when val is OpenUIArray stArr:
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
                foreach (var st in stArr.Items.Take(12))
                {
                    row.Children.Add(new Border
                    {
                        Width = 7,
                        Height = 7,
                        CornerRadius = new CornerRadius(999),
                        Background = OpenUITheme.Brush(p.ToneMarkColor(st is OpenUINull ? null : st.ToDisplayString()))
                    });
                }
                return row;
            }

            case "badge" or "chip":
            {
                var txt = val.ToDisplayString();
                var toneName = spec.Tones?.Get(txt) is { } tv && tv is not OpenUINull
                    ? tv.ToDisplayString()
                    : "neutral";
                var fg = p.ToneColor(toneName);
                var bg = Color.FromArgb(26, fg.R, fg.G, fg.B);
                return new Border
                {
                    Background = OpenUITheme.Brush(bg),
                    CornerRadius = new CornerRadius(spec.Kind == "chip" ? 6 : 999),
                    Padding = new Thickness(8, 2),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock { Text = txt, FontSize = 11.5, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(fg) }
                };
            }

            case "bar" when val is OpenUINumber bn:
            {
                var stack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                var ratio = Math.Clamp(Math.Abs(bn.Value) / spec.MaxBar, 0, 1);
                var track = new Border
                {
                    Width = 56,
                    Height = 6,
                    CornerRadius = new CornerRadius(3),
                    Background = OpenUITheme.Brush(p.SurfaceSubtle),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new Border
                    {
                        Width = 56 * ratio,
                        Height = 6,
                        CornerRadius = new CornerRadius(3),
                        Background = OpenUITheme.Brush(p.Series[0]),
                        HorizontalAlignment = HorizontalAlignment.Left
                    }
                };
                stack.Children.Add(track);
                stack.Children.Add(new TextBlock { Text = DashboardFormat.FormatNumber(bn.Value, spec.FormatProp), FontSize = 12.5, Foreground = OpenUITheme.Brush(p.Ink) });
                return stack;
            }

            case "progress" when val is OpenUINumber pn:
            {
                var ratio = Math.Clamp(pn.Value > 1.5 ? pn.Value / 100.0 : pn.Value, 0, 1);
                return new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Children =
                    {
                        new DashboardGoalBarControl(ratio, null, p) { Width = 52 },
                        new TextBlock { Text = DashboardFormat.FormatNumber(pn.Value, spec.FormatProp), FontSize = 12, Foreground = OpenUITheme.Brush(p.Ink) }
                    }
                };
            }

            case "delta" when val is OpenUINumber dn:
            {
                var dir = dn.Value > 0 ? "up" : dn.Value < 0 ? "down" : "flat";
                var prefix = dn.Value > 0 ? "+" : "";
                return new TextBlock
                {
                    Text = prefix + DashboardFormat.FormatNumber(dn.Value, spec.FormatProp),
                    FontSize = 12.5,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(p.DeltaColor(dir, spec.GoodWhen)),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
            }

            case "number":
                return new TextBlock
                {
                    Text = DashboardFormat.FormatValue(val, spec.FormatProp),
                    FontSize = 12.5,
                    Foreground = OpenUITheme.Brush(p.Ink),
                    HorizontalAlignment = HorizontalAlignment.Right
                };

            case "primary":
                return new TextBlock
                {
                    Text = val.ToDisplayString(),
                    FontSize = 13,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(p.Ink),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };

            default:
                return new TextBlock
                {
                    Text = DashboardFormat.FormatValue(val, spec.FormatProp),
                    FontSize = 12.5,
                    Foreground = OpenUITheme.Brush(p.InkSecondary),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
        }
    }

    private sealed class TableViewState(int rowCount, string search)
    {
        public int Page { get; set; }
        public int? SortColumn { get; set; }
        public bool SortDescending { get; set; }
        public string Search { get; set; } = search;

        public List<int> GetFilteredSortedRows(List<ColumnSpec> cols)
        {
            var indices = Enumerable.Range(0, rowCount).ToList();
            if (!string.IsNullOrWhiteSpace(Search))
            {
                var q = Search.Trim();
                indices = indices.Where(r => cols.Any(c =>
                    r < c.Values.Count &&
                    c.Values[r].ToDisplayString().Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
            }

            if (SortColumn is int sc && sc >= 0 && sc < cols.Count)
            {
                var spec = cols[sc];
                indices.Sort((a, b) =>
                {
                    var va = a < spec.Values.Count ? spec.Values[a] : OpenUIValue.Null;
                    var vb = b < spec.Values.Count ? spec.Values[b] : OpenUIValue.Null;
                    var cmp = (va, vb) switch
                    {
                        (OpenUINumber na, OpenUINumber nb) => na.Value.CompareTo(nb.Value),
                        _ => string.Compare(va.ToDisplayString(), vb.ToDisplayString(), StringComparison.OrdinalIgnoreCase)
                    };
                    return SortDescending ? -cmp : cmp;
                });
            }
            return indices;
        }
    }
}
