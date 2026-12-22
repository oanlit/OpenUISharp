using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Standalone, <see cref="StyledProperty{TValue}"/>-driven Skia/Avalonia real-time audio spectrum visualizer.
/// Supports <c>"bars"</c>, <c>"line"</c>, and <c>"circle"</c> modes with either externally bound FFT
/// <see cref="Bands"/> or smooth 60fps procedural animation.
/// </summary>
public sealed class AudioSpectrumControl : Border
{
    public static readonly StyledProperty<string> ModeProperty =
        AvaloniaProperty.Register<AudioSpectrumControl, string>(nameof(Mode), "bars");

    public static readonly StyledProperty<bool> IsPlayingProperty =
        AvaloniaProperty.Register<AudioSpectrumControl, bool>(nameof(IsPlaying), true);

    public static readonly StyledProperty<IReadOnlyList<double>?> BandsProperty =
        AvaloniaProperty.Register<AudioSpectrumControl, IReadOnlyList<double>?>(nameof(Bands));

    public static readonly StyledProperty<double> ViewHeightProperty =
        AvaloniaProperty.Register<AudioSpectrumControl, double>(nameof(ViewHeight), 200.0);

    public static readonly StyledProperty<bool> ShowControlsProperty =
        AvaloniaProperty.Register<AudioSpectrumControl, bool>(nameof(ShowControls));

    private readonly OpenUIThemeTokens? _explicitTheme;
    private readonly SpectrumCanvas _canvas;
    private readonly Grid _toolbar;
    private readonly Button _toggleBtn;
    private readonly TextBlock _toggleText;
    private readonly Button _modeBtn;
    private readonly TextBlock _modeText;

    private static readonly string[] Modes = ["bars", "line", "circle"];

    static AudioSpectrumControl()
    {
        ModeProperty.Changed.AddClassHandler<AudioSpectrumControl>((c, _) =>
        {
            c._canvas.Mode = c.Mode;
            c.UpdateToolbarLabels();
        });
        IsPlayingProperty.Changed.AddClassHandler<AudioSpectrumControl>((c, _) =>
        {
            c._canvas.IsPlaying = c.IsPlaying;
            c.UpdateToolbarLabels();
        });
        BandsProperty.Changed.AddClassHandler<AudioSpectrumControl>((c, _) => c._canvas.Bands = c.Bands);
        ViewHeightProperty.Changed.AddClassHandler<AudioSpectrumControl>((c, _) => c._canvas.Height = Math.Clamp(c.ViewHeight, 100, 480));
        ShowControlsProperty.Changed.AddClassHandler<AudioSpectrumControl>((c, _) => c._toolbar.IsVisible = c.ShowControls);
    }

    public AudioSpectrumControl() : this(null)
    {
    }

    internal AudioSpectrumControl(OpenUIThemeTokens? explicitTheme)
    {
        _explicitTheme = explicitTheme;

        _canvas = new SpectrumCanvas
        {
            Height = 200,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        _toggleText = new TextBlock { FontSize = 12, FontWeight = FontWeight.Medium };
        _toggleBtn = new Button
        {
            Content = _toggleText,
            Padding = new Thickness(12, 5),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1)
        };
        _toggleBtn.Click += (_, _) => IsPlaying = !IsPlaying;

        _modeText = new TextBlock { FontSize = 12, FontWeight = FontWeight.Medium };
        _modeBtn = new Button
        {
            Content = _modeText,
            Padding = new Thickness(12, 5),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1)
        };
        _modeBtn.Click += (_, _) =>
        {
            var cur = (Mode ?? "bars").ToLowerInvariant();
            var idx = Array.IndexOf(Modes, cur);
            Mode = Modes[(idx + 1) % Modes.Length];
        };

        _toolbar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            Margin = new Thickness(0, 8, 0, 0),
            IsVisible = false
        };
        Grid.SetColumn(_toggleBtn, 0);
        Grid.SetColumn(_modeBtn, 2);
        _toolbar.Children.Add(_toggleBtn);
        _toolbar.Children.Add(_modeBtn);

        var canvasFrame = new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.Parse("#101218")),
            ClipToBounds = true,
            Child = _canvas
        };

        Child = new StackPanel
        {
            Spacing = 0,
            Children = { canvasFrame, _toolbar }
        };

        ActualThemeVariantChanged += (_, _) => ApplyTheme();
        ApplyTheme();
        UpdateToolbarLabels();
    }

    public string Mode { get => GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    public bool IsPlaying { get => GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public IReadOnlyList<double>? Bands { get => GetValue(BandsProperty); set => SetValue(BandsProperty, value); }
    public double ViewHeight { get => GetValue(ViewHeightProperty); set => SetValue(ViewHeightProperty, value); }
    public bool ShowControls { get => GetValue(ShowControlsProperty); set => SetValue(ShowControlsProperty, value); }

    private static SolidColorBrush ToBrush(OpenUIColor c) => new(Color.FromArgb(c.A, c.R, c.G, c.B));

    private void ApplyTheme()
    {
        var t = _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        _toggleBtn.Background = ToBrush(t.Surface);
        _toggleBtn.BorderBrush = ToBrush(t.BorderDefault);
        _toggleText.Foreground = ToBrush(t.TextPrimary);

        _modeBtn.Background = ToBrush(t.Surface);
        _modeBtn.BorderBrush = ToBrush(t.BorderDefault);
        _modeText.Foreground = ToBrush(t.TextPrimary);
    }

    private void UpdateToolbarLabels()
    {
        _toggleText.Text = IsPlaying ? "Pause" : "Resume";
        _modeText.Text = (Mode ?? "bars").ToLowerInvariant() switch
        {
            "line" => "Mode: Line",
            "circle" => "Mode: Circle",
            _ => "Mode: Bars"
        };
    }

    private sealed class SpectrumCanvas : Control
    {
        private const int BandCount = 64;
        private static readonly string[] FreqLabels = ["20 Hz", "100 Hz", "500 Hz", "2 kHz", "10 kHz", "20 kHz"];
        private static readonly string[] CompactFreqLabels = ["20 Hz", "250 Hz", "2 kHz", "20 kHz"];
        private static readonly IBrush BgBrush = new SolidColorBrush(Color.Parse("#101218"));
        private static readonly Pen GridPen = new(new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)), 1.0);
        private static readonly Pen RingPen = new(new SolidColorBrush(Color.Parse("#4B5975")), 1.5);
        private static readonly Pen LineStrokePen = new(new SolidColorBrush(Color.Parse("#A3D8EF")), 2.0);
        private static readonly IBrush LabelBrush = new SolidColorBrush(Color.Parse("#8B96AA"));
        private static readonly LinearGradientBrush BarGradient = new()
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#A3D8EF"), 0.0),
                new GradientStop(Color.Parse("#6587CE"), 0.52),
                new GradientStop(Color.Parse("#424C85"), 1.0)
            }
        };

        private readonly DispatcherTimer _timer;
        private readonly double[] _smoothed = new double[BandCount];
        private double _phase;
        private string _mode = "bars";
        private bool _isPlaying = true;
        private IReadOnlyList<double>? _bands;

        public SpectrumCanvas()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(22) };
            _timer.Tick += (_, _) =>
            {
                _phase += 0.048;
                InvalidateVisual();
            };

            AttachedToVisualTree += (_, _) => SyncTimer();
            DetachedFromVisualTree += (_, _) => _timer.Stop();
        }

        public string Mode
        {
            get => _mode;
            set { _mode = string.IsNullOrWhiteSpace(value) ? "bars" : value.Trim().ToLowerInvariant(); InvalidateVisual(); }
        }

        public bool IsPlaying
        {
            get => _isPlaying;
            set { _isPlaying = value; SyncTimer(); InvalidateVisual(); }
        }

        public IReadOnlyList<double>? Bands
        {
            get => _bands;
            set { _bands = value; SyncTimer(); InvalidateVisual(); }
        }

        private void SyncTimer()
        {
            if (VisualRoot is not null && (_isPlaying || _bands is { Count: > 0 }))
                _timer.Start();
            else
                _timer.Stop();
        }

        private void ComputeBands()
        {
            if (_bands is { Count: > 0 } external)
            {
                for (var i = 0; i < BandCount; i++)
                {
                    var idx = (int)((double)i / BandCount * external.Count);
                    var target = Math.Clamp(external[Math.Min(idx, external.Count - 1)], 0.03, 1.0);
                    _smoothed[i] = _smoothed[i] * 0.45 + target * 0.55;
                }
                return;
            }

            for (var i = 0; i < BandCount; i++)
            {
                double target;
                if (_isPlaying)
                {
                    var raw = (0.36
                        + 0.29 * Math.Sin(i * 0.27 + _phase * 2.0)
                        + 0.18 * Math.Sin(i * 0.69 - _phase * 3.0)
                        + 0.12 * Math.Cos(i * 0.13 + _phase * 4.0)) * Math.Exp(-i / 100.0);
                    target = Math.Clamp(raw, 0.04, 0.98);
                }
                else
                {
                    target = 0.06 + 0.04 * Math.Sin(i * 0.22);
                }
                _smoothed[i] = _smoothed[i] * 0.55 + target * 0.45;
            }
        }

        public override void Render(DrawingContext context)
        {
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 16 || h <= 16) return;

            ComputeBands();

            context.FillRectangle(BgBrush, new Rect(0, 0, w, h));

            if (_mode == "circle")
            {
                RenderCircle(context, w, h);
                return;
            }

            var padL = 18.0;
            var padR = 18.0;
            var padT = 16.0;
            var padB = 26.0;
            var plotW = Math.Max(10.0, w - padL - padR);
            var plotH = Math.Max(10.0, h - padT - padB);
            var baseY = padT + plotH;

            // Subtle horizontal gridlines
            for (var g = 0; g < 4; g++)
            {
                var gy = padT + plotH * g / 4.0;
                context.DrawLine(GridPen, new Point(padL, gy), new Point(w - padR, gy));
            }

            if (_mode == "line")
            {
                var fillGeo = new StreamGeometry();
                var strokeGeo = new StreamGeometry();
                using (var fc = fillGeo.Open())
                using (var sc = strokeGeo.Open())
                {
                    fc.BeginFigure(new Point(padL, baseY), isFilled: true);
                    for (var i = 0; i < BandCount; i++)
                    {
                        var x = padL + plotW * i / (BandCount - 1);
                        var y = baseY - _smoothed[i] * plotH;
                        fc.LineTo(new Point(x, y));
                        if (i == 0) sc.BeginFigure(new Point(x, y), isFilled: false);
                        else sc.LineTo(new Point(x, y));
                    }
                    fc.LineTo(new Point(padL + plotW, baseY));
                    fc.EndFigure(isClosed: true);
                    sc.EndFigure(isClosed: false);
                }

                context.DrawGeometry(BarGradient, null, fillGeo);
                context.DrawGeometry(null, LineStrokePen, strokeGeo);
            }
            else
            {
                var step = plotW / BandCount;
                var barW = Math.Max(2.0, step * 0.68);
                var radius = Math.Min(barW / 2.0, 2.5);

                for (var i = 0; i < BandCount; i++)
                {
                    var x = padL + i * step + (step - barW) / 2.0;
                    var bh = Math.Max(3.0, _smoothed[i] * plotH);
                    context.DrawRectangle(
                        BarGradient,
                        null,
                        new RoundedRect(new Rect(x, baseY - bh, barW, bh), radius, radius, 0, 0));
                }
            }

            // Frequency axis labels (adaptive density + collision guard for narrow mobile viewports)
            var labels = plotW < 300 ? CompactFreqLabels : FreqLabels;
            var tf = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Normal);
            var lastRight = double.NegativeInfinity;
            for (var i = 0; i < labels.Length; i++)
            {
                var ft = new FormattedText(labels[i], CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 10.5, LabelBrush);
                var lx = padL + plotW * i / (labels.Length - 1);
                if (i == labels.Length - 1) lx -= ft.Width;
                else if (i > 0) lx -= ft.Width / 2.0;
                var clampedX = Math.Clamp(lx, padL, w - padR - ft.Width);
                if (i > 0 && i < labels.Length - 1 && clampedX < lastRight + 8)
                    continue;
                context.DrawText(ft, new Point(clampedX, baseY + 6));
                lastRight = clampedX + ft.Width;
            }
        }

        private void RenderCircle(DrawingContext context, double w, double h)
        {
            var cx = w / 2.0;
            var cy = h / 2.0;
            var minDim = Math.Min(w, h);
            var innerR = Math.Max(18.0, minDim * 0.20);
            var maxRay = Math.Max(14.0, minDim * 0.25);

            context.DrawEllipse(null, RingPen, new Point(cx, cy), innerR - 4, innerR - 4);

            for (var i = 0; i < BandCount; i++)
            {
                var angle = (double)i / BandCount * Math.PI * 2.0 - Math.PI / 2.0;
                var cos = Math.Cos(angle);
                var sin = Math.Sin(angle);
                var len = _smoothed[i] * maxRay;

                var p1 = new Point(cx + innerR * cos, cy + innerR * sin);
                var p2 = new Point(cx + (innerR + len) * cos, cy + (innerR + len) * sin);

                var color = HslToColor(190.0 + i * 1.5, 0.65, 0.65);
                var pen = new Pen(new SolidColorBrush(color), Math.Max(2.5, minDim * 0.015), lineCap: PenLineCap.Round);
                context.DrawLine(pen, p1, p2);
            }
        }

        private static Color HslToColor(double h, double s, double l)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            var c = (1.0 - Math.Abs(2.0 * l - 1.0)) * s;
            var x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            var m = l - c / 2.0;
            var (r, g, b) = h switch
            {
                < 60 => (c, x, 0.0),
                < 120 => (x, c, 0.0),
                < 180 => (0.0, c, x),
                < 240 => (0.0, x, c),
                < 300 => (x, 0.0, c),
                _ => (c, 0.0, x)
            };
            return Color.FromRgb(
                (byte)Math.Clamp(Math.Round((r + m) * 255), 0, 255),
                (byte)Math.Clamp(Math.Round((g + m) * 255), 0, 255),
                (byte)Math.Clamp(Math.Round((b + m) * 255), 0, 255));
        }
    }
}
