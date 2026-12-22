using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.LibVLC;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Shader;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Android;

/// <summary>
/// Phone layout of the OpenUISharp playground: library/preset pickers on top, a Preview / Source / Inspector
/// tab bar at the bottom, and a streaming simulator that replays the source chunk by chunk.
/// </summary>
public sealed partial class MainView : UserControl
{
    private sealed record PresetItem(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("code")] string Code)
    {
        public override string ToString() => Name;
    }

    private sealed record LibraryOption(string Name, string ShortLabel, AvaloniaOpenUILibrary Library, PresetItem[] Presets)
    {
        public override string ToString() => Name;
    }

    private sealed record StreamSpeedPreset(string Label, int ChunkChars, int DelayMs)
    {
        public override string ToString() => Label;
    }

    private static readonly StreamSpeedPreset[] SpeedPresets =
    [
        new("Slow", 3, 75),
        new("Medium", 7, 55),
        new("Fast", 16, 32)
    ];

    private readonly LibraryOption[] _libraries;
    private bool _suppressPresetSync;
    private bool _suppressEditorSync;
    private CancellationTokenSource? _streamCts;
    private string? _streamFullText;
    private int _activeTab;
    private TopLevel? _topLevel;

    private static PresetItem[] LoadEmbeddedPresets(string resourceSuffix)
    {
        var fullName = $"OpenUISharp.Avalonia.Android.{resourceSuffix}";
        using var stream = typeof(MainView).Assembly.GetManifestResourceStream(fullName)
            ?? throw new InvalidOperationException($"Missing embedded resource: {fullName}");
        return JsonSerializer.Deserialize<PresetItem[]>(stream) ?? [];
    }

    public MainView()
    {
        InitializeComponent();

        var intelligentPresets = LoadEmbeddedPresets("shared-presets.json")
            .Concat(LoadEmbeddedPresets("demo-presets.json"))
            .ToArray();

        _libraries =
        [
            new("Intelligent UI (57)", "IntelligentUILibrary + Media + Shader", IntelligentUILibrary.Create().UseLibVlcMedia(new MediaOptions { AllowHttp = true, AllowLocalFiles = false }).UseShader(), intelligentPresets),
            new("Dashboard (45)", "DashboardLibrary (45)", DashboardLibrary.Create(), LoadEmbeddedPresets("dashboard-presets.json"))
        ];

        PreviewView.OnAction += OnOpenUIActionTriggered;
        PreviewView.Evaluated += (_, _) => UpdateStateInspector();
        PreviewView.Engine.State.StateChanged += (_, _) => UpdateStateInspector();

        StreamSpeedCombo.ItemsSource = SpeedPresets;
        StreamSpeedCombo.SelectedIndex = 1;

        LibraryCombo.ItemsSource = _libraries;
        LibraryCombo.SelectedIndex = 0;

        ApplyShellTheme();
        ActualThemeVariantChanged += (_, _) => ApplyShellTheme();
        SetTab(0);
    }

    // ── Safe area (status bar / navigation bar / display cutouts on Android) ──

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel?.InsetsManager is { } insets)
        {
            insets.DisplayEdgeToEdgePreference = false;
            insets.SafeAreaChanged += OnSafeAreaChanged;
            var t = OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);
            insets.SystemBarColor = t.Surface;
            SyncSafeArea(insets.SafeAreaPadding);
        }
        SizeChanged += OnViewSizeChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopStream(restoreFullSource: false);
        SizeChanged -= OnViewSizeChanged;
        if (_topLevel?.InsetsManager is { } insets)
            insets.SafeAreaChanged -= OnSafeAreaChanged;
        _topLevel = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnViewSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (_topLevel?.InsetsManager is { } insets)
            SyncSafeArea(insets.SafeAreaPadding);
    }

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) =>
        SyncSafeArea(e.SafeAreaPadding);

    private void SyncSafeArea(Thickness rawPadding)
    {
        if (_topLevel?.InsetsManager is not { } insets || !insets.DisplaysEdgeToEdge)
        {
            RootGrid.Margin = default;
            return;
        }

        if (Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        // Avalonia Android can fire SafeAreaChanged before RenderScaling/Bounds are initialized (scale == 1),
        // reporting physical pixels (e.g. 133px) as DIPs; normalize by RenderScaling if still unscaled.
        var scale = _topLevel.RenderScaling;
        if (scale > 1.5 && (rawPadding.Top > 80 || rawPadding.Bottom > 80))
        {
            rawPadding = new Thickness(
                rawPadding.Left / scale,
                rawPadding.Top / scale,
                rawPadding.Right / scale,
                rawPadding.Bottom / scale);
        }

        RootGrid.Margin = rawPadding;
    }

    // ── Theming ──

    private void ApplyShellTheme()
    {
        var t = OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        if (_topLevel?.InsetsManager is { } insets)
            insets.SystemBarColor = t.Surface;
        Background = OpenUITheme.Brush(t.Background);
        HeaderBorder.Background = OpenUITheme.Brush(t.Surface);
        HeaderBorder.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        TabBar.Background = OpenUITheme.Brush(t.Surface);
        TabBar.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        PreviewSurface.Background = OpenUITheme.Brush(t.Background);
        PreviewSurface.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        foreach (var box in new[] { SourceEditor, StateInspector, EventLog })
        {
            box.Background = OpenUITheme.Brush(t.Surface);
            box.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        }
        StreamBtn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
        StreamBtn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);
        UpdateTabButtons();
    }

    private void OnToggleThemeClick(object? sender, RoutedEventArgs e)
    {
        if (global::Avalonia.Application.Current is null) return;
        global::Avalonia.Application.Current.RequestedThemeVariant =
            ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
    }

    // ── Tabs ──

    private void OnTabClick(object? sender, RoutedEventArgs e)
    {
        if (sender is global::Avalonia.Controls.Button { Tag: string tag } && int.TryParse(tag, out var index))
            SetTab(index);
    }

    private void SetTab(int index)
    {
        _activeTab = index;
        PreviewSurface.IsVisible = index == 0;
        SourcePanel.IsVisible = index == 1;
        InspectorPanel.IsVisible = index == 2;
        StreamBar.IsVisible = index != 2;
        UpdateTabButtons();
    }

    private void UpdateTabButtons()
    {
        var t = OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        var buttons = new[] { PreviewTabBtn, SourceTabBtn, InspectorTabBtn };
        for (var i = 0; i < buttons.Length; i++)
        {
            var active = i == _activeTab;
            buttons[i].Background = OpenUITheme.Brush(active ? t.PrimaryActionBg : Colors.Transparent);
            buttons[i].Foreground = OpenUITheme.Brush(active ? t.PrimaryActionFg : t.TextSecondary);
            buttons[i].FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal;
        }
    }

    // ── Library / preset selection ──

    private void OnLibraryChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (LibraryCombo.SelectedItem is not LibraryOption libOpt) return;
        _suppressPresetSync = true;
        PresetCombo.ItemsSource = libOpt.Presets;
        PresetCombo.SelectedIndex = libOpt.Presets.Length > 0 ? 0 : -1;
        _suppressPresetSync = false;
        LoadActivePreset();
    }

    private void OnPresetChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressPresetSync) return;
        LoadActivePreset();
    }

    private void LoadActivePreset()
    {
        if (LibraryCombo.SelectedItem is not LibraryOption libOpt) return;
        if (PresetCombo.SelectedItem is not PresetItem preset) return;
        StopStream(restoreFullSource: false);
        PreviewView.Library = libOpt.Library;
        PreviewView.Engine.State.Clear();
        _suppressEditorSync = true;
        SourceEditor.Text = preset.Code;
        _suppressEditorSync = false;
        PreviewView.IsStreaming = false;
        PreviewView.Response = preset.Code;
        StatusText.Text = $"{libOpt.ShortLabel} · {preset.Name}";
        StreamProgressText.Text = string.Empty;
        UpdateStateInspector();
    }

    private void OnSourceChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressEditorSync || _streamCts is not null) return;
        PreviewView.IsStreaming = false;
        PreviewView.Response = SourceEditor.Text;
    }

    // ── Streaming simulation ──

    private async void OnSimulateStreamClick(object? sender, RoutedEventArgs e)
    {
        if (_streamCts is not null)
        {
            StopStream();
            return;
        }

        var fullText = SourceEditor.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullText)) return;

        var speed = StreamSpeedCombo.SelectedItem as StreamSpeedPreset ?? SpeedPresets[1];
        var myCts = new CancellationTokenSource();
        _streamFullText = fullText;
        _streamCts = myCts;
        var ct = myCts.Token;

        StreamBtn.Content = "■ Stop";
        SourceEditor.IsReadOnly = true;
        StatusText.Text = $"Streaming ({speed.Label})...";
        StreamProgressText.Text = "0%";

        PreviewView.Engine.State.Clear();
        PreviewView.IsStreaming = true;
        PreviewView.Response = string.Empty;

        _suppressEditorSync = true;
        SourceEditor.Text = string.Empty;
        _suppressEditorSync = false;

        try
        {
            for (var pos = speed.ChunkChars; pos < fullText.Length; pos += speed.ChunkChars)
            {
                ct.ThrowIfCancellationRequested();
                var partial = fullText[..pos];

                _suppressEditorSync = true;
                SourceEditor.Text = partial;
                SourceEditor.CaretIndex = partial.Length;
                _suppressEditorSync = false;

                PreviewView.Response = partial;
                var pct = (int)Math.Round(pos * 100.0 / fullText.Length);
                StreamProgressText.Text = $"{pct}% ({pos}/{fullText.Length})";

                await Task.Delay(speed.DelayMs, ct);
            }

            ct.ThrowIfCancellationRequested();
            _suppressEditorSync = true;
            SourceEditor.Text = fullText;
            SourceEditor.CaretIndex = fullText.Length;
            _suppressEditorSync = false;

            PreviewView.Response = fullText;
            PreviewView.IsStreaming = false;
            StreamProgressText.Text = "100%";
            StatusText.Text = "Stream finished.";
        }
        catch (OperationCanceledException)
        {
            if (ReferenceEquals(_streamCts, myCts))
            {
                RestoreFullSourceAfterStop();
                StatusText.Text = "Stream stopped.";
            }
        }
        finally
        {
            myCts.Dispose();
            if (ReferenceEquals(_streamCts, myCts))
            {
                SourceEditor.IsReadOnly = false;
                _streamCts = null;
                _streamFullText = null;
                StreamBtn.Content = "▶ Stream";
            }
        }
    }

    private void RestoreFullSourceAfterStop()
    {
        var full = _streamFullText;
        _streamFullText = null;
        if (full is null) return;
        _suppressEditorSync = true;
        SourceEditor.Text = full;
        _suppressEditorSync = false;
        PreviewView.IsStreaming = false;
        PreviewView.Response = full;
        StreamProgressText.Text = string.Empty;
    }

    private void StopStream(bool restoreFullSource = true)
    {
        var cts = _streamCts;
        _streamCts = null;
        cts?.Cancel();
        if (restoreFullSource)
            RestoreFullSourceAfterStop();
        else
        {
            _streamFullText = null;
            StreamProgressText.Text = string.Empty;
        }
        SourceEditor.IsReadOnly = false;
        StreamBtn.Content = "▶ Stream";
    }

    // ── Host integration ──

    private void OnOpenUIActionTriggered(object? sender, OpenUIActionEvent evt)
    {
        var payload = new JsonObject
        {
            ["type"] = evt.Type,
            ["message"] = evt.HumanFriendlyMessage,
            ["formName"] = evt.FormName
        };

        if (evt.Params.Count > 0)
        {
            var p = new JsonObject();
            foreach (var (k, v) in evt.Params) p[k] = v.ToJsonNode();
            payload["params"] = p;
        }

        if (evt.FormState is { Count: > 0 })
        {
            var f = new JsonObject();
            foreach (var (k, v) in evt.FormState) f[k] = v.ToJsonNode();
            payload["formState"] = f;
        }

        var line = $"[{DateTime.Now:HH:mm:ss}] {payload.ToJsonString(new JsonSerializerOptions { WriteIndented = true })}";
        EventLog.Text = string.IsNullOrEmpty(EventLog.Text)
            ? line
            : $"{line}\n\n{EventLog.Text}";
        StatusText.Text = $"Action `{evt.Type}` triggered.";
    }

    private void UpdateStateInspector()
    {
        StateInspector.Text = PreviewView.Engine.State.ToJson();
    }
}
