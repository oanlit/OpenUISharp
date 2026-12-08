using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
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
                var (bg, fg, border) = ResolveButtonColors(t, variant, "primary");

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
                    cornerRadius: t.RadiusMd,
                    borderThickness: new Thickness(variant == "outline" ? 1 : 0),
                    padding: new Thickness(0),
                    minHeight: 34,
                    isEnabled: !ctx.IsStreaming);
                btn.Width = 34;
                btn.Height = 34;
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
                var radius = t.ResolveRadius(el.GetString("radius"), t.RadiusMd);

                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 6 };
                foreach (var child in ctx.RenderChildren(el.GetProp("children")))
                    stack.Children.Add(child);

                var bg = !string.IsNullOrWhiteSpace(bgStr)
                    ? t.ResolveBackgroundColor(bgStr, t.Surface)
                    : selected ? t.InfoBg : t.Surface;

                var border = new Border
                {
                    Background = OpenUITheme.Brush(bg),
                    BorderBrush = OpenUITheme.Brush(selected ? t.Accent : t.BorderDefault),
                    BorderThickness = new Thickness(selected ? 1.5 : 1),
                    CornerRadius = radius,
                    Padding = new Thickness(Math.Max(0, padding)),
                    Cursor = new Cursor(StandardCursorType.Hand),
                    Child = stack
                };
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
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var binding = el.GetBinding("value");
                var label = el.GetString("label");
                var inputType = (el.GetString("type") ?? "text").ToLowerInvariant();
                var placeholder = el.GetString("placeholder");
                var rules = el.GetObject("rules");
                var fieldKey = binding?.StateName ?? label ?? "input";

                var currentVal = binding is not null ? binding.CurrentValue : el.GetProp("value");
                var tb = new TextBox
                {
                    Text = currentVal is OpenUINull ? string.Empty : currentVal.ToDisplayString(),
                    PlaceholderText = placeholder,
                    Tag = $"iui-input:{fieldKey}",
                    CornerRadius = t.RadiusSm
                };

                var errorBlock = CreateValidationErrorBlock(t);
                var updating = false;
                tb.TextChanged += (_, _) =>
                {
                    if (updating) return;
                    updating = true;
                    try
                    {
                        var text = tb.Text ?? string.Empty;
                        OpenUIValue nextVal = inputType == "number" &&
                            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var num)
                            ? OpenUIValue.FromNumber(num)
                            : OpenUIValue.FromString(text);

                        if (binding is not null) ctx.SetState(binding.StateName, nextVal);
                        ctx.SetFormField(fieldKey, nextVal, "Input");
                        ValidateAndShow(nextVal, rules, errorBlock);
                    }
                    finally
                    {
                        updating = false;
                    }
                };

                RegisterFormValidator(ctx, () =>
                {
                    var v = OpenUIValue.FromString(tb.Text ?? string.Empty);
                    return ValidateAndShow(v, rules, errorBlock);
                });

                return WrapField(label, tb, errorBlock, t);
            },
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
            (el, ctx) =>
            {
                var t = ctx.Theme;
                var binding = el.GetBinding("value");
                var label = el.GetString("label");
                var placeholder = el.GetString("placeholder");
                var rows = Math.Clamp((int)el.GetNumber("rows", 3), 2, 12);
                var rules = el.GetObject("rules");
                var fieldKey = binding?.StateName ?? label ?? "textarea";

                var currentVal = binding is not null ? binding.CurrentValue : el.GetProp("value");
                var tb = new TextBox
                {
                    Text = currentVal is OpenUINull ? string.Empty : currentVal.ToDisplayString(),
                    PlaceholderText = placeholder,
                    AcceptsReturn = true,
                    TextWrapping = TextWrapping.Wrap,
                    MinHeight = rows * 24 + 14,
                    Tag = $"iui-textarea:{fieldKey}",
                    CornerRadius = t.RadiusSm
                };

                var errorBlock = CreateValidationErrorBlock(t);
                tb.TextChanged += (_, _) =>
                {
                    var nextVal = OpenUIValue.FromString(tb.Text ?? string.Empty);
                    if (binding is not null) ctx.SetState(binding.StateName, nextVal);
                    ctx.SetFormField(fieldKey, nextVal, "TextArea");
                    ValidateAndShow(nextVal, rules, errorBlock);
                };

                RegisterFormValidator(ctx, () => ValidateAndShow(OpenUIValue.FromString(tb.Text ?? string.Empty), rules, errorBlock));
                return WrapField(label, tb, errorBlock, t);
            },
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

                var combo = new ComboBox
                {
                    PlaceholderText = placeholder,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    ItemsSource = options.Select(o => o.Label).ToList()
                };
                var idx = options.FindIndex(o => string.Equals(o.Value, current, StringComparison.Ordinal));
                if (idx >= 0) combo.SelectedIndex = idx;

                var errorBlock = CreateValidationErrorBlock(t);
                combo.SelectionChanged += (_, _) =>
                {
                    if (combo.SelectedIndex < 0 || combo.SelectedIndex >= options.Count) return;
                    var chosen = OpenUIValue.FromString(options[combo.SelectedIndex].Value);
                    if (binding is not null) ctx.SetState(binding.StateName, chosen);
                    ctx.SetFormField(fieldKey, chosen, "Select");
                    ValidateAndShow(chosen, rules, errorBlock);
                };

                RegisterFormValidator(ctx, () =>
                {
                    var chosen = combo.SelectedIndex >= 0 && combo.SelectedIndex < options.Count
                        ? OpenUIValue.FromString(options[combo.SelectedIndex].Value)
                        : OpenUIValue.FromString(string.Empty);
                    return ValidateAndShow(chosen, rules, errorBlock);
                });

                return WrapField(label, combo, errorBlock, t);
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

                for (var i = 0; i < options.Count; i++)
                {
                    var opt = options[i];
                    var active = string.Equals(opt.Value, current, StringComparison.Ordinal);
                    var btn = OpenUIControlChrome.CreateStyledButton(
                        new TextBlock
                        {
                            Text = opt.Label,
                            FontSize = 13,
                            FontWeight = active ? FontWeight.Medium : FontWeight.Normal,
                            VerticalAlignment = VerticalAlignment.Center
                        },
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
                    var pillWrap = active
                        ? (Control)new Border
                        {
                            CornerRadius = new CornerRadius(999),
                            BoxShadow = t.PillShadow,
                            Child = btn
                        }
                        : btn;
                    var captured = opt.Value;
                    btn.Click += (_, _) =>
                    {
                        var val = OpenUIValue.FromString(captured);
                        if (binding is not null) ctx.SetState(binding.StateName, val);
                        ctx.SetFormField(binding?.StateName ?? "segmented", val, "SegmentedControl");
                    };
                    if (container is Grid g) Grid.SetColumn(pillWrap, i);
                    container.Children.Add(pillWrap);
                }

                return new Border
                {
                    Background = OpenUITheme.Brush(t.SurfaceSunk),
                    CornerRadius = new CornerRadius(999),
                    Padding = new Thickness(3),
                    HorizontalAlignment = block ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
                    Child = container
                };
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
                var max = el.GetNumber("max", 100);
                var step = el.GetNumber("step", 1);
                var label = el.GetString("label");
                var unit = el.GetString("unit") ?? string.Empty;
                var rawVal = binding is not null ? binding.CurrentValue.ToNumber() : el.GetNumber("value", min);
                var val = Math.Clamp(rawVal, min, max);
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
                    var nMax = nextEl.GetNumber("max", 100);
                    var nStep = nextEl.GetNumber("step", 1);
                    if (!string.Equals(nBinding?.StateName, binding?.StateName, StringComparison.Ordinal) ||
                        Math.Abs(nMin - min) > 1e-9 ||
                        Math.Abs(nMax - max) > 1e-9 ||
                        Math.Abs(nStep - step) > 1e-9 ||
                        !string.Equals(nextEl.GetString("label"), label, StringComparison.Ordinal) ||
                        !string.Equals(nextEl.GetString("unit"), unit, StringComparison.Ordinal))
                    {
                        return false;
                    }

                    var nextVal = nBinding is not null ? nBinding.CurrentValue.ToNumber() : nextEl.GetNumber("value", nMin);
                    var clamped = Math.Clamp(nextVal, nMin, nMax);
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
                var binding = el.GetBinding("checked");
                var label = el.GetString("label") ?? string.Empty;
                var lineThrough = el.GetBool("lineThrough");
                var rules = el.GetObject("rules");
                var isChecked = binding is not null ? binding.CurrentValue.ToBool() : el.GetBool("checked");
                var fieldKey = binding?.StateName ?? label;

                var text = new TextBlock
                {
                    Text = label,
                    FontSize = 13.5,
                    Foreground = OpenUITheme.Brush(isChecked && lineThrough ? t.TextMuted : t.TextPrimary),
                    TextDecorations = isChecked && lineThrough ? TextDecorations.Strikethrough : null,
                    TextWrapping = TextWrapping.Wrap
                };

                var cb = new CheckBox
                {
                    IsChecked = isChecked,
                    Content = text
                };
                var errorBlock = CreateValidationErrorBlock(t);
                cb.IsCheckedChanged += (_, _) =>
                {
                    var next = cb.IsChecked == true;
                    text.TextDecorations = next && lineThrough ? TextDecorations.Strikethrough : null;
                    text.Foreground = OpenUITheme.Brush(next && lineThrough ? t.TextMuted : t.TextPrimary);
                    var val = OpenUIValue.FromBool(next);
                    if (binding is not null) ctx.SetState(binding.StateName, val);
                    ctx.SetFormField(fieldKey, val, "Checkbox");
                    ValidateAndShow(val, rules, errorBlock);
                };

                RegisterFormValidator(ctx, () => ValidateAndShow(OpenUIValue.FromBool(cb.IsChecked == true), rules, errorBlock));
                return WrapField(null, cb, errorBlock, t);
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
                            Cursor = new Cursor(StandardCursorType.Hand)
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
                            Cursor = new Cursor(StandardCursorType.Hand),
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

                RegisterFormValidator(ctx, () => ValidateAndShow(OpenUIValue.FromString(current), rules, errorBlock));
                return WrapField(label, control, errorBlock, t);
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
                var binding = el.GetBinding("value");
                var label = el.GetString("label");
                var minStr = el.GetString("min");
                var maxStr = el.GetString("max");
                var rules = el.GetObject("rules");
                var fieldKey = binding?.StateName ?? label ?? "datepicker";
                var current = (binding is not null ? binding.CurrentValue : el.GetProp("value")).ToDisplayString();

                var picker = new CalendarDatePicker
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    PlaceholderText = "YYYY-MM-DD",
                    SelectedDateFormat = CalendarDatePickerFormat.Custom,
                    CustomDateFormatString = "yyyy-MM-dd"
                };

                if (DateTime.TryParse(current, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                    picker.SelectedDate = parsed;
                if (!string.IsNullOrWhiteSpace(minStr) && DateTime.TryParse(minStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var minDate))
                    picker.DisplayDateStart = minDate;
                if (!string.IsNullOrWhiteSpace(maxStr) && DateTime.TryParse(maxStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var maxDate))
                    picker.DisplayDateEnd = maxDate;

                var errorBlock = CreateValidationErrorBlock(t);
                picker.SelectedDateChanged += (_, _) =>
                {
                    var iso = picker.SelectedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
                    var ov = OpenUIValue.FromString(iso);
                    if (binding is not null) ctx.SetState(binding.StateName, ov);
                    ctx.SetFormField(fieldKey, ov, "DatePicker");
                    ValidateAndShow(ov, rules, errorBlock);
                };

                RegisterFormValidator(ctx, () =>
                {
                    var iso = picker.SelectedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
                    return ValidateAndShow(OpenUIValue.FromString(iso), rules, errorBlock);
                });

                return WrapField(label, picker, errorBlock, t);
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
                var scope = new FormScope("form");
                var childCtx = ctx.WithForm(scope);
                var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 12 };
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

    private static TextBlock CreateValidationErrorBlock(OpenUITheme t) => new()
    {
        FontSize = 11.5,
        Foreground = OpenUITheme.Brush(t.DangerFg),
        IsVisible = false,
        TextWrapping = TextWrapping.Wrap
    };

    private static bool ValidateAndShow(OpenUIValue value, OpenUIObject? rules, TextBlock errorBlock)
    {
        var err = OpenUIValidator.Validate(value, rules);
        errorBlock.Text = err ?? string.Empty;
        errorBlock.IsVisible = !string.IsNullOrEmpty(err);
        return string.IsNullOrEmpty(err);
    }

    private static void RegisterFormValidator(OpenUIRenderContext ctx, Func<bool> validator) =>
        ctx.CurrentForm?.RegisterValidator(validator);

    private static Control WrapField(string? label, Control field, TextBlock errorBlock, OpenUITheme t)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 5 };
        if (!string.IsNullOrWhiteSpace(label))
        {
            stack.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                FontWeight = FontWeight.Medium,
                Foreground = OpenUITheme.Brush(t.TextSecondary)
            });
        }
        stack.Children.Add(field);
        stack.Children.Add(errorBlock);
        return stack;
    }
}
