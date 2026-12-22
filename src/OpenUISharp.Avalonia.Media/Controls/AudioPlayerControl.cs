using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenUISharp.Abstractions;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Standalone, <see cref="StyledProperty{TValue}"/>-driven Avalonia audio player backed by a pluggable
/// <see cref="IMediaPlaybackEngine"/> (such as LibVLC or FFmpeg).
/// Renders a theme-aware OpenUI card with optional cover art (<see cref="Poster"/>), Play/Pause,
/// buffering indicator, seek bar, time display, volume slider, mute, and playback rate controls.
/// </summary>
public sealed class AudioPlayerControl : Border
{
    public static readonly StyledProperty<string> SourceProperty =
        AvaloniaProperty.Register<AudioPlayerControl, string>(nameof(Source), string.Empty);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AudioPlayerControl, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<AudioPlayerControl, string?>(nameof(Subtitle));

    public static readonly StyledProperty<string?> PosterProperty =
        AvaloniaProperty.Register<AudioPlayerControl, string?>(nameof(Poster));

    public static readonly StyledProperty<bool> AutoPlayProperty =
        AvaloniaProperty.Register<AudioPlayerControl, bool>(nameof(AutoPlay));

    public static readonly StyledProperty<bool> LoopProperty =
        AvaloniaProperty.Register<AudioPlayerControl, bool>(nameof(Loop));

    public static readonly StyledProperty<int> VolumeProperty =
        AvaloniaProperty.Register<AudioPlayerControl, int>(nameof(Volume), 100);

    public static readonly StyledProperty<bool> ShowControlsProperty =
        AvaloniaProperty.Register<AudioPlayerControl, bool>(nameof(ShowControls), true);

    public static readonly StyledProperty<bool> ShowWaveformProperty =
        AvaloniaProperty.Register<AudioPlayerControl, bool>(nameof(ShowWaveform), true);

    public static readonly StyledProperty<IReadOnlyList<double>?> WaveformSamplesProperty =
        AvaloniaProperty.Register<AudioPlayerControl, IReadOnlyList<double>?>(nameof(WaveformSamples));

    public static readonly StyledProperty<MediaOptions?> OptionsProperty =
        AvaloniaProperty.Register<AudioPlayerControl, MediaOptions?>(nameof(Options));

    private static readonly float[] PlaybackRates = [1.0f, 1.25f, 1.5f, 2.0f];

    private readonly OpenUIThemeTokens? _explicitTheme;
    private readonly Border _posterFrame;
    private readonly Image _posterImage;
    private readonly Button _playBtn;
    private readonly TextBlock _titleText;
    private readonly TextBlock _subtitleText;
    private readonly Border _bufferingBadge;
    private readonly TextBlock _bufferingText;
    private readonly MediaScrubBar _seekSlider;
    private readonly AudioWaveformControl _waveform;
    private readonly TextBlock _timeText;
    private readonly Button _muteBtn;
    private readonly MediaScrubBar _volumeSlider;
    private readonly Button _rateBtn;
    private readonly Border _statusBanner;
    private readonly TextBlock _statusText;
    private readonly StackPanel _controlsPanel;

    private IMediaPlaybackEngine? _engine;
    private IMediaEngineFactory? _engineFactory;
    private Uri? _loadedUri;
    private Uri? _pendingLoadUri;
    private CancellationTokenSource? _posterCts;
    private Bitmap? _posterBitmap;
    private int _loadGeneration;
    private bool _isPlaying;
    private bool _isMuted;
    private volatile bool _loopEnabled;
    private int _rateIndex;
    private long _durationMs;
    private long _currentTimeMs;

    static AudioPlayerControl()
    {
        SourceProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.ScheduleLoad(forceReload: false, autoPlayOverride: false));
        OptionsProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) =>
        {
            c.ScheduleLoad(forceReload: true, autoPlayOverride: false);
            c.LoadPosterAsync();
        });
        TitleProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.UpdateHeader());
        SubtitleProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.UpdateHeader());
        PosterProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.LoadPosterAsync());
        LoopProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c._loopEnabled = c.Loop);
        VolumeProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.SyncVolume(c.Volume));
        ShowControlsProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c._controlsPanel.IsVisible = c.ShowControls);
        ShowWaveformProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c.SyncSeekVisualMode());
        WaveformSamplesProperty.Changed.AddClassHandler<AudioPlayerControl>((c, _) => c._waveform.Samples = c.WaveformSamples);
    }

    public AudioPlayerControl() : this(null)
    {
    }

    internal AudioPlayerControl(OpenUIThemeTokens? explicitTheme)
    {
        _explicitTheme = explicitTheme;

        _posterImage = new Image
        {
            Stretch = Stretch.UniformToFill,
            Width = 42,
            Height = 42
        };
        _posterFrame = new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            Child = _posterImage
        };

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

        _bufferingText = new TextBlock
        {
            FontSize = 11,
            FontWeight = FontWeight.Medium
        };
        _bufferingBadge = new Border
        {
            Padding = new Thickness(7, 2),
            CornerRadius = new CornerRadius(999),
            IsVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            Child = _bufferingText
        };

        var titleRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 6
        };
        Grid.SetColumn(_titleText, 0);
        Grid.SetColumn(_bufferingBadge, 1);
        titleRow.Children.Add(_titleText);
        titleRow.Children.Add(_bufferingBadge);

        var titleStack = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            ClipToBounds = true,
            Children = { titleRow, _subtitleText }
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

        _volumeSlider = new MediaScrubBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = 100,
            Width = 64,
            Height = 18,
            TrackHeight = 3.0,
            ThumbRadius = 4.5,
            VerticalAlignment = VerticalAlignment.Center
        };
        _volumeSlider.UserValueChanged += val =>
        {
            var v = Math.Clamp((int)Math.Round(val), 0, 100);
            if (Volume != v) Volume = v;
            SyncVolume(v, unmuteIfPositive: true);
        };

        var topGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto,Auto,Auto"),
            ColumnSpacing = 8
        };
        Grid.SetColumn(_posterFrame, 0);
        Grid.SetColumn(_playBtn, 1);
        Grid.SetColumn(titleStack, 2);
        Grid.SetColumn(_rateBtn, 3);
        Grid.SetColumn(_muteBtn, 4);
        Grid.SetColumn(_volumeSlider, 5);
        topGrid.Children.Add(_posterFrame);
        topGrid.Children.Add(_playBtn);
        topGrid.Children.Add(titleStack);
        topGrid.Children.Add(_rateBtn);
        topGrid.Children.Add(_muteBtn);
        topGrid.Children.Add(_volumeSlider);

        _seekSlider = new MediaScrubBar
        {
            Minimum = 0,
            Maximum = 1000,
            Value = 0,
            Height = 18,
            TrackHeight = 3.5,
            ThumbRadius = 5.0,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false
        };
        _seekSlider.UserValueChanged += OnUserSeek;

        _waveform = new AudioWaveformControl(explicitTheme)
        {
            Height = 34,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center
        };
        _waveform.UserSeeked += ratio => OnUserSeek(ratio * 1000.0);

        var seekHost = new Grid();
        seekHost.Children.Add(_seekSlider);
        seekHost.Children.Add(_waveform);

        _timeText = new TextBlock
        {
            Text = "0:00 / 0:00",
            FontSize = 11.5,
            FontFamily = new FontFamily("Segoe UI, Inter, system-ui, sans-serif"),
            VerticalAlignment = VerticalAlignment.Center
        };

        var seekGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 10
        };
        Grid.SetColumn(seekHost, 0);
        Grid.SetColumn(_timeText, 1);
        seekGrid.Children.Add(seekHost);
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

        SizeChanged += (_, e) => _volumeSlider.IsVisible = e.NewSize.Width >= 360;
        AttachedToVisualTree += (_, _) =>
        {
            Dispatcher.UIThread.Post(() => ScheduleLoad(forceReload: false, autoPlayOverride: false), DispatcherPriority.Background);
            LoadPosterAsync();
        };
        DetachedFromVisualTree += (_, _) => CleanupPlayer();
        ActualThemeVariantChanged += (_, _) => ApplyTheme();

        ApplyTheme();
        UpdateHeader();
    }

    public string Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public string? Poster { get => GetValue(PosterProperty); set => SetValue(PosterProperty, value); }
    public bool AutoPlay { get => GetValue(AutoPlayProperty); set => SetValue(AutoPlayProperty, value); }
    public bool Loop { get => GetValue(LoopProperty); set => SetValue(LoopProperty, value); }
    public int Volume { get => GetValue(VolumeProperty); set => SetValue(VolumeProperty, value); }
    public bool ShowControls { get => GetValue(ShowControlsProperty); set => SetValue(ShowControlsProperty, value); }
    public bool ShowWaveform { get => GetValue(ShowWaveformProperty); set => SetValue(ShowWaveformProperty, value); }
    public IReadOnlyList<double>? WaveformSamples { get => GetValue(WaveformSamplesProperty); set => SetValue(WaveformSamplesProperty, value); }
    public MediaOptions? Options { get => GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

    private void SyncSeekVisualMode()
    {
        _waveform.IsVisible = ShowWaveform;
        _seekSlider.IsVisible = !ShowWaveform;
    }

    /// <summary>Current error or policy message, if any.</summary>
    public string? StatusMessage => _statusBanner.IsVisible ? _statusText.Text : null;

    /// <summary>Raised on the UI thread whenever playback enters or leaves the playing state.</summary>
    public event Action<bool>? PlayingChanged;

    private void SetPlayingState(bool playing)
    {
        if (_isPlaying == playing) return;
        _isPlaying = playing;
        _waveform.IsPlaying = playing;
        PlayingChanged?.Invoke(playing);
    }

    private static SolidColorBrush ToBrush(OpenUIColor c) => new(Color.FromArgb(c.A, c.R, c.G, c.B));

    private OpenUIThemeTokens ResolveTheme() =>
        _explicitTheme ?? OpenUIThemeTokens.Resolve(ActualThemeVariant == ThemeVariant.Dark);

    private void ApplyTheme()
    {
        var t = ResolveTheme();
        Background = ToBrush(t.Surface);
        BorderBrush = ToBrush(t.BorderDefault);
        CornerRadius = new CornerRadius(t.RadiusLg);

        _posterFrame.Background = ToBrush(t.SurfaceSunk);

        _playBtn.Background = ToBrush(t.PrimaryActionBg);
        _playBtn.Foreground = ToBrush(t.PrimaryActionFg);

        _titleText.Foreground = ToBrush(t.TextPrimary);
        _subtitleText.Foreground = ToBrush(t.TextSecondary);
        _timeText.Foreground = ToBrush(t.TextMuted);

        _bufferingBadge.Background = ToBrush(t.InfoBg);
        _bufferingText.Foreground = ToBrush(t.InfoFg);

        _rateBtn.Background = ToBrush(t.SurfaceSunk);
        _rateBtn.Foreground = ToBrush(t.TextPrimary);
        _muteBtn.Background = ToBrush(t.SurfaceSunk);
        _muteBtn.Foreground = ToBrush(t.TextPrimary);

        _statusBanner.Background = ToBrush(t.WarningBg);
        _statusText.Foreground = ToBrush(t.WarningFg);

        var trackBrush = ToBrush(t.BorderDefault);
        var fillBrush = ToBrush(t.PrimaryActionBg);
        _seekSlider.TrackBrush = trackBrush;
        _seekSlider.FillBrush = fillBrush;
        _seekSlider.ThumbBrush = fillBrush;
        _volumeSlider.TrackBrush = trackBrush;
        _volumeSlider.FillBrush = fillBrush;
        _volumeSlider.ThumbBrush = fillBrush;
        _waveform.PlayedBrush = fillBrush;
        _waveform.UnplayedBrush = trackBrush;

        RefreshIcons(t);
    }

    private void RefreshIcons(OpenUIThemeTokens? theme = null)
    {
        var t = theme ?? ResolveTheme();
        var playBrush = ToBrush(t.PrimaryActionFg);
        var muteBrush = ToBrush(t.TextPrimary);
        _playBtn.Content = _isPlaying
            ? MediaLucideIcons.CreatePause(playBrush, 15)
            : MediaLucideIcons.CreatePlay(playBrush, 15);
        _muteBtn.Content = _isMuted || Volume <= 0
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

    private async void LoadPosterAsync()
    {
        _posterCts?.Cancel();
        _posterCts?.Dispose();
        _posterCts = null;
        _posterImage.Source = null;
        _posterBitmap?.Dispose();
        _posterBitmap = null;

        if (string.IsNullOrWhiteSpace(Poster) || VisualRoot is null)
        {
            if (string.IsNullOrWhiteSpace(Poster))
            {
                _posterFrame.IsVisible = false;
                _posterImage.Source = null;
                _posterBitmap?.Dispose();
                _posterBitmap = null;
            }
            return;
        }

        var cts = new CancellationTokenSource();
        _posterCts = cts;
        var opts = Options ?? MediaOptions.Default;

        var bmp = await MediaImageLoader.TryLoadAsync(Poster, opts, cts.Token);
        if (cts.IsCancellationRequested || VisualRoot is null)
        {
            bmp?.Dispose();
            return;
        }

        var old = _posterBitmap;
        _posterBitmap = bmp;
        _posterImage.Source = bmp;
        _posterFrame.IsVisible = bmp is not null;
        old?.Dispose();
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

    private void SetBuffering(float cachePercent)
    {
        if (cachePercent >= 99.5f || cachePercent < 0f)
        {
            _bufferingBadge.IsVisible = false;
        }
        else
        {
            _bufferingText.Text = $"Buffering {Math.Clamp((int)Math.Round(cachePercent), 0, 99)}%";
            _bufferingBadge.IsVisible = true;
        }
    }

    private void ScheduleLoad(bool forceReload, bool autoPlayOverride)
    {
        UpdateHeader();

        var opts = Options ?? MediaOptions.Default;
        var (uri, err) = opts.ResolveSource(Source);
        if (err is not null || uri is null)
        {
            StopActivePlayback();
            ShowStatus(err);
            return;
        }

        if (!forceReload && _loadedUri == uri && _engine is not null)
        {
            if (_pendingLoadUri is not null && _pendingLoadUri != uri)
            {
                _loadGeneration++;
                _pendingLoadUri = null;
            }
            return;
        }

        if (VisualRoot is null)
            return;

        var gen = ++_loadGeneration;
        _pendingLoadUri = uri;
        var shouldPlay = autoPlayOverride || AutoPlay;
        _ = LoadSourceAsync(uri, opts, gen, shouldPlay);
    }

    private async Task LoadSourceAsync(Uri uri, MediaOptions opts, int generation, bool shouldPlay)
    {
        var factory = opts.ResolveEngineFactory();
        if (factory is null)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (generation != _loadGeneration || VisualRoot is null) return;
                _pendingLoadUri = null;
                ShowStatus("No media playback engine configured. Install OpenUISharp.Avalonia.Media.LibVLC and call UseLibVlcMedia() (or provide MediaOptions.EngineFactory).");
            });
            return;
        }

        IMediaPlaybackEngine? engine = null;
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (generation != _loadGeneration || VisualRoot is null)
                return;

            ShowStatus(null);
            _loadedUri = uri;
            if (WaveformSamples is null)
                _waveform.Samples = null;
            _waveform.SetSeed(uri.AbsoluteUri);
            if (uri.IsFile && WaveformSamples is null)
            {
                var localPath = uri.LocalPath;
                _ = Task.Run(() => AudioWaveformAnalyzer.TryExtractWavPeaks(localPath, 64))
                    .ContinueWith(t =>
                    {
                        if (t.Result is { Length: > 0 } peaks)
                            Dispatcher.UIThread.Post(() =>
                            {
                                if (generation == _loadGeneration && WaveformSamples is null)
                                    _waveform.Samples = peaks;
                            });
                    }, TaskScheduler.Default);
            }

            engine = EnsureEngine(factory, opts);
            // Apply initial volume/mute/rate BEFORE LoadAsync so autoPlay never bursts at default volume.
            SyncVolume(Volume, unmuteIfPositive: false);
            engine.SetMuted(_isMuted);
            engine.SetRate(PlaybackRates[_rateIndex]);
            _durationMs = 0;
            _currentTimeMs = 0;
            UpdateTimeUi();
            if (shouldPlay)
                SetBuffering(0f);
        });

        if (engine is null)
            return;

        var loadErr = await engine.LoadAsync(uri, shouldPlay).ConfigureAwait(false);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (generation != _loadGeneration || VisualRoot is null)
                return;

            _pendingLoadUri = null;
            if (!string.IsNullOrWhiteSpace(loadErr))
            {
                SetBuffering(100f);
                ShowStatus(loadErr);
                return;
            }

            SyncVolume(Volume, unmuteIfPositive: false);
            engine.SetMuted(_isMuted);
            engine.SetRate(PlaybackRates[_rateIndex]);
        });
    }

    private IMediaPlaybackEngine EnsureEngine(IMediaEngineFactory factory, MediaOptions opts)
    {
        if (_engine is not null && ReferenceEquals(_engineFactory, factory))
            return _engine;

        var oldEngine = _engine;
        _engine = null;
        if (oldEngine is not null)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { oldEngine.Stop(); } catch { }
                try { oldEngine.Dispose(); } catch { }
            });
        }

        var engine = factory.CreateAudioEngine(opts);
        engine.Buffering += cache => Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_engine, engine)) return;
            SetBuffering(cache);
        });
        engine.Playing += () => Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_engine, engine)) return;
            SetPlayingState(true);
            SetBuffering(100f);
            RefreshIcons();
            ShowStatus(null);
        });
        engine.Paused += () => Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_engine, engine)) return;
            SetPlayingState(false);
            SetBuffering(100f);
            RefreshIcons();
        });
        engine.Stopped += () => Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_engine, engine)) return;
            SetPlayingState(false);
            SetBuffering(100f);
            RefreshIcons();
        });
        engine.DurationChanged += durationMs => Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_engine, engine)) return;
            _durationMs = Math.Max(0, durationMs);
            UpdateTimeUi();
        });
        engine.PositionChanged += posMs => Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_engine, engine)) return;
            _currentTimeMs = Math.Max(0, posMs);
            UpdateTimeUi();
        });
        engine.Ended += () =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!ReferenceEquals(_engine, engine)) return;
                SetPlayingState(false);
                SetBuffering(100f);
                RefreshIcons();
            });

            if (_loopEnabled && ReferenceEquals(_engine, engine))
                engine.Replay();
        };
        engine.ErrorOccurred += msg => Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_engine, engine)) return;
            SetPlayingState(false);
            SetBuffering(100f);
            RefreshIcons();
            ShowStatus(string.IsNullOrWhiteSpace(msg) ? "Playback error: failed to open or decode audio stream." : msg);
        });

        _engine = engine;
        _engineFactory = factory;
        return engine;
    }

    private void TogglePlayPause()
    {
        if (_engine is null)
        {
            ScheduleLoad(forceReload: true, autoPlayOverride: true);
            return;
        }

        if (_isPlaying)
        {
            _engine.Pause();
        }
        else if (_engine.HasEnded)
        {
            SetBuffering(0f);
            _engine.Replay();
        }
        else
        {
            SetBuffering(0f);
            _engine.Play();
        }
    }

    private void ToggleMute()
    {
        _isMuted = !_isMuted;
        RefreshIcons();
        _engine?.SetMuted(_isMuted);
    }

    private void SyncVolume(int volume, bool unmuteIfPositive = false)
    {
        var clamped = Math.Clamp(volume, 0, 100);
        _volumeSlider.Value = clamped;

        if (_engine is not null)
        {
            _engine.SetVolume(clamped);
            if (unmuteIfPositive && clamped > 0 && _isMuted)
            {
                _isMuted = false;
                _engine.SetMuted(false);
            }
        }
        RefreshIcons();
    }

    private void CyclePlaybackRate()
    {
        _rateIndex = (_rateIndex + 1) % PlaybackRates.Length;
        var rate = PlaybackRates[_rateIndex];
        _rateBtn.Content = rate == 1.0f ? "1x" : $"{rate:0.##}x";
        _engine?.SetRate(rate);
    }

    private void OnUserSeek(double value)
    {
        if (_engine is null || _durationMs <= 0)
            return;

        var ratio = Math.Clamp(value / 1000.0, 0.0, 1.0);
        var targetMs = (long)(_durationMs * ratio);
        _currentTimeMs = targetMs;
        _engine.Seek(targetMs);
        _timeText.Text = $"{FormatMs(_currentTimeMs)} / {FormatMs(_durationMs)}";
    }

    private void UpdateTimeUi()
    {
        _timeText.Text = $"{FormatMs(_currentTimeMs)} / {FormatMs(_durationMs)}";
        if (_durationMs > 0)
        {
            var ratio = Math.Clamp((double)_currentTimeMs / _durationMs, 0.0, 1.0);
            _seekSlider.Value = ratio * 1000.0;
            _waveform.Progress = ratio;
        }
    }

    private static string FormatMs(long ms)
    {
        if (ms <= 0) return "0:00";
        var ts = TimeSpan.FromMilliseconds(ms);
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes}:{ts.Seconds:D2}";
    }

    private void StopActivePlayback()
    {
        _loadGeneration++;
        var engine = _engine;
        _engine = null;
        _engineFactory = null;
        _loadedUri = null;
        _pendingLoadUri = null;
        _durationMs = 0;
        _currentTimeMs = 0;
        SetPlayingState(false);
        SetBuffering(100f);
        UpdateTimeUi();
        RefreshIcons();

        if (engine is not null)
        {
            try { engine.Stop(); } catch { }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { engine.Dispose(); } catch { }
            });
        }
    }

    private void CleanupPlayer()
    {
        _loadGeneration++;
        _pendingLoadUri = null;
        _posterCts?.Cancel();
        _posterCts?.Dispose();
        _posterCts = null;
        _posterImage.Source = null;
        _posterBitmap?.Dispose();
        _posterBitmap = null;

        var engine = _engine;
        _engine = null;
        _engineFactory = null;
        _loadedUri = null;
        SetPlayingState(false);
        SetBuffering(100f);
        RefreshIcons();

        if (engine is not null)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { engine.Stop(); } catch { }
                try { engine.Dispose(); } catch { }
            });
        }
    }
}
