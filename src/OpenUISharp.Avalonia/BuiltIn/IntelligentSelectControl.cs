using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Native dropdown matching `@openuidev/react-components` `Select` (size="lg") inside the Intelligent UI kit:
/// subtle 2% ink fill + 12% interactive border, 10px radius, `8-1 / 12` padding, trailing chevron that rotates
/// on open, hover/open 4% highlight, and a rounded 14px canvas popup with 32px items (hover / checked = 4% ink).
/// </summary>
public sealed class IntelligentSelectControl : UserControl
{
    private readonly IReadOnlyList<(string Value, string Label)> _options;
    private readonly OpenUITheme _theme;
    private readonly Action<string> _onSelected;
    private readonly Border _trigger;
    private readonly TextBlock _valueText;
    private readonly Control _chevron;
    private readonly RotateTransform _chevronRotate = new();
    private readonly Popup _popup;
    private string? _selectedValue;
    private bool _hover;

    public IntelligentSelectControl(
        IReadOnlyList<(string Value, string Label)> options,
        string? selectedValue,
        string placeholder,
        OpenUITheme theme,
        Action<string> onSelected,
        string? tag = null,
        double fontSize = 15,
        CornerRadius? cornerRadius = null,
        Thickness? triggerPadding = null,
        double minWidth = 120)
    {
        _options = options;
        _theme = theme;
        _onSelected = onSelected;
        _selectedValue = selectedValue;
        Tag = tag;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        var selected = options.FirstOrDefault(o => string.Equals(o.Value, selectedValue, StringComparison.Ordinal));
        var hasSelection = selected.Value is not null;

        _valueText = new TextBlock
        {
            Text = hasSelection ? selected.Label : placeholder,
            FontSize = fontSize,
            Foreground = OpenUITheme.Brush(hasSelection ? theme.TextPrimary : theme.TextSecondary),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        _chevron = OpenUIControlChrome.CreateLucideIcon("chevron-down", 16, theme.TextSecondary);
        _chevron.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        _chevron.RenderTransform = _chevronRotate;
        _chevron.VerticalAlignment = VerticalAlignment.Center;

        var row = new DockPanel { LastChildFill = true };
        var chevronHost = new Border { Child = _chevron, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(chevronHost, Dock.Right);
        row.Children.Add(chevronHost);
        row.Children.Add(_valueText);

        _trigger = new Border
        {
            Padding = triggerPadding ?? new Thickness(12, 7),
            CornerRadius = cornerRadius ?? new CornerRadius(10),
            BorderThickness = new Thickness(1),
            MinWidth = minWidth,
            Cursor = OpenUIControlChrome.SafeHandCursor(),
            Background = Brushes.Transparent,
            Child = row,
            Focusable = true
        };
        ApplyTriggerVisual(isOpen: false);

        _trigger.PointerEntered += (_, _) => { _hover = true; ApplyTriggerVisual(_popup?.IsOpen == true); };
        _trigger.PointerExited += (_, _) => { _hover = false; ApplyTriggerVisual(_popup?.IsOpen == true); };
        _trigger.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(_trigger).Properties.IsLeftButtonPressed) return;
            Toggle();
            e.Handled = true;
        };
        _trigger.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Space or Key.Down)
            {
                Toggle();
                e.Handled = true;
            }
        };

        _popup = new Popup
        {
            PlacementTarget = _trigger,
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            VerticalOffset = 4,
            IsLightDismissEnabled = true,
            Child = BuildPopupContent()
        };
        _popup.Closed += (_, _) => ApplyTriggerVisual(isOpen: false);

        var host = new Grid();
        host.Children.Add(_trigger);
        host.Children.Add(_popup);
        Content = host;
    }

    private void Toggle()
    {
        if (_popup.IsOpen)
        {
            _popup.IsOpen = false;
            return;
        }

        _popup.Child = BuildPopupContent();
        _popup.IsOpen = true;
        ApplyTriggerVisual(isOpen: true);
    }

    private void ApplyTriggerVisual(bool isOpen)
    {
        var ink = _theme.TextPrimary;
        byte A(byte light, byte dark) => _theme.IsDark ? dark : light;
        var subtle = Color.FromArgb(A(5, 8), ink.R, ink.G, ink.B);          // ~2% ink
        var highlight = Color.FromArgb(A(10, 16), ink.R, ink.G, ink.B);     // ~4% ink
        var border = Color.FromArgb(A(31, 36), ink.R, ink.G, ink.B);        // ~12% ink

        _trigger.Background = new SolidColorBrush(_hover || isOpen ? highlight : subtle);
        _trigger.BorderBrush = new SolidColorBrush(border);
        _chevronRotate.Angle = isOpen ? 180 : 0;
    }

    private Border BuildPopupContent()
    {
        var ink = _theme.TextPrimary;
        var hl = Color.FromArgb(_theme.IsDark ? (byte)16 : (byte)10, ink.R, ink.G, ink.B);

        var list = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2, Margin = new Thickness(0, 4) };
        foreach (var opt in _options)
        {
            var isChecked = string.Equals(opt.Value, _selectedValue, StringComparison.Ordinal);
            var text = new TextBlock
            {
                Text = opt.Label,
                FontSize = 15,
                Foreground = OpenUITheme.Brush(_theme.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            var rowDock = new DockPanel { LastChildFill = true };
            if (isChecked)
            {
                var tick = OpenUIControlChrome.CreateLucideIcon("check", 14, _theme.TextPrimary);
                DockPanel.SetDock(tick, Dock.Right);
                tick.Margin = new Thickness(12, 0, 0, 0);
                rowDock.Children.Add(tick);
            }
            rowDock.Children.Add(text);

            var item = new Border
            {
                Height = 32,
                Padding = new Thickness(16, 0),
                Background = new SolidColorBrush(isChecked ? hl : Colors.Transparent),
                Cursor = OpenUIControlChrome.SafeHandCursor(),
                Child = rowDock
            };
            var value = opt.Value;
            item.PointerEntered += (_, _) => item.Background = new SolidColorBrush(hl);
            item.PointerExited += (_, _) => item.Background = new SolidColorBrush(isChecked ? hl : Colors.Transparent);
            item.PointerPressed += (_, e) =>
            {
                e.Handled = true;
                _selectedValue = value;
                _valueText.Text = opt.Label;
                _valueText.Foreground = OpenUITheme.Brush(_theme.TextPrimary);
                _popup.IsOpen = false;
                _onSelected(value);
            };
            list.Children.Add(item);
        }

        return new Border
        {
            MinWidth = Math.Max(_trigger.Bounds.Width, 120),
            Background = OpenUITheme.Brush(_theme.IsDark ? _theme.SurfaceElevated : _theme.Surface),
            BorderBrush = OpenUITheme.Brush(_theme.BorderDefault),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            ClipToBounds = true,
            BoxShadow = _theme.CardShadow,
            Margin = new Thickness(0, 0, 12, 14),
            Child = list
        };
    }
}
