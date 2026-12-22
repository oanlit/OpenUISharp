using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Standalone, <see cref="StyledProperty{TValue}"/>-driven Skia/Avalonia audio waveform control.
/// Renders rounded amplitude bars with played/unplayed coloring, hover playhead preview,
/// optional live animation, and direct click-or-drag seeking.
/// </summary>
public sealed class AudioWaveformControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<double>?> SamplesProperty =
        AvaloniaProperty.Register<AudioWaveformControl, IReadOnlyList<double>?>(nameof(Samples));

    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<AudioWaveformControl, double>(nameof(Progress), 0.0);

    public static readonly StyledProperty<bool> IsPlayingProperty =
        AvaloniaProperty.Register<AudioWaveformControl, bool>(nameof(IsPlaying));

    public static readonly StyledProperty<bool> IsInteractiveProperty =
        AvaloniaProperty.Register<AudioWaveformControl, bool>(nameof(IsInteractive), true);

    public static readonly StyledProperty<IBrush?> PlayedBrushProperty =
        AvaloniaProperty.Register<AudioWaveformControl, IBrush?>(nameof(PlayedBrush));

    public static readonly StyledProperty<IBrush?> UnplayedBrushProperty =
        AvaloniaProperty.Register<AudioWaveformControl, IBrush?>(nameof(UnplayedBrush));

    private readonly OpenUIThemeTokens? _explicitTheme;
    private readonly DispatcherTimer _animTimer;
    private double[] _fallbackSamples;
    private double _animPhase;
    private bool _isDragging;
    private double? _hoverRatio;

    static AudioWaveformControl()
    {
        AffectsRender<AudioWaveformControl>(
            SamplesProperty,
            ProgressProperty,
            IsPlayingProperty,
            PlayedBrushProperty,
            UnplayedBrushProperty);

        IsPlayingProperty.Changed.AddClassHandler<AudioWaveformControl>((c, _) => c.SyncAnimationTimer());
    }

    public AudioWaveformControl() : this(null)
    {
    }

    internal AudioWaveformControl(OpenUIThemeTokens? explicitTheme)
    {
        _explicitTheme = explicitTheme;
        _fallbackSamples = AudioWaveformAnalyzer.GenerateDeterministicEnvelope("openui-waveform", 64);

        Height = 40;
        try { Cursor = new Cursor(StandardCursorType.Hand); }
        catch (InvalidOperationException) { }

        _animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _animTimer.Tick += (_, _) =>
        {
            _animPhase += 0.14;
            InvalidateVisual();
        };

        AttachedToVisualTree += (_, _) => SyncAnimationTimer();
        DetachedFromVisualTree += (_, _) => _animTimer.Stop();
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public IReadOnlyList<double>? Samples { get => GetValue(SamplesProperty); set => SetValue(SamplesProperty, value); }
    public double Progress { get => GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    public bool IsPlaying { get => GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public bool IsInteractive { get => GetValue(IsInteractiveProperty); set => SetValue(IsInteractiveProperty, value); }
    public IBrush? PlayedBrush { get => GetValue(PlayedBrushProperty); set => SetValue(PlayedBrushProperty, value); }
    public IBrush? UnplayedBrush { get => GetValue(UnplayedBrushProperty); set => SetValue(UnplayedBrushProperty, value); }

    /// <summary>Raised when the user clicks or drags on the waveform (normalized <c>0.0..1.0</c>).</summary>
    public event Action<double>? UserSeeked;

    internal void SetSeed(string? seed)
    {
        _fallbackSamples = AudioWaveformAnalyzer.GenerateDeterministicEnvelope(seed, 64);
        InvalidateVisual();
    }

    private void SyncAnimationTimer()
    {
        if (IsPlaying && VisualRoot is not null)
            _animTimer.Start();
        else
            _animTimer.Stop();
    }

    public override void Render(DrawingContext context)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 8 || h <= 6) return;

        var t = _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        static SolidColorBrush ToBrush(OpenUIColor c) => new(Color.FromArgb(c.A, c.R, c.G, c.B));
        var playedBrush = PlayedBrush ?? ToBrush(t.Accent);
        var unplayedBrush = UnplayedBrush ?? ToBrush(t.BorderInteractive);
        var hoverBrush = ToBrush(t.TextMuted);

        var data = Samples is { Count: > 0 } s ? s : _fallbackSamples;
        var count = data.Count;
        var progress = Math.Clamp(Progress, 0.0, 1.0);

        var gap = count > 80 ? 1.5 : 2.5;
        var barW = Math.Max(2.0, (w - gap * (count - 1)) / count);
        var radius = Math.Min(barW / 2.0, 3.0);
        var maxBarH = Math.Max(4.0, h - 4.0);
        var cy = h / 2.0;

        for (var i = 0; i < count; i++)
        {
            var x = i * (barW + gap);
            if (x > w) break;

            var ratio = (double)i / Math.Max(1, count - 1);
            var amp = Math.Clamp(data[i], 0.08, 1.0);

            // Subtle live breathing near the active playhead when playing
            if (IsPlaying)
            {
                var dist = Math.Abs(ratio - progress);
                if (dist < 0.14)
                {
                    var mod = 1.0 + 0.18 * Math.Sin(_animPhase * 1.9 + i * 0.7) * (1.0 - dist / 0.14);
                    amp = Math.Clamp(amp * mod, 0.10, 1.0);
                }
            }

            var barH = Math.Max(4.0, amp * maxBarH);
            var y = cy - barH / 2.0;
            var brush = ratio <= progress ? playedBrush : unplayedBrush;

            context.DrawRectangle(
                brush,
                null,
                new RoundedRect(new Rect(x, y, barW, barH), radius));
        }

        // Hover playhead indicator
        if (IsInteractive && _hoverRatio is { } hr)
        {
            var hx = Math.Clamp(hr * w, 1.0, w - 1.0);
            context.DrawLine(new Pen(hoverBrush, 1.5), new Point(hx, 2), new Point(hx, h - 2));
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!IsInteractive || Bounds.Width <= 1) return;

        var ratio = Math.Clamp(e.GetPosition(this).X / Bounds.Width, 0.0, 1.0);
        _hoverRatio = ratio;

        if (_isDragging)
        {
            Progress = ratio;
            UserSeeked?.Invoke(ratio);
            e.Handled = true;
        }
        else
        {
            InvalidateVisual();
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hoverRatio = null;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsInteractive || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Bounds.Width <= 1)
            return;

        _isDragging = true;
        e.Pointer.Capture(this);
        var ratio = Math.Clamp(e.GetPosition(this).X / Bounds.Width, 0.0, 1.0);
        Progress = ratio;
        UserSeeked?.Invoke(ratio);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_isDragging) return;
        _isDragging = false;
        if (ReferenceEquals(e.Pointer.Captured, this))
            e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_isDragging)
        {
            _isDragging = false;
            InvalidateVisual();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _isDragging = false;
        _hoverRatio = null;
    }
}
