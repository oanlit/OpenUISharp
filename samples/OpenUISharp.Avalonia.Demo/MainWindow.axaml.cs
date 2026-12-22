using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Styling;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.LibVLC;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Shader;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Avalonia.WebView;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Demo;

public sealed partial class MainWindow : Window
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

    private readonly LibraryOption[] _libraries;
    private bool _suppressPresetSync;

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

    private static PresetItem[] LoadEmbeddedPresets(string resourceSuffix)
    {
        var fullName = $"OpenUISharp.Avalonia.Demo.{resourceSuffix}";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(fullName)
            ?? throw new InvalidOperationException($"Missing embedded resource: {fullName}");
        return JsonSerializer.Deserialize<PresetItem[]>(stream) ?? [];
    }

    private CancellationTokenSource? _streamCts;
    private string? _streamFullText;
    private bool _suppressEditorSync;
    private bool _isMobilePreview;

    public MainWindow()
    {
        InitializeComponent();

        var intelligentPresets = LoadEmbeddedPresets("shared-presets.json")
            .Concat(LoadEmbeddedPresets("demo-presets.json"))
            .ToArray();

        _libraries =
        [
            new("Intelligent UI (57)", "IntelligentUILibrary + WebView + Media + Shader", IntelligentUILibrary.Create().UseWebView().UseLibVlcMedia(new MediaOptions { AllowLocalFiles = true }).UseShader(), intelligentPresets),
            new("Dashboard (45)", "DashboardLibrary (45)", DashboardLibrary.Create(), LoadEmbeddedPresets("dashboard-presets.json"))
        ];

        PreviewView.OnAction += OnOpenUIActionTriggered;
        PreviewView.Evaluated += (_, _) => UpdateStateInspector();
        PreviewView.Engine.State.StateChanged += (_, _) => UpdateStateInspector();

        StreamSpeedCombo.ItemsSource = SpeedPresets;
        StreamSpeedCombo.SelectedIndex = 0; // Default to Slow so the streaming render process is clearly visible

        LibraryCombo.ItemsSource = _libraries;
        LibraryCombo.SelectedIndex = 0;

        ApplyShellTheme();
        ActualThemeVariantChanged += (_, _) => ApplyShellTheme();
    }

    private void ApplyShellTheme()
    {
        var t = OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        Background = OpenUITheme.Brush(t.Background);
        TopBarBorder.Background = OpenUITheme.Brush(t.Surface);
        TopBarBorder.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        PreviewSurface.Background = OpenUITheme.Brush(t.Background);
        PreviewSurface.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        SourceEditor.Background = OpenUITheme.Brush(t.Surface);
        SourceEditor.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        StateInspector.Background = OpenUITheme.Brush(t.Surface);
        StateInspector.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        EventLog.Background = OpenUITheme.Brush(t.Surface);
        EventLog.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        StreamBtn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
        StreamBtn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);
        UpdateViewportButtonChrome(t);
    }

    private void UpdateViewportButtonChrome(OpenUITheme t)
    {
        ViewportToggleBtn.Content = _isMobilePreview ? "Desktop View" : "Mobile View";
        if (_isMobilePreview)
        {
            ViewportToggleBtn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
            ViewportToggleBtn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);
        }
        else
        {
            ViewportToggleBtn.ClearValue(BackgroundProperty);
            ViewportToggleBtn.ClearValue(ForegroundProperty);
        }
    }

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
        UpdateStateInspector();
    }

    private void OnSourceChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressEditorSync || _streamCts is not null) return;
        PreviewView.IsStreaming = false;
        PreviewView.Response = SourceEditor.Text;
    }

    private async void OnSimulateStreamClick(object? sender, RoutedEventArgs e)
    {
        if (_streamCts is not null)
        {
            StopStream();
            return;
        }

        var fullText = SourceEditor.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullText)) return;

        var speed = StreamSpeedCombo.SelectedItem as StreamSpeedPreset ?? SpeedPresets[0];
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
                StreamBtn.Content = "▶ Stream Input";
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
        StreamBtn.Content = "▶ Stream Input";
    }

    protected override void OnClosed(EventArgs e)
    {
        StopStream(restoreFullSource: false);
        PreviewView.Dispose();
        base.OnClosed(e);
    }

    private void OnToggleViewportClick(object? sender, RoutedEventArgs e)
    {
        _isMobilePreview = !_isMobilePreview;
        PreviewSurface.Width = _isMobilePreview ? 412 : double.NaN;
        PreviewSurface.HorizontalAlignment = _isMobilePreview ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
        PreviewView.Margin = _isMobilePreview ? new Thickness(12, 14, 12, 14) : new Thickness(18, 18, 22, 18);
        UpdateViewportButtonChrome(OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark));
        StatusText.Text = _isMobilePreview ? "Preview: Mobile (412px)" : "Preview: Desktop (Full Width)";
    }

    private void OnToggleThemeClick(object? sender, RoutedEventArgs e)
    {
        if (Application.Current is null) return;
        Application.Current.RequestedThemeVariant =
            ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
    }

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
