using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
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
/// Renders decoded video frames into an Avalonia <see cref="WriteableBitmap"/> (zero Win32/D3D11 airspace overflow),
/// with an auto-hiding in-video overlay control bar styled after modern HTML5 video players, poster cover,
/// buffering indicator, volume scrub bar, subtitle toggle, and seamless fullscreen.
/// </summary>
public sealed class VideoPlayerControl : Border
{
    public static readonly StyledProperty<string> SourceProperty =
        AvaloniaProperty.Register<VideoPlayerControl, string>(nameof(Source), string.Empty);

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<VideoPlayerControl, string?>(nameof(Title));

    public static readonly StyledProperty<string?> PosterProperty =
        AvaloniaProperty.Register<VideoPlayerControl, string?>(nameof(Poster));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<VideoPlayerControl, string?>(nameof(Subtitle));

    public static readonly StyledProperty<bool> AutoPlayProperty =
        AvaloniaProperty.Register<VideoPlayerControl, bool>(nameof(AutoPlay));

    public static readonly StyledProperty<bool> LoopProperty =
        AvaloniaProperty.Register<VideoPlayerControl, bool>(nameof(Loop));

    public static readonly StyledProperty<bool> MutedProperty =
        AvaloniaProperty.Register<VideoPlayerControl, bool>(nameof(Muted));

    public static readonly StyledProperty<int> VolumeProperty =
        AvaloniaProperty.Register<VideoPlayerControl, int>(nameof(Volume), 100);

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
    private readonly StackPanel _rootStack;
    private readonly Border _headerBar;
    private readonly TextBlock _titleText;
    private readonly Border _videoSurface;
    private readonly Image _posterImage;
    private readonly Image _videoImage;
    private readonly Button _centerPlayBtn;
    private readonly Border _bufferingPill;
    private readonly TextBlock _bufferingText;
    private readonly Border _statusOverlay;
    private readonly TextBlock _statusText;
    private readonly Border _controlOverlay;
    private readonly Border _fullscreenTopBar;
    private readonly Button _fsBackBtn;
    private readonly TextBlock _fsTitleText;
    private readonly Button _playBtn;
    private readonly TextBlock _timeText;
    private readonly Button _ccBtn;
    private readonly Button _rateBtn;
    private readonly TextBlock _rateText;
    private readonly Button _muteBtn;
    private readonly Popup _volumePopup;
    private readonly TextBlock _volumeLabel;
    private readonly MediaScrubBar _volumeBar;
    private readonly Button _rotateBtn;
    private readonly Button _fullscreenBtn;
    private readonly MediaScrubBar _seekBar;
    private readonly DispatcherTimer _hideControlsTimer;
    private readonly DispatcherTimer _hideVolumeTimer;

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
    private bool _hasRenderedFrame;

    private MediaPlayer? _player;
    private LibVLCSharp.Shared.Media? _currentMedia;
    private Uri? _loadedUri;
    private CancellationTokenSource? _posterCts;
    private Bitmap? _posterBitmap;
    private Window? _fullscreenWindow;
    private Border? _fullscreenOverlay;
    private OverlayLayer? _fullscreenOverlayLayer;
    private object? _savedTopLevelContent;
    private TopLevel? _fullscreenTopLevel;
    private MediaScreenOrientation _fullscreenOrientation = MediaScreenOrientation.Unspecified;
    private bool _userOverrodeOrientation;
    private bool _isFullscreen;
    private long _lastTouchTapTicks;
    private bool _controlsVisible;
    private bool _isPointerOverSurface;
    private bool _isPointerOverControls;
    private bool _isPointerOverVolume;
    private bool _subtitlesEnabled = true;
    private int _lastSpuId = -1;
    private int _loadGeneration;
    private bool _isPlaying;
    private bool _isMuted;
    private volatile bool _loopEnabled;
    private int _rateIndex;
    private long _durationMs;
    private long _currentTimeMs;

    static VideoPlayerControl()
    {
        SourceProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.ScheduleLoad(forceReload: false, autoPlayOverride: false));
        OptionsProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) =>
        {
            c.ScheduleLoad(forceReload: true, autoPlayOverride: false);
            c.LoadPosterAsync();
        });
        TitleProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.UpdateHeader());
        PosterProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.LoadPosterAsync());
        SubtitleProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.AttachSubtitleIfReady());
        LoopProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c._loopEnabled = c.Loop);
        MutedProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.SyncMute(c.Muted));
        VolumeProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c.SyncVolume(c.Volume));
        ShowControlsProperty.Changed.AddClassHandler<VideoPlayerControl>((c, _) => c._controlOverlay.IsVisible = c.ShowControls);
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

        _hideControlsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        _hideControlsTimer.Tick += (_, _) =>
        {
            _hideControlsTimer.Stop();
            if (!_isPointerOverControls && !_isPointerOverVolume)
                SetControlsVisible(false);
        };

        _hideVolumeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        _hideVolumeTimer.Tick += (_, _) =>
        {
            _hideVolumeTimer.Stop();
            if (!_isPointerOverVolume && _volumePopup is not null)
                _volumePopup.IsOpen = false;
        };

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

        _posterImage = new Image
        {
            Stretch = Stretch.UniformToFill,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            IsVisible = false
        };

        _videoImage = new Image
        {
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        _centerPlayBtn = new Button
        {
            Width = 56,
            Height = 56,
            CornerRadius = new CornerRadius(28),
            Padding = new Thickness(0),
            Background = new SolidColorBrush(Color.FromArgb(185, 15, 23, 42)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(115, 255, 255, 255)),
            BorderThickness = new Thickness(1.5),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = MediaLucideIcons.CreatePlay(Brushes.White, 24)
        };
        _centerPlayBtn.Click += (_, _) => TogglePlayPause();

        _bufferingText = new TextBlock
        {
            Text = "Buffering...",
            FontSize = 12,
            FontWeight = FontWeight.Medium,
            Foreground = Brushes.White
        };
        _bufferingPill = new Border
        {
            Padding = new Thickness(12, 6),
            CornerRadius = new CornerRadius(999),
            Background = new SolidColorBrush(Color.FromArgb(205, 15, 23, 42)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
            Child = _bufferingText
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

        // In-video Chrome-style overlay controls
        _playBtn = CreateOverlayIconButton(32, 32);
        _playBtn.Click += (_, _) => TogglePlayPause();

        _timeText = new TextBlock
        {
            Text = "0:00 / 0:00",
            FontSize = 12,
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Segoe UI, Inter, system-ui, sans-serif"),
            VerticalAlignment = VerticalAlignment.Center
        };

        _ccBtn = CreateOverlayIconButton(30, 30);
        _ccBtn.IsVisible = false;
        _ccBtn.Click += (_, _) => ToggleSubtitles();

        _rateText = new TextBlock
        {
            Text = "1x",
            FontSize = 11.5,
            FontWeight = FontWeight.Medium,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _rateBtn = new Button
        {
            Content = _rateText,
            Foreground = Brushes.White,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(7, 4),
            MinWidth = 32,
            CornerRadius = new CornerRadius(14),
            VerticalAlignment = VerticalAlignment.Center
        };
        _rateBtn.Click += (_, _) => CyclePlaybackRate();

        _muteBtn = CreateOverlayIconButton(30, 30);
        _muteBtn.Click += (_, _) => SyncMute(!_isMuted);

        _volumeLabel = new TextBlock
        {
            Text = "100",
            FontSize = 10.5,
            FontWeight = FontWeight.Medium,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        _volumeBar = new MediaScrubBar
        {
            Orientation = Orientation.Vertical,
            Minimum = 0,
            Maximum = 100,
            Value = 100,
            Width = 24,
            Height = 84,
            TrackHeight = 3.5,
            ThumbRadius = 5.0,
            TrackBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
            FillBrush = Brushes.White,
            ThumbBrush = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _volumeBar.UserValueChanged += val =>
        {
            var v = Math.Clamp((int)Math.Round(val), 0, 100);
            if (Volume != v) Volume = v;
            else SyncVolume(v);
        };

        var volumeCard = new Border
        {
            Padding = new Thickness(6, 8),
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.FromArgb(232, 18, 22, 30)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Child = new StackPanel
            {
                Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { _volumeLabel, _volumeBar }
            }
        };
        volumeCard.PointerEntered += (_, _) =>
        {
            _isPointerOverVolume = true;
            _hideVolumeTimer.Stop();
            _hideControlsTimer.Stop();
        };
        volumeCard.PointerExited += (_, _) =>
        {
            _isPointerOverVolume = false;
            _hideVolumeTimer.Start();
            ScheduleAutoHide();
        };

        _volumePopup = new Popup
        {
            Placement = PlacementMode.Top,
            PlacementTarget = _muteBtn,
            VerticalOffset = -6,
            IsLightDismissEnabled = false,
            Child = volumeCard
        };

        var volumeAnchor = new Grid();
        volumeAnchor.Children.Add(_muteBtn);
        volumeAnchor.Children.Add(_volumePopup);
        volumeAnchor.PointerEntered += (_, _) =>
        {
            _isPointerOverVolume = true;
            _hideVolumeTimer.Stop();
            _hideControlsTimer.Stop();
            _volumePopup.IsOpen = true;
        };
        volumeAnchor.PointerExited += (_, _) =>
        {
            _isPointerOverVolume = false;
            _hideVolumeTimer.Start();
            ScheduleAutoHide();
        };

        _rotateBtn = CreateOverlayIconButton(30, 30);
        _rotateBtn.IsVisible = false;
        _rotateBtn.Click += (_, _) => ToggleFullscreenOrientation();

        _fullscreenBtn = CreateOverlayIconButton(30, 30);
        _fullscreenBtn.Click += (_, _) => ToggleFullscreen();

        var topControlsGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto,Auto,Auto,Auto,Auto"),
            ColumnSpacing = 6
        };
        Grid.SetColumn(_playBtn, 0);
        Grid.SetColumn(_timeText, 1);
        Grid.SetColumn(_ccBtn, 3);
        Grid.SetColumn(_rateBtn, 4);
        Grid.SetColumn(volumeAnchor, 5);
        Grid.SetColumn(_rotateBtn, 6);
        Grid.SetColumn(_fullscreenBtn, 7);
        topControlsGrid.Children.Add(_playBtn);
        topControlsGrid.Children.Add(_timeText);
        topControlsGrid.Children.Add(_ccBtn);
        topControlsGrid.Children.Add(_rateBtn);
        topControlsGrid.Children.Add(volumeAnchor);
        topControlsGrid.Children.Add(_rotateBtn);
        topControlsGrid.Children.Add(_fullscreenBtn);

        _seekBar = new MediaScrubBar
        {
            Minimum = 0,
            Maximum = 1000,
            Value = 0,
            Height = 18,
            TrackHeight = 3.5,
            ThumbRadius = 5.5,
            TrackBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
            FillBrush = Brushes.White,
            ThumbBrush = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        _seekBar.UserValueChanged += OnUserSeek;

        var overlayStack = new StackPanel
        {
            Spacing = 2,
            Children = { topControlsGrid, _seekBar }
        };

        _controlOverlay = new Border
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(12, 26, 12, 8),
            Opacity = 0.0,
            IsHitTestVisible = false,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.0),
                    new GradientStop(Color.FromArgb(145, 0, 0, 0), 0.48),
                    new GradientStop(Color.FromArgb(225, 0, 0, 0), 1.0)
                }
            },
            Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(180)
                }
            },
            Child = overlayStack
        };
        // Prevent clicks inside the control bar from bubbling to _videoSurface and double-toggling play/pause.
        _controlOverlay.PointerPressed += (_, e) => e.Handled = true;
        _controlOverlay.PointerEntered += (_, _) =>
        {
            _isPointerOverControls = true;
            RevealControlsTemporarily();
        };
        _controlOverlay.PointerExited += (_, _) =>
        {
            _isPointerOverControls = false;
            ScheduleAutoHide();
        };

        _fsBackBtn = CreateOverlayIconButton(36, 36);
        _fsBackBtn.Click += (_, _) => ExitFullscreen();

        _fsTitleText = new TextBlock
        {
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            Foreground = Brushes.White,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };

        var topBarGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 6
        };
        Grid.SetColumn(_fsBackBtn, 0);
        Grid.SetColumn(_fsTitleText, 1);
        topBarGrid.Children.Add(_fsBackBtn);
        topBarGrid.Children.Add(_fsTitleText);

        _fullscreenTopBar = new Border
        {
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(10, 8, 14, 18),
            IsVisible = false,
            Opacity = 0.0,
            IsHitTestVisible = false,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(205, 0, 0, 0), 0.0),
                    new GradientStop(Color.FromArgb(110, 0, 0, 0), 0.6),
                    new GradientStop(Color.FromArgb(0, 0, 0, 0), 1.0)
                }
            },
            Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(180)
                }
            },
            Child = topBarGrid
        };
        _fullscreenTopBar.PointerPressed += (_, e) => e.Handled = true;

        var videoHost = new Grid();
        videoHost.Children.Add(_posterImage);
        videoHost.Children.Add(_videoImage);
        videoHost.Children.Add(_centerPlayBtn);
        videoHost.Children.Add(_bufferingPill);
        videoHost.Children.Add(_statusOverlay);
        videoHost.Children.Add(_fullscreenTopBar);
        videoHost.Children.Add(_controlOverlay);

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
            var pt = e.GetCurrentPoint(_videoSurface);
            if (!pt.Properties.IsLeftButtonPressed) return;

            if (e.Pointer.Type is PointerType.Touch or PointerType.Pen)
            {
                var now = Environment.TickCount64;
                if (now - _lastTouchTapTicks <= 280)
                {
                    _lastTouchTapTicks = 0;
                    RevealControlsTemporarily();
                    TogglePlayPause();
                    return;
                }

                _lastTouchTapTicks = now;
                if (_controlsVisible)
                    SetControlsVisible(false);
                else
                    RevealControlsTemporarily();
                return;
            }

            RevealControlsTemporarily();
            TogglePlayPause();
        };
        _videoSurface.PointerMoved += (_, _) => RevealControlsTemporarily();
        _videoSurface.PointerEntered += (_, _) =>
        {
            _isPointerOverSurface = true;
            RevealControlsTemporarily();
        };
        _videoSurface.PointerExited += (_, _) =>
        {
            _isPointerOverSurface = false;
            if (!_isPointerOverControls && !_isPointerOverVolume)
                SetControlsVisible(false);
        };

        _rootStack = new StackPanel { Spacing = 0 };
        _rootStack.Children.Add(_headerBar);
        _rootStack.Children.Add(_videoSurface);

        BorderThickness = new Thickness(1);
        ClipToBounds = true;
        Child = _rootStack;

        SizeChanged += (_, e) => UpdateVideoHeight(e.NewSize.Width);
        AttachedToVisualTree += (_, _) =>
        {
            Dispatcher.UIThread.Post(() => ScheduleLoad(forceReload: false, autoPlayOverride: false), DispatcherPriority.Background);
            LoadPosterAsync();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            if (_isFullscreen) return;
            CleanupPlayer();
        };
        ActualThemeVariantChanged += (_, _) => ApplyTheme();

        ApplyTheme();
        UpdateHeader();
    }

    private static Button CreateOverlayIconButton(double width, double height) =>
        new()
        {
            Width = width,
            Height = height,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(Math.Min(width, height) / 2.0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

    public string Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Poster { get => GetValue(PosterProperty); set => SetValue(PosterProperty, value); }
    public string? Subtitle { get => GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public bool AutoPlay { get => GetValue(AutoPlayProperty); set => SetValue(AutoPlayProperty, value); }
    public bool Loop { get => GetValue(LoopProperty); set => SetValue(LoopProperty, value); }
    public bool Muted { get => GetValue(MutedProperty); set => SetValue(MutedProperty, value); }
    public int Volume { get => GetValue(VolumeProperty); set => SetValue(VolumeProperty, value); }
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

        _statusOverlay.Background = new SolidColorBrush(Color.FromArgb(215, 15, 23, 42));
        _statusText.Foreground = new SolidColorBrush(Color.Parse("#FDE68A"));

        RefreshIcons();
    }

    private void RefreshIcons()
    {
        var white = Brushes.White;
        IBrush ccBrush = _subtitlesEnabled ? Brushes.White : new SolidColorBrush(Color.FromArgb(140, 255, 255, 255));

        _playBtn.Content = _isPlaying
            ? MediaLucideIcons.CreatePause(white, 15)
            : MediaLucideIcons.CreatePlay(white, 15);
        _muteBtn.Content = _isMuted || Volume <= 0
            ? MediaLucideIcons.CreateVolumeMuted(white, 15)
            : MediaLucideIcons.CreateVolumeOn(white, 15);
        _ccBtn.Content = MediaLucideIcons.CreateCaptions(ccBrush, 15);
        var isMobileFullscreen = _isFullscreen && _savedTopLevelContent is not null;
        _rotateBtn.Content = MediaLucideIcons.CreateRotateScreen(white, 16);
        _rotateBtn.IsVisible = isMobileFullscreen;
        _fsBackBtn.Content = MediaLucideIcons.CreateArrowLeft(white, 18);
        _fsTitleText.Text = string.IsNullOrWhiteSpace(Title) ? "Video" : Title;
        _fullscreenTopBar.IsVisible = isMobileFullscreen;
        _fullscreenBtn.Content = _isFullscreen
            ? MediaLucideIcons.CreateMinimize(white, 15)
            : MediaLucideIcons.CreateMaximize(white, 15);
    }

    private void SetControlsVisible(bool visible)
    {
        _controlsVisible = visible;
        _controlOverlay.Opacity = visible ? 1.0 : 0.0;
        _controlOverlay.IsHitTestVisible = visible;
        _fullscreenTopBar.Opacity = visible ? 1.0 : 0.0;
        _fullscreenTopBar.IsHitTestVisible = visible && _fullscreenTopBar.IsVisible;
        if (!visible)
            _volumePopup.IsOpen = false;
    }

    private void RevealControlsTemporarily()
    {
        if (!ShowControls) return;
        SetControlsVisible(true);
        ScheduleAutoHide();
    }

    private void ScheduleAutoHide()
    {
        _hideControlsTimer.Stop();
        if (!_isPointerOverControls && !_isPointerOverVolume)
            _hideControlsTimer.Start();
    }

    private void UpdateHeader()
    {
        _titleText.Text = Title ?? string.Empty;
        _headerBar.IsVisible = !string.IsNullOrWhiteSpace(Title);
    }

    private async void LoadPosterAsync()
    {
        _posterCts?.Cancel();
        _posterCts?.Dispose();
        _posterCts = null;

        if (string.IsNullOrWhiteSpace(Poster) || VisualRoot is null)
        {
            if (string.IsNullOrWhiteSpace(Poster))
            {
                _posterImage.IsVisible = false;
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
        _posterImage.IsVisible = bmp is not null && !_hasRenderedFrame;
        old?.Dispose();
    }

    private void UpdateVideoHeight(double width)
    {
        if (_isFullscreen)
        {
            _videoSurface.Height = double.NaN;
            return;
        }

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
            _centerPlayBtn.IsVisible = !_isPlaying && !_bufferingPill.IsVisible;
        }
        else
        {
            _statusText.Text = message;
            _statusOverlay.IsVisible = true;
            _videoImage.IsVisible = false;
            _centerPlayBtn.IsVisible = false;
            _bufferingPill.IsVisible = false;
        }
    }

    private void SetBuffering(float cachePercent)
    {
        if (cachePercent >= 99.5f || cachePercent < 0f)
        {
            _bufferingPill.IsVisible = false;
            _centerPlayBtn.IsVisible = !_isPlaying && !_statusOverlay.IsVisible;
        }
        else
        {
            _bufferingText.Text = $"Buffering {Math.Clamp((int)Math.Round(cachePercent), 0, 99)}%...";
            _bufferingPill.IsVisible = true;
            _centerPlayBtn.IsVisible = false;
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
            _hasRenderedFrame = false;
            _posterImage.IsVisible = _posterBitmap is not null;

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
            SyncVolume(Volume);
            AttachSubtitleIfReady();

            if (shouldPlay)
            {
                SetBuffering(0f);
                _player.Play();
            }
        });
    }

    private void AttachSubtitleIfReady()
    {
        var hasExplicitSub = !string.IsNullOrWhiteSpace(Subtitle);
        if (_player is null)
        {
            _ccBtn.IsVisible = hasExplicitSub;
            return;
        }

        if (hasExplicitSub)
        {
            var opts = Options ?? MediaOptions.Default;
            var (subUri, err) = opts.ResolveSource(Subtitle);
            if (err is null && subUri is not null)
            {
                _player.AddSlave(MediaSlaveType.Subtitle, subUri.AbsoluteUri, select: _subtitlesEnabled);
                _ccBtn.IsVisible = true;
            }
        }

        UpdateSubtitleButtonVisibility();
    }

    private void UpdateSubtitleButtonVisibility()
    {
        var hasSub = !string.IsNullOrWhiteSpace(Subtitle) || (_player is not null && _player.SpuCount > 1);
        _ccBtn.IsVisible = hasSub;
        if (_player is not null && _player.Spu >= 0)
            _lastSpuId = _player.Spu;
    }

    private void ToggleSubtitles()
    {
        _subtitlesEnabled = !_subtitlesEnabled;
        if (_player is not null)
        {
            if (!_subtitlesEnabled)
            {
                if (_player.Spu >= 0) _lastSpuId = _player.Spu;
                _player.SetSpu(-1);
            }
            else
            {
                var target = _lastSpuId >= 0 ? _lastSpuId : FirstAvailableSpuId(_player);
                if (target >= 0) _player.SetSpu(target);
            }
        }
        RefreshIcons();
    }

    private static int FirstAvailableSpuId(MediaPlayer player)
    {
        var tracks = player.SpuDescription;
        if (tracks is null) return -1;
        foreach (var t in tracks)
        {
            if (t.Id >= 0) return t.Id;
        }
        return -1;
    }

    private void EnsurePlayer(LibVLC vlc)
    {
        if (_player is not null) return;

        var player = new MediaPlayer(vlc);
        player.SetVideoFormatCallbacks(_videoFormatCb, _videoCleanupCb);
        player.SetVideoCallbacks(_videoLockCb, _videoUnlockCb, _videoDisplayCb);

        player.Buffering += (_, e) => Dispatcher.UIThread.Post(() => SetBuffering(e.Cache));
        player.Playing += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _isPlaying = true;
            SetBuffering(100f);
            _centerPlayBtn.IsVisible = false;
            UpdateSubtitleButtonVisibility();
            RefreshIcons();
            ShowStatus(null);
            ScheduleAutoHide();
        });
        player.Paused += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _isPlaying = false;
            SetBuffering(100f);
            _centerPlayBtn.IsVisible = true;
            if (!_isPointerOverSurface) SetControlsVisible(false);
            RefreshIcons();
        });
        player.Stopped += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _isPlaying = false;
            SetBuffering(100f);
            _centerPlayBtn.IsVisible = true;
            if (!_isPointerOverSurface) SetControlsVisible(false);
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
                SetBuffering(100f);
                _centerPlayBtn.IsVisible = true;
                if (!_isPointerOverSurface) SetControlsVisible(false);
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
            SetBuffering(100f);
            SetControlsVisible(true);
            _hideControlsTimer.Stop();
            RefreshIcons();
            ShowStatus("Playback error: failed to open or decode video stream.");
        });

        _player = player;
    }

    private void ToggleFullscreen()
    {
        if (_isFullscreen)
            ExitFullscreen();
        else
            EnterFullscreen();
    }

    private void EnterFullscreen()
    {
        if (_isFullscreen || VisualRoot is null) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is Window)
        {
            EnterWindowFullscreen();
            return;
        }

        if (topLevel is not null)
        {
            EnterTopLevelFullscreen(topLevel);
            return;
        }

        var overlayLayer = OverlayLayer.GetOverlayLayer(this);
        if (overlayLayer is not null)
            EnterOverlayFullscreen(overlayLayer, topLevel);
    }

    private MediaScreenOrientation ResolvePreferredFullscreenOrientation()
    {
        int w, h;
        lock (_frameSync)
        {
            w = _frameWidth;
            h = _frameHeight;
        }

        if (w > 0 && h > 0)
            return w >= h ? MediaScreenOrientation.Landscape : MediaScreenOrientation.Portrait;

        var ratio = AspectRatio > 0.2 && AspectRatio < 5.0 ? AspectRatio : 16.0 / 9.0;
        return ratio >= 1.0 ? MediaScreenOrientation.Landscape : MediaScreenOrientation.Portrait;
    }

    private void ApplyFullscreenOrientation(MediaScreenOrientation orientation)
    {
        _fullscreenOrientation = orientation;
        if (_fullscreenOverlay is not null)
        {
            _fullscreenOverlay.Padding = orientation == MediaScreenOrientation.Landscape
                ? new Thickness(24, 6, 24, 8)
                : new Thickness(0, 12, 0, 12);
        }
        LibVlcRuntime.SetScreenOrientation?.Invoke(orientation);
    }

    private void ToggleFullscreenOrientation()
    {
        if (!_isFullscreen || _savedTopLevelContent is null)
            return;

        _userOverrodeOrientation = true;
        var next = _fullscreenOrientation == MediaScreenOrientation.Landscape
            ? MediaScreenOrientation.Portrait
            : MediaScreenOrientation.Landscape;
        ApplyFullscreenOrientation(next);
        RevealControlsTemporarily();
    }

    private void EnterTopLevelFullscreen(TopLevel topLevel)
    {
        _savedTopLevelContent = topLevel.Content;
        _fullscreenTopLevel = topLevel;
        _userOverrodeOrientation = false;
        _isFullscreen = true;

        _rootStack.Children.Remove(_videoSurface);
        _videoSurface.Height = double.NaN;
        _videoSurface.HorizontalAlignment = HorizontalAlignment.Stretch;
        _videoSurface.VerticalAlignment = VerticalAlignment.Stretch;

        var preferred = ResolvePreferredFullscreenOrientation();
        var overlay = new Border
        {
            Background = Brushes.Black,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = _videoSurface
        };
        _fullscreenOverlay = overlay;

        topLevel.BackRequested += OnFullscreenBackRequested;
        topLevel.Content = overlay;

        LibVlcRuntime.SetFullscreenSystemUi?.Invoke(true);
        ApplyFullscreenOrientation(preferred);
        RefreshIcons();
        RevealControlsTemporarily();
    }

    private void EnterWindowFullscreen()
    {
        _rootStack.Children.Remove(_videoSurface);

        _isFullscreen = true;
        _videoSurface.Height = double.NaN;

        var win = new Window
        {
            Title = string.IsNullOrWhiteSpace(Title) ? "Video" : Title,
            Background = Brushes.Black,
            WindowDecorations = WindowDecorations.None,
            WindowState = WindowState.FullScreen,
            Content = _videoSurface
        };
        win.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                ExitFullscreen();
            else if (e.Key == Key.Space)
                TogglePlayPause();
        };
        win.Closed += (_, _) => RestoreFromWindowFullscreen(win);

        _fullscreenWindow = win;
        RefreshIcons();
        RevealControlsTemporarily();
        win.Show();
    }

    private void EnterOverlayFullscreen(OverlayLayer overlayLayer, TopLevel? topLevel)
    {
        _rootStack.Children.Remove(_videoSurface);

        _isFullscreen = true;
        _videoSurface.Height = double.NaN;

        var overlay = new Border
        {
            Background = Brushes.Black,
            Padding = new Thickness(0, 28, 0, 28),
            Child = _videoSurface
        };
        Canvas.SetLeft(overlay, 0);
        Canvas.SetTop(overlay, 0);
        SyncOverlayFullscreenBounds(overlay, overlayLayer, topLevel);

        _fullscreenOverlay = overlay;
        _fullscreenOverlayLayer = overlayLayer;
        _fullscreenTopLevel = topLevel;

        overlayLayer.SizeChanged += OnOverlayLayerSizeChanged;
        if (topLevel is not null)
            topLevel.BackRequested += OnFullscreenBackRequested;

        overlayLayer.Children.Add(overlay);
        RefreshIcons();
        RevealControlsTemporarily();
    }

    private void SyncOverlayFullscreenBounds(Border overlay, OverlayLayer overlayLayer, TopLevel? topLevel)
    {
        var w = overlayLayer.Bounds.Width > 1 ? overlayLayer.Bounds.Width : topLevel?.ClientSize.Width ?? 0;
        var h = overlayLayer.Bounds.Height > 1 ? overlayLayer.Bounds.Height : topLevel?.ClientSize.Height ?? 0;
        if (w > 1) overlay.Width = w;
        if (h > 1) overlay.Height = h;
    }

    private void OnOverlayLayerSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (_fullscreenOverlay is not null && _fullscreenOverlayLayer is not null)
            SyncOverlayFullscreenBounds(_fullscreenOverlay, _fullscreenOverlayLayer, _fullscreenTopLevel);
    }

    private void OnFullscreenBackRequested(object? sender, RoutedEventArgs e)
    {
        if (!_isFullscreen) return;
        e.Handled = true;
        ExitFullscreen();
    }

    private void ExitFullscreen()
    {
        if (_fullscreenWindow is { } win)
        {
            win.Close();
            return;
        }

        if (_savedTopLevelContent is not null)
        {
            RestoreFromTopLevelFullscreen();
            return;
        }

        if (_fullscreenOverlay is not null)
            RestoreFromOverlayFullscreen();
    }

    private void RestoreFromTopLevelFullscreen()
    {
        if (!_isFullscreen) return;
        _isFullscreen = false;

        var overlay = _fullscreenOverlay;
        var savedContent = _savedTopLevelContent;
        var topLevel = _fullscreenTopLevel;

        _fullscreenOverlay = null;
        _savedTopLevelContent = null;
        _fullscreenTopLevel = null;
        _fullscreenOrientation = MediaScreenOrientation.Unspecified;
        _userOverrodeOrientation = false;

        if (topLevel is not null)
            topLevel.BackRequested -= OnFullscreenBackRequested;

        if (overlay is not null)
            overlay.Child = null;

        if (!_rootStack.Children.Contains(_videoSurface))
            _rootStack.Children.Add(_videoSurface);

        if (topLevel is not null && savedContent is not null)
            topLevel.Content = savedContent;

        LibVlcRuntime.SetFullscreenSystemUi?.Invoke(false);
        LibVlcRuntime.SetScreenOrientation?.Invoke(MediaScreenOrientation.Unspecified);
        UpdateVideoHeight(Bounds.Width);
        RefreshIcons();
    }

    private void RestoreFromWindowFullscreen(Window win)
    {
        if (!_isFullscreen) return;
        _isFullscreen = false;
        _fullscreenWindow = null;

        win.Content = null;
        if (!_rootStack.Children.Contains(_videoSurface))
            _rootStack.Children.Add(_videoSurface);

        UpdateVideoHeight(Bounds.Width);
        RefreshIcons();
    }

    private void RestoreFromOverlayFullscreen()
    {
        if (!_isFullscreen) return;
        _isFullscreen = false;

        var overlay = _fullscreenOverlay;
        var layer = _fullscreenOverlayLayer;
        var topLevel = _fullscreenTopLevel;
        _fullscreenOverlay = null;
        _fullscreenOverlayLayer = null;
        _fullscreenTopLevel = null;

        if (topLevel is not null)
            topLevel.BackRequested -= OnFullscreenBackRequested;
        if (layer is not null)
        {
            layer.SizeChanged -= OnOverlayLayerSizeChanged;
            if (overlay is not null)
                layer.Children.Remove(overlay);
        }
        if (overlay is not null)
            overlay.Child = null;

        if (!_rootStack.Children.Contains(_videoSurface))
            _rootStack.Children.Add(_videoSurface);

        UpdateVideoHeight(Bounds.Width);
        RefreshIcons();
    }

    private uint OnVideoFormat(ref IntPtr opaque, IntPtr chroma, ref uint width, ref uint height, ref uint pitches, ref uint lines)
    {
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

        if (_isFullscreen && _savedTopLevelContent is not null && !_userOverrodeOrientation)
        {
            var preferred = w >= h ? MediaScreenOrientation.Landscape : MediaScreenOrientation.Portrait;
            if (preferred != _fullscreenOrientation)
                Dispatcher.UIThread.Post(() =>
                {
                    if (_isFullscreen && _savedTopLevelContent is not null && !_userOverrodeOrientation)
                        ApplyFullscreenOrientation(preferred);
                });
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
        if (VisualRoot is null && _fullscreenWindow is null && _fullscreenOverlay is null) return;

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

        if (!_hasRenderedFrame)
        {
            _hasRenderedFrame = true;
            _posterImage.IsVisible = false;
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
            SetBuffering(0f);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { p.Stop(); p.Play(m); } catch { }
            });
        }
        else
        {
            SetBuffering(0f);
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

    private void SyncVolume(int volume)
    {
        var clamped = Math.Clamp(volume, 0, 100);
        _volumeBar.Value = clamped;
        _volumeLabel.Text = clamped.ToString();

        if (_player is not null)
        {
            _player.Volume = clamped;
            if (clamped > 0 && _isMuted)
            {
                _isMuted = false;
                _player.Mute = false;
            }
        }
        RefreshIcons();
    }

    private void CyclePlaybackRate()
    {
        _rateIndex = (_rateIndex + 1) % PlaybackRates.Length;
        var rate = PlaybackRates[_rateIndex];
        _rateText.Text = rate == 1.0f ? "1x" : $"{rate:0.##}x";
        _player?.SetRate(rate);
    }

    private void OnUserSeek(double value)
    {
        if (_player is null || _durationMs <= 0)
            return;

        var ratio = Math.Clamp(value / 1000.0, 0.0, 1.0);
        var targetMs = (long)(_durationMs * ratio);
        _currentTimeMs = targetMs;
        _player.Time = targetMs;
        _timeText.Text = $"{FormatMs(_currentTimeMs)} / {FormatMs(_durationMs)}";
    }

    private void UpdateTimeUi()
    {
        _timeText.Text = $"{FormatMs(_currentTimeMs)} / {FormatMs(_durationMs)}";
        if (_durationMs > 0)
            _seekBar.Value = Math.Clamp((double)_currentTimeMs / _durationMs * 1000.0, 0, 1000);
    }

    private static string FormatMs(long ms)
    {
        if (ms <= 0) return "0:00";
        var ts = TimeSpan.FromMilliseconds(ms);
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes}:{ts.Seconds:D2}";
    }

    private void CleanupPlayer()
    {
        _loadGeneration++;
        _hideControlsTimer.Stop();
        _hideVolumeTimer.Stop();
        _volumePopup.IsOpen = false;
        _posterCts?.Cancel();
        _posterCts?.Dispose();
        _posterCts = null;

        if (_fullscreenWindow is not null)
        {
            var fs = _fullscreenWindow;
            _fullscreenWindow = null;
            fs.Close();
        }
        if (_savedTopLevelContent is not null)
            RestoreFromTopLevelFullscreen();
        else if (_fullscreenOverlay is not null)
            RestoreFromOverlayFullscreen();

        var player = _player;
        var media = _currentMedia;
        _player = null;
        _currentMedia = null;
        _loadedUri = null;
        _isPlaying = false;
        _hasRenderedFrame = false;
        SetBuffering(100f);
        SetControlsVisible(true);
        RefreshIcons();

        _videoImage.Source = null;
        var bmp = _bitmap;
        _bitmap = null;
        bmp?.Dispose();

        _posterImage.Source = null;
        var pbmp = _posterBitmap;
        _posterBitmap = null;
        pbmp?.Dispose();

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
