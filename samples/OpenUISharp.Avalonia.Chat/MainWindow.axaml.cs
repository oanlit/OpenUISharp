using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Chat.Services;
using OpenUISharp.Avalonia.Controls;
using OpenUISharp.Avalonia.Media;
using OpenUISharp.Avalonia.Media.LibVLC;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Shader;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Chat;

public sealed partial class MainWindow : Window
{
    private sealed record StarterPrompt(string Label, string Prompt);

    private static readonly bool EnableShaders = Environment.GetEnvironmentVariable("OPENUISHARP_CHAT_SHADERS") == "1";
    private static readonly StarterPrompt[] Starters =
    [
        new("Weather in Tokyo", "What's the weather like in Tokyo right now? Show an interactive forecast chart."),
        new("AAPL stock price", "What's the current Apple stock price? Show metrics and a trend chart."),
        new("Interactive SVG + Slider", "Build an interactive solar-panel angle or water-tank simulator using Svg and Slider."),
        .. EnableShaders ? new[] { new StarterPrompt("GPU SkSL Shader", "Build an interactive GPU wave using ShaderView with sliders for speed and intensity.") } : Array.Empty<StarterPrompt>(),
        new("Flashcard & Quiz", "Create a C# async/await study card with a Flashcard, a RadioGroup quiz, and Celebration when correct.")
    ];

    private readonly LocalChatStore _store = new();
    private readonly OpenAICompatibleAgentClient _client = new();
    private readonly AvaloniaOpenUILibrary _library = CreateLibrary();

    private static AvaloniaOpenUILibrary CreateLibrary()
    {
        var library = IntelligentUILibrary.Create()
            .UseLibVlcMedia(new MediaOptions { AllowHttp = true, AllowLocalFiles = false });
        return EnableShaders ? library.UseShader(ShaderOptions.Restricted) : library;
    }

    private readonly string _systemPrompt;
    private readonly List<ChatThreadRecord> _threads;

    private LlmConnectionSettings _settings;
    private ChatThreadRecord _activeThread;
    private CancellationTokenSource? _activeTurnCts;

    public MainWindow()
    {
        InitializeComponent();

        _systemPrompt = BuildChatSystemPrompt(_library);
        _settings = _store.LoadSettings();
        _threads = _store.LoadThreads();

        if (_threads.Count == 0)
        {
            _activeThread = new ChatThreadRecord();
            _threads.Add(_activeThread);
        }
        else
        {
            _activeThread = _threads[0];
        }

        SyncSettingsInputs();
        BuildStarterPills();
        ApplyShellTheme();
        RenderThreadList();
        RenderActiveThread();

        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            SettingsToggle.IsChecked = true;
            SettingsPanel.IsVisible = true;
            StatusBanner.Text = "Configure your DeepSeek / OpenAI API key to start chatting.";
        }

        ActualThemeVariantChanged += (_, _) =>
        {
            ApplyShellTheme();
            RenderThreadList();
            if (_activeTurnCts is null)
                RenderActiveThread();
        };
        Closed += (_, _) =>
        {
            _activeTurnCts?.Cancel();
            _client.Dispose();
        };
    }

    private static string BuildChatSystemPrompt(AvaloniaOpenUILibrary library)
    {
        return library.Prompt(new OpenUILibraryPromptOptions(
            InlineMode: false,
            AdditionalRules:
            [
                "Output ONLY valid OpenUI Lang statements starting with `root = Col([...])`. Do not wrap in prose outside the OpenUI Lang program.",
                "Always use the provided tools (`get_weather`, `get_stock_price`, `search_web`) when asked about live weather, stock prices, or web lookups, then present the results using Card, Title, Caption, Badge, Chart (bar/line/area/pie/donut/scatter), or Table.",
                "For any Form, wire the submit Button to `@ToAssistant(\"Submit ...\")` so the user's submitted entries come back to you in the next turn.",
                "Use `$variables` + `Slider` / `SegmentedControl` / `Checkbox` / `RadioGroup` / `Select` / `Svg` / `Flashcard` / `Timer` / `Celebration` whenever interactive controls improve the answer.",
                EnableShaders
                    ? "For GPU visuals use one ShaderView(code, uniforms, height, playing). Use SkSL with uniform float2 iResolution, uniform float iTime and a single half4 main(float2 p) block. Limit code to 4096 characters and 48 semicolons. No loops, helper functions, directives or child shaders."
                    : "Use Svg for custom visuals.",
                "For audio/video playback or frequency visualizations, use `Audio`, `Video`, `Waveform`, or `Spectrum`.",
                "Use only components listed in Available Components with exact positional argument order."
            ],
            Examples:
            [
                """
                root = Col([header, metrics, chart], 12)
                header = Col([Title("Tokyo Weather", "xl"), Caption("Partly Cloudy · Live tool data")], 4)
                metrics = Grid([mTemp, mHum, mWind], 3)
                mTemp = Card([Caption("Temperature"), Title("22°C", "2xl"), Caption("72°F")])
                mHum = Card([Caption("Humidity"), Title("58%", "2xl"), Caption("Comfortable")])
                mWind = Card([Caption("Wind"), Title("12 km/h", "2xl"), Caption("Light breeze")])
                forecast = [
                  { day: "Today", high: 22, low: 16 },
                  { day: "Tomorrow", high: 24, low: 18 },
                  { day: "Day 3", high: 23, low: 19 }
                ]
                chart = Chart("line", forecast, "day", ["high", "low"], "number", false, 220)
                """,
                """
                root = Col([header, card], 12)
                $name = ""
                $email = ""
                $topic = "General"
                header = Col([Title("Contact Us", "xl"), Caption("Fill out the form below to send a message.")], 4)
                card = Card([contactForm])
                contactForm = Form([
                  Input($name, "Name", "text", "Your name", { required: true }),
                  Input($email, "Email", "text", "you@company.com", { required: true, email: true }),
                  SegmentedControl($topic, ["General", "Support", "Sales"]),
                  Button("Send Message", @ToAssistant("Submit contact form", { name: $name, email: $email, topic: $topic }), "solid", "primary")
                ])
                """
            ]));
    }

    private void SyncSettingsInputs()
    {
        BaseUrlBox.Text = _settings.BaseUrl;
        ModelBox.Text = _settings.Model;
        ApiKeyBox.Text = _settings.ApiKey;
        ModelBadge.Text = $"{_settings.Model} · {(string.IsNullOrWhiteSpace(_settings.ApiKey) ? "No API Key" : "Key configured")}";
    }

    private void BuildStarterPills()
    {
        StarterPanel.Children.Clear();
        foreach (var starter in Starters)
        {
            var btn = new Button
            {
                Content = starter.Label,
                Padding = new Thickness(12, 6),
                Margin = new Thickness(4),
                CornerRadius = new CornerRadius(999),
                FontSize = 12.5
            };
            var prompt = starter.Prompt;
            btn.Click += (_, _) => _ = SendMessageAsync(prompt);
            StarterPanel.Children.Add(btn);
        }
    }

    private void RenderThreadList()
    {
        ThreadListPanel.Children.Clear();
        var t = OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);

        foreach (var thread in _threads)
        {
            var isActive = thread.Id == _activeThread.Id;
            var row = new DockPanel();

            if (_threads.Count > 1)
            {
                var delBtn = new Button
                {
                    Content = "×",
                    Padding = new Thickness(6, 2),
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 13,
                    Foreground = OpenUITheme.Brush(t.TextSecondary),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(delBtn, Dock.Right);
                var capturedId = thread.Id;
                delBtn.Click += (_, _) => DeleteThread(capturedId);
                row.Children.Add(delBtn);
            }

            var selectBtn = new Button
            {
                Content = new TextBlock
                {
                    Text = thread.Title,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    FontSize = 12.5,
                    FontWeight = isActive ? FontWeight.SemiBold : FontWeight.Normal,
                    Foreground = OpenUITheme.Brush(isActive ? t.TextPrimary : t.TextSecondary)
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 7),
                CornerRadius = new CornerRadius(8),
                Background = isActive
                    ? OpenUITheme.Brush(t.SurfaceSunkDeep)
                    : Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            var captured = thread;
            selectBtn.Click += (_, _) =>
            {
                if (_activeTurnCts is not null) return;
                _activeThread = captured;
                RenderThreadList();
                RenderActiveThread();
            };
            row.Children.Add(selectBtn);

            ThreadListPanel.Children.Add(row);
        }
    }

    private void DeleteThread(string threadId)
    {
        if (_activeTurnCts is not null) return;
        var idx = _threads.FindIndex(t => t.Id == threadId);
        if (idx < 0) return;
        _threads.RemoveAt(idx);
        if (_threads.Count == 0)
            _threads.Add(new ChatThreadRecord());
        if (_activeThread.Id == threadId)
            _activeThread = _threads[0];
        _store.SaveThreads(_threads);
        RenderThreadList();
        RenderActiveThread();
    }

    private void RenderActiveThread()
    {
        ThreadTitleText.Text = _activeThread.Title;
        var isEmpty = _activeThread.Messages.Count == 0;
        EmptyStatePanel.IsVisible = isEmpty;
        StarterPanel.IsVisible = isEmpty;

        MessagesPanel.Children.Clear();
        foreach (var msg in _activeThread.Messages)
        {
            if (msg.Role == "user")
                MessagesPanel.Children.Add(CreateUserBubble(msg.Content));
            else
                MessagesPanel.Children.Add(CreateAssistantMessageCard(msg, isStreaming: false).Root);
        }

        Dispatcher.UIThread.Post(() => MessagesScroll.ScrollToEnd(), DispatcherPriority.Background);
    }

    private void ApplyShellTheme()
    {
        var t = OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        Background = OpenUITheme.Brush(t.Background);
        SidebarBorder.Background = OpenUITheme.Brush(t.Surface);
        SidebarBorder.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        HeaderBorder.Background = OpenUITheme.Brush(t.Surface);
        HeaderBorder.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        SettingsPanel.Background = OpenUITheme.Brush(t.Background);
        SettingsPanel.BorderBrush = OpenUITheme.Brush(t.BorderDefault);
        ComposerBorder.Background = OpenUITheme.Brush(t.Surface);
        ComposerBorder.BorderBrush = OpenUITheme.Brush(t.BorderInteractive);
        ComposerBorder.BoxShadow = t.CardShadow;

        NewChatBtn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
        NewChatBtn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);
        NewChatBtn.BorderThickness = new Thickness(0);

        SendBtn.Background = OpenUITheme.Brush(t.PrimaryActionBg);
        SendBtn.Foreground = OpenUITheme.Brush(t.PrimaryActionFg);
        SendBtn.BorderThickness = new Thickness(0);
    }

    private Control CreateUserBubble(string text)
    {
        var t = OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);
        return new Border
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            MaxWidth = 560,
            CornerRadius = new CornerRadius(18, 18, 6, 18),
            Padding = new Thickness(15, 10),
            Background = OpenUITheme.Brush(t.ChatUserBubbleBg),
            Child = new TextBlock
            {
                Text = text,
                Foreground = OpenUITheme.Brush(t.ChatUserBubbleFg),
                FontSize = 13.5,
                TextWrapping = TextWrapping.Wrap
            }
        };
    }

    private sealed record AssistantViewHandle(
        StackPanel Root,
        StackPanel ToolTracePanel,
        OpenUIView OpenUIView,
        TextBlock FallbackText,
        TextBox RawCodeBox,
        Border ErrorBox,
        TextBlock ErrorText
    );

    private AssistantViewHandle CreateAssistantMessageCard(ChatMessageRecord msg, bool isStreaming)
    {
        var isDark = ActualThemeVariant == ThemeVariant.Dark;
        var root = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Stretch };

        var toolPanel = new StackPanel { Spacing = 4 };
        foreach (var trace in msg.ToolCalls)
            toolPanel.Children.Add(BuildToolPill(trace, isDark));
        root.Children.Add(toolPanel);

        var openUIView = new OpenUIView
        {
            Library = _library,
            IsStreaming = isStreaming,
            Response = msg.Content
        };
        openUIView.OnAction += (_, evt) => HandleOpenUIAction(evt);

        var fallbackText = new TextBlock
        {
            Text = msg.Content,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13.5,
            IsVisible = false
        };

        openUIView.Evaluated += (_, eval) =>
        {
            var showFallback = !openUIView.IsStreaming
                               && eval.Root is null
                               && !string.IsNullOrWhiteSpace(openUIView.Response);
            fallbackText.Text = openUIView.Response ?? string.Empty;
            fallbackText.IsVisible = showFallback;
        };

        root.Children.Add(openUIView);
        root.Children.Add(fallbackText);

        var rawCodeBox = new TextBox
        {
            Text = msg.Content,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas, Cascadia Mono, monospace"),
            FontSize = 11.5,
            MaxHeight = 220,
            IsVisible = ShowCodeToggle.IsChecked == true && !string.IsNullOrWhiteSpace(msg.Content)
        };
        root.Children.Add(rawCodeBox);

        var errText = new TextBlock
        {
            Text = msg.ErrorMessage ?? string.Empty,
            Foreground = new SolidColorBrush(Color.Parse("#EF4444")),
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap
        };
        var errBox = new Border
        {
            IsVisible = !string.IsNullOrWhiteSpace(msg.ErrorMessage),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.Parse("#EF4444")),
            Child = errText
        };
        root.Children.Add(errBox);

        return new AssistantViewHandle(root, toolPanel, openUIView, fallbackText, rawCodeBox, errBox, errText);
    }

    private static Control BuildToolPill(ToolCallTrace trace, bool isDark)
    {
        var t = OpenUITheme.Resolve(isDark);
        var status = trace.IsCompleted ? "done" : "running...";
        return new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(10, 4),
            Background = OpenUITheme.Brush(t.SurfaceSunk),
            BorderThickness = new Thickness(1),
            BorderBrush = OpenUITheme.Brush(t.BorderDefault),
            Child = new TextBlock
            {
                Text = $"Tool: {trace.ToolName}({trace.ArgumentsJson}) · {status}",
                FontSize = 11.5,
                Foreground = OpenUITheme.Brush(t.TextSecondary)
            }
        };
    }

    private async Task SendMessageAsync(string rawText)
    {
        var text = rawText.Trim();
        if (text.Length == 0 || _activeTurnCts is not null) return;

        if (_activeThread.Messages.Count == 0)
        {
            _activeThread.Title = text.Length > 34 ? text[..34] + "..." : text;
            ThreadTitleText.Text = _activeThread.Title;
            EmptyStatePanel.IsVisible = false;
            StarterPanel.IsVisible = false;
            RenderThreadList();
        }

        var userMsg = new ChatMessageRecord { Role = "user", Content = text };
        _activeThread.Messages.Add(userMsg);
        MessagesPanel.Children.Add(CreateUserBubble(text));

        var assistantMsg = new ChatMessageRecord { Role = "assistant", Content = string.Empty };
        _activeThread.Messages.Add(assistantMsg);
        var viewHandle = CreateAssistantMessageCard(assistantMsg, isStreaming: true);
        MessagesPanel.Children.Add(viewHandle.Root);

        _activeThread.UpdatedAt = DateTimeOffset.UtcNow;
        _store.SaveThreads(_threads);
        Dispatcher.UIThread.Post(() => MessagesScroll.ScrollToEnd(), DispatcherPriority.Background);

        _activeTurnCts = new CancellationTokenSource();
        SendBtn.Content = "Stop";
        StatusBanner.Text = "Streaming...";

        var historyForModel = _activeThread.Messages.Take(_activeThread.Messages.Count - 1).ToList();
        var buffer = new StringBuilder();
        var isDark = ActualThemeVariant == ThemeVariant.Dark;

        try
        {
            await _client.StreamTurnAsync(
                _settings,
                _systemPrompt,
                historyForModel,
                onTextDelta: delta =>
                {
                    buffer.Append(delta);
                    var snapshot = buffer.ToString();
                    assistantMsg.Content = snapshot;
                    Dispatcher.UIThread.Post(() =>
                    {
                        viewHandle.OpenUIView.Response = snapshot;
                        viewHandle.RawCodeBox.Text = snapshot;
                        if (ShowCodeToggle.IsChecked == true)
                            viewHandle.RawCodeBox.IsVisible = true;
                        MessagesScroll.ScrollToEnd();
                    });
                },
                onToolStarted: trace =>
                {
                    assistantMsg.ToolCalls.Add(trace);
                    Dispatcher.UIThread.Post(() =>
                    {
                        StatusBanner.Text = $"Calling {trace.ToolName}...";
                        viewHandle.ToolTracePanel.Children.Add(BuildToolPill(trace, isDark));
                        MessagesScroll.ScrollToEnd();
                    });
                },
                onToolCompleted: _ =>
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        StatusBanner.Text = "Streaming UI...";
                        viewHandle.ToolTracePanel.Children.Clear();
                        foreach (var t in assistantMsg.ToolCalls)
                            viewHandle.ToolTracePanel.Children.Add(BuildToolPill(t, isDark));
                    });
                },
                ct: _activeTurnCts.Token);

            StatusBanner.Text = "Ready";
        }
        catch (OperationCanceledException)
        {
            StatusBanner.Text = "Stopped";
        }
        catch (Exception ex)
        {
            assistantMsg.ErrorMessage = ex.Message;
            viewHandle.ErrorText.Text = ex.Message;
            viewHandle.ErrorBox.IsVisible = true;
            StatusBanner.Text = "Error";
        }
        finally
        {
            viewHandle.OpenUIView.IsStreaming = false;
            _activeTurnCts?.Dispose();
            _activeTurnCts = null;
            SendBtn.Content = "Send";
            _activeThread.UpdatedAt = DateTimeOffset.UtcNow;
            _store.SaveThreads(_threads);
        }
    }

    private void HandleOpenUIAction(OpenUIActionEvent evt)
    {
        if (evt.Type == "open_url" && evt.Params.TryGetValue("url", out var urlVal))
        {
            var url = urlVal.ToDisplayString();
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
                }
                catch
                {
                    // Ignore shell launch error
                }
            }
            return;
        }

        if (evt.Type == "continue_conversation")
        {
            var sb = new StringBuilder();
            sb.Append(string.IsNullOrWhiteSpace(evt.HumanFriendlyMessage)
                ? "Continue"
                : evt.HumanFriendlyMessage.Trim());

            if (evt.FormState is { Count: > 0 })
            {
                var formObj = new JsonObject();
                foreach (var (k, v) in evt.FormState) formObj[k] = v.ToJsonNode();
                sb.Append("\n\nSubmitted form values:\n```json\n");
                sb.Append(formObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                sb.Append("\n```");
            }

            if (evt.Params.TryGetValue("context", out var ctxVal) && ctxVal is not OpenUINull)
            {
                sb.Append("\n\nContext:\n```json\n");
                sb.Append(ctxVal.ToJsonNode()?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                sb.Append("\n```");
            }

            _ = SendMessageAsync(sb.ToString());
        }
    }

    private void OnNewChatClick(object? sender, RoutedEventArgs e)
    {
        if (_activeTurnCts is not null) return;
        _activeThread = new ChatThreadRecord();
        _threads.Insert(0, _activeThread);
        _store.SaveThreads(_threads);
        RenderThreadList();
        RenderActiveThread();
        ComposerBox.Focus();
    }

    private void OnSendOrStopClick(object? sender, RoutedEventArgs e)
    {
        if (_activeTurnCts is not null)
        {
            _activeTurnCts.Cancel();
            return;
        }

        var text = ComposerBox.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text)) return;
        ComposerBox.Text = string.Empty;
        _ = SendMessageAsync(text);
    }

    private void OnComposerKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            e.Handled = true;
            OnSendOrStopClick(sender, e);
        }
    }

    private void OnSettingsToggled(object? sender, RoutedEventArgs e)
    {
        SettingsPanel.IsVisible = SettingsToggle.IsChecked == true;
    }

    private void OnShowCodeToggled(object? sender, RoutedEventArgs e)
    {
        if (_activeTurnCts is null)
            RenderActiveThread();
    }

    private void OnSaveSettingsClick(object? sender, RoutedEventArgs e)
    {
        _settings = new LlmConnectionSettings
        {
            BaseUrl = string.IsNullOrWhiteSpace(BaseUrlBox.Text) ? "https://api.deepseek.com/v1" : BaseUrlBox.Text.Trim(),
            Model = string.IsNullOrWhiteSpace(ModelBox.Text) ? "deepseek-chat" : ModelBox.Text.Trim(),
            ApiKey = ApiKeyBox.Text?.Trim() ?? string.Empty
        };
        _store.SaveSettings(_settings);
        SyncSettingsInputs();
        SettingsToggle.IsChecked = false;
        SettingsPanel.IsVisible = false;
        StatusBanner.Text = "API settings saved.";
    }

    private void OnToggleThemeClick(object? sender, RoutedEventArgs e)
    {
        if (Application.Current is null) return;
        Application.Current.RequestedThemeVariant =
            ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
    }
}
