using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

public static partial class IntelligentUILibrary
{
    private sealed record OptionItem(string Value, string Label, string? Description);

    private static void RegisterInputComponents(AvaloniaOpenUILibrary lib)
    {
        // 22. Button(label, action?, variant?, color?, size?, icon?, disabled?, block?)
        lib.Register("Button",
            "Action button supporting solid/outline/soft/ghost variants and semantic colors.",
            [
                new("label", "string", IsRequired: true),
                new("action", "ActionExpression", IsAction: true),
                new("variant", "\"solid\" | \"outline\" | \"soft\" | \"ghost\""),
                new("color", "\"primary\" | \"danger\" | \"success\""),
                new("size", "\"sm\" | \"md\" | \"lg\""),
                new("icon", "string"),
                new("disabled", "boolean"),
                new("block", "boolean")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var label = el.GetString("label") ?? "Button";
                var action = el.GetAction("action");
                var variant = (el.GetString("variant") ?? "solid").ToLowerInvariant();
                var color = (el.GetString("color") ?? "primary").ToLowerInvariant();
                var size = (el.GetString("size") ?? "md").ToLowerInvariant();
                var icon = el.GetString("icon");
                var disabled = el.GetBool("disabled");
                var block = el.GetBool("block");

                var (bg, fg, border) = ResolveButtonColors(t, variant, color);
                var (pad, fontSize) = size switch
                {
                    "sm" => (new Thickness(12, 6), 13.0),
                    "lg" => (new Thickness(20, 11), 15.0),
                    _ => (new Thickness(16, 8), 14.0)
                };

                var iconSize = size switch { "sm" => 14.0, "lg" => 16.0, _ => 15.0 };
                var content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                if (!string.IsNullOrWhiteSpace(icon))
                {
                    content.Children.Add(OpenUIControlChrome.CreateLucideIcon(icon, iconSize, fg, LookupIconGlyph));
                }
                content.Children.Add(new TextBlock
                {
                    Text = label,
                    FontSize = fontSize,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(fg),
                    VerticalAlignment = VerticalAlignment.Center
                });

                var subtleHover = Color.FromArgb(t.IsDark ? (byte)16 : (byte)13, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var subtlePressed = Color.FromArgb(t.IsDark ? (byte)24 : (byte)20, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var hoverBg = variant == "solid"
                    ? (color == "primary" ? (t.IsDark ? Color.Parse("#DCDCDC") : Color.Parse("#363636")) : bg)
                    : variant == "soft"
                        ? subtlePressed
                        : subtleHover;
                var pressedBg = variant == "solid" ? hoverBg : subtlePressed;

                var btn = OpenUIControlChrome.CreateStyledButton(
                    content,
                    normalBg: bg,
                    hoverBg: hoverBg,
                    pressedBg: pressedBg,
                    fg: fg,
                    border: border,
                    cornerRadius: new CornerRadius(999),
                    borderThickness: new Thickness(variant == "outline" ? 1 : 0),
                    padding: pad,
                    minHeight: size switch { "sm" => 32, "lg" => 44, _ => 36 },
                    isEnabled: !disabled && !ctx.IsStreaming,
                    horizontalAlignment: block ? HorizontalAlignment.Stretch : HorizontalAlignment.Left);
                btn.Click += async (_, _) => await ctx.TriggerActionAsync(action, label);
                return btn;
            },
            group: "Inputs");

        // 23. IconButton(icon, action?, label?, variant?)
        lib.Register("IconButton",
            "Compact square icon button with tooltip label.",
            [
                new("icon", "string", IsRequired: true),
                new("action", "ActionExpression", IsAction: true),
                new("label", "string"),
                new("variant", "\"outline\" | \"ghost\" | \"solid\"")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var icon = el.GetString("icon") ?? "sparkles";
                var action = el.GetAction("action");
                var label = el.GetString("label");
                var variant = (el.GetString("variant") ?? "outline").ToLowerInvariant();
                var bg = variant == "solid" ? t.PrimaryActionBg : Colors.Transparent;
                var fg = variant switch
                {
                    "solid" => t.PrimaryActionFg,
                    "ghost" => t.TextSecondary,
                    _ => t.TextPrimary
                };
                var border = variant == "outline" ? t.BorderDefault : Colors.Transparent;

                var subtleHover = Color.FromArgb(t.IsDark ? (byte)16 : (byte)13, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var subtlePressed = Color.FromArgb(t.IsDark ? (byte)24 : (byte)20, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var hoverBg = variant == "solid"
                    ? (t.IsDark ? Color.Parse("#DCDCDC") : Color.Parse("#363636"))
                    : subtleHover;
                var pressedBg = variant == "solid" ? hoverBg : subtlePressed;

                var btn = OpenUIControlChrome.CreateStyledButton(
                    OpenUIControlChrome.CreateLucideIcon(icon, 16, fg, LookupIconGlyph),
                    normalBg: bg,
                    hoverBg: hoverBg,
                    pressedBg: pressedBg,
                    fg: fg,
                    border: border,
                    cornerRadius: new CornerRadius(999),
                    borderThickness: new Thickness(variant == "outline" ? 1 : 0),
                    padding: new Thickness(0),
                    minHeight: 32,
                    isEnabled: !ctx.IsStreaming);
                btn.Width = 32;
                btn.Height = 32;
                if (!string.IsNullOrWhiteSpace(label))
                    ToolTip.SetTip(btn, label);
                btn.Click += async (_, _) => await ctx.TriggerActionAsync(action, label ?? icon);
                return btn;
            },
            group: "Inputs");

        // 24. Pressable(children, action?, selected?, padding?, background?, radius?)
        lib.Register("Pressable",
            "Interactive clickable container with optional selected highlight.",
            [
                new("children", "Node[]", IsRequired: true),
                new("action", "ActionExpression", IsAction: true),
                new("selected", "boolean"),
                new("padding", "number"),
                new("background", "Color"),
                new("radius", "Radius")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var action = el.GetAction("action");
                var selected = el.GetBool("selected");
                var padding = SpacePx(el.GetProp("padding"), 12);
                var bgStr = el.GetString("background");
                var radius = t.ResolveRadius(el.GetString("radius"), t.RadiusLg);

                var stack = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Spacing = 6,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                foreach (var child in ctx.RenderChildren(el.GetProp("children")))
                    stack.Children.Add(child);

                var inkWash = Color.FromArgb(t.IsDark ? (byte)20 : (byte)15, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var hoverWash = Color.FromArgb(t.IsDark ? (byte)16 : (byte)13, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var selectedRing = Color.FromArgb(t.IsDark ? (byte)64 : (byte)51, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                var baseBg = !string.IsNullOrWhiteSpace(bgStr)
                    ? t.ResolveBackgroundColor(bgStr, t.SurfaceSunk)
                    : t.SurfaceSunk;
                var normalBg = selected && string.IsNullOrWhiteSpace(bgStr) ? inkWash : baseBg;

                var border = new Border
                {
                    Background = OpenUITheme.Brush(normalBg),
                    BorderBrush = OpenUITheme.Brush(selected ? selectedRing : t.BorderDefault),
                    BorderThickness = new Thickness(1),
                    CornerRadius = radius,
                    Padding = new Thickness(Math.Max(0, padding)),
                    Cursor = OpenUIControlChrome.SafeHandCursor(),
                    ClipToBounds = true,
                    Child = stack
                };
                border.PointerEntered += (_, _) =>
                    border.Background = OpenUITheme.Brush(Color.FromArgb(
                        (byte)Math.Min(255, normalBg.A + hoverWash.A),
                        baseBg.A > 0 ? baseBg.R : t.TextPrimary.R,
                        baseBg.A > 0 ? baseBg.G : t.TextPrimary.G,
                        baseBg.A > 0 ? baseBg.B : t.TextPrimary.B));
                border.PointerExited += (_, _) => border.Background = OpenUITheme.Brush(normalBg);
                border.PointerPressed += async (_, _) => await ctx.TriggerActionAsync(action);
                return border;
            },
            group: "Inputs");

        // 25. Input(value, label?, type?, placeholder?, rules?)
        lib.Register("Input",
            "Single-line text or numeric input bound to `$state`.",
            [
                new("value", "string | number", IsRequired: true, IsBindable: true),
                new("label", "string"),
                new("type", "\"text\" | \"number\""),
                new("placeholder", "string"),
                new("rules", "Rules")
            ],
            (el, ctx) => BuildTextInputField(el, ctx, isTextArea: false),
            group: "Inputs");

        // 26. TextArea(value, label?, placeholder?, rows?, rules?)
        lib.Register("TextArea",
            "Multi-line text input bound to `$state`.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("label", "string"),
                new("placeholder", "string"),
                new("rows", "number"),
                new("rules", "Rules")
            ],
            (el, ctx) => BuildTextInputField(el, ctx, isTextArea: true),
            group: "Inputs");

        // 27. Select(value, options, label?, placeholder?, rules?)
        lib.Register("Select",
            "Dropdown picker supporting string or `{value, label}` options.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "(string | {value: string, label: string})[]", IsRequired: true),
                new("label", "string"),
                new("placeholder", "string"),
                new("rules", "Rules")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var binding = el.GetBinding("value");
                var options = ParseOptions(el.GetProp("options"));
                var label = el.GetString("label");
                var placeholder = el.GetString("placeholder") ?? "Select…";
                var rules = el.GetObject("rules");
                var fieldKey = binding?.StateName ?? label ?? "select";
                var current = (binding is not null ? binding.CurrentValue : el.GetProp("value")).ToDisplayString();

                var errorBlock = CreateValidationErrorBlock(t);
                var selectedValue = current;
                var combo = new IntelligentSelectControl(
                    options.Select(o => (o.Value, o.Label)).ToList(),
                    current,
                    placeholder,
                    t,
                    chosenValue =>
                    {
                        selectedValue = chosenValue;
                        var chosen = OpenUIValue.FromString(chosenValue);
                        if (binding is not null) ctx.SetState(binding.StateName, chosen);
                        ctx.SetFormField(fieldKey, chosen, "Select");
                        ValidateAndShow(chosen, rules, errorBlock);
                    },
                    tag: $"iui-select:{fieldKey}");

                RegisterFormValidator(ctx, $"select:{fieldKey}", () =>
                {
                    var chosen = OpenUIValue.FromString(selectedValue ?? string.Empty);
                    return ValidateAndShow(chosen, rules, errorBlock);
                });

                return WrapField(label, combo, errorBlock, t, required: IsRequiredRule(rules, ctx));
            },
            group: "Inputs");

        // 28. SegmentedControl(value, options, block?)
        lib.Register("SegmentedControl",
            "Segmented pill tab/option selector bound to `$state`.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "(string | {value: string, label: string})[]", IsRequired: true),
                new("block", "boolean")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var binding = el.GetBinding("value");
                var options = ParseOptions(el.GetProp("options"));
                var block = el.GetBool("block");
                var current = (binding is not null ? binding.CurrentValue : el.GetProp("value")).ToDisplayString();

                Panel container;
                if (block && options.Count > 0)
                {
                    var grid = new Grid();
                    for (var i = 0; i < options.Count; i++)
                        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                    container = grid;
                }
                else
                {
                    container = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
                }

                var itemControls = new List<(Border PillWrap, Button Btn, TextBlock Label, string Value)>(options.Count);

                void ApplyActiveStates(string activeVal, OpenUIRenderContext activeCtx)
                {
                    var theme = activeCtx.Theme;
                    foreach (var (pw, b, lbl, val) in itemControls)
                    {
                        var isAct = string.Equals(val, activeVal, StringComparison.Ordinal);
                        lbl.FontWeight = isAct ? FontWeight.Medium : FontWeight.Normal;
                        b.Background = OpenUITheme.Brush(isAct ? theme.Surface : Colors.Transparent);
                        b.Foreground = OpenUITheme.Brush(isAct ? theme.TextPrimary : theme.TextSecondary);
                        b.BorderThickness = new Thickness(isAct ? 1 : 0);
                        b.BorderBrush = OpenUITheme.Brush(isAct ? theme.BorderDefault : Colors.Transparent);
                        OpenUIControlChrome.ApplyInteractiveStyles(
                            b,
                            normalBg: isAct ? theme.Surface : Colors.Transparent,
                            hoverBg: isAct ? theme.Surface : Colors.Transparent,
                            pressedBg: isAct ? theme.Surface : Colors.Transparent,
                            normalFg: isAct ? theme.TextPrimary : theme.TextSecondary,
                            hoverFg: theme.TextPrimary);
                        pw.BoxShadow = isAct ? theme.PillShadow : default;
                    }
                }

                for (var i = 0; i < options.Count; i++)
                {
                    var opt = options[i];
                    var active = string.Equals(opt.Value, current, StringComparison.Ordinal);
                    var lbl = new TextBlock
                    {
                        Text = opt.Label,
                        FontSize = 13,
                        FontWeight = active ? FontWeight.Medium : FontWeight.Normal,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    var btn = OpenUIControlChrome.CreateStyledButton(
                        lbl,
                        normalBg: active ? t.Surface : Colors.Transparent,
                        hoverBg: active ? t.Surface : Colors.Transparent,
                        pressedBg: active ? t.Surface : Colors.Transparent,
                        fg: active ? t.TextPrimary : t.TextSecondary,
                        hoverFg: t.TextPrimary,
                        border: active ? t.BorderDefault : Colors.Transparent,
                        cornerRadius: new CornerRadius(999),
                        borderThickness: new Thickness(active ? 1 : 0),
                        padding: new Thickness(14, 6),
                        minHeight: 30,
                        isEnabled: true,
                        horizontalAlignment: block ? HorizontalAlignment.Stretch : HorizontalAlignment.Left);
                    var pillWrap = new Border
                    {
                        CornerRadius = new CornerRadius(999),
                        BoxShadow = active ? t.PillShadow : default,
                        Child = btn
                    };
                    var captured = opt.Value;
                    btn.Click += (_, _) =>
                    {
                        var val = OpenUIValue.FromString(captured);
                        if (binding is not null) ctx.SetState(binding.StateName, val);
                        ctx.SetFormField(binding?.StateName ?? "segmented", val, "SegmentedControl");
                    };
                    if (container is Grid g) Grid.SetColumn(pillWrap, i);
                    container.Children.Add(pillWrap);
                    itemControls.Add((pillWrap, btn, lbl, opt.Value));
                }

                Control innerContent = container;
                if (!block)
                {
                    var segScroll = new ScrollViewer
                    {
                        HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
                        VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                        Content = container
                    };
                    segScroll.AddHandler(Control.RequestBringIntoViewEvent, (_, e) => e.Handled = true);
                    segScroll.AddHandler(global::Avalonia.Input.InputElement.PointerWheelChangedEvent, (_, e) =>
                    {
                        var maxX = Math.Max(0.0, segScroll.Extent.Width - segScroll.Viewport.Width);
                        if (maxX <= 1.0) return;
                        if (!e.KeyModifiers.HasFlag(global::Avalonia.Input.KeyModifiers.Shift) && Math.Abs(e.Delta.X) <= 0.01) return;
                        var dx = Math.Abs(e.Delta.X) > 0.01 ? -e.Delta.X * 40.0 : -e.Delta.Y * 40.0;
                        segScroll.Offset = new Vector(Math.Clamp(segScroll.Offset.X + dx, 0.0, maxX), 0.0);
                        e.Handled = true;
                    }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
                    innerContent = segScroll;
                }

                var outer = new Border
                {
                    Background = OpenUITheme.Brush(t.SurfaceSunk),
                    CornerRadius = new CornerRadius(999),
                    Padding = new Thickness(3),
                    HorizontalAlignment = block ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
                    Child = innerContent
                };

                return OpenUIRenderContext.WithPatcher(outer, (nextEl, nextCtx) =>
                {
                    var nextOpts = ParseOptions(nextEl.GetProp("options"));
                    if (nextEl.GetBool("block") != block || nextOpts.Count != itemControls.Count)
                        return false;
                    for (var i = 0; i < nextOpts.Count; i++)
                    {
                        if (!string.Equals(nextOpts[i].Value, itemControls[i].Value, StringComparison.Ordinal))
                            return false;
                        itemControls[i].Label.Text = nextOpts[i].Label;
                    }
                    var nextBind = nextEl.GetBinding("value");
                    binding = nextBind;
                    ctx = nextCtx;
                    var nextVal = (nextBind is not null ? nextBind.CurrentValue : nextEl.GetProp("value")).ToDisplayString();
                    outer.Background = OpenUITheme.Brush(nextCtx.Theme.SurfaceSunk);
                    ApplyActiveStates(nextVal, nextCtx);
                    return true;
                });
            },
            group: "Inputs");

        // 29. Slider(value, min, max, step?, label?, unit?, marks?)
        lib.Register("Slider",
            "Numeric range slider with unit formatting and optional marks.",
            [
                new("value", "number", IsRequired: true, IsBindable: true),
                new("min", "number", IsRequired: true),
                new("max", "number", IsRequired: true),
                new("step", "number"),
                new("label", "string"),
                new("unit", "string"),
                new("marks", "{value: number, label: string}[]")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var binding = el.GetBinding("value");
                var min = el.GetNumber("min", 0);
                var max = el.GetNumber("max", Math.Max(100, min));
                if (!double.IsFinite(min)) min = 0;
                if (!double.IsFinite(max)) max = Math.Max(100, min);
                if (max < min) (min, max) = (max, min);
                var step = el.GetNumber("step", 1);
                if (!double.IsFinite(step) || step <= 0) step = 1;
                var label = el.GetString("label");
                var unit = el.GetString("unit") ?? string.Empty;
                var rawVal = binding is not null ? binding.CurrentValue.ToNumber() : el.GetNumber("value", min);
                var val = Math.Clamp(double.IsFinite(rawVal) ? rawVal : min, min, max);
                var isCurrencyPrefix = unit.StartsWith('$') || unit.StartsWith('€') || unit.StartsWith('£') || unit.StartsWith('¥') || unit.StartsWith('₹');

                string FormatVal(double n)
                {
                    var rounded = Math.Round(n, 2);
                    var numStr = rounded.ToString("N2", CultureInfo.GetCultureInfo("en-US"));
                    if (numStr.Contains('.'))
                        numStr = numStr.TrimEnd('0').TrimEnd('.');
                    if (string.IsNullOrEmpty(unit)) return numStr;
                    return isCurrencyPrefix ? $"{unit}{numStr}" : $"{numStr}{unit}";
                }

                var valueText = new TextBlock
                {
                    Text = FormatVal(val),
                    FontSize = 12,
                    FontWeight = FontWeight.Medium,
                    Foreground = OpenUITheme.Brush(t.TextPrimary)
                };

                var header = new DockPanel { LastChildFill = false };
                if (!string.IsNullOrWhiteSpace(label))
                {
                    var lbl = new TextBlock
                    {
                        Text = label,
                        FontSize = 13,
                        Foreground = OpenUITheme.Brush(t.TextPrimary)
                    };
                    DockPanel.SetDock(lbl, Dock.Left);
                    header.Children.Add(lbl);
                }
                DockPanel.SetDock(valueText, Dock.Right);
                header.Children.Add(valueText);

                var slider = new IntelligentSliderControl(
                    min,
                    max,
                    step,
                    val,
                    t,
                    snapped =>
                    {
                        valueText.Text = FormatVal(snapped);
                        var next = OpenUIValue.FromNumber(snapped);
                        if (binding is not null) ctx.SetState(binding.StateName, next);
                        ctx.SetFormField(binding?.StateName ?? label ?? "slider", next, "Slider");
                    },
                    tag: $"iui-slider:{binding?.StateName ?? label ?? "slider"}");

                var stack = new StackPanel { Spacing = 2 };
                if (!string.IsNullOrWhiteSpace(label) || !string.IsNullOrEmpty(unit))
                    stack.Children.Add(header);
                stack.Children.Add(slider);

                if (el.GetProp("marks") is OpenUIArray marksArr && marksArr.Items.Count > 0)
                {
                    var markRow = new Grid();
                    for (var i = 0; i < marksArr.Items.Count; i++)
                        markRow.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                    for (var i = 0; i < marksArr.Items.Count; i++)
                    {
                        var mLabel = marksArr.Items[i] is OpenUIObject mo
                            ? mo.Get("label").ToDisplayString()
                            : marksArr.Items[i].ToDisplayString();
                        var tb = new TextBlock
                        {
                            Text = mLabel,
                            FontSize = 11,
                            Foreground = OpenUITheme.Brush(t.TextMuted),
                            HorizontalAlignment = i == 0 ? HorizontalAlignment.Left
                                : i == marksArr.Items.Count - 1 ? HorizontalAlignment.Right
                                : HorizontalAlignment.Center
                        };
                        Grid.SetColumn(tb, i);
                        markRow.Children.Add(tb);
                    }
                    stack.Children.Add(markRow);
                }

                return OpenUIRenderContext.WithPatcher(stack, (nextEl, _) =>
                {
                    var nBinding = nextEl.GetBinding("value");
                    var nMin = nextEl.GetNumber("min", 0);
                    var nMax = nextEl.GetNumber("max", Math.Max(100, nMin));
                    if (!double.IsFinite(nMin)) nMin = 0;
                    if (!double.IsFinite(nMax)) nMax = Math.Max(100, nMin);
                    if (nMax < nMin) (nMin, nMax) = (nMax, nMin);
                    var nStep = nextEl.GetNumber("step", 1);
                    if (!double.IsFinite(nStep) || nStep <= 0) nStep = 1;
                    if (!string.Equals(nBinding?.StateName, binding?.StateName, StringComparison.Ordinal) ||
                        Math.Abs(nMin - min) > 1e-9 ||
                        Math.Abs(nMax - max) > 1e-9 ||
                        Math.Abs(nStep - step) > 1e-9 ||
                        !string.Equals(nextEl.GetString("label"), label, StringComparison.Ordinal) ||
                        !string.Equals(nextEl.GetString("unit") ?? string.Empty, unit, StringComparison.Ordinal))
                    {
                        return false;
                    }

                    var nextVal = nBinding is not null ? nBinding.CurrentValue.ToNumber() : nextEl.GetNumber("value", nMin);
                    var clamped = Math.Clamp(double.IsFinite(nextVal) ? nextVal : nMin, nMin, nMax);
                    valueText.Text = FormatVal(clamped);
                    slider.SyncValue(clamped);
                    return true;
                });
            },
            group: "Inputs");

        // 30. Checkbox(checked, label, lineThrough?, rules?)
        lib.Register("Checkbox",
            "Boolean checkbox with optional strikethrough when checked.",
            [
                new("checked", "boolean", IsRequired: true, IsBindable: true),
                new("label", "string", IsRequired: true),
                new("lineThrough", "boolean"),
                new("rules", "Rules")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var curBinding = el.GetBinding("checked");
                var curLabel = el.GetString("label") ?? string.Empty;
                var curLineThrough = el.GetBool("lineThrough");
                var curRules = el.GetObject("rules");
                var isChecked = curBinding is not null ? curBinding.CurrentValue.ToBool() : el.GetBool("checked");
                var fieldKey = curBinding?.StateName ?? curLabel;

                var checkGlyph = OpenUIControlChrome.CreateLucideIcon("check", 12, t.PrimaryActionFg, LookupIconGlyph);
                checkGlyph.IsVisible = isChecked;
                var box = new Border
                {
                    Width = 17,
                    Height = 17,
                    CornerRadius = new CornerRadius(3),
                    BorderThickness = new Thickness(1.25),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = checkGlyph
                };

                var labelText = new TextBlock
                {
                    Text = curLabel,
                    FontSize = 15,
                    LineHeight = 22.5,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(box, 0);
                Grid.SetColumn(labelText, 1);

                var row = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                    ColumnSpacing = 9,
                    MinHeight = 28,
                    Background = Brushes.Transparent,
                    Cursor = OpenUIControlChrome.SafeHandCursor(),
                    Focusable = true,
                    Children = { box, labelText }
                };

                void ApplyCheckboxVisual()
                {
                    box.Background = OpenUITheme.Brush(isChecked ? t.TextPrimary : Colors.Transparent);
                    box.BorderBrush = OpenUITheme.Brush(isChecked ? t.TextPrimary : t.TextSecondary);
                    checkGlyph.IsVisible = isChecked;
                    labelText.Foreground = OpenUITheme.Brush(isChecked && curLineThrough ? t.TextSecondary : t.TextPrimary);
                    labelText.TextDecorations = isChecked && curLineThrough ? TextDecorations.Strikethrough : null;
                }
                ApplyCheckboxVisual();

                var errorDisplay = CreateValidationErrorBlock(t);
                void ToggleChecked()
                {
                    isChecked = !isChecked;
                    ApplyCheckboxVisual();
                    ClearValidationError(errorDisplay);
                    var val = OpenUIValue.FromBool(isChecked);
                    if (curBinding is not null) ctx.SetState(curBinding.StateName, val);
                    ctx.SetFormField(fieldKey, val, "Checkbox");
                }

                row.PointerPressed += (_, e) =>
                {
                    if (!e.GetCurrentPoint(row).Properties.IsLeftButtonPressed) return;
                    ToggleChecked();
                    e.Handled = true;
                };
                row.KeyDown += (_, e) =>
                {
                    if (e.Key is Key.Space or Key.Enter)
                    {
                        ToggleChecked();
                        e.Handled = true;
                    }
                };

                var validatorKey = $"checkbox:{fieldKey}";
                Func<bool> validator = () => ValidateAndShow(OpenUIValue.FromBool(isChecked), curRules, errorDisplay);
                RegisterFormValidator(ctx, validatorKey, validator);

                var field = WrapField(null, row, errorDisplay, t);
                return OpenUIRenderContext.WithPatcher(field, (nextEl, nextCtx) =>
                {
                    curBinding = nextEl.GetBinding("checked");
                    curLabel = nextEl.GetString("label") ?? string.Empty;
                    curLineThrough = nextEl.GetBool("lineThrough");
                    curRules = nextEl.GetObject("rules");
                    isChecked = curBinding is not null ? curBinding.CurrentValue.ToBool() : nextEl.GetBool("checked");
                    fieldKey = curBinding?.StateName ?? curLabel;
                    labelText.Text = curLabel;
                    ApplyCheckboxVisual();
                    RegisterFormValidator(nextCtx, validatorKey, validator);
                    return true;
                });
            },
            group: "Inputs");

        // 31. RadioGroup(value, options, label?, variant?, rules?)
        lib.Register("RadioGroup",
            "Single-choice option selector rendered as list, pills, or selectable cards.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("options", "(string | {value: string, label: string, description?: string})[]", IsRequired: true),
                new("label", "string"),
                new("variant", "\"list\" | \"pills\" | \"cards\""),
                new("rules", "Rules")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var binding = el.GetBinding("value");
                var options = ParseOptions(el.GetProp("options"));
                var label = el.GetString("label");
                var variant = (el.GetString("variant") ?? "list").ToLowerInvariant();
                var rules = el.GetObject("rules");
                var fieldKey = binding?.StateName ?? label ?? "radiogroup";
                var current = (binding is not null ? binding.CurrentValue : el.GetProp("value")).ToDisplayString();

                var errorBlock = CreateValidationErrorBlock(t);
                void SelectValue(string val)
                {
                    current = val;
                    var ov = OpenUIValue.FromString(val);
                    if (binding is not null) ctx.SetState(binding.StateName, ov);
                    ctx.SetFormField(fieldKey, ov, "RadioGroup");
                    ValidateAndShow(ov, rules, errorBlock);
                }

                Control control;
                if (variant == "pills")
                {
                    var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
                    foreach (var opt in options)
                    {
                        var selected = string.Equals(opt.Value, current, StringComparison.Ordinal);
                        var pill = new Button
                        {
                            Content = opt.Label,
                            FontSize = 12.5,
                            FontWeight = selected ? FontWeight.SemiBold : FontWeight.Normal,
                            Padding = new Thickness(12, 6),
                            Margin = new Thickness(0, 0, 8, 8),
                            CornerRadius = new CornerRadius(999),
                            Background = OpenUITheme.Brush(selected ? t.PrimaryActionBg : t.SurfaceSunk),
                            Foreground = OpenUITheme.Brush(selected ? t.PrimaryActionFg : t.TextPrimary),
                            BorderBrush = OpenUITheme.Brush(selected ? t.PrimaryActionBg : t.BorderDefault),
                            BorderThickness = new Thickness(1),
                            Cursor = OpenUIControlChrome.SafeHandCursor()
                        };
                        var captured = opt.Value;
                        pill.Click += (_, _) => SelectValue(captured);
                        wrap.Children.Add(pill);
                    }
                    control = wrap;
                }
                else if (variant == "cards")
                {
                    // Responsive 2-column grid matching OptionCards `repeat(auto-fill, minmax(200px, 1fr))`
                    var cols = options.Count >= 2 ? 2 : 1;
                    var rowsCount = (int)Math.Ceiling(options.Count / (double)cols);
                    var grid = new Grid();
                    for (var c = 0; c < cols; c++)
                        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                    for (var r = 0; r < rowsCount; r++)
                        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

                    var selectedFill = Color.FromArgb(t.IsDark ? (byte)28 : (byte)20, t.TextPrimary.R, t.TextPrimary.G, t.TextPrimary.B);
                    for (var i = 0; i < options.Count; i++)
                    {
                        var opt = options[i];
                        var selected = string.Equals(opt.Value, current, StringComparison.Ordinal);
                        var inner = new StackPanel { Spacing = 4 };
                        inner.Children.Add(new TextBlock
                        {
                            Text = opt.Label,
                            FontSize = 15,
                            FontWeight = FontWeight.Medium,
                            Foreground = OpenUITheme.Brush(t.TextPrimary),
                            TextWrapping = TextWrapping.Wrap
                        });
                        if (!string.IsNullOrWhiteSpace(opt.Description))
                        {
                            inner.Children.Add(new TextBlock
                            {
                                Text = opt.Description,
                                FontSize = 14,
                                Foreground = OpenUITheme.Brush(t.TextSecondary),
                                TextWrapping = TextWrapping.Wrap
                            });
                        }

                        var rIdx = i / cols;
                        var cIdx = i % cols;
                        var card = new Border
                        {
                            Background = OpenUITheme.Brush(selected ? selectedFill : Colors.Transparent),
                            BorderBrush = OpenUITheme.Brush(selected ? t.PrimaryActionBg : t.BorderDefault),
                            BorderThickness = new Thickness(selected ? 2 : 1),
                            CornerRadius = t.RadiusLg,
                            Padding = new Thickness(16, 14),
                            Margin = new Thickness(cIdx == 0 ? 0 : 4, rIdx == 0 ? 0 : 4, cIdx == cols - 1 ? 0 : 4, rIdx == rowsCount - 1 ? 0 : 4),
                            Cursor = OpenUIControlChrome.SafeHandCursor(),
                            Child = inner
                        };
                        var captured = opt.Value;
                        card.PointerPressed += (_, _) => SelectValue(captured);
                        Grid.SetRow(card, rIdx);
                        Grid.SetColumn(card, cIdx);
                        grid.Children.Add(card);
                    }
                    control = grid;
                }
                else
                {
                    var stack = new StackPanel { Spacing = 6 };
                    var groupName = $"iui_radio_{fieldKey}_{Guid.NewGuid():N}";
                    foreach (var opt in options)
                    {
                        var rb = new RadioButton
                        {
                            GroupName = groupName,
                            IsChecked = string.Equals(opt.Value, current, StringComparison.Ordinal),
                            Content = string.IsNullOrWhiteSpace(opt.Description)
                                ? opt.Label
                                : $"{opt.Label} — {opt.Description}"
                        };
                        var captured = opt.Value;
                        rb.IsCheckedChanged += (_, _) =>
                        {
                            if (rb.IsChecked == true) SelectValue(captured);
                        };
                        stack.Children.Add(rb);
                    }
                    control = stack;
                }

                RegisterFormValidator(ctx, $"radiogroup:{fieldKey}", () => ValidateAndShow(OpenUIValue.FromString(current), rules, errorBlock));
                return WrapField(label, control, errorBlock, t, required: IsRequiredRule(rules, ctx));
            },
            group: "Inputs");

        // 32. DatePicker(value, label?, min?, max?, rules?)
        lib.Register("DatePicker",
            "Calendar date selector bound to an ISO `YYYY-MM-DD` string.",
            [
                new("value", "string", IsRequired: true, IsBindable: true),
                new("label", "string"),
                new("min", "string"),
                new("max", "string"),
                new("rules", "Rules")
            ],
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var curBinding = el.GetBinding("value");
                var curLabel = el.GetString("label");
                var curMin = el.GetString("min");
                var curMax = el.GetString("max");
                var curRules = el.GetObject("rules");
                var fieldKey = curBinding?.StateName ?? curLabel ?? "datepicker";
                var current = (curBinding is not null ? curBinding.CurrentValue : el.GetProp("value")).ToDisplayString();

                var errorDisplay = CreateValidationErrorBlock(t);
                var picker = new IntelligentDatePickerControl(
                    current,
                    t,
                    iso =>
                    {
                        var rangeErr = GetDateRangeError(iso, curMin, curMax);
                        if (!string.IsNullOrEmpty(rangeErr))
                        {
                            errorDisplay.Message.Text = rangeErr;
                            errorDisplay.Container.IsVisible = true;
                            errorDisplay.SetInvalid?.Invoke(true);
                            return;
                        }
                        ClearValidationError(errorDisplay);
                        var ov = OpenUIValue.FromString(iso);
                        if (curBinding is not null) ctx.SetState(curBinding.StateName, ov);
                        ctx.SetFormField(fieldKey, ov, "DatePicker");
                    },
                    tag: $"iui-datepicker:{fieldKey}");
                errorDisplay.SetInvalid = picker.SetInvalid;

                var validatorKey = $"datepicker:{fieldKey}";
                Func<bool> validator = () => ValidateAndShow(OpenUIValue.FromString(picker.CurrentIsoDate), curRules, errorDisplay);
                RegisterFormValidator(ctx, validatorKey, validator);

                var field = WrapField(curLabel, picker, errorDisplay, t, required: IsRequiredRule(curRules, ctx));
                return OpenUIRenderContext.WithPatcher(field, (nextEl, nextCtx) =>
                {
                    var nextLabel = nextEl.GetString("label");
                    var nextRules = nextEl.GetObject("rules");
                    if (!string.Equals(nextLabel, curLabel, StringComparison.Ordinal) ||
                        IsRequiredRule(nextRules, nextCtx) != IsRequiredRule(curRules, ctx))
                    {
                        return false;
                    }

                    curBinding = nextEl.GetBinding("value");
                    curMin = nextEl.GetString("min");
                    curMax = nextEl.GetString("max");
                    curRules = nextRules;
                    fieldKey = curBinding?.StateName ?? nextLabel ?? "datepicker";

                    var nextVal = (curBinding is not null ? curBinding.CurrentValue : nextEl.GetProp("value")).ToDisplayString();
                    picker.SyncExternalDate(nextVal);
                    RegisterFormValidator(nextCtx, validatorKey, validator);
                    return true;
                });
            },
            group: "Inputs");

        // 33. Timer(seconds, label?)
        lib.Register("Timer",
            "Live interactive countdown or stopwatch timer bound to seconds.",
            [
                new("seconds", "number", IsRequired: true, IsBindable: true),
                new("label", "string")
            ],
            (el, ctx) =>
            {
                var binding = el.GetBinding("seconds");
                var label = el.GetString("label");
                var current = binding is not null ? binding.CurrentValue.ToNumber() : el.GetNumber("seconds", 60);
                var key = binding?.StateName ?? label ?? "timer";
                var timer = new TimerControl(key, current, label, ctx.Theme, nextSeconds =>
                {
                    if (binding is not null)
                        ctx.SetState(binding.StateName, OpenUIValue.FromNumber(nextSeconds));
                });
                return OpenUIRenderContext.WithPatcher(timer, (nextEl, _) =>
                {
                    var nBinding = nextEl.GetBinding("seconds");
                    var nLabel = nextEl.GetString("label");
                    if (!string.Equals(nBinding?.StateName, binding?.StateName, StringComparison.Ordinal) ||
                        !string.Equals(nLabel, label, StringComparison.Ordinal))
                    {
                        return false;
                    }

                    var nextVal = nBinding is not null ? nBinding.CurrentValue.ToNumber() : nextEl.GetNumber("seconds", 60);
                    timer.SyncExternalSeconds(nextVal);
                    return true;
                });
            },
            group: "Inputs");

        // 34. Form(children)
        lib.Register("Form",
            "Form container grouping validated inputs and submit actions.",
            [new("children", "Node[]", IsRequired: true)],
            (el, ctx) =>
            {
                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 20 };
                var scope = new FormScope("form", stack);
                var childCtx = ctx.WithForm(scope);
                childCtx.ReconcilePanel(stack, el.GetProp("children"));
                return OpenUIRenderContext.WithPatcher(stack, (nextEl, nextCtx) =>
                {
                    nextCtx.WithForm(scope).ReconcilePanel(stack, nextEl.GetProp("children"));
                    return true;
                });
            },
            group: "Inputs");
    }

    private static (Color Bg, Color Fg, Color Border) ResolveButtonColors(OpenUITheme t, string variant, string color)
    {
        var (solidBg, solidFg, softBg, softFg) = color switch
        {
            "danger" => (t.DangerFg, Colors.White, t.DangerBg, t.DangerFg),
            "success" => (t.SuccessFg, Colors.White, t.SuccessBg, t.SuccessFg),
            _ => (t.PrimaryActionBg, t.PrimaryActionFg, t.SurfaceSunk, t.TextPrimary)
        };

        return variant switch
        {
            "outline" => (Colors.Transparent, color == "primary" ? t.TextPrimary : softFg, t.BorderInteractive),
            "soft" => (softBg, softFg, Colors.Transparent),
            "ghost" => (Colors.Transparent, color == "primary" ? t.TextPrimary : softFg, Colors.Transparent),
            _ => (solidBg, solidFg, solidBg)
        };
    }

    private static List<OptionItem> ParseOptions(OpenUIValue value)
    {
        var list = new List<OptionItem>();
        if (value is not OpenUIArray arr) return list;
        foreach (var item in arr.Items)
        {
            if (item is OpenUIObject obj)
            {
                var val = obj.Get("value").ToDisplayString();
                var lbl = obj.Get("label") is OpenUINull ? val : obj.Get("label").ToDisplayString();
                var desc = obj.Get("description") is OpenUINull ? null : obj.Get("description").ToDisplayString();
                list.Add(new OptionItem(val, lbl, desc));
            }
            else
            {
                var s = item.ToDisplayString();
                list.Add(new OptionItem(s, s, null));
            }
        }
        return list;
    }

    private static Control BuildTextInputField(OpenUINode el, OpenUIRenderContext ctx, bool isTextArea)
    {
        var t = ctx.Theme;
        var curBinding = el.GetBinding("value");
        var curLabel = el.GetString("label");
        var curType = isTextArea ? "text" : (el.GetString("type") ?? "text").ToLowerInvariant();
        var curPlaceholder = el.GetString("placeholder");
        var rows = isTextArea ? Math.Clamp((int)el.GetNumber("rows", 3), 2, 20) : 1;
        var curRules = el.GetObject("rules");
        var curStreaming = ctx.IsStreaming;
        var defaultKey = isTextArea ? "textarea" : "input";
        var curKey = curBinding?.StateName ?? curLabel ?? defaultKey;

        var currentVal = curBinding is not null ? curBinding.CurrentValue : el.GetProp("value");
        var lastText = currentVal is OpenUINull ? string.Empty : currentVal.ToDisplayString();

        var errorDisplay = CreateValidationErrorBlock(t);
        var (chrome, tb, setInvalid) = CreateTextBoxFieldChrome(
            t,
            minHeight: isTextArea ? rows * 24 + 16 : 40,
            verticalContentAlignment: isTextArea ? VerticalAlignment.Top : VerticalAlignment.Center,
            acceptsReturn: isTextArea,
            textWrapping: isTextArea ? TextWrapping.Wrap : TextWrapping.NoWrap);
        errorDisplay.SetInvalid = setInvalid;

        tb.Text = lastText;
        tb.PlaceholderText = curPlaceholder;
        tb.Tag = $"iui-{defaultKey}:{curKey}";

        OpenUIValue ParseValue(string text) =>
            !isTextArea && curType == "number" &&
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var num)
                ? OpenUIValue.FromNumber(num)
                : OpenUIValue.FromString(text);

        var componentType = isTextArea ? "TextArea" : "Input";
        var updating = false;
        tb.TextChanged += (_, _) =>
        {
            if (updating) return;
            var text = tb.Text ?? string.Empty;
            if (string.Equals(text, lastText, StringComparison.Ordinal)) return;
            lastText = text;
            updating = true;
            try
            {
                ClearValidationError(errorDisplay);
                var nextVal = ParseValue(text);
                if (curBinding is not null) ctx.SetState(curBinding.StateName, nextVal);
                ctx.SetFormField(curKey, nextVal, componentType);
            }
            finally
            {
                updating = false;
            }
        };
        tb.LostFocus += (_, _) =>
        {
            if (!curStreaming)
                ValidateAndShow(ParseValue(tb.Text ?? string.Empty), curRules, errorDisplay);
        };

        var validatorKey = $"{defaultKey}:{curKey}";
        Func<bool> validator = () => ValidateAndShow(ParseValue(tb.Text ?? string.Empty), curRules, errorDisplay);

        var field = WrapField(curLabel, chrome, errorDisplay, t, required: IsRequiredRule(curRules, ctx));
        RegisterFormValidator(ctx, validatorKey, field, validator);
        return OpenUIRenderContext.WithPatcher(field, (nextEl, nextCtx) =>
        {
            var nextLabel = nextEl.GetString("label");
            var nextRules = nextEl.GetObject("rules");
            var nextRows = isTextArea ? Math.Clamp((int)nextEl.GetNumber("rows", 3), 2, 20) : 1;
            if (!string.Equals(nextLabel, curLabel, StringComparison.Ordinal) ||
                nextRows != rows ||
                IsRequiredRule(nextRules, nextCtx) != IsRequiredRule(curRules, ctx))
            {
                return false;
            }

            curBinding = nextEl.GetBinding("value");
            curType = isTextArea ? "text" : (nextEl.GetString("type") ?? "text").ToLowerInvariant();
            curRules = nextRules;
            curStreaming = nextCtx.IsStreaming;
            var nextKey = curBinding?.StateName ?? nextLabel ?? defaultKey;
            if (!string.Equals(nextKey, curKey, StringComparison.Ordinal))
            {
                nextCtx.CurrentForm?.UnregisterValidator(validatorKey);
                curKey = nextKey;
                validatorKey = $"{defaultKey}:{curKey}";
                tb.Tag = $"iui-{defaultKey}:{curKey}";
            }

            var nextPlaceholder = nextEl.GetString("placeholder");
            if (!string.Equals(tb.PlaceholderText, nextPlaceholder, StringComparison.Ordinal))
                tb.PlaceholderText = nextPlaceholder;

            var nv = curBinding is not null ? curBinding.CurrentValue : nextEl.GetProp("value");
            var nextText = nv is OpenUINull ? string.Empty : nv.ToDisplayString();
            var currentText = tb.Text ?? string.Empty;
            var preserveNumericTyping = !isTextArea &&
                                        curType == "number" &&
                                        tb.IsFocused &&
                                        nv is OpenUINumber numVal &&
                                        double.TryParse(currentText, NumberStyles.Float, CultureInfo.InvariantCulture, out var typedNum) &&
                                        Math.Abs(typedNum - numVal.Value) < 1e-12;
            if (!preserveNumericTyping && !string.Equals(currentText, nextText, StringComparison.Ordinal))
            {
                updating = true;
                try
                {
                    lastText = nextText;
                    tb.Text = nextText;
                }
                finally
                {
                    updating = false;
                }
            }

            RegisterFormValidator(nextCtx, validatorKey, field, validator);
            return true;
        });
    }

    private sealed class FieldErrorDisplay
    {
        public required StackPanel Container { get; init; }
        public required TextBlock Message { get; init; }
        public Action<bool>? SetInvalid { get; set; }
    }

    private static (Border Chrome, TextBox TextBox, Action<bool> SetInvalid) CreateTextBoxFieldChrome(
        OpenUITheme t,
        double minHeight,
        VerticalAlignment verticalContentAlignment,
        bool acceptsReturn,
        TextWrapping textWrapping)
    {
        var ink = t.TextPrimary;
        var subtleFill = Color.FromArgb(t.IsDark ? (byte)8 : (byte)5, ink.R, ink.G, ink.B);
        var focusBorder = Color.FromArgb(t.IsDark ? (byte)82 : (byte)76, ink.R, ink.G, ink.B);

        var tb = new TextBox
        {
            AcceptsReturn = acceptsReturn,
            TextWrapping = textWrapping,
            MinHeight = minHeight,
            Padding = new Thickness(12, 8),
            FontSize = 15.5,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(10),
            Foreground = OpenUITheme.Brush(ink),
            PlaceholderForeground = OpenUITheme.Brush(t.TextSecondary),
            VerticalContentAlignment = verticalContentAlignment
        };

        foreach (var selector in new Func<Selector?, Selector>[]
        {
            x => x.OfType<TextBox>(),
            x => x.OfType<TextBox>().Class(":pointerover"),
            x => x.OfType<TextBox>().Class(":focus"),
        })
        {
            var s = new Style(x => selector(x).Template().OfType<Border>().Name("PART_BorderElement"));
            s.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent));
            s.Setters.Add(new Setter(Border.BorderBrushProperty, Brushes.Transparent));
            s.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(0)));
            tb.Styles.Add(s);
        }

        var isInvalid = false;
        var chrome = new Border
        {
            Background = OpenUITheme.Brush(subtleFill),
            BorderBrush = OpenUITheme.Brush(t.BorderInteractive),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Child = tb
        };

        void UpdateBorder()
        {
            chrome.BorderBrush = OpenUITheme.Brush(
                isInvalid ? t.DangerFg : tb.IsFocused ? focusBorder : t.BorderInteractive);
        }

        tb.GotFocus += (_, _) => UpdateBorder();
        tb.LostFocus += (_, _) => UpdateBorder();
        chrome.PointerPressed += (_, e) =>
        {
            if (!tb.IsFocused) tb.Focus();
        };

        return (chrome, tb, invalid =>
        {
            if (isInvalid != invalid)
            {
                isInvalid = invalid;
                UpdateBorder();
            }
        });
    }

    private static string? GetDateRangeError(string iso, string? min, string? max)
    {
        if (string.IsNullOrEmpty(iso)) return null;
        var enUs = CultureInfo.GetCultureInfo("en-US");
        if (!string.IsNullOrWhiteSpace(min) &&
            DateTime.TryParseExact(min, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var minDate) &&
            string.CompareOrdinal(iso, min) < 0)
        {
            return $"Choose {minDate.ToString("MMM d, yyyy", enUs)} or later";
        }
        if (!string.IsNullOrWhiteSpace(max) &&
            DateTime.TryParseExact(max, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var maxDate) &&
            string.CompareOrdinal(iso, max) > 0)
        {
            return $"Choose {maxDate.ToString("MMM d, yyyy", enUs)} or earlier";
        }
        return null;
    }

    private static bool IsRequiredRule(OpenUIObject? rules, OpenUIRenderContext ctx) =>
        ctx.CurrentForm is not null &&
        rules is not null &&
        rules.Properties.TryGetValue("required", out var req) &&
        req.ToBool();

    private static FieldErrorDisplay CreateValidationErrorBlock(OpenUITheme t)
    {
        var icon = OpenUIControlChrome.CreateLucideIcon("circle-alert", 14, t.DangerFg, LookupIconGlyph);
        icon.VerticalAlignment = VerticalAlignment.Center;
        var msg = new TextBlock
        {
            FontSize = 13,
            Foreground = OpenUITheme.Brush(t.DangerFg),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            IsVisible = false,
            Children = { icon, msg }
        };
        return new FieldErrorDisplay { Container = row, Message = msg };
    }

    private static void ClearValidationError(FieldErrorDisplay errorDisplay)
    {
        errorDisplay.Message.Text = string.Empty;
        errorDisplay.Container.IsVisible = false;
        errorDisplay.SetInvalid?.Invoke(false);
    }

    private static bool ValidateAndShow(OpenUIValue value, OpenUIObject? rules, FieldErrorDisplay errorDisplay)
    {
        var err = OpenUIValidator.Validate(value, rules);
        var hasError = !string.IsNullOrEmpty(err);
        errorDisplay.Message.Text = err ?? string.Empty;
        errorDisplay.Container.IsVisible = hasError;
        errorDisplay.SetInvalid?.Invoke(hasError);
        return !hasError;
    }

    private static void RegisterFormValidator(OpenUIRenderContext ctx, string key, Func<bool> validator) =>
        ctx.CurrentForm?.RegisterValidator(key, validator);

    private static void RegisterFormValidator(OpenUIRenderContext ctx, string key, Control owner, Func<bool> validator) =>
        ctx.CurrentForm?.RegisterValidator(key, owner, validator);

    private static Control WrapField(string? label, Control field, FieldErrorDisplay errorDisplay, OpenUITheme t, bool required = false)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 8 };
        if (!string.IsNullOrWhiteSpace(label))
        {
            var labelText = new TextBlock
            {
                Text = label,
                FontSize = 14,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(t.TextPrimary),
                TextWrapping = TextWrapping.Wrap
            };
            stack.Children.Add(required
                ? new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 2,
                    Children =
                    {
                        labelText,
                        new TextBlock
                        {
                            Text = "*",
                            FontSize = 14,
                            FontWeight = FontWeight.Medium,
                            Foreground = OpenUITheme.Brush(t.TextPrimary)
                        }
                    }
                }
                : labelText);
        }
        stack.Children.Add(field);
        stack.Children.Add(errorDisplay.Container);
        return stack;
    }
}
