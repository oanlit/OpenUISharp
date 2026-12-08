using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.BuiltIn;

/// <summary>
/// Custom native Avalonia slider matching `@openuidev/intelligent-ui-library`'s
/// 24px pill track + 18px solid ink circular thumb inside a 40px interactive hit area.
/// Maintains continuous dragging even when reactive `$state` updates rebuild `OpenUIView`'s tree.
/// </summary>
public sealed class IntelligentSliderControl : Control
{
    private sealed class DragSession
    {
        public required string Key { get; init; }
        public required TopLevel TopLevel { get; init; }
        public required IPointer Pointer { get; init; }
        public required IntelligentSliderControl Current { get; set; }
        public double ValidWidth { get; set; }
    }

    private static DragSession? s_activeDrag;

    private readonly double _min;
    private readonly double _max;
    private readonly double _step;
    private readonly OpenUITheme _theme;
    private readonly Action<double> _onChanged;
    private readonly string _dragKey;
    private double _value;

    public IntelligentSliderControl(
        double min,
        double max,
        double step,
        double value,
        OpenUITheme theme,
        Action<double> onChanged,
        string? tag = null)
    {
        _min = double.IsFinite(min) ? min : 0;
        _max = double.IsFinite(max) && max > _min ? max : _min + 100;
        _step = double.IsFinite(step) && step > 0 ? step : 1;
        _value = Math.Clamp(double.IsFinite(value) ? value : _min, _min, _max);
        _theme = theme;
        _onChanged = onChanged;
        _dragKey = tag ?? Guid.NewGuid().ToString("N");

        Tag = tag;
        Focusable = true;
        Height = 40;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Cursor = new Cursor(StandardCursorType.Hand);

        AttachedToVisualTree += (_, _) =>
        {
            if (s_activeDrag is { } drag && string.Equals(drag.Key, _dragKey, StringComparison.Ordinal))
            {
                drag.Current = this;
                if (Bounds.Width > 24) drag.ValidWidth = Bounds.Width;
            }
        };
        LayoutUpdated += (_, _) =>
        {
            if (s_activeDrag is { } drag && ReferenceEquals(drag.Current, this) && Bounds.Width > 24)
                drag.ValidWidth = Bounds.Width;
        };
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 24 || h <= 0) return;

        const double trackHeight = 24;
        const double thumbSize = 18;
        const double inset = (trackHeight - thumbSize) / 2.0; // 3px

        var trackY = (h - trackHeight) / 2.0;
        var trackRect = new Rect(0, trackY, w, trackHeight);

        // rangeTrack: color-mix(in srgb, ink 6%, transparent)
        var trackColor = Color.FromArgb(_theme.IsDark ? (byte)32 : (byte)15, _theme.TextPrimary.R, _theme.TextPrimary.G, _theme.TextPrimary.B);
        context.DrawRectangle(new SolidColorBrush(trackColor), null, trackRect, trackHeight / 2.0, trackHeight / 2.0);

        var span = _max - _min;
        var ratio = span > 0 ? Math.Clamp((_value - _min) / span, 0, 1) : 0;
        var usableWidth = Math.Max(1, w - thumbSize - inset * 2);
        var thumbCx = inset + thumbSize / 2.0 + usableWidth * ratio;
        var thumbCy = h / 2.0;

        context.DrawEllipse(
            OpenUITheme.Brush(_theme.TextPrimary),
            null,
            new Point(thumbCx, thumbCy),
            thumbSize / 2.0,
            thumbSize / 2.0);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        EndActiveDrag();

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is not null)
        {
            s_activeDrag = new DragSession
            {
                Key = _dragKey,
                TopLevel = topLevel,
                Pointer = e.Pointer,
                Current = this,
                ValidWidth = Bounds.Width
            };

            topLevel.AddHandler(PointerMovedEvent, OnTopLevelPointerMoved, global::Avalonia.Interactivity.RoutingStrategies.Tunnel | global::Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
            topLevel.AddHandler(PointerReleasedEvent, OnTopLevelPointerReleased, global::Avalonia.Interactivity.RoutingStrategies.Tunnel | global::Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
            topLevel.AddHandler(PointerCaptureLostEvent, OnTopLevelCaptureLost, global::Avalonia.Interactivity.RoutingStrategies.Tunnel | global::Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
            e.Pointer.Capture(topLevel);
        }

        Focus();
        UpdateFromLocalX(e.GetPosition(this).X);
        e.Handled = true;
    }

    private static void OnTopLevelPointerMoved(object? sender, PointerEventArgs e)
    {
        if (s_activeDrag is not { } drag) return;
        if (!e.GetCurrentPoint(drag.TopLevel).Properties.IsLeftButtonPressed)
        {
            EndActiveDrag();
            return;
        }
        var current = drag.Current;
        var pos = e.GetPosition(current);
        var width = current.Bounds.Width > 24 ? current.Bounds.Width : drag.ValidWidth;
        current.UpdateFromLocalX(pos.X, width);
        e.Handled = true;
    }

    private static void OnTopLevelPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (s_activeDrag is null) return;
        EndActiveDrag();
        e.Handled = true;
    }

    private static void OnTopLevelCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (s_activeDrag is null) return;
        EndActiveDrag();
    }

    private static void EndActiveDrag()
    {
        if (s_activeDrag is not { } drag) return;
        s_activeDrag = null;
        drag.TopLevel.RemoveHandler(PointerMovedEvent, OnTopLevelPointerMoved);
        drag.TopLevel.RemoveHandler(PointerReleasedEvent, OnTopLevelPointerReleased);
        drag.TopLevel.RemoveHandler(PointerCaptureLostEvent, OnTopLevelCaptureLost);
        if (drag.Pointer.Captured == drag.TopLevel)
            drag.Pointer.Capture(null);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var delta = e.Key switch
        {
            Key.Left or Key.Down => -_step,
            Key.Right or Key.Up => _step,
            Key.PageDown => -_step * 5,
            Key.PageUp => _step * 5,
            _ => 0d
        };
        if (delta == 0d) return;
        SetSnappedValue(_value + delta);
        e.Handled = true;
    }

    private void UpdateFromLocalX(double x, double? overrideWidth = null)
    {
        const double thumbSize = 18;
        const double inset = 3;
        var width = overrideWidth ?? Bounds.Width;
        if (width <= thumbSize + inset * 2) return;
        var usable = Math.Max(1, width - thumbSize - inset * 2);
        var ratio = Math.Clamp((x - inset - thumbSize / 2.0) / usable, 0, 1);
        SetSnappedValue(_min + ratio * (_max - _min));
    }

    private void SetSnappedValue(double raw)
    {
        var snapped = _min + Math.Round((raw - _min) / _step) * _step;
        snapped = Math.Clamp(Math.Round(snapped, 6), _min, _max);
        if (Math.Abs(snapped - _value) < 1e-9) return;
        _value = snapped;
        InvalidateVisual();
        _onChanged(snapped);
    }
}

/// <summary>
/// Interactive click-to-flip flashcard with optional hint reveal.
/// </summary>
public sealed class FlashcardControl : UserControl
{
    private static readonly Dictionary<string, bool> FlipStates = new(StringComparer.Ordinal);
    private bool _flipped;
    private bool _showHint;

    public FlashcardControl(string stateKey, Control frontContent, Control backContent, string? hint, OpenUITheme theme)
    {
        _flipped = FlipStates.TryGetValue(stateKey, out var saved) && saved;

        var sideBadge = new TextBlock
        {
            Text = _flipped ? "BACK · Click card to flip back" : "FRONT · Click card to flip",
            FontSize = 11,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(theme.TextMuted)
        };

        var bodyHost = new ContentControl { Content = _flipped ? backContent : frontContent };

        var hintText = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(hint) ? string.Empty : $"Hint: {hint}",
            FontSize = 12,
            FontStyle = FontStyle.Italic,
            Foreground = OpenUITheme.Brush(theme.InfoFg),
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false
        };

        var headerRow = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(sideBadge, Dock.Left);
        headerRow.Children.Add(sideBadge);

        if (!string.IsNullOrWhiteSpace(hint))
        {
            var hintBtn = new Button
            {
                Content = "Show Hint",
                FontSize = 11,
                Padding = new Thickness(8, 3),
                CornerRadius = theme.RadiusSm,
                Background = OpenUITheme.Brush(theme.SurfaceSunk),
                Foreground = OpenUITheme.Brush(theme.TextSecondary),
                BorderThickness = new Thickness(0)
            };
            hintBtn.Click += (_, e) =>
            {
                e.Handled = true;
                _showHint = !_showHint;
                hintText.IsVisible = _showHint && !_flipped;
                hintBtn.Content = _showHint ? "Hide Hint" : "Show Hint";
            };
            DockPanel.SetDock(hintBtn, Dock.Right);
            headerRow.Children.Add(hintBtn);
        }

        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(headerRow);
        stack.Children.Add(bodyHost);
        if (!string.IsNullOrWhiteSpace(hint))
            stack.Children.Add(hintText);

        var card = new Border
        {
            Background = OpenUITheme.Brush(_flipped ? theme.InfoBg : theme.Surface),
            BorderBrush = OpenUITheme.Brush(_flipped ? theme.InfoBorder : theme.BorderInteractive),
            BorderThickness = new Thickness(1),
            CornerRadius = theme.RadiusLg,
            Padding = new Thickness(18, 16),
            BoxShadow = theme.CardShadow,
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = stack
        };

        card.PointerPressed += (_, _) =>
        {
            _flipped = !_flipped;
            FlipStates[stateKey] = _flipped;
            bodyHost.Content = _flipped ? backContent : frontContent;
            sideBadge.Text = _flipped ? "BACK · Click card to flip back" : "FRONT · Click card to flip";
            card.Background = OpenUITheme.Brush(_flipped ? theme.InfoBg : theme.Surface);
            card.BorderBrush = OpenUITheme.Brush(_flipped ? theme.InfoBorder : theme.BorderInteractive);
            hintText.IsVisible = _showHint && !_flipped;
        };

        Content = card;
    }
}

/// <summary>
/// Live interactive countdown/stopwatch timer synced with `$state`.
/// </summary>
public sealed class TimerControl : UserControl
{
    private static readonly Dictionary<string, (bool Running, double ResetTarget, bool CountDown)> TimerStates = new(StringComparer.Ordinal);
    private readonly DispatcherTimer _timer;
    private readonly Action<double> _onChanged;
    private readonly TextBlock _readout;
    private readonly Button _toggleBtn;
    private readonly string _timerKey;
    private readonly double _resetTarget;
    private readonly bool _countDown;
    private double _seconds;
    private bool _running;

    public TimerControl(string timerKey, double currentSeconds, string? label, OpenUITheme theme, Action<double> onChanged)
    {
        _timerKey = timerKey;
        _seconds = Math.Max(0, currentSeconds);
        _onChanged = onChanged;

        if (!TimerStates.TryGetValue(timerKey, out var state))
        {
            state = (Running: false, ResetTarget: _seconds, CountDown: _seconds > 0);
            TimerStates[timerKey] = state;
        }
        _resetTarget = state.ResetTarget;
        _countDown = state.CountDown;
        _running = state.Running;

        _readout = new TextBlock
        {
            Text = FormatClock(_seconds),
            FontSize = 26,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(theme.TextPrimary),
            VerticalAlignment = VerticalAlignment.Center
        };

        _toggleBtn = new Button
        {
            Content = _running ? "Pause" : "Start",
            Padding = new Thickness(12, 6),
            CornerRadius = theme.RadiusSm,
            Background = OpenUITheme.Brush(theme.PrimaryActionBg),
            Foreground = OpenUITheme.Brush(theme.PrimaryActionFg),
            BorderThickness = new Thickness(0),
            FontSize = 12,
            FontWeight = FontWeight.Medium
        };

        var resetBtn = new Button
        {
            Content = "Reset",
            Padding = new Thickness(10, 6),
            CornerRadius = theme.RadiusSm,
            Background = OpenUITheme.Brush(theme.SurfaceSunk),
            Foreground = OpenUITheme.Brush(theme.TextPrimary),
            BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
            BorderThickness = new Thickness(1),
            FontSize = 12
        };

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            if (_countDown)
            {
                _seconds = Math.Max(0, _seconds - 1);
                if (_seconds <= 0) Stop();
            }
            else
            {
                _seconds += 1;
            }
            _readout.Text = FormatClock(_seconds);
            _onChanged(_seconds);
        };

        _toggleBtn.Click += (_, _) =>
        {
            if (_running) Stop();
            else Start();
        };

        resetBtn.Click += (_, _) =>
        {
            Stop();
            _seconds = _resetTarget;
            _readout.Text = FormatClock(_seconds);
            _onChanged(_seconds);
        };

        AttachedToVisualTree += (_, _) =>
        {
            if (_running) _timer.Start();
        };
        DetachedFromVisualTree += (_, _) => _timer.Stop();

        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        controls.Children.Add(_toggleBtn);
        controls.Children.Add(resetBtn);

        var row = new DockPanel { LastChildFill = false };
        var left = new StackPanel { Spacing = 2 };
        if (!string.IsNullOrWhiteSpace(label))
        {
            left.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12,
                Foreground = OpenUITheme.Brush(theme.TextSecondary)
            });
        }
        left.Children.Add(_readout);
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(controls, Dock.Right);
        row.Children.Add(left);
        row.Children.Add(controls);

        Content = new Border
        {
            Background = OpenUITheme.Brush(theme.Surface),
            BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
            BorderThickness = new Thickness(1),
            CornerRadius = theme.RadiusMd,
            Padding = new Thickness(14, 10),
            Child = row
        };
    }

    private void Start()
    {
        _running = true;
        TimerStates[_timerKey] = (true, _resetTarget, _countDown);
        _toggleBtn.Content = "Pause";
        _timer.Start();
    }

    private void Stop()
    {
        _running = false;
        TimerStates[_timerKey] = (false, _resetTarget, _countDown);
        _toggleBtn.Content = "Start";
        _timer.Stop();
    }

    private static string FormatClock(double totalSeconds)
    {
        var s = (int)Math.Max(0, Math.Round(totalSeconds));
        var h = s / 3600;
        var m = (s % 3600) / 60;
        var sec = s % 60;
        return h > 0 ? $"{h:D2}:{m:D2}:{sec:D2}" : $"{m:D2}:{sec:D2}";
    }
}

/// <summary>
/// Celebratory confetti banner displayed when `Celebration(when)` evaluates to true.
/// </summary>
public sealed class CelebrationControl : UserControl
{
    public CelebrationControl(OpenUITheme theme)
    {
        var grid = new Grid { Height = 56 };
        grid.Children.Add(new ConfettiStrip(theme));
        grid.Children.Add(new TextBlock
        {
            Text = "🎉  Well done!",
            FontSize = 15,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(theme.SuccessFg),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        Content = new Border
        {
            Background = OpenUITheme.Brush(theme.SuccessBg),
            BorderBrush = OpenUITheme.Brush(theme.SuccessBorder),
            BorderThickness = new Thickness(1),
            CornerRadius = theme.RadiusLg,
            ClipToBounds = true,
            Child = grid
        };
    }

    private sealed class ConfettiStrip(OpenUITheme theme) : Control
    {
        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 0 || h <= 0) return;

            var rng = new Random(2026);
            var palette = theme.ChartPalette;
            for (var i = 0; i < 28; i++)
            {
                var x = rng.NextDouble() * w;
                var y = rng.NextDouble() * h;
                var color = palette[i % palette.Count];
                var brush = new SolidColorBrush(Color.FromArgb(145, color.R, color.G, color.B));
                if (i % 3 == 0)
                    context.DrawEllipse(brush, null, new Point(x, y), 3.5, 3.5);
                else
                    context.DrawRectangle(brush, null, new Rect(x, y, 7, 3.5), 1, 1);
            }
        }
    }
}

/// <summary>
/// Asynchronously loads an `http`/`https` or local image with aspect ratio, radius, and alt-text fallback.
/// </summary>
public sealed class AsyncImageControl : UserControl
{
    private static readonly HttpClient SharedHttp = new() { Timeout = TimeSpan.FromSeconds(12) };

    public AsyncImageControl(string src, string alt, double? aspectRatio, CornerRadius radius, string fit, OpenUITheme theme)
    {
        var fallback = new Border
        {
            Background = OpenUITheme.Brush(theme.SurfaceSunk),
            Padding = new Thickness(16),
            MinHeight = 120,
            Child = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(alt) ? src : alt,
                FontSize = 12,
                Foreground = OpenUITheme.Brush(theme.TextMuted),
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        var image = new Image
        {
            Stretch = string.Equals(fit, "contain", StringComparison.OrdinalIgnoreCase)
                ? Stretch.Uniform
                : Stretch.UniformToFill,
            IsVisible = false
        };

        var container = new Grid();
        container.Children.Add(fallback);
        container.Children.Add(image);

        var frame = new Border
        {
            CornerRadius = radius,
            ClipToBounds = true,
            BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
            BorderThickness = new Thickness(1),
            Child = container
        };

        if (aspectRatio.HasValue && aspectRatio.Value > 0.1)
        {
            frame.Height = Math.Clamp(320 / aspectRatio.Value, 120, 420);
        }
        else
        {
            frame.MaxHeight = 360;
        }

        Content = frame;

        if (!string.IsNullOrWhiteSpace(src))
            _ = LoadAsync(src, image, fallback);
    }

    private static async Task LoadAsync(string src, Image target, Control fallback)
    {
        try
        {
            Bitmap? bmp = null;
            if (Uri.TryCreate(src, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                var bytes = await SharedHttp.GetByteArrayAsync(uri);
                using var ms = new MemoryStream(bytes);
                bmp = new Bitmap(ms);
            }
            else if (File.Exists(src))
            {
                bmp = new Bitmap(src);
            }

            if (bmp is not null)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    target.Source = bmp;
                    target.IsVisible = true;
                    fallback.IsVisible = false;
                });
            }
        }
        catch
        {
            // Keep clean alt-text fallback visible if image cannot be reached
        }
    }
}
