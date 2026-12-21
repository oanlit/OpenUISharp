using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using LibVLCSharp.Shared;
using OpenUISharp.Avalonia.Theming;

namespace OpenUISharp.Avalonia.Media.Controls;

/// <summary>
/// Standalone, <see cref="StyledProperty{TValue}"/>-driven Avalonia video player powered by LibVLCSharp.
/// Renders decoded video frames directly into an Avalonia <see cref="WriteableBitmap"/> inside an
/// <see cref="Image"/> control — completely eliminating Win32/D3D11 airspace overflow, supporting
/// native <see cref="ScrollViewer"/> clipping, rounded corners, and cross-platform consistency.
/// </summary>
public sealed class VideoPlayerControl : Border
{
    public static readonly StyledProperty<string> SourceProperty =
        AvaloniaProperty.Register<VideoPlayerControl, string>(nameof(Source), string.Empty);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<VideoPlayerControl, string?>(nameof(Title));

    public static readonly StyledProperty<bool> AutoPlayProperty =
        AvaloniaProperty.Register<VideoPlayerControl, bool>(nameof(AutoPlay));

    public static readonly StyledProperty<bool> LoopProperty =
        AvaloniaProperty.Register<VideoPlayerControl, bool>(nameof(Loop));

    public static readonly StyledProperty<bool> MutedProperty =
        AvaloniaProperty.Register<VideoPlayerControl, bool>(nameof(Muted));

    public static readonly StyledProperty<bool> ShowControlsProperty =
        AvaloniaProperty.Register<VideoPlayerControl, bool>(nameof(ShowControls), true);

    public static readonly StyledProperty<double> AspectRatioProperty =
        AvaloniaProperty.Register<VideoPlayerControl, double>(nameof(AspectRatio), 16.0 / 9.0);

    public static readonly StyledProperty<double> ViewHeightProperty =
        AvaloniaProperty.Register<VideoPlayerControl, double>(nameof(ViewHeight), double.NaN);

    public static readonly StyledProperty<MediaOptions?> OptionsProperty =
        AvaloniaProperty.Register<VideoPlayerControl, MediaOptions?>(nameof(Options));

    private static readonly float[] PlaybackRates = [1.0f, 1.25f, 1.5f, 2.0f];

    private readonly OpenUITheme? _explicitTheme;
    private readonly Border _headerBar;
    private readonly TextBlock _titleText;
    private readonly Border _videoSurface;
    private readonly Image _videoImage;
    private readonly Border _statusOverlay;
    private readonly TextBlock _statusText;
    private readonly Border _controlBar;
    private readonly Button _playBtn;
    private readonly Slider _seekSlider;
    private readonly TextBlock _timeText;
    private readonly Button _muteBtn;
    private readonly Button _rateBtn;

    // Keep LibVLC callback delegates alive as instance fields so GC never collects them while native code holds pointers.
    private readonly MediaPlayer.LibVLCVideoFormatCb _videoFormatCb;
    private readonly MediaPlayer.LibVLCVideoCleanupCb _videoCleanupCb;
    private readonly MediaPlayer.LibVLCVideoLockCb _videoLockCb;
    private readonly MediaPlayer.LibVLCVideoUnlockCb _videoUnlockCb;
    private readonly MediaPlayer.LibVLCVideoDisplayCb _videoDisplayCb;

    private readonly Lock _frameSync = new();
    private IntPtr _backBuffer;
    private IntPtr _frontBuffer;
    private int _frameWidth;
    private int _frameHeight;
    private int _frameByteCount;
    private int _framePending;
    private WriteableBitmap? _bitmap;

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

    static VideoPlayerControl()
    {
        SourceProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.ScheduleLoad(forceReload: false, autoPlayOverride: false));
        OptionsProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.ScheduleLoad(forceReload: true, autoPlayOverride: false));
        TitleProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.UpdateHeader());
        LoopProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c._loopEnabled = c.Loop);
        MutedProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.SyncMute(c.Muted));
        ShowControlsProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c._controlBar.IsVisible = c.ShowControls);
        AspectRatioProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.UpdateVideoHeight(c.Bounds.Width));
        ViewHeightProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.UpdateVideoHeight(c.Bounds.Width));
    }

    public VideoPlayerControl() : this(null)
    {
    }

    internal VideoPlayerControl(OpenUITheme? explicitTheme)
    {
        _explicitTheme = explicitTheme;

        _videoFormatCb = OnVideoFormat;
        _videoCleanupCb = OnVideoCleanup;
        _videoLockCb = OnVideoLock;
        _videoUnlockCb = OnVideoUnlock;
        _videoDisplayCb = OnVideoDisplay;

        _titleText = new TextBlock
        {
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _headerBar = new Border
        {
            Padding = new Thickness(12, 8),
            BorderThickness = new Thickness(0, 0, 0, 1),
            IsVisible = false,
            Child = _titleText
        };

        _videoImage = new Image
        {
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        _statusText = new TextBlock
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        _statusOverlay = new Border
        {
            Padding = new Thickness(16),
            IsVisible = false,
            Child = _statusText
        };

        var videoHost = new Grid();
        videoHost.Children.Add(_videoImage);
        videoHost.Children.Add(_statusOverlay);

        _videoSurface = new Border
        {
            Height = 220,
            Background = Brushes.Black,
            ClipToBounds = true,
            Child = videoHost
        };
        try { _videoSurface.Cursor = new Cursor(StandardCursorType.Hand); }
        catch (InvalidOperationException) { }
        _videoSurface.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(_videoSurface).Properties.IsLeftButtonPressed)
                TogglePlayPause();
        };

        _playBtn = new Button
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _playBtn.Click += (_, _) => TogglePlayPause();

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

        _rateBtn = new Button
        {
            Content = "1x",
            FontSize = 11,
            Padding = new Thickness(7, 4),
            MinWidth = 34,
            CornerRadius = new CornerRadius(6),
            VerticalAlignment = VerticalAlignment.Center
        };
        _rateBtn.Click += (_, _) => CyclePlaybackRate();

        _muteBtn = new Button
        {
            Width = 28,
            Height = 24,
            Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(6),
            VerticalAlignment = VerticalAlignment.Center
        };
        _muteBtn.Click += (_, _) => SyncMute(!_isMuted);

        var controlsGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto,Auto"),
            ColumnSpacing = 8
        };
        Grid.SetColumn(_playBtn, 0);
        Grid.SetColumn(_seekSlider, 1);
        Grid.SetColumn(_timeText, 2);
        Grid.SetColumn(_rateBtn, 3);
        Grid.SetColumn(_muteBtn, 4);
        controlsGrid.Children.Add(_playBtn);
        controlsGrid.Children.Add(_seekSlider);
        controlsGrid.Children.Add(_timeText);
        controlsGrid.Children.Add(_rateBtn);
        controlsGrid.Children.Add(_muteBtn);

        _controlBar = new Border
        {
            Padding = new Thickness(10, 8),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = controlsGrid
        };

        var root = new StackPanel { Spacing = 0 };
        root.Children.Add(_headerBar);
        root.Children.Add(_videoSurface);
        root.Children.Add(_controlBar);

        BorderThickness = new Thickness(1);
        ClipToBounds = true;
        Child = root;

        SizeChanged += (_, e) => UpdateVideoHeight(e.NewSize.Width);
        AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() => ScheduleLoad(forceReload: false, autoPlayOverride: false), DispatcherPriority.Background);
        DetachedFromVisualTree += (_, _) => CleanupPlayer();
        ActualThemeVariantChanged += (_, _) => ApplyTheme();

        ApplyTheme();
        UpdateHeader();
    }

    public string Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public bool AutoPlay { get => GetValue(AutoPlayProperty); set => SetValue(AutoPlayProperty, value); }
    public bool Loop { get => GetValue(LoopProperty); set => SetValue(LoopProperty, value); }
    public bool Muted { get => GetValue(MutedProperty); set => SetValue(MutedProperty, value); }
    public bool ShowControls { get => GetValue(ShowControlsProperty); set => SetValue(ShowControlsProperty, value); }
    public double AspectRatio { get => GetValue(AspectRatioProperty); set => SetValue(AspectRatioProperty, value); }
    public double ViewHeight { get => GetValue(ViewHeightProperty); set => SetValue(ViewHeightProperty, value); }
    public MediaOptions? Options { get => GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

    /// <summary>Current error or policy message, if any.</summary>
    public string? StatusMessage => _statusOverlay.IsVisible ? _statusText.Text : null;

    private OpenUITheme ResolveTheme() =>
        _explicitTheme ?? OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);

    private void ApplyTheme()
    {
        var t = ResolveTheme();
        Background = OpenUITheme.Brush(t.Surface);
        BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        CornerRadius = t.RadiusLg;

        _headerBar.Background = OpenUITheme.Brush(t.Surface);
        _headerBar.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        _titleText.Foreground = OpenUITheme.Brush(t.TextPrimary);

        _controlBar.Background = OpenUITheme.Brush(t.Surface);
        _controlBar.BorderBrush = OpenUITheme.Brush(t.BorderDefault);

        _playBtn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
        _playBtn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);
        _timeText.Foreground = OpenUITheme.Brush(t.TextMuted);

        _rateBtn.Background = OpenUITheme.Brush(t.SurfaceSunk);
        _rateBtn.Foreground = OpenUITheme.Brush(t.TextPrimary);
        _muteBtn.Background = OpenUITheme.Brush(t.SurfaceSunk);
        _muteBtn.Foreground = OpenUITheme.Brush(t.TextPrimary);

        _statusOverlay.Background = OpenUITheme.Brush(t.SurfaceSunkDeep);
        _statusText.Foreground = OpenUITheme.Brush(t.WarningFg);

        RefreshIcons(t);
    }

    private void RefreshIcons(OpenUITheme? theme = null)
    {
        var t = theme ?? ResolveTheme();
        var playBrush = OpenUITheme.Brush(t.PrimaryActionFg);
        var muteBrush = OpenUITheme.Brush(t.TextPrimary);
        _playBtn.Content = _isPlaying
            ? MediaLucideIcons.CreatePause(playBrush, 14)
            : MediaLucideIcons.CreatePlay(playBrush, 14);
        _muteBtn.Content = _isMuted
            ? MediaLucideIcons.CreateVolumeMuted(muteBrush, 14)
            : MediaLucideIcons.CreateVolumeOn(muteBrush, 14);
    }

    private void UpdateHeader()
    {
        _titleText.Text = Title ?? string.Empty;
        _headerBar.IsVisible = !string.IsNullOrWhiteSpace(Title);
    }

    private void UpdateVideoHeight(double width)
    {
        if (!double.IsNaN(ViewHeight))
        {
            _videoSurface.Height = Math.Clamp(ViewHeight, 120, 720);
            return;
        }

        if (width > 40)
        {
            var ratio = AspectRatio > 0.2 && AspectRatio < 5.0 ? AspectRatio : 16.0 / 9.0;
            _videoSurface.Height = Math.Clamp(Math.Round(width / ratio), 140, 640);
        }
    }

    private void ShowStatus(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            _statusOverlay.IsVisible = false;
            _statusText.Text = string.Empty;
            _videoImage.IsVisible = true;
        }
        else
        {
            _statusText.Text = message;
            _statusOverlay.IsVisible = true;
            _videoImage.IsVisible = false;
        }
    }

    private void ScheduleLoad(bool forceReload, bool autoPlayOverride)
    {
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
            SyncMute(Muted);

            if (shouldPlay)
                _player.Play();
        });
    }

    private void EnsurePlayer(LibVLC vlc)
    {
        if (_player is not null) return;

        var player = new MediaPlayer(vlc);
        player.SetVideoFormatCallbacks(_videoFormatCb, _videoCleanupCb);
        player.SetVideoCallbacks(_videoLockCb, _videoUnlockCb, _videoDisplayCb);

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
            ShowStatus("Playback error: failed to open or decode video stream.");
        });

        _player = player;
    }

    private uint OnVideoFormat(ref IntPtr opaque, IntPtr chroma, ref uint width, ref uint height, ref uint pitches, ref uint lines)
    {
        // Request RV32 (BGRA32) matching Avalonia PixelFormat.Bgra8888.
        Marshal.WriteByte(chroma, 0, (byte)'R');
        Marshal.WriteByte(chroma, 1, (byte)'V');
        Marshal.WriteByte(chroma, 2, (byte)'3');
        Marshal.WriteByte(chroma, 3, (byte)'2');

        var w = Math.Max(1u, width);
        var h = Math.Max(1u, height);
        var pitch = w * 4u;
        pitches = pitch;
        lines = h;

        var byteCount = checked((int)(pitch * h));

        lock (_frameSync)
        {
            FreeBuffersLocked();
            _frameWidth = (int)w;
            _frameHeight = (int)h;
            _frameByteCount = byteCount;
            _backBuffer = Marshal.AllocHGlobal(byteCount);
            _frontBuffer = Marshal.AllocHGlobal(byteCount);
        }

        return 1;
    }

    private void OnVideoCleanup(ref IntPtr opaque)
    {
        lock (_frameSync)
        {
            FreeBuffersLocked();
        }
    }

    private IntPtr OnVideoLock(IntPtr opaque, IntPtr planes)
    {
        lock (_frameSync)
        {
            if (_backBuffer != IntPtr.Zero)
                Marshal.WriteIntPtr(planes, _backBuffer);
        }
        return IntPtr.Zero;
    }

    private void OnVideoUnlock(IntPtr opaque, IntPtr picture, IntPtr planes)
    {
        // Nothing required here; frame copy happens in OnVideoDisplay.
    }

    private unsafe void OnVideoDisplay(IntPtr opaque, IntPtr picture)
    {
        lock (_frameSync)
        {
            if (_backBuffer == IntPtr.Zero || _frontBuffer == IntPtr.Zero || _frameByteCount <= 0)
                return;

            Buffer.MemoryCopy((void*)_backBuffer, (void*)_frontBuffer, _frameByteCount, _frameByteCount);
        }

        if (Interlocked.Exchange(ref _framePending, 1) == 0)
            Dispatcher.UIThread.Post(PresentFrame, DispatcherPriority.Render);
    }

    private unsafe void PresentFrame()
    {
        Interlocked.Exchange(ref _framePending, 0);
        if (VisualRoot is null) return;

        lock (_frameSync)
        {
            if (_frontBuffer == IntPtr.Zero || _frameWidth <= 0 || _frameHeight <= 0 || _frameByteCount <= 0)
                return;

            if (_bitmap is null || _bitmap.PixelSize.Width != _frameWidth || _bitmap.PixelSize.Height != _frameHeight)
            {
                var old = _bitmap;
                _bitmap = new WriteableBitmap(
                    new PixelSize(_frameWidth, _frameHeight),
                    new Vector(96, 96),
                    PixelFormat.Bgra8888,
                    AlphaFormat.Opaque);
                _videoImage.Source = _bitmap;
                old?.Dispose();
            }

            using var fb = _bitmap.Lock();
            var expectedStride = _frameWidth * 4;
            if (fb.RowBytes == expectedStride)
            {
                Buffer.MemoryCopy((void*)_frontBuffer, (void*)fb.Address, _frameByteCount, _frameByteCount);
            }
            else
            {
                var srcBase = (byte*)_frontBuffer;
                var dstBase = (byte*)fb.Address;
                for (var y = 0; y < _frameHeight; y++)
                    Buffer.MemoryCopy(srcBase + (y * expectedStride), dstBase + (y * fb.RowBytes), expectedStride, expectedStride);
            }
        }

        _videoImage.InvalidateVisual();
    }

    private void FreeBuffersLocked()
    {
        if (_backBuffer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_backBuffer);
            _backBuffer = IntPtr.Zero;
        }
        if (_frontBuffer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_frontBuffer);
            _frontBuffer = IntPtr.Zero;
        }
        _frameWidth = 0;
        _frameHeight = 0;
        _frameByteCount = 0;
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

    private void SyncMute(bool muted)
    {
        _isMuted = muted;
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

        _videoImage.Source = null;
        var bmp = _bitmap;
        _bitmap = null;
        bmp?.Dispose();

        if (player is not null || media is not null)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { player?.Stop(); } catch { }
                try { player?.Dispose(); } catch { }
                try { media?.Dispose(); } catch { }
                lock (_frameSync)
                {
                    FreeBuffersLocked();
                }
            });
        }
        else
        {
            lock (_frameSync)
            {
                FreeBuffersLocked();
            }
        }
    }
}
