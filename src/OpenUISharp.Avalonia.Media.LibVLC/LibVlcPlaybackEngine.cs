using System.Runtime.InteropServices;
using LibVLCSharp.Shared;
using VlcInstance = LibVLCSharp.Shared.LibVLC;

namespace OpenUISharp.Avalonia.Media.LibVLC;

/// <summary>
/// <see cref="IMediaPlaybackEngine"/> implementation backed by <see cref="LibVLCSharp.Shared.MediaPlayer"/>.
/// For video playback, decodes into a double-buffered native BGRA32 frame buffer for zero-airspace rendering.
/// </summary>
public sealed class LibVlcPlaybackEngine : IMediaPlaybackEngine
{
    private readonly bool _enableVideo;
    private readonly string[]? _libVlcOptions;

    // Keep callback delegates rooted while native LibVLC holds function pointers.
    private readonly MediaPlayer.LibVLCVideoFormatCb? _videoFormatCb;
    private readonly MediaPlayer.LibVLCVideoCleanupCb? _videoCleanupCb;
    private readonly MediaPlayer.LibVLCVideoLockCb? _videoLockCb;
    private readonly MediaPlayer.LibVLCVideoUnlockCb? _videoUnlockCb;
    private readonly MediaPlayer.LibVLCVideoDisplayCb? _videoDisplayCb;

    private const uint MaxVideoDimension = 4096;
    private const ulong MaxVideoPixels = 16_777_216UL; // 4096x4096 (4K cap)

    private readonly Lock _playerSync = new();
    private readonly Lock _frameSync = new();
    private IntPtr _backBuffer;
    private IntPtr _frontBuffer;
    private int _frameWidth;
    private int _frameHeight;
    private int _frameByteCount;

    private MediaPlayer? _player;
    private LibVLCSharp.Shared.Media? _currentMedia;
    private long _loadGeneration;
    private int _lastSpuId = -1;
    private int _desiredVolume = 100;
    private bool _desiredMuted;
    private float _desiredRate = 1.0f;
    private volatile bool _disposed;

    public LibVlcPlaybackEngine(bool enableVideo, string[]? libVlcOptions = null)
    {
        _enableVideo = enableVideo;
        _libVlcOptions = libVlcOptions;

        if (_enableVideo)
        {
            _videoFormatCb = OnVideoFormat;
            _videoCleanupCb = OnVideoCleanup;
            _videoLockCb = OnVideoLock;
            _videoUnlockCb = OnVideoUnlock;
            _videoDisplayCb = OnVideoDisplay;
        }
    }

    public bool IsPlaying => _player?.IsPlaying == true;
    public bool HasEnded => _player?.State == VLCState.Ended;
    public bool HasSubtitles => _player is not null && _player.SpuCount > 1;

    public event Action? Playing;
    public event Action? Paused;
    public event Action? Stopped;
    public event Action? Ended;
    public event Action<float>? Buffering;
    public event Action<long>? PositionChanged;
    public event Action<long>? DurationChanged;
    public event Action<string>? ErrorOccurred;
    public event Action<bool>? SubtitleAvailabilityChanged;
    public event Action<int, int>? VideoFrameReady;

    public async Task<string?> LoadAsync(Uri source, bool autoPlay, CancellationToken cancellationToken = default)
    {
        if (_disposed) return "Playback engine has been disposed.";

        var myGen = Interlocked.Increment(ref _loadGeneration);
        var (vlc, vlcErr) = await LibVlcRuntime.GetAsync(_libVlcOptions).ConfigureAwait(false);
        if (cancellationToken.IsCancellationRequested || _disposed || Volatile.Read(ref _loadGeneration) != myGen)
            return null;

        if (vlc is null)
            return vlcErr ?? "LibVLC native runtime unavailable.";

        LibVLCSharp.Shared.Media? oldMedia = null;
        lock (_playerSync)
        {
            if (_disposed || cancellationToken.IsCancellationRequested || Volatile.Read(ref _loadGeneration) != myGen)
                return null;

            EnsurePlayerLocked(vlc);
            var player = _player;
            if (player is null)
                return null;

            var nextMedia = new LibVLCSharp.Shared.Media(vlc, source);
            oldMedia = _currentMedia;
            _currentMedia = nextMedia;
            _lastSpuId = -1;
            player.Media = nextMedia;
            ApplyDesiredAudioStateLocked(player);

            if (autoPlay)
                player.Play();
        }

        try { oldMedia?.Dispose(); } catch { }
        return null;
    }

    public void Play()
    {
        lock (_playerSync)
        {
            if (!_disposed) _player?.Play();
        }
    }

    public void Pause()
    {
        lock (_playerSync)
        {
            if (!_disposed) _player?.Pause();
        }
    }

    public void Stop()
    {
        lock (_playerSync)
        {
            if (!_disposed) _player?.Stop();
        }
    }

    public void Replay()
    {
        MediaPlayer? expectedPlayer;
        LibVLCSharp.Shared.Media? expectedMedia;
        lock (_playerSync)
        {
            if (_disposed || _player is null || _currentMedia is null) return;
            expectedPlayer = _player;
            expectedMedia = _currentMedia;
        }

        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                lock (_playerSync)
                {
                    if (_disposed || !ReferenceEquals(_player, expectedPlayer) || !ReferenceEquals(_currentMedia, expectedMedia))
                        return;
                    expectedPlayer.Stop();
                    expectedPlayer.Play(expectedMedia);
                }
            }
            catch
            {
                // Ignore race during teardown.
            }
        });
    }

    public void Seek(long positionMs)
    {
        if (_player is not null)
            _player.Time = Math.Max(0, positionMs);
    }

    public void SetVolume(int volume)
    {
        lock (_playerSync)
        {
            _desiredVolume = Math.Clamp(volume, 0, 100);
            if (!_disposed && _player is not null)
                _player.Volume = _desiredVolume;
        }
    }

    public void SetMuted(bool muted)
    {
        lock (_playerSync)
        {
            _desiredMuted = muted;
            if (!_disposed && _player is not null)
                _player.Mute = _desiredMuted;
        }
    }

    public void SetRate(float rate)
    {
        lock (_playerSync)
        {
            _desiredRate = rate;
            if (!_disposed && _player is not null)
                _player.SetRate(_desiredRate);
        }
    }

    private void ApplyDesiredAudioStateLocked(MediaPlayer player)
    {
        player.Volume = _desiredVolume;
        player.Mute = _desiredMuted;
        player.SetRate(_desiredRate);
    }

    public void AddSubtitle(Uri subtitleUri, bool select)
    {
        if (_player is null) return;
        _player.AddSlave(MediaSlaveType.Subtitle, subtitleUri.AbsoluteUri, select);
        SubtitleAvailabilityChanged?.Invoke(true);
    }

    public void SetSubtitleEnabled(bool enabled)
    {
        var player = _player;
        if (player is null) return;

        if (!enabled)
        {
            if (player.Spu >= 0) _lastSpuId = player.Spu;
            player.SetSpu(-1);
        }
        else
        {
            var target = _lastSpuId >= 0 ? _lastSpuId : FirstAvailableSpuId(player);
            if (target >= 0) player.SetSpu(target);
        }
    }

    public unsafe bool TryCopyLatestFrame(IntPtr destination, int destinationStride, int expectedWidth, int expectedHeight)
    {
        lock (_frameSync)
        {
            if (_frontBuffer == IntPtr.Zero ||
                _frameWidth != expectedWidth ||
                _frameHeight != expectedHeight ||
                _frameByteCount <= 0)
            {
                return false;
            }

            var expectedStride = _frameWidth * 4;
            if (destinationStride == expectedStride)
            {
                Buffer.MemoryCopy((void*)_frontBuffer, (void*)destination, _frameByteCount, _frameByteCount);
            }
            else
            {
                var srcBase = (byte*)_frontBuffer;
                var dstBase = (byte*)destination;
                for (var y = 0; y < _frameHeight; y++)
                    Buffer.MemoryCopy(srcBase + (y * expectedStride), dstBase + (y * destinationStride), expectedStride, expectedStride);
            }

            return true;
        }
    }

    private void EnsurePlayerLocked(VlcInstance vlc)
    {
        if (_player is not null) return;

        var player = new MediaPlayer(vlc);
        ApplyDesiredAudioStateLocked(player);
        if (_enableVideo &&
            _videoFormatCb is not null &&
            _videoCleanupCb is not null &&
            _videoLockCb is not null &&
            _videoUnlockCb is not null &&
            _videoDisplayCb is not null)
        {
            player.SetVideoFormatCallbacks(_videoFormatCb, _videoCleanupCb);
            player.SetVideoCallbacks(_videoLockCb, _videoUnlockCb, _videoDisplayCb);
        }

        player.Buffering += (_, e) => Buffering?.Invoke(e.Cache);
        player.Playing += (_, _) =>
        {
            if (player.Spu >= 0) _lastSpuId = player.Spu;
            SubtitleAvailabilityChanged?.Invoke(player.SpuCount > 1);
            Playing?.Invoke();
        };
        player.Paused += (_, _) => Paused?.Invoke();
        player.Stopped += (_, _) => Stopped?.Invoke();
        player.LengthChanged += (_, e) => DurationChanged?.Invoke(Math.Max(0, e.Length));
        player.TimeChanged += (_, e) => PositionChanged?.Invoke(Math.Max(0, e.Time));
        player.EndReached += (_, _) => Ended?.Invoke();
        player.EncounteredError += (_, _) =>
            ErrorOccurred?.Invoke(_enableVideo
                ? "Playback error: failed to open or decode video stream."
                : "Playback error: failed to open or decode audio stream.");

        _player = player;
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

    private uint OnVideoFormat(ref IntPtr opaque, IntPtr chroma, ref uint width, ref uint height, ref uint pitches, ref uint lines)
    {
        try
        {
            var w = Math.Max(1u, width);
            var h = Math.Max(1u, height);
            if (w > MaxVideoDimension || h > MaxVideoDimension || (ulong)w * h > MaxVideoPixels)
            {
                lock (_frameSync) FreeBuffersLocked();
                return 0;
            }

            var pitch = checked(w * 4u);
            var byteCount = checked((int)((ulong)pitch * h));

            var nextBack = IntPtr.Zero;
            var nextFront = IntPtr.Zero;
            try
            {
                nextBack = Marshal.AllocHGlobal(byteCount);
                nextFront = Marshal.AllocHGlobal(byteCount);
            }
            catch
            {
                if (nextBack != IntPtr.Zero) Marshal.FreeHGlobal(nextBack);
                if (nextFront != IntPtr.Zero) Marshal.FreeHGlobal(nextFront);
                lock (_frameSync) FreeBuffersLocked();
                return 0;
            }

            Marshal.WriteByte(chroma, 0, (byte)'R');
            Marshal.WriteByte(chroma, 1, (byte)'V');
            Marshal.WriteByte(chroma, 2, (byte)'3');
            Marshal.WriteByte(chroma, 3, (byte)'2');
            pitches = pitch;
            lines = h;

            lock (_frameSync)
            {
                FreeBuffersLocked();
                _frameWidth = (int)w;
                _frameHeight = (int)h;
                _frameByteCount = byteCount;
                _backBuffer = nextBack;
                _frontBuffer = nextFront;
            }

            return 1;
        }
        catch
        {
            try
            {
                lock (_frameSync) FreeBuffersLocked();
            }
            catch { }
            return 0;
        }
    }

    private void OnVideoCleanup(ref IntPtr opaque)
    {
        try
        {
            lock (_frameSync)
            {
                FreeBuffersLocked();
            }
        }
        catch { }
    }

    private IntPtr OnVideoLock(IntPtr opaque, IntPtr planes)
    {
        try
        {
            lock (_frameSync)
            {
                Marshal.WriteIntPtr(planes, _backBuffer);
            }
        }
        catch { }
        return IntPtr.Zero;
    }

    private unsafe void OnVideoUnlock(IntPtr opaque, IntPtr picture, IntPtr planes)
    {
        try
        {
            lock (_frameSync)
            {
                if (_backBuffer == IntPtr.Zero || _frontBuffer == IntPtr.Zero || _frameByteCount <= 0)
                    return;

                // Copy finished decoded frame to _frontBuffer before LibVLC can reuse _backBuffer.
                Buffer.MemoryCopy((void*)_backBuffer, (void*)_frontBuffer, _frameByteCount, _frameByteCount);
            }
        }
        catch { }
    }

    private void OnVideoDisplay(IntPtr opaque, IntPtr picture)
    {
        int w, h;
        lock (_frameSync)
        {
            if (_frontBuffer == IntPtr.Zero || _frameByteCount <= 0)
                return;

            w = _frameWidth;
            h = _frameHeight;
        }

        VideoFrameReady?.Invoke(w, h);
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

    public void Dispose()
    {
        MediaPlayer? player;
        LibVLCSharp.Shared.Media? media;
        lock (_playerSync)
        {
            if (_disposed) return;
            _disposed = true;
            Interlocked.Increment(ref _loadGeneration);
            player = _player;
            media = _currentMedia;
            _player = null;
            _currentMedia = null;
        }

        try { player?.Stop(); } catch { }
        try { player?.Dispose(); } catch { }
        try { media?.Dispose(); } catch { }

        lock (_frameSync)
        {
            FreeBuffersLocked();
        }
    }
}
