using System.Diagnostics;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenUISharp.Register.Interface;
using SkiaSharp;

namespace OpenUISharp.Avalonia.Shader.Controls;

// Shared by controls registered on one library. Attachment and detachment run on the UI thread.
internal sealed class ShaderBudget
{
    private int _attached;

    internal bool TryAcquire()
    {
        if (_attached >= 2) return false;
        _attached++;
        return true;
    }

    internal void Release() => _attached--;

    internal static string? Validate(string source)
    {
        if (source.Length > 4096) return "Restricted shaders are limited to 4096 characters.";
        if (Regex.IsMatch(source, @"\b(for|while|do|shader)\b|#") ||
            source.Count(c => c == '{') != 1 || source.Count(c => c == ';') > 48)
            return "Use a single main block with at most 48 statements, no loops, directives or child shaders.";
        return null;
    }
}

/// <summary>
/// Standalone, <see cref="StyledProperty{TValue}"/>-driven native SkSL fragment shader control.
/// Renders GPU-accelerated Skia <see cref="SKRuntimeEffect"/> shaders directly inside Avalonia's
/// rendering pipeline (zero WebView, zero airspace issues, native clipping and rounded corners).
/// </summary>
public sealed class SkslShaderControl : Border
{
    public static readonly StyledProperty<string> ShaderCodeProperty =
        AvaloniaProperty.Register<SkslShaderControl, string>(nameof(ShaderCode), string.Empty);

    public static readonly StyledProperty<IReadOnlyDictionary<string, object>?> UniformsProperty =
        AvaloniaProperty.Register<SkslShaderControl, IReadOnlyDictionary<string, object>?>(nameof(Uniforms));

    public static readonly StyledProperty<bool> IsPlayingProperty =
        AvaloniaProperty.Register<SkslShaderControl, bool>(nameof(IsPlaying), true);

    public static readonly StyledProperty<bool> IsStreamingProperty =
        AvaloniaProperty.Register<SkslShaderControl, bool>(nameof(IsStreaming));

    public static readonly StyledProperty<double> ViewHeightProperty =
        AvaloniaProperty.Register<SkslShaderControl, double>(nameof(ViewHeight), 260.0);

    private static readonly Regex UnsafeLoopRegex = new(@"\b(while|do)\s*[\(\{]", RegexOptions.Compiled);
    private const int MaxShaderSourceLength = 16 * 1024;

    private readonly OpenUIThemeTokens? _explicitTheme;
    private readonly ShaderCanvas _canvas;
    private readonly ShaderBudget? _budget;
    private bool _admitted;
    private readonly Border _loadingPill;
    private readonly TextBlock _loadingText;
    private readonly global::Avalonia.Controls.Shapes.Ellipse[] _loadingDots;
    private readonly TranslateTransform[] _dotTransforms;
    private readonly Border _errorOverlay;
    private readonly TextBlock _errorText;

    static SkslShaderControl()
    {
        ShaderCodeProperty.Changed.AddClassHandler<SkslShaderControl>((c, _) => c.CompileShader());
        UniformsProperty.Changed.AddClassHandler<SkslShaderControl>((c, _) => c._canvas.SetUniforms(c.Uniforms));
        IsPlayingProperty.Changed.AddClassHandler<SkslShaderControl>((c, _) => c._canvas.IsPlaying = c.IsPlaying);
        IsStreamingProperty.Changed.AddClassHandler<SkslShaderControl>((c, _) => c.OnStreamingChanged());
        ViewHeightProperty.Changed.AddClassHandler<SkslShaderControl>((c, _) => c._canvas.Height = Math.Clamp(c.ViewHeight, 80.0, 720.0));
    }

    public SkslShaderControl() : this(null)
    {
    }

    internal SkslShaderControl(OpenUIThemeTokens? explicitTheme, ShaderBudget? budget = null)
    {
        _explicitTheme = explicitTheme;

        _budget = budget;
        _canvas = new ShaderCanvas(budget is not null)
        {
            Height = 260.0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        _loadingText = new TextBlock
        {
            Text = "Generating shader",
            FontSize = 12,
            FontWeight = FontWeight.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };

        _loadingDots = new global::Avalonia.Controls.Shapes.Ellipse[3];
        _dotTransforms = new TranslateTransform[3];
        var dotsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 3,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 2, 0, 0)
        };
        for (var i = 0; i < 3; i++)
        {
            var tr = new TranslateTransform();
            var dot = new global::Avalonia.Controls.Shapes.Ellipse
            {
                Width = 4,
                Height = 4,
                RenderTransform = tr
            };
            _dotTransforms[i] = tr;
            _loadingDots[i] = dot;
            dotsPanel.Children.Add(dot);
        }

        _loadingPill = new Border
        {
            Padding = new Thickness(12, 6),
            CornerRadius = new CornerRadius(999),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { _loadingText, dotsPanel }
            }
        };

        _canvas.ShimmerTick += UpdateLoadingDotsAnimation;

        _errorText = new TextBlock
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        _errorOverlay = new Border
        {
            Padding = new Thickness(16),
            IsVisible = false,
            Child = _errorText
        };

        var host = new Grid();
        host.Children.Add(_canvas);
        host.Children.Add(_loadingPill);
        host.Children.Add(_errorOverlay);

        BorderThickness = new Thickness(1);
        ClipToBounds = true;
        Child = host;

        DetachedFromVisualTree += (_, _) =>
        {
            _canvas.ReleaseEffect();
            if (_admitted) _budget!.Release();
            _admitted = false;
        };
        AttachedToVisualTree += (_, _) => CompileShader();
        ActualThemeVariantChanged += (_, _) => ApplyTheme();

        ApplyTheme();
    }

    public string ShaderCode { get => GetValue(ShaderCodeProperty); set => SetValue(ShaderCodeProperty, value); }
    public IReadOnlyDictionary<string, object>? Uniforms { get => GetValue(UniformsProperty); set => SetValue(UniformsProperty, value); }
    public bool IsPlaying { get => GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public bool IsStreaming { get => GetValue(IsStreamingProperty); set => SetValue(IsStreamingProperty, value); }
    public double ViewHeight { get => GetValue(ViewHeightProperty); set => SetValue(ViewHeightProperty, value); }

    /// <summary>Last SkSL validation or compilation error, if any.</summary>
    public string? ErrorMessage => _errorOverlay.IsVisible ? _errorText.Text : null;

    /// <summary>
    /// Validates untrusted SkSL source before compiling (length guard and banning unbounded <c>while</c>/<c>do</c> loops).
    /// </summary>
    public static string? ValidateShaderSource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return "Shader source is empty.";
        if (source.Length > MaxShaderSourceLength)
            return $"Shader source exceeds maximum length ({MaxShaderSourceLength} characters).";
        if (UnsafeLoopRegex.IsMatch(source))
            return "Unbounded 'while' / 'do' loops are blocked in SkSL shaders for GPU safety. Use bounded 'for' loops instead.";
        return null;
    }

    private static SolidColorBrush ToBrush(OpenUIColor c) => new(Color.FromArgb(c.A, c.R, c.G, c.B));

    private void ApplyTheme()
    {
        var t = _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        Background = ToBrush(t.SurfaceSunk);
        BorderBrush = ToBrush(t.BorderDefault);
        CornerRadius = new CornerRadius(t.RadiusLg);

        _errorOverlay.Background = ToBrush(t.SurfaceSunk);
        _errorText.Foreground = ToBrush(t.WarningFg);
        _loadingPill.Background = new SolidColorBrush(t.IsDark
            ? Color.FromArgb(190, 24, 28, 38)
            : Color.FromArgb(215, 255, 255, 255));
        _loadingPill.BorderBrush = ToBrush(t.BorderDefault);
        var textBrush = ToBrush(t.TextSecondary);
        _loadingText.Foreground = textBrush;
        foreach (var dot in _loadingDots)
            dot.Fill = textBrush;
        _canvas.IsDarkTheme = t.IsDark;
    }

    private void UpdateLoadingDotsAnimation(float elapsedSeconds)
    {
        if (!_loadingPill.IsVisible) return;
        for (var i = 0; i < 3; i++)
        {
            var wave = Math.Max(0.0, Math.Sin(elapsedSeconds * 5.2 - i * 1.05));
            _dotTransforms[i].Y = -3.5 * wave;
            _loadingDots[i].Opacity = 0.42 + 0.58 * wave;
        }
    }

    private void OnStreamingChanged()
    {
        var shimmering = IsStreaming && !_canvas.HasCompiledEffect;
        _canvas.IsShimmering = shimmering;
        _loadingPill.IsVisible = shimmering;
        CompileShader();
    }

    private void CompileShader()
    {
        var code = ShaderCode;
        if (_budget is not null && VisualRoot is not null && !_admitted)
        {
            _admitted = _budget.TryAcquire();
            if (!_admitted)
            {
                _canvas.IsShimmering = _loadingPill.IsVisible = false;
                ShowError("Only two shader views can be attached at once.");
                return;
            }
        }

        var validationError = ValidateShaderSource(code);
        if (_budget is not null)
        {
            if (IsStreaming)
            {
                _canvas.ReleaseEffect();
                _canvas.IsShimmering = _loadingPill.IsVisible = _admitted;
                ShowError(null);
                return;
            }
            validationError ??= ShaderBudget.Validate(code);
        }
        if (validationError is not null)
        {
            _canvas.ReleaseEffect();
            if (IsStreaming)
            {
                _canvas.IsShimmering = true;
                _loadingPill.IsVisible = true;
                ShowError(null);
            }
            else
            {
                _canvas.IsShimmering = false;
                _loadingPill.IsVisible = false;
                ShowError(validationError);
            }
            return;
        }

        // Skip native Skia compilation until attached to a visual tree so pure headless unit tests don't require native Skia.
        if (VisualRoot is null)
        {
            ShowError(null);
            return;
        }

        var error = _canvas.SetShaderCode(code);
        if (error is not null && IsStreaming)
        {
            _canvas.IsShimmering = true;
            _loadingPill.IsVisible = true;
            ShowError(null);
        }
        else
        {
            _canvas.IsShimmering = false;
            _loadingPill.IsVisible = false;
            ShowError(error);
        }
    }

    private void ShowError(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            _errorOverlay.IsVisible = false;
            _errorText.Text = string.Empty;
        }
        else
        {
            _errorText.Text = message;
            _errorOverlay.IsVisible = true;
        }
    }

    /// <summary>
    /// Thread-safe reference-counted wrapper around <see cref="SKRuntimeEffect"/> so the UI thread
    /// never disposes the native Skia effect while Avalonia's render thread is still executing a <see cref="SkslDrawOp"/>.
    /// </summary>
    private sealed class RefCountedEffect(SKRuntimeEffect effect)
    {
        private int _refCount = 1;
        public SKRuntimeEffect Effect { get; } = effect;

        public bool TryAddRef()
        {
            while (true)
            {
                var current = Volatile.Read(ref _refCount);
                if (current <= 0) return false;
                if (Interlocked.CompareExchange(ref _refCount, current + 1, current) == current)
                    return true;
            }
        }

        public void Release()
        {
            if (Interlocked.Decrement(ref _refCount) == 0)
                Effect.Dispose();
        }
    }

    private sealed class ShaderCanvas : Control
    {
        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _stopwatch = new();
        private RefCountedEffect? _effect;
        private string? _compiledCode;
        private IReadOnlyDictionary<string, object>? _uniforms;
        private bool _isPlaying = true;
        private bool _isShimmering;
        private bool _isDarkTheme;
        private float _elapsedSeconds;
        private long _lastTickMs;
        private Point _pointerPos;
        private Point _prevPointerPos;
        private bool _pointerDown;
        private bool _hasPointerMoved;
        private readonly FeedbackSurfacePair _feedback = new();

        public event Action<float>? ShimmerTick;

        public ShaderCanvas(bool restricted)
        {
            _timer = new DispatcherTimer { Interval = restricted ? TimeSpan.FromSeconds(1.0 / 30) : TimeSpan.FromMilliseconds(16) };
            _timer.Tick += (_, _) =>
            {
                if (_isPlaying || _isShimmering)
                {
                    var now = _stopwatch.ElapsedMilliseconds;
                    var dt = Math.Clamp((now - _lastTickMs) / 1000.0f, 0.0f, 0.05f);
                    _lastTickMs = now;
                    _elapsedSeconds += dt;
                    if (_isShimmering)
                        ShimmerTick?.Invoke(_elapsedSeconds);
                    InvalidateVisual();
                }
            };

            AttachedToVisualTree += (_, _) => SyncTimer();
            DetachedFromVisualTree += (_, _) => _timer.Stop();
        }

        public bool HasCompiledEffect => _effect is not null;

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set { _isDarkTheme = value; InvalidateVisual(); }
        }

        public bool IsShimmering
        {
            get => _isShimmering;
            set { _isShimmering = value; SyncTimer(); InvalidateVisual(); }
        }

        public bool IsPlaying
        {
            get => _isPlaying;
            set { _isPlaying = value; SyncTimer(); InvalidateVisual(); }
        }

        public void SetUniforms(IReadOnlyDictionary<string, object>? uniforms)
        {
            _uniforms = uniforms;
            InvalidateVisual();
        }

        public string? SetShaderCode(string code)
        {
            if (string.Equals(_compiledCode, code, StringComparison.Ordinal) && _effect is not null)
                return null;

            ReleaseEffect();
            try
            {
                var effect = SKRuntimeEffect.CreateShader(code, out var errorText);
                if (effect is null)
                    return $"SkSL compile error: {errorText}";

                _effect = new RefCountedEffect(effect);
                _compiledCode = code;
                SyncTimer();
                InvalidateVisual();
                return null;
            }
            catch (Exception ex)
            {
                return $"SkSL runtime unavailable: {ex.Message}";
            }
        }

        public void ReleaseEffect()
        {
            _timer.Stop();
            var old = _effect;
            _effect = null;
            _compiledCode = null;
            old?.Release();
            _feedback.Dispose();
        }

        private void SyncTimer()
        {
            if (VisualRoot is not null && ((_effect is not null && _isPlaying) || _isShimmering))
            {
                if (!_stopwatch.IsRunning) _stopwatch.Start();
                _lastTickMs = _stopwatch.ElapsedMilliseconds;
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            var pos = e.GetPosition(this);
            if (!_hasPointerMoved)
            {
                _prevPointerPos = pos;
                _hasPointerMoved = true;
            }
            _pointerPos = pos;
            if (!_isPlaying) InvalidateVisual();
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            var pos = e.GetPosition(this);
            _prevPointerPos = pos;
            _pointerPos = pos;
            _hasPointerMoved = true;
            _pointerDown = true;
            if (!_isPlaying) InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _pointerDown = false;
            if (!_isPlaying) InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
            if (bounds.Width <= 1 || bounds.Height <= 1)
                return;

            var effectRef = _effect;
            if (effectRef is null)
            {
                if (_isShimmering)
                    RenderShimmerCard(context, bounds);
                return;
            }

            if (!effectRef.TryAddRef())
                return;

            var scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
            var snapshot = BuildUniformSnapshot(effectRef.Effect, bounds.Width, bounds.Height, scale);
            _prevPointerPos = _pointerPos;
            var usesFeedback = UsesPreviousFrame(effectRef.Effect);
            context.Custom(new SkslDrawOp(bounds, effectRef, snapshot, usesFeedback ? _feedback : null));
        }

        private static bool UsesPreviousFrame(SKRuntimeEffect effect)
        {
            foreach (var child in effect.Children)
            {
                if (string.Equals(child, "iPreviousFrame", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private void RenderShimmerCard(DrawingContext context, Rect bounds)
        {
            // Subtle, low-saturation pearlescent breathing skeleton so it reads clearly as a loading state.
            var t = _elapsedSeconds;
            var baseColor = _isDarkTheme ? Color.Parse("#161922") : Color.Parse("#F3F4F6");
            context.FillRectangle(new SolidColorBrush(baseColor), bounds);

            byte blobAlpha = _isDarkTheme ? (byte)36 : (byte)34;
            DrawFlowingBlob(context, bounds,
                0.30 + 0.25 * Math.Sin(t * 0.95),
                0.38 + 0.22 * Math.Cos(t * 0.75),
                0.65,
                Color.FromArgb(blobAlpha, 96, 165, 250));

            DrawFlowingBlob(context, bounds,
                0.70 + 0.22 * Math.Cos(t * 0.80 + 1.4),
                0.55 + 0.24 * Math.Sin(t * 0.90 + 0.8),
                0.68,
                Color.FromArgb(blobAlpha, 167, 139, 250));

            DrawFlowingBlob(context, bounds,
                0.50 + 0.26 * Math.Sin(t * 0.70 + 2.6),
                0.65 + 0.20 * Math.Cos(t * 1.05 + 1.9),
                0.60,
                Color.FromArgb((byte)(blobAlpha - 8), 244, 114, 182));
        }

        private static void DrawFlowingBlob(DrawingContext context, Rect bounds, double cx, double cy, double radius, Color color)
        {
            var brush = new RadialGradientBrush
            {
                Center = new RelativePoint(cx, cy, RelativeUnit.Relative),
                GradientOrigin = new RelativePoint(cx, cy, RelativeUnit.Relative),
                RadiusX = new RelativeScalar(radius, RelativeUnit.Relative),
                RadiusY = new RelativeScalar(radius, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(color, 0.0),
                    new GradientStop(Color.FromArgb((byte)(color.A / 3), color.R, color.G, color.B), 0.55),
                    new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1.0)
                }
            };
            context.FillRectangle(brush, bounds);
        }

        private Dictionary<string, float[]> BuildUniformSnapshot(SKRuntimeEffect effect, double width, double height, double scale)
        {
            var map = new Dictionary<string, float[]>(StringComparer.Ordinal);
            var w = (float)Math.Max(1.0, width);
            var h = (float)Math.Max(1.0, height);
            var px = (float)Math.Clamp(_pointerPos.X, 0.0, width);
            var py = (float)Math.Clamp(_pointerPos.Y, 0.0, height);
            var ppx = (float)Math.Clamp(_prevPointerPos.X, 0.0, width);
            var ppy = (float)Math.Clamp(_prevPointerPos.Y, 0.0, height);

            foreach (var name in effect.Uniforms)
            {
                switch (name)
                {
                    case "iResolution":
                        map[name] = [w, h];
                        continue;
                    case "iTime":
                        map[name] = [_elapsedSeconds];
                        continue;
                    case "iMouse":
                        map[name] = [px, py, _pointerDown ? 1.0f : 0.0f, (float)scale];
                        continue;
                    case "iPrevMouse":
                        map[name] = [ppx, ppy, px - ppx, py - ppy];
                        continue;
                }

                if (_uniforms is null) continue;
                if (!_uniforms.TryGetValue(name, out var raw))
                {
                    foreach (var kv in _uniforms)
                    {
                        if (kv.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
                        {
                            raw = kv.Value;
                            break;
                        }
                    }
                }

                if (raw is not null && TryConvertUniform(raw, out var values))
                    map[name] = values;
            }

            return map;
        }

        private static bool TryConvertUniform(object raw, out float[] values)
        {
            switch (raw)
            {
                case float f:
                    values = [f];
                    return true;
                case double d:
                    values = [(float)d];
                    return true;
                case int i:
                    values = [i];
                    return true;
                case long l:
                    values = [l];
                    return true;
                case bool b:
                    values = [b ? 1.0f : 0.0f];
                    return true;
                case float[] fa when fa.Length is >= 1 and <= 4:
                    values = fa;
                    return true;
                case double[] da when da.Length is >= 1 and <= 4:
                    values = Array.ConvertAll(da, x => (float)x);
                    return true;
                case IReadOnlyList<double> list when list.Count is >= 1 and <= 4:
                    var arr = new float[list.Count];
                    for (var i = 0; i < list.Count; i++) arr[i] = (float)list[i];
                    values = arr;
                    return true;
                default:
                    values = [];
                    return false;
            }
        }
    }

    private sealed class FeedbackSurfacePair : IDisposable
    {
        private readonly Lock _sync = new();
        private SKSurface? _front;
        private SKSurface? _back;
        private GRContext? _grContext;
        private int _width;
        private int _height;
        private float _lastReset = float.NaN;
        private bool _clearRequested = true;

        public void RequestClear()
        {
            lock (_sync)
                _clearRequested = true;
        }

        public void Dispose()
        {
            lock (_sync)
            {
                _front?.Dispose();
                _back?.Dispose();
                _front = null;
                _back = null;
                _grContext = null;
                _width = 0;
                _height = 0;
                _clearRequested = true;
            }
        }

        public void RenderWithFeedback(
            SKCanvas targetCanvas,
            GRContext? grContext,
            int width,
            int height,
            SKRuntimeEffect effect,
            SKRuntimeEffectUniforms uniforms,
            float? resetToken)
        {
            lock (_sync)
            {
                var sizeChanged = _front is null || _back is null || _width != width || _height != height ||
                                  !ReferenceEquals(_grContext, grContext);
                var resetTriggered = resetToken is { } rt && (!float.IsNaN(_lastReset) && Math.Abs(rt - _lastReset) > 0.001f);
                if (resetToken is { } rt2) _lastReset = rt2;

                if (sizeChanged)
                {
                    _front?.Dispose();
                    _back?.Dispose();
                    var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
                    _front = (grContext is not null ? SKSurface.Create(grContext, true, info) : null) ?? SKSurface.Create(info);
                    _back = (grContext is not null ? SKSurface.Create(grContext, true, info) : null) ?? SKSurface.Create(info);
                    _grContext = grContext;
                    _width = width;
                    _height = height;
                    _clearRequested = true;
                }

                if (_front is null || _back is null) return;

                if (_clearRequested || resetTriggered)
                {
                    _front.Canvas.Clear(new SKColor(8, 18, 22, 255));
                    _back.Canvas.Clear(new SKColor(8, 18, 22, 255));
                    _clearRequested = false;
                }

                using var prevImage = _front.Snapshot();
                using var prevShader = prevImage.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
                var children = new SKRuntimeEffectChildren(effect) { ["iPreviousFrame"] = prevShader };

                using var shader = effect.ToShader(uniforms, children);
                if (shader is null) return;

                using var paint = new SKPaint { Shader = shader, IsAntialias = false };
                _back.Canvas.DrawRect(SKRect.Create(0, 0, width, height), paint);
                _back.Canvas.Flush();

                (_front, _back) = (_back, _front);

                using var outputImage = _front.Snapshot();
                targetCanvas.DrawImage(outputImage, SKRect.Create(0, 0, width, height));
            }
        }
    }

    private sealed class SkslDrawOp(
        Rect bounds,
        RefCountedEffect effectRef,
        Dictionary<string, float[]> uniformValues,
        FeedbackSurfacePair? feedback) : ICustomDrawOperation
    {
        private RefCountedEffect? _effectRef = effectRef;

        public Rect Bounds { get; } = bounds;
        public bool Equals(ICustomDrawOperation? other) => false;
        public bool HitTest(Point p) => Bounds.Contains(p);

        public void Dispose()
        {
            var r = Interlocked.Exchange(ref _effectRef, null);
            r?.Release();
        }

        public void Render(ImmediateDrawingContext context)
        {
            var r = _effectRef;
            if (r is null) return;

            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature is null)
                return;

            using var lease = leaseFeature.Lease();
            var canvas = lease.SkCanvas;
            var effect = r.Effect;

            using var uniforms = new SKRuntimeEffectUniforms(effect);
            float? resetToken = null;
            foreach (var (name, vals) in uniformValues)
            {
                if (name.Equals("uReset", StringComparison.OrdinalIgnoreCase) && vals.Length == 1)
                    resetToken = vals[0];

                TryAssignUniform(uniforms, name, vals);
            }

            try
            {
                if (feedback is not null)
                {
                    var w = Math.Max(1, (int)Math.Ceiling(Bounds.Width));
                    var h = Math.Max(1, (int)Math.Ceiling(Bounds.Height));
                    feedback.RenderWithFeedback(canvas, lease.GrContext, w, h, effect, uniforms, resetToken);
                    return;
                }

                using var shader = effect.ToShader(uniforms);
                if (shader is null) return;

                using var paint = new SKPaint { Shader = shader, IsAntialias = true };
                canvas.DrawRect(SKRect.Create(0, 0, (float)Bounds.Width, (float)Bounds.Height), paint);
            }
            catch
            {
                // Never allow malformed shader uniform bindings or transient GPU errors to crash the render thread.
            }
        }

        private static void TryAssignUniform(SKRuntimeEffectUniforms uniforms, string name, float[] vals)
        {
            try
            {
                switch (vals.Length)
                {
                    case 1:
                        uniforms[name] = vals[0];
                        return;
                    case 2:
                        uniforms[name] = new[] { vals[0], vals[1] };
                        return;
                    case 3:
                        uniforms[name] = new[] { vals[0], vals[1], vals[2] };
                        return;
                    case 4:
                        uniforms[name] = new[] { vals[0], vals[1], vals[2], vals[3] };
                        return;
                }
            }
            catch (ArgumentException)
            {
                // Graceful fallback for common Shadertoy/SkSL declarations (e.g. float3 iResolution, float2 iMouse, int uMode).
                if (vals.Length == 2 && name.Equals("iResolution", StringComparison.Ordinal))
                {
                    try { uniforms[name] = new[] { vals[0], vals[1], 1.0f }; return; } catch { }
                }
                else if (vals.Length == 4 && name.Equals("iMouse", StringComparison.Ordinal))
                {
                    try { uniforms[name] = new[] { vals[0], vals[1] }; return; } catch { }
                }
                else if (vals.Length == 1)
                {
                    try { uniforms[name] = (int)Math.Round(vals[0]); return; } catch { }
                }
            }
        }
    }
}
