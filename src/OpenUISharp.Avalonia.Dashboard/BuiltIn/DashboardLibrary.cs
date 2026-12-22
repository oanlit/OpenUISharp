using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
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
                var p = DashboardPalette.Resolve(ctx.Theme);
                var panel = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Spacing = 20,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                ctx.ReconcilePanel(panel, el.GetProp("children"));
                var frame = new Border
                {
                    Background = OpenUITheme.Brush(p.Page),
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(18),
                    Child = panel
                };
                return OpenUIRenderContext.WithPatcher(frame, (nextEl, nextCtx) =>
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
                    TextBlock? dtb = null;
                    if (!string.IsNullOrWhiteSpace(desc))
                    {
                        dtb = new TextBlock
                        {
                            Text = desc,
                            FontSize = 12,
                            Foreground = OpenUITheme.Brush(p.InkMuted),
                            VerticalAlignment = VerticalAlignment.Center,
                            TextWrapping = TextWrapping.Wrap
                        };
                    }
                    TextBlock? tb = null;
                    if (!string.IsNullOrWhiteSpace(title))
                    {
                        tb = new TextBlock
                        {
                            Text = title,
                            FontSize = 15,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = OpenUITheme.Brush(p.Ink),
                            TextWrapping = TextWrapping.Wrap,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                    }
                    Control hdrContent = tb is not null && dtb is not null
                        ? new CardHeaderPanel(tb, dtb)
                        : (Control)(tb ?? dtb)!;
                    root.Children.Add(new Border
                    {
                        Background = OpenUITheme.Brush(Color.FromArgb(8, p.Ink.R, p.Ink.G, p.Ink.B)),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(14, 8),
                        Child = hdrContent
                    });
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

                var widths = new List<string>(itemNodes.Count);
                var panel = new DashboardRowPanel(widths);

                foreach (var node in itemNodes)
                {
                    var ctrl = ctx.RenderChild(node);
                    if (ctrl is null) continue;
                    var wToken = node is OpenUINode cardEl
                        ? (cardEl.GetString("width") ?? "half").ToLowerInvariant()
                        : "half";
                    if (minH > 0) ctrl.MinHeight = minH;
                    widths.Add(wToken);
                    panel.Children.Add(ctrl);
                }

                return panel;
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
                var cardHost = new DashboardCardHost
                {
                    Background = OpenUITheme.Brush(p.Surface),
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(18),
                    BoxShadow = t.CardShadow,
                    Child = body
                };

                var ctrlsRow = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (el.GetProp("controls") is OpenUIArray ctrlArr && ctrlArr.Items.Count > 0)
                {
                    foreach (var ctrl in ctx.RenderChildren(ctrlArr))
                        ctrlsRow.Children.Add(ctrl);
                }
                ctrlsRow.Children.Add(cardHost.HeaderSlot);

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
                body.Children.Add(new CardHeaderPanel(titleCol, ctrlsRow));

                var contentStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 12 };
                ctx.ReconcilePanel(contentStack, el.GetProp("content"));
                body.Children.Add(contentStack);

                return cardHost;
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
                var host = new StickyFilterBarHost(panel);
                PopulateFilterBar(panel, el.GetProp("filters"), ctx);
                host.ApplyTheme(DashboardPalette.Resolve(ctx.Theme));
                return OpenUIRenderContext.WithPatcher(host, (nextEl, nextCtx) =>
                {
                    host.ClosePopup();
                    PopulateFilterBar(panel, nextEl.GetProp("filters"), nextCtx);
                    host.ApplyTheme(DashboardPalette.Resolve(nextCtx.Theme));
                    host.UpdateStickyOffset();
                    return true;
                });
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
                    opts = [("7d", "Last 7 days"), ("30d", "Last 30 days"), ("90d", "Last 90 days"), ("12m", "Last 12 months"), ("ytd", "Year to date")];
                return BuildDateRangeFilterControl(el, ctx, opts, el.GetString("label"));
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

    private static Control BuildChipGroupControl(OpenUINode el, OpenUIRenderContext ctx, string? label, bool segmentedBorder)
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

        var strip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = segmentedBorder ? 2 : 4, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (val, lbl) in opts)
        {
            var isSel = string.Equals(val, current, StringComparison.Ordinal);
            var chipBorder = segmentedBorder
                ? (isSel ? p.Border : Colors.Transparent)
                : (isSel ? p.Ink : p.BorderStrong);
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
                border: chipBorder,
                cornerRadius: new CornerRadius(999),
                borderThickness: new Thickness(1),
                padding: new Thickness(segmentedBorder ? 10 : 12, 4),
                minHeight: segmentedBorder ? 26 : 30,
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

    private static void PopulateFilterBar(WrapPanel panel, OpenUIValue? filtersVal, OpenUIRenderContext ctx)
    {
        panel.Children.Clear();
        if (filtersVal is not OpenUIArray arr || arr.Items.Count == 0) return;

        var p = DashboardPalette.Resolve(ctx.Theme);
        static string FilterGroupKey(string? typeName) => typeName switch
        {
            "PeriodPicker" or "DateRangeFilter" => "when",
            "SelectFilter" or "MultiSelectFilter" => "dropdown",
            "CompareToggle" or "SearchFilter" => "actions",
            _ => typeName ?? "other"
        };

        string? prevGroup = null;
        foreach (var node in arr.Items)
        {
            var ctrl = ctx.RenderChild(node);
            if (ctrl is null) continue;
            var typeName = (node as OpenUINode)?.TypeName;
            var group = FilterGroupKey(typeName);
            var insertDot = prevGroup is not null && (group != prevGroup || typeName == "ChipFilter");
            if (insertDot)
            {
                panel.Children.Add(new Border
                {
                    Width = 3,
                    Height = 3,
                    CornerRadius = new CornerRadius(999),
                    Background = OpenUITheme.Brush(p.InkMuted),
                    Opacity = 0.5,
                    Margin = new Thickness(4, 0, 10, 6),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            ctrl.Margin = new Thickness(0, 0, 6, 6);
            ctrl.VerticalAlignment = VerticalAlignment.Center;
            panel.Children.Add(ctrl);
            prevGroup = group;
        }
    }

    private static Control BuildFilterPopoverTrigger(
        DashboardPalette p,
        bool isStreaming,
        string? leadingIcon,
        string? prefixLabel,
        Control summaryContent,
        bool isActive,
        Func<Action, Control> popupBodyFactory,
        double? popupWidth = null)
    {
        var chevron = OpenUIControlChrome.CreateLucideIcon("chevron-down", 13.5, p.InkMuted);
        var chevronRotate = new RotateTransform();
        chevron.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        chevron.RenderTransform = chevronRotate;
        chevron.VerticalAlignment = VerticalAlignment.Center;

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (!string.IsNullOrWhiteSpace(leadingIcon))
        {
            var ic = OpenUIControlChrome.CreateLucideIcon(leadingIcon, 13.5, p.InkSecondary);
            ic.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(ic);
        }
        if (!string.IsNullOrWhiteSpace(prefixLabel))
        {
            row.Children.Add(new TextBlock
            {
                Text = $"{prefixLabel}:",
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.InkMuted),
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        summaryContent.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(summaryContent);
        row.Children.Add(chevron);

        var activeBg = Color.FromArgb(8, p.Ink.R, p.Ink.G, p.Ink.B);
        var activeBorder = Color.FromArgb(46, p.Ink.R, p.Ink.G, p.Ink.B);
        var trigger = new Border
        {
            Height = 30,
            Padding = new Thickness(10, 0),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Background = OpenUITheme.Brush(isActive ? activeBg : p.Surface),
            BorderBrush = OpenUITheme.Brush(isActive ? activeBorder : p.BorderStrong),
            Cursor = OpenUIControlChrome.SafeHandCursor(),
            IsEnabled = !isStreaming,
            Opacity = isStreaming ? 0.55 : 1.0,
            Child = row,
            Focusable = true
        };

        var popShadow = new BoxShadows(new BoxShadow
        {
            OffsetX = 0,
            OffsetY = 6,
            Blur = 18,
            Color = Color.Parse(p.IsDark ? "#66000000" : "#22000000")
        });

        var popup = new Popup
        {
            PlacementTarget = trigger,
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            VerticalOffset = 6,
            IsLightDismissEnabled = true
        };

        var hover = false;
        void RefreshVisual()
        {
            var highlighted = hover || popup.IsOpen;
            trigger.Background = OpenUITheme.Brush(isActive || highlighted ? activeBg : p.Surface);
            trigger.BorderBrush = OpenUITheme.Brush(isActive || highlighted ? activeBorder : p.BorderStrong);
            chevronRotate.Angle = popup.IsOpen ? 180 : 0;
        }

        Border WrapPopupContent() => new()
        {
            Background = OpenUITheme.Brush(p.Surface),
            BorderBrush = OpenUITheme.Brush(p.Border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(6),
            MinWidth = popupWidth ?? 175,
            Width = popupWidth ?? double.NaN,
            BoxShadow = popShadow,
            Child = popupBodyFactory(() => popup.IsOpen = false)
        };

        void Toggle()
        {
            if (isStreaming) return;
            if (popup.IsOpen)
            {
                popup.IsOpen = false;
                return;
            }
            popup.Child = WrapPopupContent();
            popup.IsOpen = true;
            RefreshVisual();
        }

        trigger.PointerEntered += (_, _) => { hover = true; RefreshVisual(); };
        trigger.PointerExited += (_, _) => { hover = false; RefreshVisual(); };
        trigger.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(trigger).Properties.IsLeftButtonPressed) return;
            Toggle();
            e.Handled = true;
        };
        trigger.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Space or Key.Down)
            {
                Toggle();
                e.Handled = true;
            }
        };
        popup.Closed += (_, _) => RefreshVisual();

        var host = new Grid { VerticalAlignment = VerticalAlignment.Center };
        host.Children.Add(trigger);
        host.Children.Add(popup);
        return host;
    }

    private static Control BuildSingleSelectOptionList(
        DashboardPalette p,
        IReadOnlyList<(string Value, string Label)> options,
        string current,
        Action<string> onSelect)
    {
        var listPanel = new StackPanel { Spacing = 2 };
        foreach (var (val, lbl) in options)
        {
            var isSel = string.Equals(val, current, StringComparison.Ordinal);
            var rowDock = new DockPanel { LastChildFill = true };
            if (isSel)
            {
                var chk = OpenUIControlChrome.CreateLucideIcon("check", 13.5, p.Ink);
                chk.Margin = new Thickness(12, 0, 0, 0);
                DockPanel.SetDock(chk, Dock.Right);
                rowDock.Children.Add(chk);
            }
            rowDock.Children.Add(new TextBlock
            {
                Text = lbl,
                FontSize = 13,
                FontWeight = isSel ? FontWeight.Medium : FontWeight.Normal,
                Foreground = OpenUITheme.Brush(p.Ink),
                VerticalAlignment = VerticalAlignment.Center
            });

            var itemBorder = new Border
            {
                Padding = new Thickness(8, 6),
                CornerRadius = new CornerRadius(8),
                Background = OpenUITheme.Brush(isSel ? p.SurfaceSubtle : Colors.Transparent),
                Cursor = OpenUIControlChrome.SafeHandCursor(),
                Child = rowDock
            };
            itemBorder.PointerEntered += (_, _) => itemBorder.Background = OpenUITheme.Brush(p.SurfaceSubtle);
            itemBorder.PointerExited += (_, _) => itemBorder.Background = OpenUITheme.Brush(isSel ? p.SurfaceSubtle : Colors.Transparent);
            itemBorder.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(itemBorder).Properties.IsLeftButtonPressed) return;
                onSelect(val);
                e.Handled = true;
            };
            listPanel.Children.Add(itemBorder);
        }
        return listPanel;
    }

    private static Control BuildSelectFilterControl(
        OpenUINode el,
        OpenUIRenderContext ctx,
        List<(string Value, string Label)> opts,
        string prefixLabel,
        string? leadingIcon = null)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var rawVal = binding is not null ? binding.CurrentValue : el.GetProp("value");
        var current = rawVal is OpenUINull
            ? (opts.FirstOrDefault().Value ?? string.Empty)
            : rawVal.ToDisplayString();

        var selIdx = opts.FindIndex(o => string.Equals(o.Value, current, StringComparison.Ordinal));
        var labelText = selIdx >= 0 ? opts[selIdx].Label : current;
        var isActive = opts.Count > 1 && selIdx > 0;

        return BuildFilterPopoverTrigger(
            p,
            ctx.IsStreaming,
            leadingIcon,
            prefixLabel,
            new TextBlock
            {
                Text = labelText,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.Ink),
                MaxWidth = 170,
                TextTrimming = TextTrimming.CharacterEllipsis
            },
            isActive,
            close => BuildSingleSelectOptionList(p, opts, current, val =>
            {
                close();
                if (stateKey is not null) ctx.SetState(stateKey, OpenUIValue.FromString(val));
            }));
    }

    internal static bool TryParseCustomDateRange(string value, out DateOnly from, out DateOnly to)
    {
        from = default;
        to = default;
        var sep = value.IndexOf("..", StringComparison.Ordinal);
        if (sep != 10 || value.Length != 22) return false;
        return DateOnly.TryParseExact(value.AsSpan(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out from)
            && DateOnly.TryParseExact(value.AsSpan(12, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out to);
    }

    internal static (DateOnly From, DateOnly To)? ResolvePresetDateRange(string value, DateOnly today)
    {
        if (TryParseCustomDateRange(value, out var cf, out var ct))
            return (cf, ct);
        if (value.Length >= 2 && (value[^1] == 'd' || value[^1] == 'm') && int.TryParse(value[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var num) && num > 0)
        {
            if (value[^1] == 'd')
                return (today.AddDays(1 - num), today);
            return (today.AddMonths(-num).AddDays(1), today);
        }
        if (string.Equals(value, "ytd", StringComparison.OrdinalIgnoreCase))
            return (new DateOnly(today.Year, 1, 1), today);
        return null;
    }

    internal static string? FormatDateRangeLabel(string value)
    {
        if (!TryParseCustomDateRange(value, out var from, out var to))
            return null;
        var sameYear = from.Year == to.Year;
        var fromFmt = sameYear ? "MMM d" : "MMM d, yyyy";
        return $"{from.ToString(fromFmt, CultureInfo.InvariantCulture)} – {to.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}";
    }

    private static Control BuildDateRangeFilterControl(
        OpenUINode el,
        OpenUIRenderContext ctx,
        List<(string Value, string Label)> opts,
        string? prefixLabel)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var rawVal = binding is not null ? binding.CurrentValue : el.GetProp("value");
        var fallbackVal = opts.Count > 1 ? opts[1].Value : (opts.FirstOrDefault().Value ?? string.Empty);
        var current = rawVal is OpenUINull ? fallbackVal : rawVal.ToDisplayString();

        var selIdx = opts.FindIndex(o => string.Equals(o.Value, current, StringComparison.Ordinal));
        var labelText = selIdx >= 0 ? opts[selIdx].Label : (FormatDateRangeLabel(current) ?? current);
        var defaultVal = opts.Count > 1 ? opts[1].Value : (opts.FirstOrDefault().Value ?? string.Empty);
        var isActive = !string.Equals(current, defaultVal, StringComparison.Ordinal);

        return BuildFilterPopoverTrigger(
            p,
            ctx.IsStreaming,
            "calendar",
            prefixLabel,
            new TextBlock
            {
                Text = labelText,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(p.Ink),
                MaxWidth = 220,
                TextTrimming = TextTrimming.CharacterEllipsis
            },
            isActive,
            close => BuildDateRangePopoverBody(p, opts, current, DateOnly.FromDateTime(DateTime.Now), val =>
            {
                close();
                if (stateKey is not null) ctx.SetState(stateKey, OpenUIValue.FromString(val));
            }),
            popupWidth: 432);
    }

    internal static Control CreateDateRangePopoverForTest(
        DashboardPalette p,
        IReadOnlyList<(string Value, string Label)> opts,
        string current,
        DateOnly today) =>
        BuildDateRangePopoverBody(p, opts, current, today, _ => { });

    private static Control BuildDateRangePopoverBody(
        DashboardPalette p,
        IReadOnlyList<(string Value, string Label)> opts,
        string current,
        DateOnly today,
        Action<string> onApply)
    {
        var isCustomCurrent = TryParseCustomDateRange(current, out var curFrom, out var curTo);
        var initial = isCustomCurrent ? (curFrom, curTo) : ResolvePresetDateRange(current, today);
        DateOnly? from = initial?.Item1;
        DateOnly? to = initial?.Item2;
        DateOnly? hoverDay = null;
        var initialFocus = to ?? from ?? today;
        var displayMonth = new DateOnly(initialFocus.Year, initialFocus.Month, 1);

        var gridRoot = new Grid { ColumnDefinitions = new ColumnDefinitions("148,*") };

        // Left pane: Preset options list with subtle vertical separator
        var presetsHost = new Border
        {
            BorderBrush = OpenUITheme.Brush(p.Border),
            BorderThickness = new Thickness(0, 0, 1, 0),
            Padding = new Thickness(0, 0, 8, 0),
            Child = BuildSingleSelectOptionList(p, opts, current, onApply)
        };
        Grid.SetColumn(presetsHost, 0);
        gridRoot.Children.Add(presetsHost);

        // Right pane: Month calendar + readout + Apply footer
        var rightStack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Spacing = 10,
            Margin = new Thickness(12, 2, 4, 2)
        };
        Grid.SetColumn(rightStack, 1);
        gridRoot.Children.Add(rightStack);

        var monthTitle = new TextBlock
        {
            FontSize = 13,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(p.Ink),
            VerticalAlignment = VerticalAlignment.Center
        };
        var prevBtn = OpenUIControlChrome.CreateStyledButton(
            OpenUIControlChrome.CreateLucideIcon("chevron-left", 13, p.InkSecondary),
            normalBg: Colors.Transparent,
            hoverBg: p.SurfaceSubtle,
            pressedBg: p.NeutralSoft,
            fg: p.InkSecondary,
            border: Colors.Transparent,
            cornerRadius: new CornerRadius(6),
            borderThickness: new Thickness(0),
            padding: new Thickness(0),
            minHeight: 24);
        prevBtn.Width = 24;
        prevBtn.Height = 24;

        var nextBtn = OpenUIControlChrome.CreateStyledButton(
            OpenUIControlChrome.CreateLucideIcon("chevron-right", 13, p.InkSecondary),
            normalBg: Colors.Transparent,
            hoverBg: p.SurfaceSubtle,
            pressedBg: p.NeutralSoft,
            fg: p.InkSecondary,
            border: Colors.Transparent,
            cornerRadius: new CornerRadius(6),
            borderThickness: new Thickness(0),
            padding: new Thickness(0),
            minHeight: 24);
        nextBtn.Width = 24;
        nextBtn.Height = 24;

        var navRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        navRow.Children.Add(prevBtn);
        navRow.Children.Add(nextBtn);
        var calHead = new DockPanel { LastChildFill = true, Margin = new Thickness(4, 0, 0, 0) };
        DockPanel.SetDock(navRow, Dock.Right);
        calHead.Children.Add(navRow);
        calHead.Children.Add(monthTitle);
        rightStack.Children.Add(calHead);

        var calGridContainer = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*,*,*,*,*")
        };
        rightStack.Children.Add(calGridContainer);

        var readoutText = new TextBlock
        {
            FontSize = 12,
            Foreground = OpenUITheme.Brush(p.InkSecondary),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        var applyBtn = OpenUIControlChrome.CreateStyledButton(
            new TextBlock
            {
                Text = "Apply",
                FontSize = 12,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(p.Surface)
            },
            normalBg: p.Ink,
            hoverBg: p.Ink,
            pressedBg: p.Ink,
            fg: p.Surface,
            border: Colors.Transparent,
            cornerRadius: new CornerRadius(6),
            borderThickness: new Thickness(0),
            padding: new Thickness(12, 0),
            minHeight: 28);
        var footerDock = new DockPanel
        {
            LastChildFill = true,
            Margin = new Thickness(0, 0, 0, 0)
        };
        DockPanel.SetDock(applyBtn, Dock.Right);
        footerDock.Children.Add(applyBtn);
        footerDock.Children.Add(readoutText);
        var footerWrap = new Border
        {
            BorderBrush = OpenUITheme.Brush(p.Border),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 10, 0, 0),
            Child = footerDock
        };
        rightStack.Children.Add(footerWrap);

        var cells = new List<(DateOnly Day, int Column, int Index, int DaysInMonth, Border LeftBand, Border RightBand, Border Pill, TextBlock Label, Border? TodayDot)>();
        var bandBrush = OpenUITheme.Brush(Color.FromArgb(13, p.Ink.R, p.Ink.G, p.Ink.B));
        var todayMonth = new DateOnly(today.Year, today.Month, 1);

        void RefreshSelectionVisuals()
        {
            var end = to ?? (from is DateOnly f && hoverDay is DateOnly h && h >= f ? h : null);
            var hasSpan = from is DateOnly fs && end is DateOnly es && fs != es;

            foreach (var c in cells)
            {
                var isStart = from is DateOnly f1 && c.Day == f1;
                var isEnd = end is DateOnly e1 && c.Day == e1;
                var inside = from is DateOnly f2 && end is DateOnly e2 && c.Day > f2 && c.Day < e2;
                var isFuture = c.Day > today;
                var isPressed = isStart || isEnd;
                var isHover = !isPressed && !isFuture && hoverDay == c.Day;

                var leftEdge = c.Column == 0 || c.Index == 0;
                var rightEdge = c.Column == 6 || c.Index == c.DaysInMonth - 1;
                var insideRadius = new CornerRadius(leftEdge ? 6 : 0, rightEdge ? 6 : 0, rightEdge ? 6 : 0, leftEdge ? 6 : 0);

                if (inside)
                {
                    c.LeftBand.Background = bandBrush;
                    c.RightBand.Background = bandBrush;
                    c.LeftBand.CornerRadius = new CornerRadius(insideRadius.TopLeft, 0, 0, insideRadius.BottomLeft);
                    c.RightBand.CornerRadius = new CornerRadius(0, insideRadius.TopRight, insideRadius.BottomRight, 0);
                }
                else
                {
                    c.LeftBand.Background = isEnd && hasSpan ? bandBrush : Brushes.Transparent;
                    c.RightBand.Background = isStart && hasSpan ? bandBrush : Brushes.Transparent;
                    c.LeftBand.CornerRadius = default;
                    c.RightBand.CornerRadius = default;
                }

                c.Pill.Background = isPressed
                    ? OpenUITheme.Brush(p.Ink)
                    : OpenUITheme.Brush(isHover ? p.SurfaceSubtle : Colors.Transparent);
                c.Label.Foreground = OpenUITheme.Brush(isPressed ? p.Surface : (isFuture ? p.InkMuted : p.Ink));
                if (c.TodayDot is not null)
                    c.TodayDot.Background = OpenUITheme.Brush(isPressed ? p.Surface : p.Ink);
            }

            string? draft = from is DateOnly df && to is DateOnly dt
                ? $"{df:yyyy-MM-dd}..{dt:yyyy-MM-dd}"
                : null;
            readoutText.Text = draft is not null
                ? FormatDateRangeLabel(draft) ?? draft
                : from is DateOnly onlyFrom
                    ? $"{onlyFrom.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} – pick an end date"
                    : "Pick a start date";

            var unchanged = string.Equals(draft, current, StringComparison.Ordinal)
                || (initial is var initRange && !isCustomCurrent && from == initRange?.Item1 && to == initRange?.Item2);
            var canApply = draft is not null && !unchanged;
            applyBtn.IsEnabled = canApply;
            applyBtn.Opacity = canApply ? 1.0 : 0.4;
        }

        void RebuildMonthGrid()
        {
            calGridContainer.Children.Clear();
            calGridContainer.RowDefinitions.Clear();
            cells.Clear();

            monthTitle.Text = displayMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            var nextAllowed = displayMonth.AddMonths(1) <= todayMonth;
            nextBtn.IsEnabled = nextAllowed;
            nextBtn.Opacity = nextAllowed ? 1.0 : 0.3;

            string[] weekdays = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"];
            calGridContainer.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var col = 0; col < 7; col++)
            {
                var wd = new TextBlock
                {
                    Text = weekdays[col],
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = OpenUITheme.Brush(p.InkMuted),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                Grid.SetRow(wd, 0);
                Grid.SetColumn(wd, col);
                calGridContainer.Children.Add(wd);
            }

            var lead = ((int)displayMonth.DayOfWeek + 6) % 7;
            var daysCount = DateTime.DaysInMonth(displayMonth.Year, displayMonth.Month);
            var totalRows = (int)Math.Ceiling((lead + daysCount) / 7.0);
            for (var r = 0; r < totalRows; r++)
                calGridContainer.RowDefinitions.Add(new RowDefinition(new GridLength(32)));

            for (var idx = 0; idx < daysCount; idx++)
            {
                var slot = lead + idx;
                var row = 1 + slot / 7;
                var col = slot % 7;
                var day = new DateOnly(displayMonth.Year, displayMonth.Month, idx + 1);
                var isFuture = day > today;

                var cellGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,*"),
                    Height = 30,
                    Margin = new Thickness(0, 1)
                };
                var leftBand = new Border();
                var rightBand = new Border();
                Grid.SetColumn(leftBand, 0);
                Grid.SetColumn(rightBand, 1);
                cellGrid.Children.Add(leftBand);
                cellGrid.Children.Add(rightBand);

                var label = new TextBlock
                {
                    Text = (idx + 1).ToString(CultureInfo.InvariantCulture),
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var pillOverlay = new Grid();
                pillOverlay.Children.Add(label);

                Border? todayDot = null;
                if (day == today)
                {
                    todayDot = new Border
                    {
                        Width = 3,
                        Height = 3,
                        CornerRadius = new CornerRadius(999),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Margin = new Thickness(0, 0, 0, 4),
                        Opacity = 0.6
                    };
                    pillOverlay.Children.Add(todayDot);
                }

                var pill = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Height = 30,
                    Opacity = isFuture ? 0.45 : 1.0,
                    Cursor = isFuture ? null : OpenUIControlChrome.SafeHandCursor(),
                    Child = pillOverlay
                };
                Grid.SetColumnSpan(pill, 2);
                cellGrid.Children.Add(pill);

                if (!isFuture)
                {
                    pill.PointerEntered += (_, _) =>
                    {
                        hoverDay = day;
                        RefreshSelectionVisuals();
                    };
                    pill.PointerExited += (_, _) =>
                    {
                        if (hoverDay == day)
                        {
                            hoverDay = null;
                            RefreshSelectionVisuals();
                        }
                    };
                    pill.PointerPressed += (_, e) =>
                    {
                        if (!e.GetCurrentPoint(pill).Properties.IsLeftButtonPressed) return;
                        if (from is null || to is not null || day < from)
                        {
                            from = day;
                            to = null;
                        }
                        else
                        {
                            to = day;
                        }
                        RefreshSelectionVisuals();
                        e.Handled = true;
                    };
                }

                Grid.SetRow(cellGrid, row);
                Grid.SetColumn(cellGrid, col);
                calGridContainer.Children.Add(cellGrid);
                cells.Add((day, col, idx, daysCount, leftBand, rightBand, pill, label, todayDot));
            }

            RefreshSelectionVisuals();
        }

        prevBtn.Click += (_, _) =>
        {
            displayMonth = displayMonth.AddMonths(-1);
            hoverDay = null;
            RebuildMonthGrid();
        };
        nextBtn.Click += (_, _) =>
        {
            var next = displayMonth.AddMonths(1);
            if (next > todayMonth) return;
            displayMonth = next;
            hoverDay = null;
            RebuildMonthGrid();
        };
        applyBtn.Click += (_, _) =>
        {
            if (from is DateOnly df && to is DateOnly dt)
                onApply($"{df:yyyy-MM-dd}..{dt:yyyy-MM-dd}");
        };

        RebuildMonthGrid();
        return gridRoot;
    }

    private static Control BuildMultiSelectFilterControl(OpenUINode el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var label = el.GetString("label") ?? "Filter";
        var opts = DashboardHelpers.ParseOptions(el.GetProp("options"));

        var rawVal = stateKey is not null ? ctx.Engine.State.Get(stateKey) : el.GetProp("value");
        var selectedList = rawVal is OpenUIArray arr
            ? arr.Items.Select(x => x.ToDisplayString()).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);

        var chosen = opts.Where(o => selectedList.Contains(o.Value)).ToList();
        var all = chosen.Count == 0 || chosen.Count == opts.Count;

        Control summaryCtrl;
        if (all)
        {
            summaryCtrl = new TextBlock { Text = "All", FontSize = 13, Foreground = OpenUITheme.Brush(p.Ink) };
        }
        else if (chosen.Count == 1)
        {
            summaryCtrl = new TextBlock { Text = chosen[0].Label, FontSize = 13, Foreground = OpenUITheme.Brush(p.Ink) };
        }
        else
        {
            summaryCtrl = new Border
            {
                MinWidth = 18,
                Height = 18,
                Padding = new Thickness(5, 0),
                CornerRadius = new CornerRadius(6),
                Background = OpenUITheme.Brush(p.Surface),
                BorderBrush = OpenUITheme.Brush(p.BorderStrong),
                BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = chosen.Count.ToString(CultureInfo.InvariantCulture),
                    FontSize = 12,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(p.Ink),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        return BuildFilterPopoverTrigger(
            p,
            ctx.IsStreaming,
            leadingIcon: null,
            label,
            summaryCtrl,
            isActive: !all,
            close =>
            {
                var outer = new StackPanel { Spacing = 2 };
                var listPanel = new StackPanel { Spacing = 2 };

                void ToggleValue(string val)
                {
                    var baseSet = all
                        ? opts.Select(o => o.Value).ToHashSet(StringComparer.Ordinal)
                        : chosen.Select(o => o.Value).ToHashSet(StringComparer.Ordinal);
                    if (baseSet.Contains(val)) baseSet.Remove(val);
                    else baseSet.Add(val);
                    if (baseSet.Count == 0) return;

                    List<OpenUIValue> nextItems = baseSet.Count == opts.Count
                        ? []
                        : opts.Where(o => baseSet.Contains(o.Value)).Select(o => (OpenUIValue)OpenUIValue.FromString(o.Value)).ToList();
                    close();
                    if (stateKey is not null) ctx.SetState(stateKey, new OpenUIArray(nextItems));
                }

                foreach (var (val, lbl) in opts)
                {
                    var isChecked = all || chosen.Any(o => string.Equals(o.Value, val, StringComparison.Ordinal));
                    var isLocked = !all && isChecked && chosen.Count == 1;

                    var box = new Border
                    {
                        Width = 15,
                        Height = 15,
                        CornerRadius = new CornerRadius(4),
                        BorderThickness = new Thickness(isChecked ? 0 : 1),
                        Background = OpenUITheme.Brush(isChecked ? p.Ink : p.Surface),
                        BorderBrush = OpenUITheme.Brush(isChecked ? Colors.Transparent : p.BorderStrong),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = isChecked ? OpenUIControlChrome.CreateLucideIcon("check", 10, p.Surface) : null
                    };

                    var optRow = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        VerticalAlignment = VerticalAlignment.Center,
                        Children =
                        {
                            box,
                            new TextBlock
                            {
                                Text = lbl,
                                FontSize = 13,
                                Foreground = OpenUITheme.Brush(p.Ink),
                                VerticalAlignment = VerticalAlignment.Center
                            }
                        }
                    };

                    var optBorder = new Border
                    {
                        Padding = new Thickness(8, 6),
                        CornerRadius = new CornerRadius(8),
                        Background = Brushes.Transparent,
                        Opacity = isLocked ? 0.65 : 1.0,
                        Cursor = isLocked ? null : OpenUIControlChrome.SafeHandCursor(),
                        Child = optRow
                    };
                    if (!isLocked)
                    {
                        optBorder.PointerEntered += (_, _) => optBorder.Background = OpenUITheme.Brush(p.SurfaceSubtle);
                        optBorder.PointerExited += (_, _) => optBorder.Background = Brushes.Transparent;
                        optBorder.PointerPressed += (_, e) =>
                        {
                            if (!e.GetCurrentPoint(optBorder).Properties.IsLeftButtonPressed) return;
                            ToggleValue(val);
                            e.Handled = true;
                        };
                    }
                    listPanel.Children.Add(optBorder);
                }

                outer.Children.Add(listPanel);

                var footerBtn = new Border
                {
                    Padding = new Thickness(8, 6),
                    CornerRadius = new CornerRadius(8),
                    Background = Brushes.Transparent,
                    Opacity = all ? 0.4 : 1.0,
                    Cursor = all ? null : OpenUIControlChrome.SafeHandCursor(),
                    Child = new TextBlock
                    {
                        Text = "Select all",
                        FontSize = 13,
                        Foreground = OpenUITheme.Brush(p.InkSecondary)
                    }
                };
                if (!all)
                {
                    footerBtn.PointerEntered += (_, _) => footerBtn.Background = OpenUITheme.Brush(p.SurfaceSubtle);
                    footerBtn.PointerExited += (_, _) => footerBtn.Background = Brushes.Transparent;
                    footerBtn.PointerPressed += (_, e) =>
                    {
                        if (!e.GetCurrentPoint(footerBtn).Properties.IsLeftButtonPressed) return;
                        close();
                        if (stateKey is not null) ctx.SetState(stateKey, new OpenUIArray([]));
                        e.Handled = true;
                    };
                }

                outer.Children.Add(new Border
                {
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(0, 1, 0, 0),
                    Margin = new Thickness(0, 4, 0, 0),
                    Padding = new Thickness(0, 4, 0, 0),
                    Child = footerBtn
                });
                return outer;
            });
    }

    private static Control BuildCompareToggleControl(OpenUINode el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var label = el.GetString("label") ?? "Previous period";
        var defaultOn = el.GetBool("defaultOn");
        var binding = el.GetBinding("value");
        var stateKey = binding?.StateName;
        var given = DashboardHelpers.ParseOptions(el.GetProp("options"));
        var list = given.Count > 0 ? given : [("previous", label)];

        const string compareUserFlagKey = "$__openui_dashboard_compare_user";
        var userSet = ctx.Engine.State.Get(compareUserFlagKey) is not OpenUINull;
        var activeVal = stateKey is not null ? ctx.Engine.State.Get(stateKey) : ctx.Engine.State.Get(DashboardHelpers.CompareStateKey);

        if (!userSet)
        {
            // Initialize/update defaults without firing StateChanged during render (avoids infinite render loops).
            var desired = defaultOn ? list[0].Value : "off";
            ctx.Engine.State.DeclareDefault(DashboardHelpers.CompareStateKey, OpenUIValue.FromString(desired));
            ctx.Engine.State.DeclareDefault("$__openui_dashboard_compare_label", OpenUIValue.FromString(list[0].Label));
            if (stateKey is not null && activeVal is OpenUINull)
            {
                ctx.Engine.State.DeclareDefault(stateKey, OpenUIValue.FromString(desired));
                activeVal = OpenUIValue.FromString(desired);
            }
            else if (stateKey is null)
            {
                activeVal = OpenUIValue.FromString(desired);
            }
        }

        var current = activeVal is OpenUINull
            ? (defaultOn ? list[0].Value : "off")
            : activeVal.ToDisplayString();

        var choices = new List<(string Value, string Label)> { ("off", "None") };
        foreach (var (val, lbl) in list)
            choices.Add((val, lbl));

        var currentLabel = current == "off"
            ? "None"
            : (list.FirstOrDefault(x => x.Value == current).Label ?? current);

        return BuildFilterPopoverTrigger(
            p,
            ctx.IsStreaming,
            leadingIcon: null,
            prefixLabel: "Compare",
            new TextBlock
            {
                Text = currentLabel,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(current == "off" ? p.InkSecondary : p.Ink),
                MaxWidth = 175,
                TextTrimming = TextTrimming.CharacterEllipsis
            },
            isActive: current != "off",
            close => BuildSingleSelectOptionList(p, choices, current, val =>
            {
                close();
                var chosenLbl = list.FirstOrDefault(x => x.Value == val).Label ?? label;
                ctx.Engine.State.Set(compareUserFlagKey, OpenUIValue.True);
                ctx.Engine.State.Set("$__openui_dashboard_compare_label", OpenUIValue.FromString(chosenLbl));
                ctx.SetState(DashboardHelpers.CompareStateKey, OpenUIValue.FromString(val));
                if (stateKey is not null) ctx.SetState(stateKey, OpenUIValue.FromString(val));
            }));
    }

    private static void RegisterMetricAndTableComponents(AvaloniaOpenUILibrary lib)
    {
        // ── Metrics (10) ──

        // 12. Kpis(items)
        lib.Register("Kpis",
            "Responsive grid of Kpi tiles separated by hairline dividers.",
            [new("items", "Kpi[]", IsRequired: true)],
            (el, ctx) =>
            {
                var p = DashboardPalette.Resolve(ctx.Theme);
                var items = ctx.RenderChildren(el.GetProp("items")).ToList();
                var gridPanel = new DashboardKpisPanel();
                foreach (var tile in items)
                    gridPanel.Children.Add(tile);
                var dividers = new DashboardKpisDividerLayer(gridPanel, p);
                gridPanel.OnLayoutChanged = () => dividers.InvalidateVisual();

                var layerHost = new Grid();
                layerHost.Children.Add(dividers);
                layerHost.Children.Add(gridPanel);

                return new Border
                {
                    Background = OpenUITheme.Brush(p.Surface),
                    BorderBrush = OpenUITheme.Brush(p.Border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(4, 6),
                    BoxShadow = ctx.Theme.CardShadow,
                    Child = layerHost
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
                    Margin = new Thickness(14, 10)
                };

                stack.Children.Add(new TextBlock
                {
                    Text = label,
                    FontSize = 12.5,
                    Foreground = OpenUITheme.Brush(p.InkSecondary),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                var valRow = new Grid { ColumnSpacing = 10 };
                valRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                valRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                var formatted = DashboardFormat.FormatValue(valProp, fmtProp);
                var valueColor = !string.IsNullOrWhiteSpace(tone) ? p.ToneColor(tone) : p.Ink;
                var valTb = new TextBlock
                {
                    Text = formatted,
                    FontSize = 22,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(valueColor),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(valTb, 0);
                valRow.Children.Add(valTb);

                // Sparkline Trend sits inline right beside the KPI value!
                if (chartProp is OpenUINode chartEl && chartEl.TypeName == "Trend")
                {
                    var spark = BuildMiniTrendControl(chartEl, ctx, 84, 30);
                    spark.HorizontalAlignment = HorizontalAlignment.Right;
                    spark.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(spark, 1);
                    valRow.Children.Add(spark);
                }
                stack.Children.Add(valRow);

                // Progress / Split / States charts stack directly below KPI value
                if (chartProp is OpenUINode belowChart && belowChart.TypeName != "Trend")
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
                var inlineLabel = !string.IsNullOrWhiteSpace(lbl) && lbl.Length >= 2 && char.IsUpper(lbl[0]) && char.IsLower(lbl[1])
                    ? char.ToLowerInvariant(lbl[0]) + lbl[1..]
                    : lbl;
                var valRow = new WrapPanel { Orientation = Orientation.Horizontal };
                valRow.Children.Add(new TextBlock
                {
                    Text = DashboardFormat.FormatValue(valProp, fmtProp),
                    FontSize = 30,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(p.Ink),
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 8, 0)
                });
                if (!string.IsNullOrWhiteSpace(inlineLabel))
                {
                    valRow.Children.Add(new TextBlock
                    {
                        Text = inlineLabel,
                        FontSize = 12.5,
                        Foreground = OpenUITheme.Brush(p.InkMuted),
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                }
                stack.Children.Add(valRow);

                if (valProp is OpenUINumber curN && prevVal is OpenUINumber prevN)
                {
                    var d = DashboardFormat.ComputeDelta(curN.Value, prevN.Value, fmtProp);
                    if (d is not null)
                    {
                        var cmpLbl = DashboardHelpers.CompareLabel(ctx);
                        var cmpSuffix = string.IsNullOrWhiteSpace(cmpLbl)
                            ? ""
                            : (cmpLbl.StartsWith("previous", StringComparison.OrdinalIgnoreCase) || cmpLbl.StartsWith("same", StringComparison.OrdinalIgnoreCase)
                                ? $" in {cmpLbl.ToLowerInvariant()}"
                                : $" {cmpLbl.ToLowerInvariant()}");
                        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                        row.Children.Add(new TextBlock
                        {
                            Text = d.Value.Text,
                            FontSize = 13,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = OpenUITheme.Brush(p.DeltaColor(d.Value.Direction, goodWhen)),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        row.Children.Add(new TextBlock
                        {
                            Text = $"vs {DashboardFormat.FormatNumber(prevN.Value, fmtProp)}{cmpSuffix}",
                            FontSize = 12.5,
                            Foreground = OpenUITheme.Brush(p.InkMuted),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        stack.Children.Add(row);
                    }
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

                var progress = value / target;
                var ceiling = string.Equals(goodWhen, "down", StringComparison.OrdinalIgnoreCase);
                double? paceRatio = !ceiling && pace.HasValue
                    ? Math.Clamp(pace.Value > 1.5 ? pace.Value / target : pace.Value, 0, 1)
                    : null;
                var goalState = ceiling
                    ? (progress <= 1.0 ? "ahead" : "over")
                    : (!paceRatio.HasValue ? "neutral" : (progress >= paceRatio.Value ? "ahead" : "behind"));
                var fillColor = goalState switch
                {
                    "ahead" => p.GoodMark,
                    "behind" => p.WarningMark,
                    "over" => p.BadMark,
                    _ => p.Series[0]
                };

                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 8 };

                var topRow = new DockPanel { LastChildFill = false };
                var titleTb = new TextBlock { Text = lbl, FontSize = 13, FontWeight = FontWeight.Medium, Foreground = OpenUITheme.Brush(p.Ink) };
                DockPanel.SetDock(titleTb, Dock.Left);
                topRow.Children.Add(titleTb);
                var rightHeader = new StackPanel { Orientation = Orientation.Horizontal };
                rightHeader.Children.Add(new TextBlock
                {
                    Text = DashboardFormat.FormatNumber(value, fmtProp),
                    FontSize = 13,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = OpenUITheme.Brush(p.Ink)
                });
                rightHeader.Children.Add(new TextBlock
                {
                    Text = $" / {DashboardFormat.FormatNumber(target, fmtProp)}",
                    FontSize = 13,
                    Foreground = OpenUITheme.Brush(p.InkMuted)
                });
                DockPanel.SetDock(rightHeader, Dock.Right);
                topRow.Children.Add(rightHeader);
                stack.Children.Add(topRow);

                var pct = Math.Clamp(progress, 0, 1);
                stack.Children.Add(new DashboardGoalBarControl(pct, paceRatio, p, fillColor));

                var subRow = new DockPanel { LastChildFill = false };
                if (ceiling || paceRatio.HasValue || progress > 1.0)
                {
                    var stateText = ceiling
                        ? (goalState == "ahead" ? "Within limit" : "Over limit")
                        : (progress > 1.0 ? "Past target" : (goalState == "ahead" ? "Ahead of pace" : "Behind pace"));
                    var toneName = goalState switch
                    {
                        "ahead" => "good",
                        "behind" => "warning",
                        "over" => "bad",
                        _ => "good"
                    };
                    var stRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
                    Control stMark = toneName == "warning"
                        ? new global::Avalonia.Controls.Shapes.Polygon
                        {
                            Width = 7.5,
                            Height = 7,
                            Points = [new Point(3.75, 0.5), new Point(7, 6.5), new Point(0.5, 6.5)],
                            Fill = OpenUITheme.Brush(p.ToneMarkColor(toneName)),
                            VerticalAlignment = VerticalAlignment.Center
                        }
                        : new Border
                        {
                            Width = 7,
                            Height = 7,
                            CornerRadius = new CornerRadius(999),
                            Background = OpenUITheme.Brush(p.ToneMarkColor(toneName)),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                    stRow.Children.Add(stMark);
                    stRow.Children.Add(new TextBlock { Text = stateText, FontSize = 12, Foreground = OpenUITheme.Brush(p.InkSecondary), VerticalAlignment = VerticalAlignment.Center });
                    DockPanel.SetDock(stRow, Dock.Left);
                    subRow.Children.Add(stRow);
                }

                if (hasPrev)
                {
                    var d = DashboardFormat.ComputeDelta(value, prev, fmtProp);
                    if (d is not null)
                    {
                        var dTb = new TextBlock
                        {
                            Text = $"{d.Value.Text} vs {DashboardFormat.FormatNumber(prev, fmtProp)}",
                            FontSize = 12,
                            Foreground = OpenUITheme.Brush(p.DeltaColor(d.Value.Direction, goodWhen)),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        DockPanel.SetDock(dTb, Dock.Right);
                        subRow.Children.Add(dTb);
                    }
                }
                if (subRow.Children.Count > 0) stack.Children.Add(subRow);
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

    private static Control BuildMiniKpiSubChart(OpenUINode chartEl, OpenUIValue valProp, OpenUIValue? fmtProp, DashboardPalette p)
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
                var l = new TextBlock { Text = $"{(current / target) * 100:0.#}% of target", FontSize = 11, Foreground = OpenUITheme.Brush(p.InkMuted) };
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

                var legend = new WrapPanel { Orientation = Orientation.Horizontal };
                for (var i = 0; i < Math.Min(labels.Count, values.Count); i++)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0, 2, 10, 0) };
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
                var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4) };
                var goodCount = 0;
                foreach (var st in states.Take(16))
                {
                    if (string.Equals(st, "good", StringComparison.OrdinalIgnoreCase)) goodCount++;
                    Control mark = string.Equals(st, "warning", StringComparison.OrdinalIgnoreCase)
                        ? new global::Avalonia.Controls.Shapes.Polygon
                        {
                            Width = 8,
                            Height = 7.5,
                            Points = [new Point(4, 0.5), new Point(7.5, 7.5), new Point(0.5, 7.5)],
                            Fill = OpenUITheme.Brush(p.ToneMarkColor(st)),
                            Margin = new Thickness(0, 0, 3.5, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        }
                        : new Border
                        {
                            Width = 7,
                            Height = 7,
                            CornerRadius = new CornerRadius(999),
                            Background = OpenUITheme.Brush(p.ToneMarkColor(st)),
                            Margin = new Thickness(0, 0, 3.5, 0),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                    wrap.Children.Add(mark);
                }
                if (states.Count > 0)
                {
                    wrap.Children.Add(new TextBlock
                    {
                        Text = $"{goodCount} of {states.Count} good",
                        FontSize = 11,
                        Foreground = OpenUITheme.Brush(p.InkMuted),
                        Margin = new Thickness(3, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                return wrap;
            }
            default:
                return new Border();
        }
    }

    private static Control BuildMiniTrendControl(OpenUINode el, OpenUIRenderContext ctx, double width, double height)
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

    private sealed class DashboardGoalBarControl(double progress, double? pace, DashboardPalette palette, Color? fillColorOverride = null) : Control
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
                var fillColor = fillColorOverride ?? (progress >= 1.0 ? palette.GoodMark : palette.Series[0]);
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
        double MaxBar,
        List<string>? PaddedValues = null);

    private static Control BuildDashboardTable(OpenUINode el, OpenUIRenderContext ctx)
    {
        var p = DashboardPalette.Resolve(ctx.Theme);
        var colsRaw = el.GetProp("columns") as OpenUIArray;
        var colNodes = colsRaw?.Items.OfType<OpenUINode>().ToList() ?? [];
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
            List<string>? padded = kind is "number" or "progress"
                ? DashboardFormat.PadColumnDecimals(vals.Select(v => v is OpenUINumber n ? DashboardFormat.FormatNumber(n.Value, fmt) : string.Empty).ToList())
                : null;
            cols.Add(new ColumnSpec(lbl, vals, kind, fmt, tones, goodWhen, totalMode, Math.Max(1e-6, maxBar), padded));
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
                tableGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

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
                        Foreground = OpenUITheme.Brush(state.SortColumn == colIdx ? p.Ink : p.InkMuted)
                    },
                    normalBg: Colors.Transparent,
                    hoverBg: p.SurfaceSubtle,
                    pressedBg: p.NeutralSoft,
                    fg: p.InkMuted,
                    border: Colors.Transparent,
                    cornerRadius: new CornerRadius(4),
                    borderThickness: new Thickness(0),
                    padding: new Thickness(12, 6),
                    minHeight: 28,
                    horizontalAlignment: HorizontalAlignment.Stretch);
                hdrBtn.HorizontalContentAlignment = isNum ? HorizontalAlignment.Right : HorizontalAlignment.Left;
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

            // Data rows with row-wide hover / tap highlight
            var hasTotals = showTotals && filteredIndices.Count > 0;
            var allRowCells = new List<Border[]>(pageRows.Count);
            var activeRow = -1;
            void SetActiveRow(int next)
            {
                if (activeRow == next) return;
                if (activeRow >= 0 && activeRow < allRowCells.Count)
                {
                    foreach (var cell in allRowCells[activeRow])
                        cell.Background = Brushes.Transparent;
                }
                activeRow = next;
                if (activeRow >= 0 && activeRow < allRowCells.Count)
                {
                    var hl = OpenUITheme.Brush(p.SurfaceSubtle);
                    foreach (var cell in allRowCells[activeRow])
                        cell.Background = hl;
                }
            }

            for (var r = 0; r < pageRows.Count; r++)
            {
                var rIdx = r;
                var srcRow = pageRows[r];
                var gridRow = r + 1;
                tableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var rowCells = new Border[cols.Count];

                for (var c = 0; c < cols.Count; c++)
                {
                    var spec = cols[c];
                    var val = srcRow < spec.Values.Count ? spec.Values[srcRow] : OpenUIValue.Null;
                    var paddedText = spec.PaddedValues is not null && srcRow < spec.PaddedValues.Count
                        ? spec.PaddedValues[srcRow]
                        : null;
                    var cell = new Border
                    {
                        Background = Brushes.Transparent,
                        BorderBrush = OpenUITheme.Brush(p.Border),
                        BorderThickness = new Thickness(0, 0, 0, hasTotals && r == pageRows.Count - 1 ? 0 : 1),
                        Padding = new Thickness(12, 9),
                        Child = RenderTableCell(val, spec, p, paddedText)
                    };
                    cell.PointerEntered += (_, _) => SetActiveRow(rIdx);
                    cell.PointerPressed += (_, _) => SetActiveRow(rIdx);
                    Grid.SetRow(cell, gridRow);
                    Grid.SetColumn(cell, c);
                    tableGrid.Children.Add(cell);
                    rowCells[c] = cell;
                }
                allRowCells.Add(rowCells);
            }
            tableGrid.PointerExited += (_, _) => SetActiveRow(-1);

            // Optional Totals footer
            if (hasTotals)
            {
                var totalRowIdx = pageRows.Count + 1;
                tableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var totalBg = Color.FromArgb(8, p.Ink.R, p.Ink.G, p.Ink.B);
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
                        Background = OpenUITheme.Brush(totalBg),
                        CornerRadius = new CornerRadius(c == 0 ? 6 : 0, c == cols.Count - 1 ? 6 : 0, c == cols.Count - 1 ? 6 : 0, c == 0 ? 6 : 0),
                        Padding = new Thickness(12, 9),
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

            var tableScroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                Content = tableGrid
            };
            // Bottom-right < > horizontal scroll stepper (matches official ScrollArea)
            var leftBtn = OpenUIControlChrome.CreateStyledButton(
                new StepperChevronIcon(p.InkSecondary, left: true),
                Colors.Transparent, p.SurfaceSubtle, p.NeutralSoft, p.InkSecondary,
                Colors.Transparent, new CornerRadius(6), new Thickness(0), new Thickness(0), minHeight: 20);
            leftBtn.Width = 22;
            leftBtn.Height = 20;
            global::Avalonia.Automation.AutomationProperties.SetName(leftBtn, "Scroll left");

            var rightBtn = OpenUIControlChrome.CreateStyledButton(
                new StepperChevronIcon(p.InkSecondary, left: false),
                Colors.Transparent, p.SurfaceSubtle, p.NeutralSoft, p.InkSecondary,
                Colors.Transparent, new CornerRadius(6), new Thickness(0), new Thickness(0), minHeight: 20);
            rightBtn.Width = 22;
            rightBtn.Height = 20;
            global::Avalonia.Automation.AutomationProperties.SetName(rightBtn, "Scroll right");

            var stepperPill = new Border
            {
                IsVisible = false,
                HorizontalAlignment = HorizontalAlignment.Right,
                Padding = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                BorderBrush = OpenUITheme.Brush(p.BorderStrong),
                Background = OpenUITheme.Brush(p.Surface),
                Margin = new Thickness(0, 2, 0, 0),
                BoxShadow = new BoxShadows(new BoxShadow
                {
                    OffsetX = 0,
                    OffsetY = 1,
                    Blur = 3,
                    Color = Color.Parse(p.IsDark ? "#40000000" : "#14000000")
                }),
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children = { leftBtn, rightBtn }
                }
            };

            void SyncStepper()
            {
                var maxX = Math.Max(0.0, tableScroll.Extent.Width - tableScroll.Viewport.Width);
                var overflow = maxX > 4.0;
                stepperPill.IsVisible = overflow;
                if (!overflow) return;
                var canLeft = tableScroll.Offset.X > 4.0;
                var canRight = maxX - tableScroll.Offset.X > 4.0;
                leftBtn.IsEnabled = canLeft;
                leftBtn.Opacity = canLeft ? 1.0 : 0.4;
                rightBtn.IsEnabled = canRight;
                rightBtn.Opacity = canRight ? 1.0 : 0.4;
            }

            void StepScroll(int dir)
            {
                var maxX = Math.Max(0.0, tableScroll.Extent.Width - tableScroll.Viewport.Width);
                var delta = Math.Max(80.0, tableScroll.Viewport.Width * 0.6) * dir;
                tableScroll.Offset = new Vector(Math.Clamp(tableScroll.Offset.X + delta, 0.0, maxX), 0.0);
                SyncStepper();
            }

            leftBtn.Click += (_, _) => StepScroll(-1);
            rightBtn.Click += (_, _) => StepScroll(1);

            // Desktop Shift+Wheel / trackpad horizontal wheel
            tableScroll.AddHandler(InputElement.PointerWheelChangedEvent, (_, e) =>
            {
                var maxX = Math.Max(0.0, tableScroll.Extent.Width - tableScroll.Viewport.Width);
                if (maxX <= 1.0) return;
                if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift) && Math.Abs(e.Delta.X) <= 0.01) return;
                var dx = Math.Abs(e.Delta.X) > 0.01 ? -e.Delta.X * 48.0 : -e.Delta.Y * 48.0;
                tableScroll.Offset = new Vector(Math.Clamp(tableScroll.Offset.X + dx, 0.0, maxX), 0.0);
                SyncStepper();
                e.Handled = true;
            }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);

            // Mobile touch / pen horizontal swipe (without hijacking vertical page scroll)
            Point? touchStart = null;
            double touchStartOffX = 0;
            bool draggingHoriz = false;
            tableScroll.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
            {
                if (e.Pointer.Type == PointerType.Mouse) return;
                var maxX = Math.Max(0.0, tableScroll.Extent.Width - tableScroll.Viewport.Width);
                if (maxX <= 1.0) return;
                touchStart = e.GetPosition(tableScroll);
                touchStartOffX = tableScroll.Offset.X;
                draggingHoriz = false;
            }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
            tableScroll.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
            {
                if (touchStart is not Point start) return;
                var cur = e.GetPosition(tableScroll);
                var dx = cur.X - start.X;
                var dy = cur.Y - start.Y;
                if (!draggingHoriz)
                {
                    if (Math.Abs(dx) > 8 && Math.Abs(dx) > Math.Abs(dy) * 1.15)
                        draggingHoriz = true;
                    else if (Math.Abs(dy) > 10)
                    {
                        touchStart = null;
                        return;
                    }
                }
                if (draggingHoriz)
                {
                    var maxX = Math.Max(0.0, tableScroll.Extent.Width - tableScroll.Viewport.Width);
                    tableScroll.Offset = new Vector(Math.Clamp(touchStartOffX - dx, 0.0, maxX), 0.0);
                    SyncStepper();
                    e.Handled = true;
                }
            }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
            tableScroll.AddHandler(InputElement.PointerReleasedEvent, (_, _) => { touchStart = null; draggingHoriz = false; }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
            tableScroll.AddHandler(InputElement.PointerCaptureLostEvent, (_, _) => { touchStart = null; draggingHoriz = false; }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);

            tableScroll.ScrollChanged += (_, _) => SyncStepper();
            tableScroll.PropertyChanged += (_, e) =>
            {
                if (e.Property == ScrollViewer.ExtentProperty || e.Property == ScrollViewer.ViewportProperty || e.Property == ScrollViewer.OffsetProperty)
                    SyncStepper();
            };

            double naturalTableWidth = 0;
            bool isWideMode = false;
            void UpdateTableSizing()
            {
                if (tableGrid.ColumnDefinitions.Count == 0) return;
                if (!isWideMode && tableGrid.DesiredSize.Width > 0)
                    naturalTableWidth = Math.Max(naturalTableWidth, tableGrid.DesiredSize.Width);

                var availW = tableScroll.Bounds.Width;
                if (availW > 0 && naturalTableWidth > 0)
                {
                    var wantWide = availW > naturalTableWidth + 2;
                    if (wantWide != isWideMode)
                    {
                        isWideMode = wantWide;
                        for (var c = 0; c < cols.Count; c++)
                        {
                            tableGrid.ColumnDefinitions[c].Width = wantWide
                                ? (cols[c].Kind == "primary" ? new GridLength(1.4, GridUnitType.Star) : GridLength.Star)
                                : GridLength.Auto;
                        }
                    }

                    var targetW = wantWide ? availW : double.NaN;
                    if (!(double.IsNaN(tableGrid.Width) && double.IsNaN(targetW)) &&
                        (double.IsNaN(tableGrid.Width) != double.IsNaN(targetW) || Math.Abs(tableGrid.Width - targetW) > 0.5))
                    {
                        tableGrid.Width = targetW;
                    }
                }
                SyncStepper();
            }

            tableGrid.LayoutUpdated += (_, _) => UpdateTableSizing();
            tableScroll.SizeChanged += (_, _) => UpdateTableSizing();
            container.Children.Add(tableScroll);
            container.Children.Add(stepperPill);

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

    private static Control RenderTableCell(OpenUIValue val, ColumnSpec spec, DashboardPalette p, string? paddedText = null)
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
                { Width = 66, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };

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
                var isStatus = spec.Kind == "badge";
                var fg = p.ToneColor(toneName);
                var bg = isStatus && toneName != "neutral"
                    ? Color.FromArgb(28, fg.R, fg.G, fg.B)
                    : (isStatus ? p.Surface : p.Surface);
                var border = isStatus && toneName != "neutral"
                    ? Color.FromArgb(64, fg.R, fg.G, fg.B)
                    : p.BorderStrong;

                var inner = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (isStatus && !string.Equals(toneName, "neutral", StringComparison.OrdinalIgnoreCase))
                {
                    Control mark = string.Equals(toneName, "warning", StringComparison.OrdinalIgnoreCase)
                        ? new global::Avalonia.Controls.Shapes.Polygon
                        {
                            Width = 7,
                            Height = 6.5,
                            Points = [new Point(3.5, 0.5), new Point(6.5, 6), new Point(0.5, 6)],
                            Fill = OpenUITheme.Brush(p.ToneMarkColor(toneName)),
                            VerticalAlignment = VerticalAlignment.Center
                        }
                        : new Border
                        {
                            Width = 6,
                            Height = 6,
                            CornerRadius = new CornerRadius(999),
                            Background = OpenUITheme.Brush(p.ToneMarkColor(toneName)),
                            VerticalAlignment = VerticalAlignment.Center
                        };
                    inner.Children.Add(mark);
                }
                inner.Children.Add(new TextBlock
                {
                    Text = txt,
                    FontSize = 11.5,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(fg),
                    VerticalAlignment = VerticalAlignment.Center
                });

                return new Border
                {
                    Background = OpenUITheme.Brush(bg),
                    BorderBrush = OpenUITheme.Brush(border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 2),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = inner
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
                        new TextBlock { Text = paddedText ?? DashboardFormat.FormatNumber(pn.Value, spec.FormatProp), FontSize = 12, Foreground = OpenUITheme.Brush(p.Ink) }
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
                    Text = !string.IsNullOrEmpty(paddedText) ? paddedText : DashboardFormat.FormatValue(val, spec.FormatProp),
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

    /// <summary>Computes balanced KPI column count for the given tile count and container width.</summary>
    public static int ComputeKpisColumns(int count, double availableWidth)
    {
        if (count <= 1) return Math.Max(1, count);
        if (double.IsInfinity(availableWidth) || availableWidth <= 0)
            return Math.Min(count, 4);
        const double minTileWidth = 210.0;
        const int maxPerRow = 6;
        var perRow = Math.Max(1, Math.Min(maxPerRow, (int)Math.Floor(availableWidth / minTileWidth)));
        var rows = (int)Math.Ceiling(count / (double)perRow);
        var cols = (int)Math.Ceiling(count / (double)rows);
        return Math.Clamp(cols, 1, count);
    }

    private sealed class DashboardKpisPanel : Panel
    {
        public int Columns { get; private set; } = 1;
        public double[] RowHeights { get; private set; } = [];
        public Action? OnLayoutChanged { get; set; }
        private Size _lastArrangedSize;
        private int _lastArrangedCols;

        protected override Size MeasureOverride(Size availableSize)
        {
            var count = Children.Count;
            if (count == 0) return new Size(0, 0);

            Columns = ComputeKpisColumns(count, availableSize.Width);
            var rows = (int)Math.Ceiling(count / (double)Columns);
            var colW = !double.IsInfinity(availableSize.Width) ? availableSize.Width / Columns : double.PositiveInfinity;
            var rowHeights = new double[rows];
            var maxChildW = 0.0;

            for (var i = 0; i < count; i++)
            {
                var r = i / Columns;
                Children[i].Measure(new Size(colW, double.PositiveInfinity));
                rowHeights[r] = Math.Max(rowHeights[r], Children[i].DesiredSize.Height);
                maxChildW = Math.Max(maxChildW, Children[i].DesiredSize.Width);
            }

            RowHeights = rowHeights;
            var totalW = !double.IsInfinity(availableSize.Width) ? availableSize.Width : maxChildW * Columns;
            return new Size(totalW, rowHeights.Sum());
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var count = Children.Count;
            if (count == 0) return finalSize;

            Columns = ComputeKpisColumns(count, finalSize.Width);
            var rows = (int)Math.Ceiling(count / (double)Columns);
            var colW = finalSize.Width / Columns;
            var rowHeights = new double[rows];
            for (var i = 0; i < count; i++)
                rowHeights[i / Columns] = Math.Max(rowHeights[i / Columns], Children[i].DesiredSize.Height);
            RowHeights = rowHeights;

            var y = 0.0;
            for (var r = 0; r < rows; r++)
            {
                var rh = rowHeights[r];
                for (var c = 0; c < Columns; c++)
                {
                    var idx = r * Columns + c;
                    if (idx >= count) break;
                    Children[idx].Arrange(new Rect(c * colW, y, colW, rh));
                }
                y += rh;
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

    private sealed class DashboardKpisDividerLayer(DashboardKpisPanel panel, DashboardPalette p) : Control
    {
        public override void Render(DrawingContext context)
        {
            var count = panel.Children.Count;
            var rowHeights = panel.RowHeights;
            var cols = Math.Max(1, panel.Columns);
            if (count <= 1 || rowHeights.Length == 0 || Bounds.Width <= 0) return;

            var colW = Bounds.Width / cols;
            var vPen = new Pen(OpenUITheme.Brush(p.Border), 1);
            var hPen = new Pen(OpenUITheme.Brush(p.BorderStrong), 1, new DashStyle([2, 3], 0));

            var y = 0.0;
            for (var r = 0; r < rowHeights.Length; r++)
            {
                var rh = rowHeights[r];
                if (r > 0)
                {
                    var hy = Math.Round(y) + 0.5;
                    context.DrawLine(hPen, new Point(12, hy), new Point(Bounds.Width - 12, hy));
                }

                var itemsInRow = Math.Min(cols, count - r * cols);
                var y0 = y + 8;
                var y1 = y + rh - 8;
                if (y1 > y0)
                {
                    for (var c = 1; c < itemsInRow; c++)
                    {
                        var vx = Math.Round(c * colW) + 0.5;
                        context.DrawLine(vPen, new Point(vx, y0), new Point(vx, y1));
                    }
                }
                y += rh;
            }
        }
    }

    /// <summary>Computes responsive 12-column card spans matching @openuidev/dashboard-library Row breakpoints.</summary>
    public static int[] ComputeRowSpans(IReadOnlyList<string> widths, double availableWidth)
    {
        var n = widths.Count;
        if (n == 0) return [];

        static int BaseSpan(string w) => w.ToLowerInvariant() switch
        {
            "quarter" => 3,
            "third" => 4,
            "two-thirds" => 8,
            "three-quarters" => 9,
            "full" => 12,
            _ => 6
        };

        static HashSet<int> FindOrphans(IReadOnlyList<string> list, HashSet<string> halves)
        {
            var fill = new HashSet<int>();
            int? open = null;
            for (var i = 0; i < list.Count; i++)
            {
                var w = list[i].ToLowerInvariant();
                if (!halves.Contains(w))
                {
                    if (open.HasValue) fill.Add(open.Value);
                    open = null;
                }
                else if (!open.HasValue)
                {
                    open = i;
                }
                else
                {
                    open = null;
                }
            }
            if (open.HasValue) fill.Add(open.Value);
            return fill;
        }

        var w = double.IsInfinity(availableWidth) || availableWidth <= 0 ? 1200.0 : availableWidth;
        if (w <= 440.0)
        {
            var xs = new int[n];
            Array.Fill(xs, 12);
            return xs;
        }

        if (w <= 680.0)
        {
            var smallOrphans = FindOrphans(widths, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "quarter" });
            var sm = new int[n];
            for (var i = 0; i < n; i++)
                sm[i] = !smallOrphans.Contains(i) && string.Equals(widths[i], "quarter", StringComparison.OrdinalIgnoreCase) ? 6 : 12;
            return sm;
        }

        if (w <= 1060.0)
        {
            var mdHalves = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "quarter", "third", "half" };
            var mdOrphans = FindOrphans(widths, mdHalves);
            var md = new int[n];
            for (var i = 0; i < n; i++)
                md[i] = !mdOrphans.Contains(i) && mdHalves.Contains(widths[i]) ? 6 : 12;
            return md;
        }

        var result = new int[n];
        for (var i = 0; i < n; i++)
            result[i] = BaseSpan(widths[i]);

        // Distribute leftover columns on each full-width line (fillLines in Row.tsx)
        var start = 0;
        var used = 0;
        void CloseLine(int end)
        {
            var count = end - start;
            var spare = 12 - used;
            if (count <= 0 || spare <= 0) return;
            for (var j = 0; j < count; j++)
                result[start + j] += spare / count + (j >= count - (spare % count) ? 1 : 0);
        }

        for (var i = 0; i < n; i++)
        {
            if (used + result[i] > 12)
            {
                CloseLine(i);
                start = i;
                used = 0;
            }
            used += result[i];
        }
        CloseLine(n);
        return result;
    }

    private sealed class DashboardRowPanel(IReadOnlyList<string> widths) : Panel
    {
        private const double Gap = 12.0;

        private (List<(int Row, int StartCol, int Span)> Placements, int RowCount) BuildPlacements(double width)
        {
            var spans = ComputeRowSpans(widths, width);
            var list = new List<(int, int, int)>(spans.Length);
            var row = 0;
            var col = 0;
            foreach (var span in spans)
            {
                if (col + span > 12)
                {
                    row++;
                    col = 0;
                }
                list.Add((row, col, span));
                col += span;
            }
            return (list, Math.Max(1, row + 1));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var count = Children.Count;
            if (count == 0) return new Size(0, 0);

            var finiteW = !double.IsInfinity(availableSize.Width) && availableSize.Width > 0;
            var (placements, rowCount) = BuildPlacements(finiteW ? availableSize.Width : 1200.0);
            var trackW = finiteW ? Math.Max(0, (availableSize.Width - 11 * Gap) / 12.0) : 0;
            var rowHeights = new double[rowCount];

            for (var i = 0; i < count; i++)
            {
                var (r, _, span) = placements[i];
                var cellW = finiteW ? Math.Max(0, span * trackW + Math.Max(0, span - 1) * Gap) : double.PositiveInfinity;
                Children[i].Measure(new Size(cellW, double.PositiveInfinity));
                rowHeights[r] = Math.Max(rowHeights[r], Children[i].DesiredSize.Height);
            }

            var totalH = rowHeights.Sum() + Math.Max(0, rowCount - 1) * Gap;
            var totalW = finiteW ? availableSize.Width : Children.Sum(c => c.DesiredSize.Width) + Math.Max(0, count - 1) * Gap;
            return new Size(totalW, totalH);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var count = Children.Count;
            if (count == 0) return finalSize;

            var (placements, rowCount) = BuildPlacements(finalSize.Width);
            var trackW = Math.Max(0, (finalSize.Width - 11 * Gap) / 12.0);
            var rowHeights = new double[rowCount];

            for (var i = 0; i < count; i++)
                rowHeights[placements[i].Row] = Math.Max(rowHeights[placements[i].Row], Children[i].DesiredSize.Height);

            var rowTops = new double[rowCount];
            var y = 0.0;
            for (var r = 0; r < rowCount; r++)
            {
                rowTops[r] = y;
                y += rowHeights[r] + Gap;
            }

            for (var i = 0; i < count; i++)
            {
                var (r, startCol, span) = placements[i];
                var x = startCol * (trackW + Gap);
                var w = Math.Max(0, span * trackW + Math.Max(0, span - 1) * Gap);
                Children[i].Arrange(new Rect(x, rowTops[r], w, rowHeights[r]));
            }
            return finalSize;
        }
    }

    internal sealed class DashboardCardHost : Border
    {
        public StackPanel HeaderSlot { get; } = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    internal static Control BuildViewSwitchControl(
        string? prefix,
        IReadOnlyList<(string Value, string Label)> options,
        string initialValue,
        Action<string> onChange,
        DashboardPalette p)
    {
        var current = initialValue;
        var strip = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 1,
            VerticalAlignment = VerticalAlignment.Center
        };

        var buttons = new List<(string Value, Border Pill, TextBlock Text)>(options.Count);
        void Refresh()
        {
            foreach (var (val, pill, tb) in buttons)
            {
                var isSel = string.Equals(val, current, StringComparison.Ordinal);
                pill.Background = OpenUITheme.Brush(isSel ? p.Surface : Colors.Transparent);
                pill.BorderBrush = OpenUITheme.Brush(isSel ? p.BorderStrong : Colors.Transparent);
                tb.Foreground = OpenUITheme.Brush(isSel ? p.Ink : p.InkSecondary);
            }
        }

        foreach (var (val, lbl) in options)
        {
            var tb = new TextBlock
            {
                Text = lbl,
                FontSize = 12,
                FontWeight = FontWeight.Medium,
                VerticalAlignment = VerticalAlignment.Center
            };
            var pill = new Border
            {
                Height = 24,
                Padding = new Thickness(9, 0),
                CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(1),
                Cursor = OpenUIControlChrome.SafeHandCursor(),
                Child = tb
            };
            pill.PointerEntered += (_, _) =>
            {
                if (!string.Equals(val, current, StringComparison.Ordinal))
                    tb.Foreground = OpenUITheme.Brush(p.Ink);
            };
            pill.PointerExited += (_, _) => Refresh();
            pill.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(pill).Properties.IsLeftButtonPressed) return;
                if (!string.Equals(current, val, StringComparison.Ordinal))
                {
                    current = val;
                    Refresh();
                    onChange(val);
                }
                e.Handled = true;
            };
            buttons.Add((val, pill, tb));
            strip.Children.Add(pill);
        }

        Refresh();
        var segmented = new Border
        {
            Background = OpenUITheme.Brush(p.NeutralSoft),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = strip
        };

        if (string.IsNullOrWhiteSpace(prefix))
            return segmented;

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(new TextBlock
        {
            Text = prefix,
            FontSize = 12,
            Foreground = OpenUITheme.Brush(p.InkMuted),
            VerticalAlignment = VerticalAlignment.Center
        });
        row.Children.Add(segmented);
        return row;
    }

    internal static void AttachViewSwitchToCardOrFallback(Control chartRoot, Control viewSwitch, Border localFallback)
    {
        StackPanel? mountedSlot = null;
        chartRoot.AttachedToVisualTree += (_, _) =>
        {
            var hostSlot = chartRoot.FindAncestorOfType<DashboardCardHost>()?.HeaderSlot;
            if (hostSlot is not null)
            {
                localFallback.Child = null;
                localFallback.IsVisible = false;
                if (mountedSlot != hostSlot)
                {
                    mountedSlot?.Children.Remove(viewSwitch);
                    if (!hostSlot.Children.Contains(viewSwitch))
                        hostSlot.Children.Add(viewSwitch);
                    mountedSlot = hostSlot;
                }
            }
            else
            {
                mountedSlot?.Children.Remove(viewSwitch);
                mountedSlot = null;
                localFallback.Child = viewSwitch;
                localFallback.IsVisible = true;
            }
        };
        chartRoot.DetachedFromVisualTree += (_, _) =>
        {
            mountedSlot?.Children.Remove(viewSwitch);
            mountedSlot = null;
        };
    }

    /// <summary>Computes vertical sticky translation so FilterBar pins cleanly at top: 0 of its ScrollViewer.</summary>
    internal static double ComputeStickyFilterOffset(double naturalViewportY, double parentHeight, double barTop, double barHeight)
    {
        var maxShift = Math.Max(0.0, parentHeight - barTop - barHeight);
        return Math.Clamp(-naturalViewportY, 0.0, maxShift);
    }

    /// <summary>Sticky toolbar host matching @openuidev/dashboard-library `.openui-dashboard-filterbar` behavior.</summary>
    private sealed class StickyFilterBarHost : Border
    {
        private readonly TranslateTransform _shift = new();
        private readonly WrapPanel _inlinePanel;
        private readonly StackPanel _sheetStack;
        private readonly Button _filtersBtn;
        private readonly Border _sheetCard;
        private readonly global::Avalonia.Controls.Primitives.Popup _sheetPopup;
        private readonly Grid _rootHost;
        private readonly List<(Control Ctrl, Thickness OrigMargin)> _movedControls = [];
        private ScrollViewer? _scrollViewer;
        private Layoutable? _parentLayoutable;
        private DashboardPalette _palette = DashboardPalette.Light;

        public StickyFilterBarHost(WrapPanel content)
        {
            _inlinePanel = content;
            _sheetStack = new StackPanel { Spacing = 10 };
            _sheetCard = new Border
            {
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(14),
                MinWidth = 280,
                MaxWidth = 360,
                Child = _sheetStack
            };
            _sheetPopup = new global::Avalonia.Controls.Primitives.Popup
            {
                IsLightDismissEnabled = true,
                Placement = PlacementMode.BottomEdgeAlignedLeft,
                VerticalOffset = 6,
                Child = _sheetCard
            };

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            btnRow.Children.Add(new FilterFunnelIcon(_palette.InkMuted));
            btnRow.Children.Add(new TextBlock { Text = "Filters", FontSize = 13, VerticalAlignment = VerticalAlignment.Center });

            _filtersBtn = OpenUIControlChrome.CreateStyledButton(
                btnRow,
                normalBg: _palette.Surface,
                hoverBg: _palette.SurfaceSubtle,
                pressedBg: _palette.NeutralSoft,
                fg: _palette.Ink,
                border: _palette.BorderStrong,
                cornerRadius: new CornerRadius(12),
                borderThickness: new Thickness(1),
                padding: new Thickness(12, 0),
                minHeight: 30);
            _filtersBtn.Height = 30;
            _filtersBtn.IsVisible = false;
            _sheetPopup.PlacementTarget = _filtersBtn;

            _filtersBtn.Click += (_, _) =>
            {
                if (_sheetPopup.IsOpen) { _sheetPopup.IsOpen = false; return; }
                _movedControls.Clear();
                foreach (var child in _inlinePanel.Children.ToList())
                {
                    if (child is Border b && b.Width <= 4 && b.Height <= 4) continue; // skip dot separators
                    _movedControls.Add((child, child.Margin));
                    _inlinePanel.Children.Remove(child);
                    child.Margin = new Thickness(0, 2);
                    _sheetStack.Children.Add(child);
                }
                _sheetPopup.IsOpen = true;
            };
            _sheetPopup.Closed += (_, _) =>
            {
                // Restore moved controls back to inline WrapPanel in original order (dots stay untouched)
                var restoreIdx = 0;
                for (var i = 0; i < _inlinePanel.Children.Count && restoreIdx < _movedControls.Count; i++)
                {
                    if (_inlinePanel.Children[i] is Border b && b.Width <= 4 && b.Height <= 4)
                    {
                        var (ctrl, origMargin) = _movedControls[restoreIdx++];
                        _sheetStack.Children.Remove(ctrl);
                        ctrl.Margin = origMargin;
                        _inlinePanel.Children.Insert(i, ctrl);
                        i++;
                    }
                }
                while (restoreIdx < _movedControls.Count)
                {
                    var (ctrl, origMargin) = _movedControls[restoreIdx++];
                    _sheetStack.Children.Remove(ctrl);
                    ctrl.Margin = origMargin;
                    _inlinePanel.Children.Add(ctrl);
                }
                _movedControls.Clear();
            };

            _rootHost = new Grid();
            _rootHost.Children.Add(_inlinePanel);
            _rootHost.Children.Add(_filtersBtn);
            _rootHost.Children.Add(_sheetPopup);

            Child = _rootHost;
            Margin = new Thickness(-12, -8, -12, 0);
            Padding = new Thickness(12, 8, 12, 6);
            CornerRadius = new CornerRadius(14);
            ZIndex = 20;
            RenderTransform = _shift;

            SizeChanged += (_, e) =>
            {
                if (e.NewSize.Width <= 0) return;
                var isNarrow = e.NewSize.Width <= 560;
                _inlinePanel.IsVisible = !isNarrow;
                _filtersBtn.IsVisible = isNarrow;
                if (!isNarrow && _sheetPopup.IsOpen) _sheetPopup.IsOpen = false;
            };
        }

        public void ClosePopup()
        {
            if (_sheetPopup.IsOpen) _sheetPopup.IsOpen = false;
        }

        public void ApplyTheme(DashboardPalette palette)
        {
            _palette = palette;
            _sheetCard.Background = OpenUITheme.Brush(palette.Surface);
            _sheetCard.BorderBrush = OpenUITheme.Brush(palette.Border);
            _filtersBtn.Background = OpenUITheme.Brush(palette.Surface);
            _filtersBtn.BorderBrush = OpenUITheme.Brush(palette.BorderStrong);
            _filtersBtn.Foreground = OpenUITheme.Brush(palette.Ink);
            RefreshBackdrop();
        }

        private void RefreshBackdrop()
        {
            var isStuck = _shift.Y > 0.5;
            Background = OpenUITheme.Brush(_palette.Page);
            BorderBrush = OpenUITheme.Brush(_palette.Border);
            BorderThickness = new Thickness(0, 0, 0, isStuck ? 1 : 0);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            AttachScrollListeners();
            UpdateStickyOffset();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            DetachScrollListeners();
            base.OnDetachedFromVisualTree(e);
        }

        private void AttachScrollListeners()
        {
            DetachScrollListeners();
            _scrollViewer = this.FindAncestorOfType<ScrollViewer>();
            _parentLayoutable = Parent as Layoutable;
            if (_scrollViewer is not null)
            {
                _scrollViewer.ScrollChanged += OnScrollOrLayoutChanged;
                _scrollViewer.LayoutUpdated += OnScrollOrLayoutChanged;
            }
            if (_parentLayoutable is not null)
                _parentLayoutable.LayoutUpdated += OnScrollOrLayoutChanged;
        }

        private void DetachScrollListeners()
        {
            if (_scrollViewer is not null)
            {
                _scrollViewer.ScrollChanged -= OnScrollOrLayoutChanged;
                _scrollViewer.LayoutUpdated -= OnScrollOrLayoutChanged;
                _scrollViewer = null;
            }
            if (_parentLayoutable is not null)
            {
                _parentLayoutable.LayoutUpdated -= OnScrollOrLayoutChanged;
                _parentLayoutable = null;
            }
        }

        private void OnScrollOrLayoutChanged(object? sender, EventArgs e) => UpdateStickyOffset();

        public void UpdateStickyOffset()
        {
            var sv = _scrollViewer ?? this.FindAncestorOfType<ScrollViewer>();
            if (sv is null || Parent is not Visual parentVisual)
            {
                if (Math.Abs(_shift.Y) > 0.1)
                {
                    _shift.Y = 0;
                    RefreshBackdrop();
                }
                return;
            }

            var topInViewport = parentVisual.TranslatePoint(new Point(0, Bounds.Top), sv);
            if (topInViewport is null) return;

            var nextY = ComputeStickyFilterOffset(topInViewport.Value.Y, parentVisual.Bounds.Height, Bounds.Top, Bounds.Height);
            if (Math.Abs(nextY - _shift.Y) > 0.1)
            {
                var wasStuck = _shift.Y > 0.5;
                _shift.Y = nextY;
                if (wasStuck != (nextY > 0.5))
                    RefreshBackdrop();
            }
        }
    }

    private sealed class FilterFunnelIcon(Color ink) : Control
    {
        protected override Size MeasureOverride(Size availableSize) => new(14, 14);

        public override void Render(DrawingContext context)
        {
            var s = Math.Min(Bounds.Width, Bounds.Height) / 16.0;
            if (s <= 0) return;
            var g = new StreamGeometry();
            using (var gc = g.Open())
            {
                gc.BeginFigure(new Point(2.5 * s, 3.5 * s), false);
                gc.LineTo(new Point(13.5 * s, 3.5 * s));
                gc.LineTo(new Point(9.2 * s, 8.6 * s));
                gc.LineTo(new Point(9.2 * s, 11.8 * s));
                gc.LineTo(new Point(6.8 * s, 13.1 * s));
                gc.LineTo(new Point(6.8 * s, 8.6 * s));
                gc.EndFigure(true);
            }
            var pen = new Pen(OpenUITheme.Brush(ink), 1.3 * s, lineJoin: PenLineJoin.Round);
            context.DrawGeometry(null, pen, g);
        }
    }

    private sealed class StepperChevronIcon(Color ink, bool left) : Control
    {
        protected override Size MeasureOverride(Size availableSize) => new(11, 11);

        public override void Render(DrawingContext context)
        {
            var s = Math.Min(Bounds.Width, Bounds.Height) / 12.0;
            if (s <= 0) return;
            var g = new StreamGeometry();
            using (var gc = g.Open())
            {
                if (left)
                {
                    gc.BeginFigure(new Point(7.5 * s, 3 * s), false);
                    gc.LineTo(new Point(4.5 * s, 6 * s));
                    gc.LineTo(new Point(7.5 * s, 9 * s));
                }
                else
                {
                    gc.BeginFigure(new Point(4.5 * s, 3 * s), false);
                    gc.LineTo(new Point(7.5 * s, 6 * s));
                    gc.LineTo(new Point(4.5 * s, 9 * s));
                }
                gc.EndFigure(false);
            }
            var pen = new Pen(OpenUITheme.Brush(ink), 1.5 * s, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
            context.DrawGeometry(null, pen, g);
        }
    }

    internal sealed class CardHeaderPanel : Panel
    {
        private readonly Control _title;
        private readonly Control _controls;

        public CardHeaderPanel(Control title, Control controls)
        {
            _title = title;
            _controls = controls;
            Children.Add(title);
            Children.Add(controls);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            _controls.Measure(availableSize);
            _title.Measure(availableSize);

            var hasCtrls = _controls.DesiredSize.Width > 0.5 && _controls.DesiredSize.Height > 0.5;
            if (!hasCtrls)
                return _title.DesiredSize;

            var sideBySide = double.IsInfinity(availableSize.Width) ||
                _title.DesiredSize.Width + 12.0 + _controls.DesiredSize.Width <= availableSize.Width;

            if (sideBySide)
            {
                return new Size(
                    Math.Min(availableSize.Width, _title.DesiredSize.Width + 12.0 + _controls.DesiredSize.Width),
                    Math.Max(_title.DesiredSize.Height, _controls.DesiredSize.Height));
            }

            return new Size(
                Math.Max(_title.DesiredSize.Width, _controls.DesiredSize.Width),
                _title.DesiredSize.Height + 8.0 + _controls.DesiredSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var hasCtrls = _controls.DesiredSize.Width > 0.5 && _controls.DesiredSize.Height > 0.5;
            if (!hasCtrls)
            {
                _title.Arrange(new global::Avalonia.Rect(0, 0, finalSize.Width, finalSize.Height));
                _controls.Arrange(new global::Avalonia.Rect(0, 0, 0, 0));
                return finalSize;
            }

            var sideBySide = _title.DesiredSize.Width + 12.0 + _controls.DesiredSize.Width <= finalSize.Width + 0.5;
            if (sideBySide)
            {
                var th = _title.DesiredSize.Height;
                var ch = _controls.DesiredSize.Height;
                var cw = _controls.DesiredSize.Width;
                _title.Arrange(new global::Avalonia.Rect(0, Math.Max(0, (finalSize.Height - th) * 0.5), Math.Max(0, finalSize.Width - cw - 12.0), th));
                _controls.Arrange(new global::Avalonia.Rect(Math.Max(0, finalSize.Width - cw), Math.Max(0, (finalSize.Height - ch) * 0.5), cw, ch));
            }
            else
            {
                var th = _title.DesiredSize.Height;
                var ch = _controls.DesiredSize.Height;
                _title.Arrange(new global::Avalonia.Rect(0, 0, finalSize.Width, th));
                _controls.Arrange(new global::Avalonia.Rect(0, th + 8.0, Math.Min(finalSize.Width, _controls.DesiredSize.Width), ch));
            }
            return finalSize;
        }
    }
}
