using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using LibVLCSharp.Shared;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Standalone, <see cref="StyledProperty{TValue}"/>-driven Avalonia audio player powered by LibVLCSharp.
/// Renders a theme-aware OpenUI card with Play/Pause, seek bar, time display, mute, and playback rate controls.
/// </summary>
public sealed class AudioPlayerControl : Border
{
    public static readonly StyledProperty<string> SourceProperty =
        AvaloniaProperty.Register<AudioPlayerControl, string>(nameof(Source), string.Empty);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AudioPlayerControl, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<AudioPlayerControl, string?>(nameof(Subtitle));

    public static readonly StyledProperty<bool> AutoPlayProperty =
        AvaloniaProperty.Register<AudioPlayerControl, bool>(nameof(AutoPlay));

    public static readonly StyledProperty<bool> LoopProperty =
        AvaloniaProperty.Register<AudioPlayerControl, bool>(nameof(Loop));

    public static readonly StyledProperty<bool> ShowControlsProperty =
        AvaloniaProperty.Register<AudioPlayerControl, bool>(nameof(ShowControls), true);

    public static readonly StyledProperty<MediaOptions?> OptionsProperty =
        AvaloniaProperty.Register<AudioPlayerControl, MediaOptions?>(nameof(Options));

    private static readonly float[] PlaybackRates = [1.0f, 1.25f, 1.5f, 2.0f];

    private readonly OpenUITheme? _explicitTheme;
    private readonly Button _playBtn;
    private readonly TextBlock _titleText;
    private readonly TextBlock _subtitleText;
    private readonly Slider _seekSlider;
    private readonly TextBlock _timeText;
    private readonly Button _muteBtn;
    private readonly Button _rateBtn;
    private readonly Border _statusBanner;
    private readonly TextBlock _statusText;
    private readonly StackPanel _controlsPanel;

    private MediaPlayer? _player;
    private LibVLCSharp.Shared.Media? _currentMedia;
    private Uri? _loadedUri;
    private int _loadGeneration;
    private bool _isPlaying;
    private bool _isMuted;
    private volatile bool _loopEnabled;
    private int _rateIndex;
    private bool _suppressSeek;
    private long _durationMs;
    private long _currentTimeMs;

    static AudioPlayerControl()
    {
        SourceProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.ScheduleLoad(forceReload: false, autoPlayOverride: false));
        OptionsProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.ScheduleLoad(forceReload: true, autoPlayOverride: false));
        TitleProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.UpdateHeader());
        SubtitleProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.UpdateHeader());
        LoopProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c._loopEnabled = c.Loop);
        ShowControlsProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c._controlsPanel.IsVisible = c.ShowControls);
    }

    public AudioPlayerControl() : this(null)
    {
    }

    internal AudioPlayerControl(OpenUITheme? explicitTheme)
    {
        _explicitTheme = explicitTheme;

        _playBtn = new Button
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(19),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _playBtn.Click += (_, _) => TogglePlayPause();

        _titleText = new TextBlock
        {
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        _subtitleText = new TextBlock
        {
            FontSize = 12,
            TextTrimming = TextTrimming.CharacterEllipsis,
            IsVisible = false
        };

        var titleStack = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _titleText, _subtitleText }
        };

        _rateBtn = new Button
        {
            Content = "1x",
            FontSize = 11,
            Padding = new Thickness(8, 4),
            MinWidth = 36,
            CornerRadius = new CornerRadius(6),
            VerticalAlignment = VerticalAlignment.Center
        };
        _rateBtn.Click += (_, _) => CyclePlaybackRate();

        _muteBtn = new Button
        {
            Width = 30,
            Height = 26,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(6),
            VerticalAlignment = VerticalAlignment.Center
        };
        _muteBtn.Click += (_, _) => ToggleMute();

        var topGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
            ColumnSpacing = 10
        };
        Grid.SetColumn(_playBtn, 0);
        Grid.SetColumn(titleStack, 1);
        Grid.SetColumn(_rateBtn, 2);
        Grid.SetColumn(_muteBtn, 3);
        topGrid.Children.Add(_playBtn);
        topGrid.Children.Add(titleStack);
        topGrid.Children.Add(_rateBtn);
        topGrid.Children.Add(_muteBtn);

        _seekSlider = new Slider
        {
            Minimum = 0,
            Maximum = 1000,
            Value = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        };
        _seekSlider.PropertyChanged += OnSeekSliderPropertyChanged;

        _timeText = new TextBlock
        {
            Text = "00:00 / 00:00",
            FontSize = 11,
            FontFamily = new FontFamily("Consolas, Menlo, monospace"),
            VerticalAlignment = VerticalAlignment.Center
        };

        var seekGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 10
        };
        Grid.SetColumn(_seekSlider, 0);
        Grid.SetColumn(_timeText, 1);
        seekGrid.Children.Add(_seekSlider);
        seekGrid.Children.Add(_timeText);

        _controlsPanel = new StackPanel
        {
            Spacing = 6,
            Children = { topGrid, seekGrid }
        };

        _statusText = new TextBlock
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        };
        _statusBanner = new Border
        {
            Padding = new Thickness(10, 6),
            CornerRadius = new CornerRadius(6),
            IsVisible = false,
            Child = _statusText
        };

        Padding = new Thickness(12);
        BorderThickness = new Thickness(1);
        Child = new StackPanel
        {
            Spacing = 8,
            Children = { _controlsPanel, _statusBanner }
        };

        AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() => ScheduleLoad(forceReload: false, autoPlayOverride: false), DispatcherPriority.Background);
        DetachedFromVisualTree += (_, _) => CleanupPlayer();
        ActualThemeVariantChanged += (_, _) => ApplyTheme();

        ApplyTheme();
        UpdateHeader();
    }

    public string Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public bool AutoPlay { get => GetValue(AutoPlayProperty); set => SetValue(AutoPlayProperty, value); }
    public bool Loop { get => GetValue(LoopProperty); set => SetValue(LoopProperty, value); }
    public bool ShowControls { get => GetValue(ShowControlsProperty); set => SetValue(ShowControlsProperty, value); }
    public MediaOptions? Options { get => GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

    /// <summary>Current error or policy message, if any.</summary>
    public string? StatusMessage => _statusBanner.IsVisible ? _statusText.Text : null;

    private OpenUITheme ResolveTheme() =>
        _explicitTheme ?? OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);

    private void ApplyTheme()
    {
        var t = ResolveTheme();
        Background = OpenUITheme.Brush(t.Surface);
        BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        CornerRadius = t.RadiusLg;

        _playBtn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
        _playBtn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);

        _titleText.Foreground = OpenUITheme.Brush(t.TextPrimary);
        _subtitleText.Foreground = OpenUITheme.Brush(t.TextSecondary);
        _timeText.Foreground = OpenUITheme.Brush(t.TextMuted);

        _rateBtn.Background = OpenUITheme.Brush(t.SurfaceSunk);
        _rateBtn.Foreground = OpenUITheme.Brush(t.TextPrimary);
        _muteBtn.Background = OpenUITheme.Brush(t.SurfaceSunk);
        _muteBtn.Foreground = OpenUITheme.Brush(t.TextPrimary);

        _statusBanner.Background = OpenUITheme.Brush(t.WarningBg);
        _statusText.Foreground = OpenUITheme.Brush(t.WarningFg);

        RefreshIcons(t);
    }

    private void RefreshIcons(OpenUITheme? theme = null)
    {
        var t = theme ?? ResolveTheme();
        var playBrush = OpenUITheme.Brush(t.PrimaryActionFg);
        var muteBrush = OpenUITheme.Brush(t.TextPrimary);
        _playBtn.Content = _isPlaying
            ? MediaLucideIcons.CreatePause(playBrush, 15)
            : MediaLucideIcons.CreatePlay(playBrush, 15);
        _muteBtn.Content = _isMuted
            ? MediaLucideIcons.CreateVolumeMuted(muteBrush, 15)
            : MediaLucideIcons.CreateVolumeOn(muteBrush, 15);
    }

    private void UpdateHeader()
    {
        if (!string.IsNullOrWhiteSpace(Title))
            _titleText.Text = Title;
        else if (!string.IsNullOrWhiteSpace(Source))
            _titleText.Text = ExtractDisplayName(Source);
        else
            _titleText.Text = "Audio";

        _subtitleText.Text = Subtitle ?? string.Empty;
        _subtitleText.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);
    }

    private static string ExtractDisplayName(string src)
    {
        if (Uri.TryCreate(src.Trim(), UriKind.Absolute, out var u))
        {
            var name = Path.GetFileName(u.LocalPath);
            if (!string.IsNullOrWhiteSpace(name)) return Uri.UnescapeDataString(name);
            return u.Host;
        }
        var file = Path.GetFileName(src.Trim());
        return string.IsNullOrWhiteSpace(file) ? "Audio" : file;
    }

    private void ShowStatus(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            _statusBanner.IsVisible = false;
            _statusText.Text = string.Empty;
        }
        else
        {
            _statusText.Text = message;
            _statusBanner.IsVisible = true;
        }
    }

    private void ScheduleLoad(bool forceReload, bool autoPlayOverride)
    {
        UpdateHeader();

        var opts = Options ?? MediaOptions.Default;
        var (uri, err) = opts.ResolveSource(Source);
        if (err is not null || uri is null)
        {
            ShowStatus(err);
            _loadedUri = null;
            return;
        }

        if (!forceReload && _loadedUri == uri && _player is not null)
            return;

        if (VisualRoot is null)
            return;

        var gen = ++_loadGeneration;
        var shouldPlay = autoPlayOverride || AutoPlay;
        _ = LoadSourceAsync(uri, opts, gen, shouldPlay);
    }

    private async Task LoadSourceAsync(Uri uri, MediaOptions opts, int generation, bool shouldPlay)
    {
        var (vlc, vlcErr) = await LibVlcRuntime.GetAsync(opts.LibVlcOptions).ConfigureAwait(false);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (generation != _loadGeneration || VisualRoot is null)
                return;

            if (vlc is null)
            {
                ShowStatus(vlcErr);
                return;
            }

            ShowStatus(null);
            _loadedUri = uri;

            EnsurePlayer(vlc);
            if (_player is null) return;

            var oldMedia = _currentMedia;
            _currentMedia = new LibVLCSharp.Shared.Media(vlc, uri);
            _player.Media = _currentMedia;
            oldMedia?.Dispose();

            _durationMs = 0;
            _currentTimeMs = 0;
            UpdateTimeUi();

            if (shouldPlay)
                _player.Play();
        });
    }

    private void EnsurePlayer(LibVLC vlc)
    {
        if (_player is not null) return;

        var player = new MediaPlayer(vlc);
        player.Playing += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _isPlaying = true;
            RefreshIcons();
            ShowStatus(null);
        });
        player.Paused += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _isPlaying = false;
            RefreshIcons();
        });
        player.Stopped += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _isPlaying = false;
            RefreshIcons();
        });
        player.LengthChanged += (_, e) => Dispatcher.UIThread.Post(() =>
        {
            _durationMs = Math.Max(0, e.Length);
            UpdateTimeUi();
        });
        player.TimeChanged += (_, e) => Dispatcher.UIThread.Post(() =>
        {
            _currentTimeMs = Math.Max(0, e.Time);
            UpdateTimeUi();
        });
        player.EndReached += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                _isPlaying = false;
                RefreshIcons();
            });

            if (_loopEnabled)
            {
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        var p = _player;
                        var m = _currentMedia;
                        if (p is not null && m is not null)
                        {
                            p.Stop();
                            p.Play(m);
                        }
                    }
                    catch
                    {
                        // Ignore race on teardown.
                    }
                });
            }
        };
        player.EncounteredError += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _isPlaying = false;
            RefreshIcons();
            ShowStatus("Playback error: failed to open or decode audio stream.");
        });

        _player = player;
    }

    private void TogglePlayPause()
    {
        if (_player is null)
        {
            ScheduleLoad(forceReload: true, autoPlayOverride: true);
            return;
        }

        if (_isPlaying)
        {
            _player.Pause();
        }
        else if (_player.State == VLCState.Ended && _currentMedia is not null)
        {
            var p = _player;
            var m = _currentMedia;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { p.Stop(); p.Play(m); } catch { }
            });
        }
        else
        {
            _player.Play();
        }
    }

    private void ToggleMute()
    {
        _isMuted = !_isMuted;
        RefreshIcons();
        if (_player is not null)
            _player.Mute = _isMuted;
    }

    private void CyclePlaybackRate()
    {
        _rateIndex = (_rateIndex + 1) % PlaybackRates.Length;
        var rate = PlaybackRates[_rateIndex];
        _rateBtn.Content = rate == 1.0f ? "1x" : $"{rate:0.##}x";
        _player?.SetRate(rate);
    }

    private void OnSeekSliderPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != RangeBase.ValueProperty || _suppressSeek || _player is null || _durationMs <= 0)
            return;

        var ratio = Math.Clamp(_seekSlider.Value / 1000.0, 0.0, 1.0);
        var targetMs = (long)(_durationMs * ratio);
        if (Math.Abs(targetMs - _currentTimeMs) > 600)
        {
            _currentTimeMs = targetMs;
            _player.Time = targetMs;
            _timeText.Text = $"{FormatMs(_currentTimeMs)} / {FormatMs(_durationMs)}";
        }
    }

    private void UpdateTimeUi()
    {
        _timeText.Text = $"{FormatMs(_currentTimeMs)} / {FormatMs(_durationMs)}";
        if (_durationMs > 0)
        {
            _suppressSeek = true;
            try
            {
                _seekSlider.Value = Math.Clamp((double)_currentTimeMs / _durationMs * 1000.0, 0, 1000);
            }
            finally
            {
                _suppressSeek = false;
            }
        }
    }

    private static string FormatMs(long ms)
    {
        if (ms <= 0) return "00:00";
        var ts = TimeSpan.FromMilliseconds(ms);
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    private void CleanupPlayer()
    {
        _loadGeneration++;
        var player = _player;
        var media = _currentMedia;
        _player = null;
        _currentMedia = null;
        _loadedUri = null;
        _isPlaying = false;
        RefreshIcons();

        if (player is not null || media is not null)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { player?.Stop(); } catch { }
                try { player?.Dispose(); } catch { }
                try { media?.Dispose(); } catch { }
            });
        }
    }
}
