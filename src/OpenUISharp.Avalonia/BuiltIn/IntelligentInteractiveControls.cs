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
