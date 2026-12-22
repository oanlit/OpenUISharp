using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Sleek custom-drawn media scrub bar (progress / volume) supporting both horizontal and vertical orientation:
/// thin rounded track, crisp active fill, circular thumb, and direct click-or-drag interaction.
/// </summary>
internal sealed class MediaScrubBar : Control
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<MediaScrubBar, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<MediaScrubBar, double>(nameof(Minimum), 0.0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<MediaScrubBar, double>(nameof(Maximum), 1000.0);

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<MediaScrubBar, double>(nameof(Value), 0.0);

    public static readonly StyledProperty<IBrush> TrackBrushProperty =
        AvaloniaProperty.Register<MediaScrubBar, IBrush>(nameof(TrackBrush), new SolidColorBrush(Color.FromArgb(85, 255, 255, 255)));

    public static readonly StyledProperty<IBrush> FillBrushProperty =
        AvaloniaProperty.Register<MediaScrubBar, IBrush>(nameof(FillBrush), Brushes.White);

    public static readonly StyledProperty<IBrush> ThumbBrushProperty =
        AvaloniaProperty.Register<MediaScrubBar, IBrush>(nameof(ThumbBrush), Brushes.White);

    public static readonly StyledProperty<double> TrackHeightProperty =
        AvaloniaProperty.Register<MediaScrubBar, double>(nameof(TrackHeight), 3.5);

    public static readonly StyledProperty<double> ThumbRadiusProperty =
        AvaloniaProperty.Register<MediaScrubBar, double>(nameof(ThumbRadius), 5.5);

    private bool _isDragging;
    private bool _isHovered;

    static MediaScrubBar()
    {
        AffectsRender<MediaScrubBar>(
            OrientationProperty,
            MinimumProperty,
            MaximumProperty,
            ValueProperty,
            TrackBrushProperty,
            FillBrushProperty,
            ThumbBrushProperty,
            TrackHeightProperty,
            ThumbRadiusProperty);
    }

    public MediaScrubBar()
    {
        Height = 20;
        try { Cursor = new Cursor(StandardCursorType.Hand); }
        catch (InvalidOperationException) { }
    }

    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public IBrush TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public IBrush FillBrush { get => GetValue(FillBrushProperty); set => SetValue(FillBrushProperty, value); }
    public IBrush ThumbBrush { get => GetValue(ThumbBrushProperty); set => SetValue(ThumbBrushProperty, value); }
    public double TrackHeight { get => GetValue(TrackHeightProperty); set => SetValue(TrackHeightProperty, value); }
    public double ThumbRadius { get => GetValue(ThumbRadiusProperty); set => SetValue(ThumbRadiusProperty, value); }

    /// <summary>Raised only when the user clicks or drags the bar (never on programmatic <see cref="Value"/> updates).</summary>
    public event Action<double>? UserValueChanged;

    public override void Render(DrawingContext context)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 2 || h <= 2) return;

        var thumbR = _isDragging || _isHovered ? ThumbRadius + 1.0 : ThumbRadius;
        var trackThickness = _isDragging || _isHovered ? TrackHeight + 1.0 : TrackHeight;
        var trackRadius = trackThickness / 2.0;

        var range = Math.Max(1e-9, Maximum - Minimum);
        var ratio = Math.Clamp((Value - Minimum) / range, 0.0, 1.0);

        if (Orientation == Orientation.Vertical)
        {
            var pad = Math.Max(thumbR, 6.0);
            var usableH = Math.Max(1.0, h - pad * 2.0);
            var cx = w / 2.0;
            var trackX = cx - trackThickness / 2.0;
            var fillH = usableH * ratio;
            var bottomY = pad + usableH;
            var thumbY = bottomY - fillH;

            context.DrawRectangle(
                TrackBrush,
                null,
                new RoundedRect(new Rect(trackX, pad, trackThickness, usableH), trackRadius));

            if (fillH > 0.5)
            {
                context.DrawRectangle(
                    FillBrush,
                    null,
                    new RoundedRect(new Rect(trackX, thumbY, trackThickness, fillH), trackRadius));
            }

            context.DrawEllipse(ThumbBrush, null, new Point(cx, thumbY), thumbR, thumbR);
        }
        else
        {
            var pad = Math.Max(thumbR, 6.0);
            var usableW = Math.Max(1.0, w - pad * 2.0);
            var cy = h / 2.0;
            var trackY = cy - trackThickness / 2.0;
            var fillW = usableW * ratio;

            context.DrawRectangle(
                TrackBrush,
                null,
                new RoundedRect(new Rect(pad, trackY, usableW, trackThickness), trackRadius));

            if (fillW > 0.5)
            {
                context.DrawRectangle(
                    FillBrush,
                    null,
                    new RoundedRect(new Rect(pad, trackY, fillW, trackThickness), trackRadius));
            }

            context.DrawEllipse(ThumbBrush, null, new Point(pad + fillW, cy), thumbR, thumbR);
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _isHovered = true;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _isHovered = false;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _isDragging = true;
        e.Pointer.Capture(this);
        UpdateFromPointer(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isDragging) return;
        UpdateFromPointer(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_isDragging) return;
        _isDragging = false;
        if (ReferenceEquals(e.Pointer.Captured, this))
            e.Pointer.Capture(null);
        InvalidateVisual();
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
        _isHovered = false;
    }

    private void UpdateFromPointer(Point pos)
    {
        var pad = Math.Max(ThumbRadius, 6.0);
        double ratio;
        if (Orientation == Orientation.Vertical)
        {
            var usableH = Math.Max(1.0, Bounds.Height - pad * 2.0);
            ratio = 1.0 - Math.Clamp((pos.Y - pad) / usableH, 0.0, 1.0);
        }
        else
        {
            var usableW = Math.Max(1.0, Bounds.Width - pad * 2.0);
            ratio = Math.Clamp((pos.X - pad) / usableW, 0.0, 1.0);
        }

        var next = Minimum + ratio * (Maximum - Minimum);
        Value = next;
        UserValueChanged?.Invoke(next);
    }
}
