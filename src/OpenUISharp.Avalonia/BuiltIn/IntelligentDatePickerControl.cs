using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Native DatePicker matching `@openuidev/react-components` `DatePicker` + `Calendar`:
/// - Field trigger matching `Select`: 2% subtle ink fill (4% on hover/open), 12% border,
///   10px radius, `MMM d, yyyy` display text, and rotating `chevron-down`.
/// - Popup calendar (`14px` rounded canvas, `18px` padding): Month &amp; Year dropdown selectors
///   using in-popup selector overlays, 7-column `40x40` day grid with `Su..Sa` headers,
///   today fill (`4%` ink), selected day highlight (`Accent` + white text), and `8px` cell radius.
/// </summary>
public sealed class IntelligentDatePickerControl : UserControl
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly string[] DayHeaders = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"];
    private static readonly string[] MonthNames =
    [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    ];

    private readonly OpenUITheme _theme;
    private readonly Action<string> _onDateChanged;
    private readonly Border _trigger;
    private readonly TextBlock _valueText;
    private readonly Control _chevron;
    private readonly RotateTransform _chevronRotate = new();
    private readonly Popup _popup;

    private DateTime? _selectedDate;
    private int _viewYear;
    private int _viewMonth;
    private bool _hover;
    private bool _isInvalid;

    public IntelligentDatePickerControl(
        string? initialIsoDate,
        OpenUITheme theme,
        Action<string> onDateChanged,
        string? tag = null)
    {
        _theme = theme;
        _onDateChanged = onDateChanged;
        Tag = tag;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        _selectedDate = ParseIsoDate(initialIsoDate);
        var anchor = _selectedDate ?? DateTime.Today;
        _viewYear = anchor.Year;
        _viewMonth = anchor.Month;

        _valueText = new TextBlock
        {
            FontSize = 15,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        SyncTriggerText();

        _chevron = OpenUIControlChrome.CreateLucideIcon("chevron-down", 16, theme.TextSecondary);
        _chevron.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        _chevron.RenderTransform = _chevronRotate;
        _chevron.VerticalAlignment = VerticalAlignment.Center;

        var row = new DockPanel { LastChildFill = true };
        var chevronHost = new Border
        {
            Child = _chevron,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(chevronHost, Dock.Right);
        row.Children.Add(chevronHost);
        row.Children.Add(_valueText);

        _trigger = new Border
        {
            Padding = new Thickness(12, 7),
            MinHeight = 40,
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            Cursor = OpenUIControlChrome.SafeHandCursor(),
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
            VerticalOffset = 5,
            IsLightDismissEnabled = true,
            Child = BuildCalendarPopup()
        };
        _popup.Closed += (_, _) => ApplyTriggerVisual(isOpen: false);

        var host = new Grid();
        host.Children.Add(_trigger);
        host.Children.Add(_popup);
        Content = host;
    }

    public string CurrentIsoDate =>
        _selectedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    public void SetInvalid(bool invalid)
    {
        if (_isInvalid == invalid) return;
        _isInvalid = invalid;
        ApplyTriggerVisual(_popup.IsOpen);
    }

    public void SyncExternalDate(string? isoDate)
    {
        var parsed = ParseIsoDate(isoDate);
        if (_selectedDate == parsed) return;
        _selectedDate = parsed;
        if (parsed is { } d)
        {
            _viewYear = d.Year;
            _viewMonth = d.Month;
        }
        SyncTriggerText();
        if (_popup.IsOpen)
            _popup.Child = BuildCalendarPopup();
    }

    private void Toggle()
    {
        if (_popup.IsOpen)
        {
            _popup.IsOpen = false;
            return;
        }

        var anchor = _selectedDate ?? DateTime.Today;
        _viewYear = anchor.Year;
        _viewMonth = anchor.Month;
        _popup.Child = BuildCalendarPopup();
        _popup.IsOpen = true;
        ApplyTriggerVisual(isOpen: true);
    }

    private void SyncTriggerText()
    {
        if (_selectedDate is { } d)
        {
            _valueText.Text = d.ToString("MMM d, yyyy", EnUs);
            _valueText.Foreground = OpenUITheme.Brush(_theme.TextPrimary);
        }
        else
        {
            _valueText.Text = "Select a date";
            _valueText.Foreground = OpenUITheme.Brush(_theme.TextSecondary);
        }
    }

    private void ApplyTriggerVisual(bool isOpen)
    {
        var ink = _theme.TextPrimary;
        byte A(byte light, byte dark) => _theme.IsDark ? dark : light;
        var subtle = Color.FromArgb(A(5, 8), ink.R, ink.G, ink.B);
        var highlight = Color.FromArgb(A(10, 16), ink.R, ink.G, ink.B);
        var restingBorder = Color.FromArgb(A(31, 36), ink.R, ink.G, ink.B);
        var activeBorder = Color.FromArgb(A(64, 72), ink.R, ink.G, ink.B);

        _trigger.Background = new SolidColorBrush(_hover || isOpen ? highlight : subtle);
        _trigger.BorderBrush = OpenUITheme.Brush(
            _isInvalid ? _theme.DangerFg : (_hover || isOpen ? activeBorder : restingBorder));
        _chevronRotate.Angle = isOpen ? 180 : 0;
    }

    private Border BuildCalendarPopup()
    {
        var ink = _theme.TextPrimary;
        var subtle = Color.FromArgb(_theme.IsDark ? (byte)8 : (byte)5, ink.R, ink.G, ink.B);
        var sunk = Color.FromArgb(_theme.IsDark ? (byte)16 : (byte)10, ink.R, ink.G, ink.B);
        var border = Color.FromArgb(_theme.IsDark ? (byte)36 : (byte)31, ink.R, ink.G, ink.B);
        var canvas = _theme.IsDark ? _theme.SurfaceElevated : _theme.Surface;

        var contentStack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 8 };
        var overlayHost = new Grid();
        Border? activeOverlay = null;

        void ClosePickerOverlay()
        {
            if (activeOverlay is null) return;
            overlayHost.Children.Remove(activeOverlay);
            activeOverlay = null;
        }

        void OpenListOverlay(Control anchor, IReadOnlyList<(string Label, bool Selected, Action OnPick)> entries, int? scrollToIndex = null)
        {
            var wasSame = activeOverlay?.Tag == anchor;
            ClosePickerOverlay();
            if (wasSame) return;

            var list = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2 };
            Control? scrollTarget = null;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var item = new Border
                {
                    Height = 30,
                    Padding = new Thickness(12, 0),
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(entry.Selected ? sunk : Colors.Transparent),
                    Cursor = OpenUIControlChrome.SafeHandCursor(),
                    Child = new DockPanel
                    {
                        LastChildFill = true,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = entry.Label,
                                FontSize = 14,
                                FontWeight = entry.Selected ? FontWeight.Medium : FontWeight.Normal,
                                Foreground = OpenUITheme.Brush(_theme.TextPrimary),
                                VerticalAlignment = VerticalAlignment.Center
                            }
                        }
                    }
                };
                if (entry.Selected)
                {
                    var tick = OpenUIControlChrome.CreateLucideIcon("check", 13, _theme.TextPrimary);
                    DockPanel.SetDock(tick, Dock.Right);
                    ((DockPanel)item.Child!).Children.Insert(0, tick);
                }
                item.PointerEntered += (_, _) => item.Background = new SolidColorBrush(sunk);
                item.PointerExited += (_, _) => item.Background = new SolidColorBrush(entry.Selected ? sunk : Colors.Transparent);
                var pick = entry.OnPick;
                item.PointerPressed += (_, e) =>
                {
                    e.Handled = true;
                    pick();
                    _popup.Child = BuildCalendarPopup();
                };
                list.Children.Add(item);
                if (scrollToIndex == i || (scrollToIndex is null && entry.Selected))
                    scrollTarget = item;
            }

            var sv = new ScrollViewer
            {
                MaxHeight = 220,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = list
            };
            OpenUIControlChrome.ApplyMinimalScrollBars(sv.Styles);
            if (scrollTarget is not null)
                sv.Loaded += (_, _) => scrollTarget.BringIntoView();

            activeOverlay = new Border
            {
                Tag = anchor,
                Background = OpenUITheme.Brush(canvas),
                BorderBrush = OpenUITheme.Brush(border),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(4),
                BoxShadow = _theme.CardShadow,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 2, 0, 0),
                Child = sv
            };
            overlayHost.Children.Add(activeOverlay);
        }

        // Caption row: Month dropdown + Year dropdown (matching Calendar.tsx captionLayout="dropdown")
        var captionGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,8,*")
        };

        Control BuildCaptionDropdown(string label, Action<Control> onClick)
        {
            var inner = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new TextBlock
                    {
                        Text = label,
                        FontSize = 15,
                        Foreground = OpenUITheme.Brush(ink),
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    OpenUIControlChrome.CreateLucideIcon("chevron-down", 14, _theme.TextSecondary)
                }
            };
            var box = new Border
            {
                Padding = new Thickness(8, 6),
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                Cursor = OpenUIControlChrome.SafeHandCursor(),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = inner
            };
            box.PointerEntered += (_, _) => box.Background = new SolidColorBrush(subtle);
            box.PointerExited += (_, _) => box.Background = Brushes.Transparent;
            box.PointerPressed += (_, e) =>
            {
                e.Handled = true;
                onClick(box);
            };
            return box;
        }

        var monthBtn = BuildCaptionDropdown(MonthNames[_viewMonth - 1], btn =>
        {
            var items = MonthNames
                .Select((name, idx) => (name, idx + 1 == _viewMonth, (Action)(() => _viewMonth = idx + 1)))
                .ToList();
            OpenListOverlay(btn, items, _viewMonth - 1);
        });
        Grid.SetColumn(monthBtn, 0);

        var yearBtn = BuildCaptionDropdown(_viewYear.ToString(CultureInfo.InvariantCulture), btn =>
        {
            const int minYear = 1900;
            const int maxYear = 2100;
            var items = Enumerable.Range(minYear, maxYear - minYear + 1)
                .Select(y => (y.ToString(CultureInfo.InvariantCulture), y == _viewYear, (Action)(() => _viewYear = y)))
                .ToList();
            OpenListOverlay(btn, items, _viewYear - minYear);
        });
        Grid.SetColumn(yearBtn, 2);

        captionGrid.Children.Add(monthBtn);
        captionGrid.Children.Add(yearBtn);
        contentStack.Children.Add(captionGrid);

        // Day grid: 7 columns x 40px cells (header row + 6 week rows)
        var dayGrid = new Grid();
        for (var c = 0; c < 7; c++)
            dayGrid.ColumnDefinitions.Add(new ColumnDefinition(40, GridUnitType.Pixel));
        dayGrid.RowDefinitions.Add(new RowDefinition(40, GridUnitType.Pixel));
        for (var r = 0; r < 6; r++)
            dayGrid.RowDefinitions.Add(new RowDefinition(40, GridUnitType.Pixel));

        for (var c = 0; c < 7; c++)
        {
            var wd = new TextBlock
            {
                Text = DayHeaders[c],
                FontSize = 14,
                Foreground = OpenUITheme.Brush(_theme.TextSecondary),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(wd, 0);
            Grid.SetColumn(wd, c);
            dayGrid.Children.Add(wd);
        }

        var firstOfMonth = new DateTime(_viewYear, _viewMonth, 1);
        var leadingDays = (int)firstOfMonth.DayOfWeek; // Sunday = 0
        var gridStart = firstOfMonth.AddDays(-leadingDays);
        var today = DateTime.Today;

        for (var i = 0; i < 42; i++)
        {
            var date = gridStart.AddDays(i);
            var inMonth = date.Month == _viewMonth && date.Year == _viewYear;
            var isSelected = _selectedDate is { } sel && sel.Date == date.Date;
            var isTodayUnselected = date.Date == today && !isSelected;

            var normalBg = isSelected
                ? _theme.Accent
                : (isTodayUnselected ? sunk : Colors.Transparent);
            var hoverBg = isSelected ? _theme.Accent : subtle;
            var fgColor = isSelected
                ? _theme.AccentFg
                : (inMonth ? ink : Color.FromArgb(90, ink.R, ink.G, ink.B));

            var cell = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(normalBg),
                Cursor = OpenUIControlChrome.SafeHandCursor(),
                Child = new TextBlock
                {
                    Text = date.Day.ToString(CultureInfo.InvariantCulture),
                    FontSize = 15,
                    Foreground = OpenUITheme.Brush(fgColor),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            cell.PointerEntered += (_, _) => cell.Background = new SolidColorBrush(hoverBg);
            cell.PointerExited += (_, _) => cell.Background = new SolidColorBrush(normalBg);
            cell.PointerPressed += (_, e) =>
            {
                e.Handled = true;
                _selectedDate = date;
                _viewYear = date.Year;
                _viewMonth = date.Month;
                SyncTriggerText();
                _popup.IsOpen = false;
                _onDateChanged(CurrentIsoDate);
            };

            Grid.SetRow(cell, 1 + i / 7);
            Grid.SetColumn(cell, i % 7);
            dayGrid.Children.Add(cell);
        }

        overlayHost.Children.Add(dayGrid);
        contentStack.Children.Add(overlayHost);

        return new Border
        {
            Background = OpenUITheme.Brush(canvas),
            BorderBrush = OpenUITheme.Brush(border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(18),
            BoxShadow = _theme.CardShadow,
            Margin = new Thickness(0, 0, 12, 14),
            Child = contentStack
        };
    }

    private static DateTime? ParseIsoDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateTime.TryParseExact(
            text.Trim(),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date)
            ? date.Date
            : null;
    }
}
