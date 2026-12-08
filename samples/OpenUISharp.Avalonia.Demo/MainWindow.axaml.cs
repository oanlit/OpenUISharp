using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Styling;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Demo;

public sealed partial class MainWindow : Window
{
    private sealed record PresetItem(string Name, string Code, bool UseIntelligentUI = false)
    {
        public override string ToString() => Name;
    }

    private readonly AvaloniaOpenUILibrary _standardLibrary = StandardLibrary.Create();
    private readonly AvaloniaOpenUILibrary _intelligentLibrary = IntelligentUILibrary.Create();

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

    private static readonly PresetItem[] Presets =
    [
        new(
            "Intelligent UI: SVG, Multi-Chart & @Functions",
            """
            // Full 52-component IntelligentUILibrary + 59 @functions — pure native Avalonia 12
            root = Col([badges, header, topGrid, chartCard, timelineCard], 14)

            $level = 68
            $chartType = "bar"
            $loanAmount = 320000

            badges = Row([
              Badge("52 Components", "info", "sparkles"),
              Badge("59 @Functions", "purple", "code"),
              Badge("Native SVG + Charts", "success", "chart"),
              Badge("Zero WebView", "pink", "check")
            ], 8, "center", "start", true)

            header = Row([
              Col([
                Title("Intelligent UI Native Studio", "xl"),
                Caption("Drag the slider to animate native Skia SVG + @MixColor, or switch Chart types live.")
              ], 4),
              Popover("Formula Info", [
                Title("Powered by OpenUISharp.Lang", "sm"),
                Text("Monthly mortgage uses @Payment(rate, nper, pv) and SVG fill color blends with @MixColor.", "sm", "secondary"),
                Math("M = P \cdot r / (1 - (1 + r)^{-n})", false)
              ])
            ], 12, "center", "between")

            topGrid = Grid([svgCard, financeCard], 2, null, 12)

            tankFill = @MixColor("#0285FF", "#00A67D", $level / 100)
            fillH = @Round($level * 1.4, 0)
            fillY = 170 - fillH

            svgCard = Card([
              Row([Title("Interactive SVG Reservoir", "md"), Badge($level + "%", "info")], 8, "center", "between"),
              Svg([
                Rect(35, 24, 150, 150, "soft", "border", 2, 1, 14),
                Rect(39, fillY, 142, fillH, tankFill, "none", 0, 0.85, 10),
                Line(25, 100, 195, 100, "muted", 1, 0.4),
                Circle(110, fillY, 5, "white", tankFill, 2, 1),
                SvgText($level + "% FULL", 110, 108, 16, "primary", "middle", "semibold")
              ], "0 0 220 195", "Reactive Skia DrawingContext SVG", null, 175),
              Slider($level, 5, 100, 1, "Reservoir Level", "%")
            ], "outline", 10, 14)

            monthlyPay = @Round(@Payment($loanAmount, 5.5 / 12, 360), 0)
            split = @Allocate($loanAmount, [50, 30, 20])
            stats = @Stats([142, 188, 215, 196, 260, 289])

            financeCard = Card([
              Title("Live @Payment & @Stats", "md"),
              Slider($loanAmount, 100000, 800000, 10000, "Loan Principal", " USD"),
              Box([
                Caption("30-Year Fixed @ 5.5%"),
                Title(@Format(monthlyPay, "currency", "USD") + " / mo", "2xl", "accent"),
                Caption("50/30/20 @Allocate: " + @Join(split, " / "))
              ], "col", 4, 12, "soft", "md", false),
              Divider(),
              Caption("Series @Stats — Mean: " + @Round(stats.mean, 1) + " · Median: " + stats.median + " · Max: " + stats.max),
              Row([
                Button("Reset", @Reset($level, $loanAmount), "outline", "primary", "sm", "refresh"),
                Button("Send Summary", @ToAssistant("Analyze this loan & reservoir state", { level: $level, loan: $loanAmount, monthly: monthlyPay }), "solid", "primary", "sm", "send")
              ], 8)
            ], "outline", 10, 14)

            seriesData = [
              { quarter: "Q1", revenue: 142, profit: 48 },
              { quarter: "Q2", revenue: 188, profit: 64 },
              { quarter: "Q3", revenue: 215, profit: 79 },
              { quarter: "Q4", revenue: 289, profit: 112 }
            ]

            chartCard = Card([
              Row([
                Title("Multi-Type Native Chart", "md"),
                SegmentedControl($chartType, [
                  { value: "bar", label: "Bar" },
                  { value: "line", label: "Line" },
                  { value: "area", label: "Area" },
                  { value: "donut", label: "Donut" }
                ])
              ], 12, "center", "between"),
              Chart($chartType, seriesData, "quarter", ["revenue", "profit"], "number", false, 220)
            ], "outline", 10, 14)

            timelineCard = Card([
              Title("Release Timeline", "md"),
              List([
                ListItem("OpenUISharp.Lang", "Parser, auto-closer, reactive $state & 59 @functions."),
                ListItem("OpenUISharp.Avalonia", "52 native Intelligent UI components with Light/Dark OpenUITheme."),
                ListItem("Avalonia 12 Desktop", "Zero WebView, crisp Skia charts & SVG.")
              ], "bullet", true)
            ], "soft", 10, 14)
            """,
            UseIntelligentUI: true),
        new(
            "Intelligent UI: Play, Quiz, Timer & Inputs",
            """
            // Showcases Flashcard, Timer, RadioGroup (cards), Celebration, DatePicker, Checkbox, Quote & Code
            root = Col([titleRow, studyGrid, quizCard, celeb, extraCard], 14)

            $seconds = 90
            $answer = ""
            $targetDate = "2026-12-15"
            $done1 = true
            $done2 = false

            titleRow = Row([
              Title("Interactive Study & Play Studio", "xl"),
              Badge("Play + Inputs", "success", "star")
            ], 10, "center", "between")

            studyGrid = Grid([flashcard, timerCard], 2, null, 12)

            flashcard = Flashcard(
              [Title("What does OpenUI Lang stream?", "md"), Caption("Tap this card to reveal the answer.")],
              [Title("Declarative UI Statements", "md", "accent"), Text("Line-oriented component trees with reactive $state, auto-closed mid-stream and rendered natively in Avalonia 12.", "sm")],
              "Think of progressive token-by-token rendering"
            )

            timerCard = Card([
              Title("Focus Countdown", "md"),
              Timer($seconds, "Study Sprint"),
              Caption("Remaining seconds in $state: " + @Duration($seconds))
            ], "outline", 10, 14)

            quizCard = Card([
              Title("Quick Check", "md"),
              RadioGroup($answer, [
                { value: "webview", label: "Embedded WebView", description: "Wraps a browser engine for HTML rendering." },
                { value: "avalonia", label: "Native Avalonia 12 + Skia", description: "Pure C# controls, charts, and SVG DrawingContext." },
                { value: "pdf", label: "Static PDF export", description: "Non-interactive document snapshot." }
              ], "How does OpenUISharp.Avalonia render Intelligent UI?", "cards")
            ], "outline", 10, 14)

            celeb = Celebration($answer == "avalonia")

            extraCard = Card([
              Title("Checklist, DatePicker & Snippets", "md"),
              Grid([
                Col([
                  Checkbox($done1, "Implement all 59 Intelligent UI @functions", true),
                  Checkbox($done2, "Ship custom Avalonia AI desktop agent", true),
                  DatePicker($targetDate, "Target Milestone Date")
                ], 8),
                Col([
                  Quote("Good generative UI feels instant, tactile, and native to the host platform.", "OpenUISharp Design Notes"),
                  Code("var lib = IntelligentUILibrary.Create();\nview.Library = lib;", "csharp")
                ], 8)
              ], 2, null, 14)
            ], "outline", 10, 14)
            """,
            UseIntelligentUI: true),
        new(
            "[Standard] Budget Calculator & Live Chart",
            """
            // Pure declarative Avalonia UI — drag sliders or switch tier for instant updates
            root = Col([badges, header, controlsCard, metricsRow, chart, actionsRow])

            $tier = "Comfort"
            $people = 5
            $nights = 3
            $includeFlight = true

            badges = Row([Badge("Native Avalonia", "info"), Badge("Zero WebView", "success"), Badge("$State Reactive", "warning")])
            header = Header("Interactive Trip Budget Planner", "Adjust tier, guests, or nights — KPIs and the bar chart recompute locally in C#.")

            controlsCard = Card([tierCtrl, peopleSlider, nightsSlider, flightCheck], "Parameters")
            tierCtrl = SegmentedControl($tier, ["Budget", "Comfort", "Luxury"], "Travel Tier")
            peopleSlider = Slider($people, 1, 15, "Travelers", 1)
            nightsSlider = Slider($nights, 1, 14, "Nights", 1)
            flightCheck = CheckBox($includeFlight, "Include round-trip flights")

            nightlyRate = $tier == "Luxury" ? 420 : ($tier == "Comfort" ? 210 : 95)
            hotelCost = nightlyRate * $nights * $people
            foodCost = ($tier == "Luxury" ? 140 : ($tier == "Comfort" ? 75 : 40)) * $nights * $people
            flightCost = $includeFlight ? 380 * $people : 0
            activityCost = 65 * $nights * $people
            totalCost = hotelCost + foodCost + flightCost + activityCost
            perPerson = @Round(totalCost / $people, 0)

            metricsRow = Grid([mTotal, mPerPerson, mStatus], 3)
            mTotal = Metric("Estimated Total", @Format(totalCost, "currency", "USD"), @Plural($people, "traveler"))
            mPerPerson = Metric("Per Person", @Format(perPerson, "currency", "USD"), @Plural($nights, "night"))
            mStatus = Metric("Budget Tier", totalCost > 8000 ? "High Spend" : "On Track", $tier + " plan")

            chart = BarChart(["Hotel", "Food", "Flights", "Activities"], [costSeries], "Cost Breakdown (USD)")
            costSeries = Series($tier, [hotelCost, foodCost, flightCost, activityCost])

            actionsRow = Row([planBtn, resetBtn])
            planBtn = Button("Ask AI for Detailed Itinerary", @ToAssistant("Build a detailed itinerary for this trip", { tier: $tier, people: $people, nights: $nights, total: totalCost }), "primary")
            resetBtn = Button("Reset Defaults", @Reset($tier, $people, $nights, $includeFlight), "outline")
            """),
        new(
            "[Standard] Filterable Metrics & Table",
            """
            root = Col([header, filterRow, kpiGrid, table])

            $region = "All"
            $sortBy = "revenue"

            header = Header("Quarterly Sales Explorer", "Client-side @Filter, @Sort, @Sum, and @Each running in OpenUISharp.Lang.")

            filterRow = Row([regionPicker, sortPicker])
            regionPicker = SegmentedControl($region, ["All", "APAC", "EMEA", "NA"], "Region")
            sortPicker = Select($sortBy, ["revenue", "growth"], "Sort By")

            rawDeals = [
              { team: "Tokyo Enterprise", region: "APAC", revenue: 184000, growth: 28 },
              { team: "Berlin Cloud", region: "EMEA", revenue: 142000, growth: 19 },
              { team: "San Francisco AI", region: "NA", revenue: 265000, growth: 34 },
              { team: "Singapore FinTech", region: "APAC", revenue: 129000, growth: 22 },
              { team: "London Core", region: "EMEA", revenue: 158000, growth: 14 },
              { team: "New York Labs", region: "NA", revenue: 211000, growth: 31 }
            ]

            filtered = $region == "All" ? rawDeals : @Filter(rawDeals, "region", "==", $region)
            sorted = @Sort(filtered, $sortBy, "desc")

            kpiGrid = Grid([kCount, kRev, kAvgGrowth], 3)
            kCount = Metric("Active Teams", @Count(sorted), "Region: " + $region)
            kRev = Metric("Total Revenue", @Format(@Sum(sorted.revenue), "currency", "USD"), "Filtered sum")
            kAvgGrowth = Metric("Avg YoY Growth", @Format(@Avg(sorted.growth), "percent"), "Top: " + @First(sorted).team)

            tableRows = @Each(sorted, "d", [d.team, Badge(d.region, "info"), @Format(d.revenue, "currency", "USD"), @Format(d.growth, "percent")])
            table = Table(["Team", "Region", "Revenue", "Growth"], tableRows, "Sorted descending by " + $sortBy)
            """),
        new(
            "[Standard] Validated Contact Form",
            """
            root = Col([header, formCard])

            $topic = "Technical Support"

            header = Header("Contact & Support Request", "Built-in OpenUI spec 5.4 validation runs before @ToAssistant fires.")

            formCard = Card([contactForm])
            contactForm = Form("contact", [nameCtrl, emailCtrl, topicCtrl, urgencyNotice, msgCtrl], [submitBtn])

            nameCtrl = FormControl("Full Name", Input("name", "Ada Lovelace", "text", { required: true, minLength: 2 }), "At least 2 characters")
            emailCtrl = FormControl("Work Email", Input("email", "ada@company.com", "email", { required: true, email: true }))
            topicCtrl = FormControl("Topic", SegmentedControl($topic, ["Technical Support", "Enterprise Sales", "Bug Report"]))
            urgencyNotice = $topic == "Bug Report"
              ? Alert("Include reproduction steps", "Our engineering team prioritizes bug reports with exact steps and logs.", "warning")
              : null
            msgCtrl = FormControl("Message", Input("message", "Tell us how we can help...", "text", { required: true, minLength: 5 }))

            submitBtn = Button("Submit Request", @ToAssistant("Submit contact request", { topic: $topic }), "primary")
            """)
    ];

    private CancellationTokenSource? _streamCts;
    private string? _streamFullText;
    private bool _suppressEditorSync;

    public MainWindow()
    {
        InitializeComponent();

        PreviewView.ActionTriggered += OnOpenUIActionTriggered;
        PreviewView.Evaluated += (_, _) => UpdateStateInspector();
        PreviewView.Engine.State.StateChanged += (_, _) => UpdateStateInspector();

        StreamSpeedCombo.ItemsSource = SpeedPresets;
        StreamSpeedCombo.SelectedIndex = 0; // Default to Slow so the streaming render process is clearly visible

        PresetCombo.ItemsSource = Presets;
        PresetCombo.SelectedIndex = 0;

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
    }

    private void OnPresetChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (PresetCombo.SelectedItem is not PresetItem preset) return;
        StopStream();
        PreviewView.Library = preset.UseIntelligentUI ? _intelligentLibrary : _standardLibrary;
        PreviewView.Engine.State.Clear();
        _suppressEditorSync = true;
        SourceEditor.Text = preset.Code;
        _suppressEditorSync = false;
        PreviewView.IsStreaming = false;
        PreviewView.Source = preset.Code;
        var libLabel = preset.UseIntelligentUI ? "IntelligentUILibrary (52)" : "StandardLibrary (23)";
        StatusText.Text = $"{libLabel} · {preset.Name}";
        UpdateStateInspector();
    }

    private void OnSourceChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressEditorSync) return;
        PreviewView.IsStreaming = false;
        PreviewView.Source = SourceEditor.Text;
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
        _streamFullText = fullText;
        _streamCts = new CancellationTokenSource();
        var ct = _streamCts.Token;

        StreamBtn.Content = "■ Stop";
        SourceEditor.IsReadOnly = true;
        StatusText.Text = $"Streaming ({speed.Label})...";
        StreamProgressText.Text = "0%";

        PreviewView.Engine.State.Clear();
        PreviewView.IsStreaming = true;
        PreviewView.Source = string.Empty;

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

                PreviewView.Source = partial;
                var pct = (int)Math.Round(pos * 100.0 / fullText.Length);
                StreamProgressText.Text = $"{pct}% ({pos}/{fullText.Length})";

                await Task.Delay(speed.DelayMs, ct);
            }

            _suppressEditorSync = true;
            SourceEditor.Text = fullText;
            SourceEditor.CaretIndex = fullText.Length;
            _suppressEditorSync = false;

            PreviewView.Source = fullText;
            PreviewView.IsStreaming = false;
            StreamProgressText.Text = "100%";
            StatusText.Text = "Stream finished.";
        }
        catch (OperationCanceledException)
        {
            RestoreFullSourceAfterStop();
            StatusText.Text = "Stream stopped.";
        }
        finally
        {
            SourceEditor.IsReadOnly = false;
            _streamCts?.Dispose();
            _streamCts = null;
            _streamFullText = null;
            StreamBtn.Content = "▶ Stream Input";
        }
    }

    private void RestoreFullSourceAfterStop()
    {
        if (_streamFullText is null) return;
        _suppressEditorSync = true;
        SourceEditor.Text = _streamFullText;
        _suppressEditorSync = false;
        PreviewView.IsStreaming = false;
        PreviewView.Source = _streamFullText;
        StreamProgressText.Text = string.Empty;
    }

    private void StopStream()
    {
        _streamCts?.Cancel();
        _streamCts?.Dispose();
        _streamCts = null;
        RestoreFullSourceAfterStop();
        SourceEditor.IsReadOnly = false;
        StreamBtn.Content = "▶ Stream Input";
    }

    private async void OnCopyPromptClick(object? sender, RoutedEventArgs e)
    {
        var prompt = PreviewView.Library?.GenerateSystemPrompt() ?? string.Empty;
        if (Clipboard is not null)
        {
            await Clipboard.SetTextAsync(prompt);
            StatusText.Text = $"Copied System Prompt ({prompt.Length} chars) to clipboard.";
        }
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
