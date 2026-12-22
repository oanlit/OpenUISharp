using Avalonia;
using Avalonia.Rendering;
using Avalonia.Threading;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public sealed class ReviewEngineRegressionTests
{
    [Fact]
    public async Task P1_01_ConcurrentSameFingerprintQueries_OldFinallyDoesNotClearNewInFlightOrDropResult()
    {
        var firstGate = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondGate = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        engine.RegisterTool("fetch", async (_, _) =>
        {
            var n = Interlocked.Increment(ref calls);
            return n == 1 ? await firstGate.Task : await secondGate.Task;
        });

        const string program = """
            q = Query("fetch", { id: 1 }, { label: "fallback" })
            root = Text(q.label)
            """;

        // First Update starts request #1
        engine.Update(program, isStreaming: false);
        // Second Update with identical fingerprint cancels old CTS and starts request #2
        engine.Update(program, isStreaming: false);

        Assert.Equal(2, calls);
        Assert.True(engine.IsQueryLoading);

        // Request #1 completes first (ignoring cancellation token, like real non-cooperative handlers)
        firstGate.SetResult(new OpenUIObject(new Dictionary<string, OpenUIValue> { ["label"] = OpenUIValue.FromString("stale-1") }));
        await Task.Delay(50);

        // Request #2 is STILL in flight — loading must NOT prematurely flip to false!
        Assert.True(engine.IsQueryLoading);
        Assert.Equal("fallback", Assert.IsType<OpenUINode>(engine.CurrentResult.Root).GetString("text"));

        // Now request #2 succeeds — its result MUST be applied!
        secondGate.SetResult(new OpenUIObject(new Dictionary<string, OpenUIValue> { ["label"] = OpenUIValue.FromString("fresh-2") }));
        await Task.Delay(50);

        Assert.False(engine.IsQueryLoading);
        Assert.Null(engine.GetQueryError("q"));
        Assert.Equal("fresh-2", Assert.IsType<OpenUINode>(engine.CurrentResult.Root).GetString("text"));
    }

    [Fact]
    public async Task P1_01_StaleFailingQuery_DoesNotOverwriteNewerSuccessfulQuery()
    {
        var oldGate = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var newGate = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        engine.RegisterTool("fetch", async (args, _) =>
        {
            var id = args.Properties.TryGetValue("id", out var v) ? v.ToDisplayString() : "";
            return id == "1" ? await oldGate.Task : await newGate.Task;
        });

        engine.Update("""
            $id = "1"
            q = Query("fetch", { id: $id }, { label: "loading" })
            root = Text(q.label)
            """, isStreaming: false);

        // Switch state to id = "2" (starts request #2 while request #1 is still pending)
        engine.State.Set("$id", OpenUIValue.FromString("2"));

        // Request #2 succeeds first
        newGate.SetResult(new OpenUIObject(new Dictionary<string, OpenUIValue> { ["label"] = OpenUIValue.FromString("ok-2") }));
        await Task.Delay(50);

        // Now stale request #1 throws!
        oldGate.SetException(new InvalidOperationException("old network failure"));
        await Task.Delay(50);

        Assert.Null(engine.GetQueryError("q"));
        Assert.Equal("ok-2", Assert.IsType<OpenUINode>(engine.CurrentResult.Root).GetString("text"));
    }

    [Fact]
    public async Task P1_SwitchBackToCachedQuery_InvalidatesInFlightObsoleteQuery()
    {
        var gateB = new TaskCompletionSource<OpenUIValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callsA = 0;

        using var engine = new OpenUIEngine(StandardLibrary.Create().Schema);
        engine.RegisterTool("fetch", async (args, _) =>
        {
            var id = args.Properties.TryGetValue("id", out var v) ? v.ToDisplayString() : "";
            if (id == "A")
            {
                Interlocked.Increment(ref callsA);
                return new OpenUIObject(new Dictionary<string, OpenUIValue> { ["label"] = OpenUIValue.FromString("cached-A") });
            }

            return await gateB.Task;
        });

        engine.Update("""
            $id = "A"
            q = Query("fetch", { id: $id }, { label: "loading" })
            root = Text(q.label)
            """, isStreaming: false);

        await Task.Delay(50);
        Assert.Equal(1, callsA);
        Assert.Equal("cached-A", Assert.IsType<OpenUINode>(engine.CurrentResult.Root).GetString("text"));
        Assert.False(engine.IsQueryRefetching);

        // Switch to B (starts async request B)
        engine.State.Set("$id", OpenUIValue.FromString("B"));
        Assert.True(engine.IsQueryRefetching);

        // Switch back to A before B completes — cache hit must invalidate in-flight B
        engine.State.Set("$id", OpenUIValue.FromString("A"));
        Assert.False(engine.IsQueryRefetching);
        Assert.Equal("cached-A", Assert.IsType<OpenUINode>(engine.CurrentResult.Root).GetString("text"));

        // Now obsolete B resolves — it must NOT overwrite A or trigger a refetch of A
        gateB.SetResult(new OpenUIObject(new Dictionary<string, OpenUIValue> { ["label"] = OpenUIValue.FromString("obsolete-B") }));
        await Task.Delay(50);

        Assert.False(engine.IsQueryRefetching);
        Assert.Equal("cached-A", Assert.IsType<OpenUINode>(engine.CurrentResult.Root).GetString("text"));
        Assert.Equal(1, callsA);
    }
}

[Collection("AvaloniaUI")]
public sealed class ReviewRegressionTests
{
    private sealed class MockPlaybackEngine : IMediaPlaybackEngine
    {
        public Uri? LastLoadedUri { get; private set; }
        public bool LastAutoPlay { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool HasEnded => false;
        public bool HasSubtitles => false;
        public int Volume { get; private set; } = 100;
        public bool Muted { get; private set; }
        public int StopCount { get; private set; }
        public int DisposeCount { get; private set; }
        public List<string> CallLog { get; } = [];
        public Func<Uri, bool, CancellationToken, Task<string?>>? LoadHandler { get; set; }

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

        public Task<string?> LoadAsync(Uri source, bool autoPlay, CancellationToken cancellationToken = default)
        {
            CallLog.Add($"Load:{source.AbsoluteUri}");
            LastLoadedUri = source;
            LastAutoPlay = autoPlay;
            if (LoadHandler is not null)
                return LoadHandler(source, autoPlay, cancellationToken);
            if (autoPlay) Play();
            return Task.FromResult<string?>(null);
        }

        public void Play() { IsPlaying = true; Playing?.Invoke(); }
        public void Pause() { IsPlaying = false; Paused?.Invoke(); }
        public void Stop() { IsPlaying = false; StopCount++; Stopped?.Invoke(); }
        public void Replay() => Play();
        public void Seek(long positionMs) => PositionChanged?.Invoke(positionMs);
        public void SetVolume(int volume) => Volume = volume;
        public void SetMuted(bool muted) => Muted = muted;
        public void SetRate(float rate) { }
        public void AddSubtitle(Uri subtitleUri, bool select)
        {
            CallLog.Add($"AddSubtitle:{subtitleUri.AbsoluteUri}");
            SubtitleAvailabilityChanged?.Invoke(true);
        }
        public void SetSubtitleEnabled(bool enabled) { }
        public bool TryCopyLatestFrame(IntPtr destination, int destinationStride, int expectedWidth, int expectedHeight) => false;
        public void Dispose() => DisposeCount++;

        // Suppress unused-event warnings for interface events not triggered in these unit tests.
        internal void TouchUnusedEvents()
        {
            Ended?.Invoke();
            Buffering?.Invoke(100f);
            DurationChanged?.Invoke(0);
            ErrorOccurred?.Invoke(string.Empty);
            VideoFrameReady?.Invoke(0, 0);
        }
    }

    private sealed class MockEngineFactory : IMediaEngineFactory
    {
        public List<MockPlaybackEngine> CreatedEngines { get; } = [];
        public Func<Uri, bool, CancellationToken, Task<string?>>? LoadHandler { get; set; }

        public IMediaPlaybackEngine CreateAudioEngine(MediaOptions options)
        {
            var e = new MockPlaybackEngine { LoadHandler = LoadHandler };
            CreatedEngines.Add(e);
            return e;
        }

        public IMediaPlaybackEngine CreateVideoEngine(MediaOptions options)
        {
            var e = new MockPlaybackEngine { LoadHandler = LoadHandler };
            CreatedEngines.Add(e);
            return e;
        }
    }

    [Fact]
    public void P1_02_SwitchingLibrary_InvalidatesReusedControlsAndAppliesNewMediaOptions()
    {
        var libAllow = IntelligentUILibrary.Create().UseMedia(new MediaOptions { AllowHttp = true });
        var libBlock = IntelligentUILibrary.Create().UseMedia(new MediaOptions { AllowHttp = false });

        using var engine = new OpenUIEngine(libAllow.Schema);
        var result = engine.Update("""root = Video("https://example.com/clip.mp4")""", isStreaming: false);
        Assert.NotNull(result.Root);

        var ctxAllow = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? libAllow.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: libAllow);

        var first = Assert.IsType<VideoPlayerControl>(ctxAllow.ReconcileChild(result.Root, existing: null));
        Assert.True(first.Options?.AllowHttp);

        var ctxBlock = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? libBlock.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: libBlock);

        var second = Assert.IsType<VideoPlayerControl>(ctxBlock.ReconcileChild(result.Root, existing: first));
        Assert.NotSame(first, second);
        Assert.False(second.Options?.AllowHttp);
    }

    [Fact]
    public void P2_01_VideoPlayer_MutedRemainsTrueAfterSyncVolumeDuringInit()
    {
        var factory = new MockEngineFactory();
        var opts = new MediaOptions { AllowHttp = true, EngineFactory = factory };
        var ctrl = new VideoPlayerControl { Options = opts, Muted = true, Volume = 80 };

        // Simulate engine already created and volume synced (as in LoadSourceAsync)
        var engine = new MockPlaybackEngine();
        typeof(VideoPlayerControl)
            .GetField("_engine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(ctrl, engine);

        var syncVolume = typeof(VideoPlayerControl)
            .GetMethod("SyncVolume", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var syncMute = typeof(VideoPlayerControl)
            .GetMethod("SyncMute", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;

        syncMute.Invoke(ctrl, [true]);
        syncVolume.Invoke(ctrl, [80, false]);

        Assert.True(engine.Muted);
        Assert.Equal(80, engine.Volume);

        // Explicit user volume adjustment unmutes
        syncVolume.Invoke(ctrl, [60, true]);
        Assert.False(engine.Muted);
        Assert.Equal(60, engine.Volume);
    }

    [Fact]
    public void P2_02_ClearingSource_StopsActiveEngineForAudioAndVideo()
    {
        var audio = new AudioPlayerControl { Options = new MediaOptions { AllowHttp = true } };
        var audioEngine = new MockPlaybackEngine();
        audioEngine.Play();
        typeof(AudioPlayerControl)
            .GetField("_engine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(audio, audioEngine);

        audio.Source = "https://example.com/a.mp3";
        audio.Source = "";
        Assert.False(audioEngine.IsPlaying);
        Assert.True(audioEngine.StopCount >= 1);

        var video = new VideoPlayerControl { Options = new MediaOptions { AllowHttp = true } };
        var videoEngine = new MockPlaybackEngine();
        videoEngine.Play();
        typeof(VideoPlayerControl)
            .GetField("_engine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(video, videoEngine);

        video.Source = "https://example.com/v.mp4";
        video.Source = "";
        Assert.False(videoEngine.IsPlaying);
        Assert.True(videoEngine.StopCount >= 1);
    }

    [Fact]
    public void P2_03_PatchingSourceAndAutoPlay_UpdatesAutoPlayBeforeSource()
    {
        var lib = IntelligentUILibrary.Create().UseMedia(new MediaOptions { AllowHttp = true });
        using var engine = new OpenUIEngine(lib.Schema);

        var r1 = engine.Update("""
            $src = "https://example.com/1.mp4"
            $auto = false
            root = Video($src, "T", $auto)
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? lib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: lib);

        var ctrl = Assert.IsType<VideoPlayerControl>(ctx.ReconcileChild(r1.Root, existing: null));
        Assert.False(ctrl.AutoPlay);

        bool? autoPlayWhenSourceChanged = null;
        ctrl.PropertyChanged += (_, e) =>
        {
            if (e.Property == VideoPlayerControl.SourceProperty)
                autoPlayWhenSourceChanged = ctrl.AutoPlay;
        };

        var r2 = engine.Update("""
            $src = "https://example.com/2.mp4"
            $auto = true
            root = Video($src, "T", $auto)
            """, isStreaming: false);

        var patched = ctx.ReconcileChild(r2.Root, existing: ctrl);
        Assert.Same(ctrl, patched);
        Assert.True(autoPlayWhenSourceChanged);
    }

    [Fact]
    public void P2_ClearingSource_IgnoresQueuedStaleEngineEvents()
    {
        var factory = new MockEngineFactory();
        var opts = new MediaOptions { AllowHttp = true, EngineFactory = factory };

        // AudioPlayerControl: queue Playing on UI thread, then clear Source before Dispatcher flushes
        var audio = new AudioPlayerControl { Options = opts, Source = "https://example.com/a.mp3" };
        var ensureAudio = typeof(AudioPlayerControl)
            .GetMethod("EnsureEngine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var audioEngine = Assert.IsType<MockPlaybackEngine>(ensureAudio.Invoke(audio, [factory, opts]));

        var playingEventsAfterClear = new List<bool>();
        audioEngine.Play(); // posts Playing -> SetPlayingState(true) to UIThread
        audio.PlayingChanged += isPlaying => playingEventsAfterClear.Add(isPlaying);
        audio.Source = "";  // StopActivePlayback() detaches _engine and stops it
        Dispatcher.UIThread.RunJobs();

        Assert.DoesNotContain(true, playingEventsAfterClear);
        var audioIsPlaying = (bool)typeof(AudioPlayerControl)
            .GetField("_isPlaying", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(audio)!;
        Assert.False(audioIsPlaying);

        // VideoPlayerControl: queue Playing on UI thread, then clear Source before Dispatcher flushes
        var video = new VideoPlayerControl { Options = opts, Source = "https://example.com/v.mp4" };
        var ensureVideo = typeof(VideoPlayerControl)
            .GetMethod("EnsureEngine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var videoEngine = Assert.IsType<MockPlaybackEngine>(ensureVideo.Invoke(video, [factory, opts]));

        videoEngine.Play(); // posts Playing -> _isPlaying = true to UIThread
        video.Source = "";  // StopActivePlayback() detaches _engine and stops it
        Dispatcher.UIThread.RunJobs();

        var videoIsPlaying = (bool)typeof(VideoPlayerControl)
            .GetField("_isPlaying", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(video)!;
        Assert.False(videoIsPlaying);
    }

    [Fact]
    public void P3_PatchingVideoSourceAndSubtitle_DoesNotAttachNewSubtitleToOldMedia()
    {
        var factory = new MockEngineFactory();
        var opts = new MediaOptions { AllowHttp = true, EngineFactory = factory };
        var lib = IntelligentUILibrary.Create().UseMedia(opts);
        using var engine = new OpenUIEngine(lib.Schema);

        var r1 = engine.Update("""
            $src = "https://example.com/a.mp4"
            $sub = "https://example.com/a.srt"
            root = Video($src, "T", false, false, false, true, 0, "", $sub)
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine, false, OpenUITheme.Light,
            (v, c) => v is OpenUINode n ? lib.Render(n, c) : null,
            (_, _) => Task.CompletedTask,
            libraryKey: lib);

        var ctrl = Assert.IsType<VideoPlayerControl>(ctx.ReconcileChild(r1.Root, existing: null));
        Assert.Equal("https://example.com/a.srt", ctrl.Subtitle);
        var ensureVideo = typeof(VideoPlayerControl)
            .GetMethod("EnsureEngine", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var mockEngine = Assert.IsType<MockPlaybackEngine>(ensureVideo.Invoke(ctrl, [factory, opts]));
        mockEngine.CallLog.Clear();

        // Patch BOTH src and subtitle together: new subtitle must NOT be attached to the old media before load
        var r2 = engine.Update("""
            $src = "https://example.com/b.mp4"
            $sub = "https://example.com/b.srt"
            root = Video($src, "T", false, false, false, true, 0, "", $sub)
            """, isStreaming: false);

        var patched = ctx.ReconcileChild(r2.Root, existing: ctrl);
        Assert.Same(ctrl, patched);
        Assert.Equal("https://example.com/b.srt", ctrl.Subtitle);
        Assert.Empty(mockEngine.CallLog);

        // Patch ONLY subtitle (same src): must attach immediately once
        var r3 = engine.Update("""
            $src = "https://example.com/b.mp4"
            $sub = "https://example.com/c.srt"
            root = Video($src, "T", false, false, false, true, 0, "", $sub)
            """, isStreaming: false);

        patched = ctx.ReconcileChild(r3.Root, existing: ctrl);
        Assert.Same(ctrl, patched);
        Assert.Single(mockEngine.CallLog);
        Assert.Equal("AddSubtitle:https://example.com/c.srt", mockEngine.CallLog[0]);
    }

    private static void AttachFakeVisualRoot(global::Avalonia.Controls.Control control)
    {
        var psType = typeof(global::Avalonia.Controls.Control).Assembly.GetType("Avalonia.Controls.PresentationSource")!;
        var ps = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(psType);
        psType.GetField("<RootVisual>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(ps, control);
        psType.GetField("<RenderScaling>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(ps, 1.0);
        typeof(Visual).GetField("<PresentationSource>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(control, ps);
    }

    private static void PumpUntil(Func<bool> condition, int maxIterations = 30)
    {
        for (var i = 0; i < maxIterations && !condition(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            if (!condition())
                Thread.Sleep(5);
        }
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public void P2_RapidSwitchBackToLoadedSource_CancelsQueuedLoadForAudioAndVideo()
    {
        // AudioPlayerControl
        var audioFactory = new MockEngineFactory();
        var audioOpts = new MediaOptions { AllowHttp = true, EngineFactory = audioFactory };
        var audio = new AudioPlayerControl { Options = audioOpts };
        AttachFakeVisualRoot(audio);
        audio.Source = "https://example.com/b.mp3";
        PumpUntil(() => audioFactory.CreatedEngines.Count > 0 && audioFactory.CreatedEngines[0].LastLoadedUri is not null);
        Assert.Single(audioFactory.CreatedEngines);
        var audioEngine = audioFactory.CreatedEngines[0];
        Assert.Equal("https://example.com/b.mp3", audioEngine.LastLoadedUri?.AbsoluteUri);

        // Rapidly switch b -> d -> b before UI queue processes d
        audio.Source = "https://example.com/d.mp3";
        audio.Source = "https://example.com/b.mp3";
        for (var i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Assert.Equal("https://example.com/b.mp3", audioEngine.LastLoadedUri?.AbsoluteUri);
        Assert.DoesNotContain("Load:https://example.com/d.mp3", audioEngine.CallLog);

        // VideoPlayerControl
        var videoFactory = new MockEngineFactory();
        var videoOpts = new MediaOptions { AllowHttp = true, EngineFactory = videoFactory };
        var video = new VideoPlayerControl { Options = videoOpts };
        AttachFakeVisualRoot(video);
        video.Source = "https://example.com/b.mp4";
        PumpUntil(() => videoFactory.CreatedEngines.Count > 0 && videoFactory.CreatedEngines[0].LastLoadedUri is not null);
        Assert.Single(videoFactory.CreatedEngines);
        var videoEngine = videoFactory.CreatedEngines[0];
        Assert.Equal("https://example.com/b.mp4", videoEngine.LastLoadedUri?.AbsoluteUri);

        // Rapidly switch b -> d -> b before UI queue processes d
        video.Source = "https://example.com/d.mp4";
        video.Source = "https://example.com/b.mp4";
        for (var i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Assert.Equal("https://example.com/b.mp4", videoEngine.LastLoadedUri?.AbsoluteUri);
        Assert.DoesNotContain("Load:https://example.com/d.mp4", videoEngine.CallLog);
    }

    [Fact]
    public void P3_ChangingSubtitleDuringSlowVideoLoad_AttachesSubtitleOnlyOnceAfterLoad()
    {
        var loadGate = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var factory = new MockEngineFactory { LoadHandler = (_, _, _) => loadGate.Task };
        var opts = new MediaOptions { AllowHttp = true, EngineFactory = factory };
        var video = new VideoPlayerControl { Options = opts };
        AttachFakeVisualRoot(video);
        video.Source = "https://example.com/slow.mp4";
        PumpUntil(() => factory.CreatedEngines.Count > 0 && factory.CreatedEngines[0].CallLog.Count > 0);

        Assert.Single(factory.CreatedEngines);
        var mockEngine = factory.CreatedEngines[0];
        Assert.Equal(["Load:https://example.com/slow.mp4"], mockEngine.CallLog);

        // Change subtitle while LoadAsync is still in flight — must NOT attach prematurely
        video.Subtitle = "https://example.com/slow.srt";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["Load:https://example.com/slow.mp4"], mockEngine.CallLog);

        // Finish LoadAsync — subtitle must now attach exactly once
        loadGate.SetResult(null);
        for (var i = 0; i < 20 && mockEngine.CallLog.Count < 2; i++)
        {
            Thread.Sleep(10);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(
            ["Load:https://example.com/slow.mp4", "AddSubtitle:https://example.com/slow.srt"],
            mockEngine.CallLog);
    }
}
