using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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
        Cursor = OpenUIControlChrome.SafeHandCursor();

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

    public void SyncValue(double nextValue)
    {
        var clamped = Math.Clamp(double.IsFinite(nextValue) ? nextValue : _min, _min, _max);
        if (Math.Abs(clamped - _value) < 1e-9) return;
        _value = clamped;
        InvalidateVisual();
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
/// Interactive click-to-flip flashcard matching `@openuidev/intelligent-ui-library`:
/// clean centered front/back faces, subtle bottom hint on front face, and smooth 3D Y-axis flip animation.
/// </summary>
public sealed class FlashcardControl : UserControl
{
    private static readonly Dictionary<string, bool> FlipStates = new(StringComparer.Ordinal);
    private readonly DispatcherTimer _flipTimer;
    private readonly Border _frontFace;
    private readonly Border _backFace;
    private readonly Rotate3DTransform _cardTransform;
    private readonly string _stateKey;

    private bool _flipped;
    private double _angle;      // 0 (front) -> 180 (back)
    private double _targetAngle;

    public FlashcardControl(string stateKey, Control frontContent, Control backContent, string? hint, OpenUITheme theme)
    {
        _stateKey = stateKey;
        _flipped = FlipStates.TryGetValue(stateKey, out var saved) && saved;
        _angle = _flipped ? 180.0 : 0.0;
        _targetAngle = _angle;

        frontContent.HorizontalAlignment = HorizontalAlignment.Center;
        backContent.HorizontalAlignment = HorizontalAlignment.Center;
        CenterChildText(frontContent);
        CenterChildText(backContent);

        // Front face: centered content + bottom faint hint ("Tap to flip" fallback)
        var frontGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("*,Auto"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        var frontBody = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 6, 0, 12),
            Child = frontContent
        };
        frontGrid.Children.Add(frontBody);

        var hintText = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(hint) ? "Tap to flip" : hint,
            FontSize = 11,
            Foreground = OpenUITheme.Brush(theme.TextMuted),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetRow(hintText, 1);
        frontGrid.Children.Add(hintText);

        _frontFace = new Border
        {
            MinHeight = 168,
            Background = OpenUITheme.Brush(theme.Surface),
            BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
            BorderThickness = new Thickness(1),
            CornerRadius = theme.RadiusXl,
            Padding = new Thickness(18, 20, 18, 10),
            IsVisible = !_flipped,
            Child = frontGrid
        };

        // Back face: subtle sunk surface matching `--_openui-intelligent-flashcard-face-background: surface`
        _backFace = new Border
        {
            MinHeight = 168,
            Background = OpenUITheme.Brush(theme.SurfaceSunk),
            BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
            BorderThickness = new Thickness(1),
            CornerRadius = theme.RadiusXl,
            Padding = new Thickness(18, 20, 18, 20),
            IsVisible = _flipped,
            Child = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = backContent
            }
        };

        _cardTransform = new Rotate3DTransform { AngleY = 0, Depth = 900 };

        var host = new Grid
        {
            MinHeight = 168,
            Cursor = OpenUIControlChrome.SafeHandCursor(),
            RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RenderTransform = _cardTransform
        };
        host.Children.Add(_frontFace);
        host.Children.Add(_backFace);

        _flipTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _flipTimer.Tick += (_, _) => StepFlip();

        host.PointerPressed += (_, _) =>
        {
            _flipped = !_flipped;
            FlipStates[_stateKey] = _flipped;
            _targetAngle = _flipped ? 180.0 : 0.0;
            _flipTimer.Start();
        };

        DetachedFromVisualTree += (_, _) => _flipTimer.Stop();
        Content = host;
    }

    private void StepFlip()
    {
        var diff = _targetAngle - _angle;
        if (Math.Abs(diff) < 1.2)
        {
            _angle = _targetAngle;
            _flipTimer.Stop();
        }
        else
        {
            _angle += diff * 0.24;
        }

        // Cross midpoint cleanly at 90 degrees so neither face appears mirrored
        var showBack = _angle >= 90.0;
        _frontFace.IsVisible = !showBack;
        _backFace.IsVisible = showBack;
        _cardTransform.AngleY = showBack ? _angle - 180.0 : _angle;
    }

    private static void CenterChildText(Control control)
    {
        if (control is TextBlock tb)
        {
            tb.TextAlignment = TextAlignment.Center;
            tb.HorizontalAlignment = HorizontalAlignment.Center;
        }
        else if (control is Panel panel)
        {
            foreach (var child in panel.Children)
                CenterChildText(child);
        }
        else if (control is Decorator { Child: Control inner })
        {
            CenterChildText(inner);
        }
    }
}

/// <summary>
/// Live interactive countdown/stopwatch timer matching `@openuidev/intelligent-ui-library`:
/// `m:ss` clock display, pill `▶ Start` solid button, and ghost `↻ Reset` button.
/// </summary>
public sealed class TimerControl : UserControl
{
    public static readonly StyledProperty<double> SecondsProperty =
        AvaloniaProperty.Register<TimerControl, double>(nameof(Seconds), 60.0);

    public event Action<double>? SecondsChanged;

    private static readonly Dictionary<string, (bool Running, double? StartedAt)> TimerStates = new(StringComparer.Ordinal);
    private readonly DispatcherTimer _timer;
    private readonly Action<double> _onChanged;
    private readonly TextBlock _readout;
    private readonly Button _toggleBtn;
    private readonly Button _resetBtn;
    private readonly TextBlock _toggleLabel;
    private readonly ContentControl _toggleIconHost;
    private readonly OpenUITheme _theme;
    private readonly string _timerKey;
    private double? _startedAt;
    private double _seconds;
    private bool _running;

    static TimerControl()
    {
        SecondsProperty.Changed.AddClassHandler<TimerControl>((c, e) =>
        {
            if (e.NewValue is double v) c.SyncExternalSeconds(v);
        });
    }

    public TimerControl()
        : this(Guid.NewGuid().ToString("N"), 60, null, OpenUITheme.Resolve(false), _ => { })
    {
    }

    public double Seconds { get => GetValue(SecondsProperty); set => SetValue(SecondsProperty, value); }

    public TimerControl(string timerKey, double currentSeconds, string? label, OpenUITheme theme, Action<double> onChanged)
    {
        _timerKey = timerKey;
        _theme = theme;
        _seconds = Math.Max(0, Math.Floor(currentSeconds));
        _onChanged = s =>
        {
            SetCurrentValue(SecondsProperty, s);
            onChanged(s);
            SecondsChanged?.Invoke(s);
        };

        if (!TimerStates.TryGetValue(timerKey, out var state))
        {
            state = (Running: false, StartedAt: null);
            TimerStates[timerKey] = state;
        }
        _startedAt = state.StartedAt;
        _running = state.Running;

        var done = _seconds <= 0 && _startedAt is not null;
        _readout = new TextBlock
        {
            Text = FormatClock(_seconds),
            FontSize = 32,
            FontWeight = FontWeight.SemiBold,
            Foreground = OpenUITheme.Brush(done ? theme.SuccessFg : theme.TextPrimary),
            VerticalAlignment = VerticalAlignment.Center
        };

        _toggleIconHost = new ContentControl
        {
            Content = OpenUIControlChrome.CreateLucideIcon(_running ? "pause" : "play", 13, theme.PrimaryActionFg),
            VerticalAlignment = VerticalAlignment.Center
        };
        _toggleLabel = new TextBlock
        {
            Text = GetToggleLabel(),
            FontSize = 13,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(theme.PrimaryActionFg),
            VerticalAlignment = VerticalAlignment.Center
        };
        var toggleContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center
        };
        toggleContent.Children.Add(_toggleIconHost);
        toggleContent.Children.Add(_toggleLabel);

        // Preserve solid ink look on hover (`inkHover` instead of FluentTheme light gray wash)
        var solidHover = theme.IsDark ? Color.Parse("#DCDCDC") : Color.Parse("#363636");
        var solidPressed = theme.IsDark ? Color.Parse("#C4C4C4") : Color.Parse("#454545");
        _toggleBtn = OpenUIControlChrome.CreateStyledButton(
            toggleContent,
            normalBg: theme.PrimaryActionBg,
            hoverBg: solidHover,
            pressedBg: solidPressed,
            fg: theme.PrimaryActionFg,
            border: Colors.Transparent,
            cornerRadius: new CornerRadius(999),
            borderThickness: new Thickness(0),
            padding: new Thickness(12, 5),
            minHeight: 32,
            isEnabled: _seconds > 0);

        var resetContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5,
            VerticalAlignment = VerticalAlignment.Center
        };
        resetContent.Children.Add(OpenUIControlChrome.CreateLucideIcon("rotate-ccw", 13, theme.TextPrimary));
        resetContent.Children.Add(new TextBlock
        {
            Text = "Reset",
            FontSize = 13,
            FontWeight = FontWeight.Medium,
            Foreground = OpenUITheme.Brush(theme.TextPrimary),
            VerticalAlignment = VerticalAlignment.Center
        });

        var ghostHover = Color.FromArgb(theme.IsDark ? (byte)16 : (byte)13, theme.TextPrimary.R, theme.TextPrimary.G, theme.TextPrimary.B);
        var ghostPressed = Color.FromArgb(theme.IsDark ? (byte)24 : (byte)20, theme.TextPrimary.R, theme.TextPrimary.G, theme.TextPrimary.B);
        _resetBtn = OpenUIControlChrome.CreateStyledButton(
            resetContent,
            normalBg: Colors.Transparent,
            hoverBg: ghostHover,
            pressedBg: ghostPressed,
            fg: theme.TextPrimary,
            border: Colors.Transparent,
            cornerRadius: new CornerRadius(999),
            borderThickness: new Thickness(0),
            padding: new Thickness(10, 5),
            minHeight: 32,
            isEnabled: _startedAt is not null);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            _seconds = Math.Max(0, _seconds - 1);
            if (_seconds <= 0) Stop();
            UpdateUi();
            _onChanged(_seconds);
        };

        _toggleBtn.Click += (_, _) =>
        {
            if (_running) Stop();
            else Start();
        };

        _resetBtn.Click += (_, _) =>
        {
            Stop();
            if (_startedAt is double target)
                _seconds = target;
            _startedAt = null;
            TimerStates[_timerKey] = (false, null);
            UpdateUi();
            _onChanged(_seconds);
        };

        AttachedToVisualTree += (_, _) =>
        {
            if (_running) _timer.Start();
        };
        DetachedFromVisualTree += (_, _) => _timer.Stop();

        var left = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        if (!string.IsNullOrWhiteSpace(label))
        {
            left.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 13,
                Foreground = OpenUITheme.Brush(theme.TextSecondary)
            });
        }
        left.Children.Add(_readout);

        var controls = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        _toggleBtn.Margin = new Thickness(0, 0, 6, 4);
        _resetBtn.Margin = new Thickness(0, 0, 0, 4);
        controls.Children.Add(_toggleBtn);
        controls.Children.Add(_resetBtn);

        var wrap = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        left.Margin = new Thickness(0, 0, 14, 6);
        controls.Margin = new Thickness(0, 4, 0, 2);
        wrap.Children.Add(left);
        wrap.Children.Add(controls);

        Content = new Border
        {
            Background = Brushes.Transparent,
            BorderBrush = OpenUITheme.Brush(theme.BorderDefault),
            BorderThickness = new Thickness(1),
            CornerRadius = theme.RadiusLg,
            Padding = new Thickness(16, 12),
            Child = wrap
        };
    }

    public void SyncExternalSeconds(double nextSeconds)
    {
        var floored = Math.Max(0, Math.Floor(nextSeconds));
        if (Math.Abs(floored - _seconds) < 0.5) return;
        _seconds = floored;
        if (_seconds <= 0 && _running)
            Stop();
        else
            UpdateUi();
    }

    private string GetToggleLabel() =>
        _running ? "Pause" : (_startedAt is null || _seconds <= 0 ? "Start" : "Resume");

    private void UpdateUi()
    {
        var done = _seconds <= 0 && _startedAt is not null;
        _readout.Text = FormatClock(_seconds);
        _readout.Foreground = OpenUITheme.Brush(done ? _theme.SuccessFg : _theme.TextPrimary);
        _toggleIconHost.Content = OpenUIControlChrome.CreateLucideIcon(_running ? "pause" : "play", 13, _theme.PrimaryActionFg);
        _toggleLabel.Text = GetToggleLabel();
        _toggleBtn.IsEnabled = _seconds > 0;
        _resetBtn.IsEnabled = _startedAt is not null;
    }

    private void Start()
    {
        if (_seconds <= 0) return;
        _startedAt ??= _seconds;
        _running = true;
        TimerStates[_timerKey] = (true, _startedAt);
        UpdateUi();
        _timer.Start();
    }

    private void Stop()
    {
        _running = false;
        TimerStates[_timerKey] = (false, _startedAt);
        _timer.Stop();
        UpdateUi();
    }

    private static string FormatClock(double totalSeconds)
    {
        var s = (int)Math.Max(0, Math.Floor(totalSeconds));
        var h = s / 3600;
        var m = (s % 3600) / 60;
        var sec = s % 60;
        return h > 0 ? $"{h}:{m:D2}:{sec:D2}" : $"{m}:{sec:D2}";
    }
}

/// <summary>
/// Full-viewport confetti ribbon burst matching `@openuidev/intelligent-ui-library`'s `Celebration`:
/// occupies zero layout space inline (`IsVisible = false`), and overlays 70 falling colored ribbons
/// across the window's `OverlayLayer` when rendered with `when = true` outside streaming.
/// </summary>
public sealed class CelebrationControl : Control
{
    private readonly OpenUITheme _theme;
    private readonly bool _paused;
    private bool _hasBurst;
    private OverlayLayer? _attachedOverlay;
    private ConfettiOverlay? _confetti;

    public CelebrationControl(OpenUITheme theme, bool paused = false)
    {
        _theme = theme;
        _paused = paused;
        IsVisible = false;
        IsHitTestVisible = false;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!_paused && !_hasBurst)
        {
            _hasBurst = true;
            StartBurst();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        StopBurst();
    }

    private void StartBurst()
    {
        var overlay = OverlayLayer.GetOverlayLayer(this)
            ?? (Parent is Visual parentVisual ? OverlayLayer.GetOverlayLayer(parentVisual) : null);
        if (overlay is null) return;

        StopBurst();
        var confetti = new ConfettiOverlay(_theme, overlay, StopBurst);
        _attachedOverlay = overlay;
        _confetti = confetti;
        overlay.Children.Add(confetti);
    }

    private void StopBurst()
    {
        if (_confetti is null) return;
        _confetti.Stop();
        _attachedOverlay?.Children.Remove(_confetti);
        _confetti = null;
        _attachedOverlay = null;
    }

    private sealed class ConfettiOverlay : Control
    {
        private const int PieceCount = 70;
        private const double TotalWindowMs = 2250.0;

        private readonly IReadOnlyList<Color> _palette;
        private readonly OverlayLayer _overlay;
        private readonly Action _onFinished;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly DispatcherTimer _timer;

        public ConfettiOverlay(OpenUITheme theme, OverlayLayer overlay, Action onFinished)
        {
            _palette = theme.ChartPalette;
            _overlay = overlay;
            _onFinished = onFinished;
            IsHitTestVisible = false;
            Width = overlay.Bounds.Width;
            Height = overlay.Bounds.Height;
            Canvas.SetLeft(this, 0);
            Canvas.SetTop(this, 0);

            _overlay.PropertyChanged += OnOverlayBoundsChanged;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _timer.Tick += (_, _) =>
            {
                if (_clock.Elapsed.TotalMilliseconds >= TotalWindowMs)
                {
                    _onFinished();
                    return;
                }
                InvalidateVisual();
            };
            _timer.Start();
        }

        private void OnOverlayBoundsChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == BoundsProperty)
            {
                Width = _overlay.Bounds.Width;
                Height = _overlay.Bounds.Height;
                InvalidateVisual();
            }
        }

        public void Stop()
        {
            _timer.Stop();
            _overlay.PropertyChanged -= OnOverlayBoundsChanged;
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 0 || h <= 0) return;

            var elapsed = _clock.Elapsed.TotalMilliseconds;
            if (elapsed >= TotalWindowMs) return;

            for (var i = 0; i < PieceCount; i++)
            {
                var delay = (i % 10) * 40.0;
                var duration = 1200.0 + ((i * 53) % 900);
                if (elapsed < delay) continue;

                var t = Math.Clamp((elapsed - delay) / duration, 0.0, 1.0);
                var p = SolveCubicBezierY(t, 0.2, 0.6, 0.4, 1.0);

                var left = ((i * 37) % 100) * 0.01 * w;
                var drift = ((i * 71) % 200) - 100.0;
                var spinDeg = (i * 97) % 720;

                var x = left + drift * p;
                var y = -12.0 + (1.05 * h + 12.0) * p;
                var angleRad = spinDeg * p * (Math.PI / 180.0);

                var opacity = t >= 1.0
                    ? 0.0
                    : (1.0 - 0.3 * p) * Math.Clamp((TotalWindowMs - elapsed) / 150.0, 0.0, 1.0);
                if (opacity <= 0.01) continue;

                var color = _palette[i % _palette.Count];
                var brush = new SolidColorBrush(Color.FromArgb((byte)(opacity * 255), color.R, color.G, color.B));
                var transform = Matrix.CreateRotation(angleRad) * Matrix.CreateTranslation(x, y);
                using (context.PushTransform(transform))
                {
                    context.DrawRectangle(brush, null, new Rect(-4, -6, 8, 12), 2, 2);
                }
            }
        }

        private static double SolveCubicBezierY(double xTarget, double x1, double y1, double x2, double y2)
        {
            // Solve B_x(u) = xTarget via Newton-Raphson, then evaluate B_y(u)
            var u = xTarget;
            for (var iter = 0; iter < 5; iter++)
            {
                var inv = 1.0 - u;
                var bx = 3 * inv * inv * u * x1 + 3 * inv * u * u * x2 + u * u * u;
                var dbx = 3 * inv * inv * x1 + 6 * inv * u * (x2 - x1) + 3 * u * u * (1.0 - x2);
                if (Math.Abs(dbx) < 1e-6) break;
                u = Math.Clamp(u - (bx - xTarget) / dbx, 0.0, 1.0);
            }
            var invU = 1.0 - u;
            return 3 * invU * invU * u * y1 + 3 * invU * u * u * y2 + u * u * u;
        }
    }
}

/// <summary>
/// Asynchronously loads an `http`/`https` or local image with aspect ratio, radius, and alt-text fallback.
/// </summary>
public sealed class AsyncImageControl : UserControl
{
    private static readonly HttpClient SharedHttp = new() { Timeout = TimeSpan.FromSeconds(12) };
    private readonly double _aspectRatio;

    public AsyncImageControl(string src, string alt, double? aspectRatio, CornerRadius radius, string fit, OpenUITheme theme)
    {
        // Official Photo component clamps aspectRatio to (0.2, 5) with 1.5 default.
        _aspectRatio = aspectRatio is > 0.2 and < 5.0 ? aspectRatio.Value : 1.5;

        var fallback = new Border
        {
            Background = OpenUITheme.Brush(theme.SurfaceSunk),
            Padding = new Thickness(16),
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
            Background = OpenUITheme.Brush(theme.SurfaceSunk),
            Child = container
        };

        Content = frame;

        if (!string.IsNullOrWhiteSpace(src))
            _ = LoadAsync(src, image, fallback);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = !double.IsInfinity(availableSize.Width) && availableSize.Width > 0
            ? availableSize.Width
            : 320.0;
        if (!double.IsInfinity(availableSize.Height) && availableSize.Height > 0)
            width = Math.Min(width, availableSize.Height * _aspectRatio);

        var height = width / _aspectRatio;
        base.MeasureOverride(new Size(width, height));
        return new Size(width, height);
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
