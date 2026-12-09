using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

[Collection("AvaloniaUI")]
public sealed class DashboardLibraryTests
{
    private static readonly string[] Expected45Components =
    [
        // Structure (4)
        "Dashboard", "Section", "Row", "Card",
        // Filters (7)
        "FilterBar", "PeriodPicker", "DateRangeFilter", "ChipFilter", "SelectFilter", "MultiSelectFilter", "CompareToggle",
        // Metrics (10)
        "Kpis", "Kpi", "Trend", "Progress", "Split", "States", "Stat", "KeyValues", "KeyValue", "Goal",
        // Tables (2)
        "Table", "Column",
        // Trends (6)
        "TimeSeries", "Series", "Reference", "Marker", "SmallMultiples", "StatusTimeline",
        // Comparison (5)
        "Bars", "Distribution", "Dumbbell", "Intervals", "Leaderboard",
        // Composition (4)
        "Donut", "SegmentedBar", "Treemap", "Waterfall",
        // Flow (2)
        "Funnel", "Flow",
        // Relationships (3)
        "Cohorts", "Heatmap", "Scatter",
        // Maps (2)
        "GeoMap", "PointMap"
    ];

    [Fact]
    public void DashboardLibrary_RegistersAll45Components()
    {
        var lib = DashboardLibrary.Create();
        Assert.Equal("Dashboard", lib.Schema.RootComponent);
        Assert.Equal(45, lib.Schema.Components.Count);

        foreach (var name in Expected45Components)
        {
            Assert.True(lib.Schema.Components.ContainsKey(name), $"Missing dashboard component '{name}'.");
        }
    }

    [Fact]
    public void AllDashboardDemoPresets_ParseAndEvaluateWithZeroErrors_AndCoverAll45Components()
    {
        var presetsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples", "dashboard-presets.json"));
        Assert.True(File.Exists(presetsPath), $"Expected dashboard presets at {presetsPath}");

        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(presetsPath));
        var schema = DashboardLibrary.Create().Schema;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var count = 0;

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var name = item.GetProperty("name").GetString()!;
            var code = item.GetProperty("code").GetString()!;
            var engine = new OpenUIEngine(schema);
            var res = engine.Update(code, isStreaming: false);

            Assert.True(res.Errors.Count == 0, $"Preset '{name}' had errors: {string.Join("; ", res.Errors.Select(e => e.Message))}");
            Assert.NotNull(res.Root);
            CollectNames(res.Root, seen);
            count++;
        }

        Assert.Equal(5, count);
        foreach (var expected in Expected45Components)
        {
            Assert.True(seen.Contains(expected), $"Expected component '{expected}' to be showcased in dashboard-presets.json");
        }
    }

    [Fact]
    public void DashboardFormat_MatchesOfficialPresetsAndComputeDelta()
    {
        Assert.Equal("$484K", DashboardFormat.FormatNumber(484000, OpenUIValue.FromString("currency-compact")));
        Assert.Equal("$1,284.50", DashboardFormat.FormatNumber(1284.5, OpenUIValue.FromString("currency-precise")));
        Assert.Equal("12.9K", DashboardFormat.FormatNumber(12904, OpenUIValue.FromString("compact")));
        Assert.Equal("96.4%", DashboardFormat.FormatNumber(96.4, OpenUIValue.FromString("percent")));
        Assert.Equal("3.2%", DashboardFormat.FormatNumber(0.0321, OpenUIValue.FromString("ratio")));
        Assert.Equal("3.2x", DashboardFormat.FormatNumber(3.2, OpenUIValue.FromString("multiplier")));
        Assert.Equal("3m 58s", DashboardFormat.FormatNumber(238, OpenUIValue.FromString("duration")));
        Assert.Equal("1.45 s", DashboardFormat.FormatNumber(1450, OpenUIValue.FromString("ms")));
        Assert.Equal("2.5d", DashboardFormat.FormatNumber(2.5, OpenUIValue.FromString("days")));

        var custom = new OpenUIObject(new Dictionary<string, OpenUIValue>
        {
            ["type"] = OpenUIValue.FromString("number"),
            ["suffix"] = OpenUIValue.FromString(" ms"),
            ["decimals"] = OpenUIValue.FromNumber(0)
        });
        Assert.Equal("38 ms", DashboardFormat.FormatNumber(38, custom));

        var amountDelta = DashboardFormat.ComputeDelta(484000, 441200, OpenUIValue.FromString("currency-compact"));
        Assert.NotNull(amountDelta);
        Assert.Equal("+9.7%", amountDelta!.Value.Text);
        Assert.Equal("up", amountDelta.Value.Direction);

        var rateDelta = DashboardFormat.ComputeDelta(96.4, 91.0, OpenUIValue.FromString("percent"));
        Assert.NotNull(rateDelta);
        Assert.Equal("+5.4 pts", rateDelta!.Value.Text);
    }

    [Fact]
    public void DashboardMapsAtlas_LoadsOfflineAndProjectsCoordinatesAccurately()
    {
        var atlas = DashboardHelpers.Atlas;
        Assert.NotNull(atlas);
        Assert.True(atlas!.World.Shapes.Length >= 170);
        Assert.Equal(51, atlas.Us.Shapes.Length);

        var sfWorld = DashboardHelpers.ProjectWorldNaturalEarth(37.77, -122.42, atlas.World.Scale, atlas.World.Translate[0], atlas.World.Translate[1]);
        Assert.InRange(sfWorld.X, 134, 139);
        Assert.InRange(sfWorld.Y, 122, 128);

        var tokyoWorld = DashboardHelpers.ProjectWorldNaturalEarth(35.68, 139.69, atlas.World.Scale, atlas.World.Translate[0], atlas.World.Translate[1]);
        Assert.InRange(tokyoWorld.X, 657, 663);
        Assert.InRange(tokyoWorld.Y, 127, 133);

        var sfUs = DashboardHelpers.ProjectUsAlbers(37.77, -122.42, atlas.Us.Scale, atlas.Us.Translate[0], atlas.Us.Translate[1]);
        Assert.NotNull(sfUs);
        Assert.InRange(sfUs!.Value.X, 68, 77);
        Assert.InRange(sfUs.Value.Y, 180, 189);

        var nyUs = DashboardHelpers.ProjectUsAlbers(40.71, -74.01, atlas.Us.Scale, atlas.Us.Translate[0], atlas.Us.Translate[1]);
        Assert.NotNull(nyUs);
        Assert.InRange(nyUs!.Value.X, 686, 696);
        Assert.InRange(nyUs.Value.Y, 145, 155);
    }

    [Fact]
    public void DashboardLibrary_HeadlessRenderEvaluatesAll5PresetsToAvaloniaTrees()
    {
        var presetsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples", "dashboard-presets.json"));
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(presetsPath));
        var lib = DashboardLibrary.Create();

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var code = item.GetProperty("code").GetString()!;
            var engine = new OpenUIEngine(lib.Schema);
            var res = engine.Update(code, isStreaming: false);
            var ctx = new OpenUIRenderContext(
                engine,
                isStreaming: false,
                OpenUITheme.Light,
                (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
                (_, _) => Task.CompletedTask);

            var rootCtrl = lib.Render(res.Root!, ctx);
            Assert.NotNull(rootCtrl);
        }
    }

    [Fact]
    public void DashboardLibrary_KpisWrapAndDonutVerticalStackMatchSpec()
    {
        // Responsive KPI wrapping: MIN_TILE = 210, balanced rows
        Assert.Equal(1, DashboardLibrary.ComputeKpisColumns(4, 300));
        Assert.Equal(2, DashboardLibrary.ComputeKpisColumns(4, 480));
        Assert.Equal(2, DashboardLibrary.ComputeKpisColumns(4, 540));
        Assert.Equal(4, DashboardLibrary.ComputeKpisColumns(4, 920));
        Assert.Equal(2, DashboardLibrary.ComputeKpisColumns(3, 500));

        // Donut renders as vertical stack (centered semicircle arch + full-width legend below)
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update(
            "root = Dashboard([Section(\"S\", [Row([Card(\"C\", [Donut([\"Direct\", \"Partner\"], [100, 50])])])])])",
            isStreaming: false);
        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res.Root!, ctx));
        Assert.Equal(new global::Avalonia.CornerRadius(16), rootBorder.CornerRadius);

        // Column decimal padding matches React's columnFormatter behavior
        var paddedArr = DashboardFormat.PadColumnDecimals(["$124K", "$92K", "$68.5K", "$41.2K"]);
        Assert.Equal(["$124.0K", "$92.0K", "$68.5K", "$41.2K"], paddedArr);
        var paddedPct = DashboardFormat.PadColumnDecimals(["47.1%", "30.2%", "14%", "8.7%"]);
        Assert.Equal(["47.1%", "30.2%", "14.0%", "8.7%"], paddedPct);

        // Responsive Row breakpoints match official Row.tsx / base.styles.ts
        Assert.Equal([8, 4], DashboardLibrary.ComputeRowSpans(["two-thirds", "third"], 1200));
        Assert.Equal([12, 12], DashboardLibrary.ComputeRowSpans(["two-thirds", "third"], 900));
        Assert.Equal([6, 6], DashboardLibrary.ComputeRowSpans(["half", "half"], 900));
        Assert.Equal([12, 12], DashboardLibrary.ComputeRowSpans(["half", "half"], 600));
        Assert.Equal([6, 6], DashboardLibrary.ComputeRowSpans(["quarter", "quarter"], 600));
        Assert.Equal([12, 12], DashboardLibrary.ComputeRowSpans(["quarter", "quarter"], 400));

        // OpenUIControlChrome button ContentPresenter propagates Left/Right alignment for Table headers
        var leftBtn = OpenUIControlChrome.CreateStyledButton(
            new global::Avalonia.Controls.TextBlock { Text = "Account" },
            global::Avalonia.Media.Colors.Transparent, global::Avalonia.Media.Colors.Transparent,
            global::Avalonia.Media.Colors.Transparent, global::Avalonia.Media.Colors.Black,
            global::Avalonia.Media.Colors.Transparent, new global::Avalonia.CornerRadius(4),
            new global::Avalonia.Thickness(0), new global::Avalonia.Thickness(8, 6),
            horizontalAlignment: global::Avalonia.Layout.HorizontalAlignment.Stretch);
        leftBtn.HorizontalContentAlignment = global::Avalonia.Layout.HorizontalAlignment.Left;
        leftBtn.Template = leftBtn.Theme!.Setters
            .OfType<global::Avalonia.Styling.Setter>()
            .Where(s => s.Property == global::Avalonia.Controls.Primitives.TemplatedControl.TemplateProperty)
            .Select(s => s.Value as global::Avalonia.Controls.Templates.IControlTemplate)
            .First();
        leftBtn.ApplyTemplate();
        var border = Assert.IsType<global::Avalonia.Controls.Border>(
            global::Avalonia.VisualTree.VisualExtensions.GetVisualChildren(leftBtn).FirstOrDefault());
        var presenter = Assert.IsType<global::Avalonia.Controls.Presenters.ContentPresenter>(border.Child);
        Assert.Equal(global::Avalonia.Layout.HorizontalAlignment.Left, presenter.HorizontalAlignment);
    }

    [Fact]
    public void DashboardLibrary_CompareToggleStreamingRecoversDefaultOnAndTimeSeriesShowsForecastLegend()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);

        // Simulate Frame 1 during streaming before `true` argument of CompareToggle arrives
        var partialCode = """
            root = Dashboard([
              FilterBar([CompareToggle("Previous period")]),
              Section("S", [Row([Card("C", [TimeSeries(["Oct 5", "Oct 12", "Nov 2"], [Series("Revenue", [96, 108, 118], [91, 99, 108])], "area", "currency-compact", false, [Reference("Goal", 105)], "up", [], "smooth", "Nov 2")])])])
            ])
            """;
        var res1 = engine.Update(partialCode, isStreaming: true);
        var ctx1 = new OpenUIRenderContext(
            engine,
            isStreaming: true,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        Assert.NotNull(lib.Render(res1.Root!, ctx1));
        Assert.Equal("off", engine.State.Get("$__openui_dashboard_compare").ToDisplayString());

        // Simulate final frame when CompareToggle("Previous period", true) arrives
        var fullCode = partialCode.Replace("CompareToggle(\"Previous period\")", "CompareToggle(\"Previous period\", true)");
        var res2 = engine.Update(fullCode, isStreaming: false);
        var ctx2 = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res2.Root!, ctx2));
        Assert.Equal("previous", engine.State.Get("$__openui_dashboard_compare").ToDisplayString());
        Assert.Equal("Previous period", engine.State.Get("$__openui_dashboard_compare_label").ToDisplayString());

        // Collect all TextBlock labels to verify Revenue, Previous period, Goal, and Forecast legend entries
        var texts = new HashSet<string>();
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
            {
                foreach (var ch in pnl.Children)
                    Walk(ch);
            }
        }
        Walk(rootBorder);
        Assert.Contains("Revenue", texts);
        Assert.Contains("Previous period", texts);
        Assert.Contains("Goal", texts);
        Assert.Contains("Forecast", texts);
    }

    [Fact]
    public void DashboardLibrary_FilterBarRendersCalendarPrefixAndMultiSelectCountPill()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            $range = "q4"
            $region = "all"
            $teams = ["core", "ai"]
            root = Dashboard([
              FilterBar([
                DateRangeFilter($range, [{value: "q3", label: "Q3 2026"}, {value: "q4", label: "Q4 2026"}], "Quarter"),
                SelectFilter($region, [{value: "all", label: "Global"}, {value: "na", label: "North America"}], "Region"),
                MultiSelectFilter($teams, [{value: "core", label: "Core"}, {value: "ai", label: "AI"}, {value: "infra", label: "Infra"}], "Teams")
              ])
            ])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res.Root!, ctx));

        var texts = new HashSet<string>();
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.Contains("Quarter:", texts);
        Assert.Contains("Q4 2026", texts);
        Assert.Contains("Region:", texts);
        Assert.Contains("Global", texts);
        Assert.Contains("Teams:", texts);
        Assert.Contains("2", texts);

        var dashPanel = Assert.IsType<global::Avalonia.Controls.StackPanel>(rootBorder.Child);
        var filterHost = Assert.IsAssignableFrom<global::Avalonia.Controls.Border>(dashPanel.Children[0]);
        Assert.Equal(20, filterHost.ZIndex);
        Assert.Equal(new global::Avalonia.Thickness(-12, -8, -12, 0), filterHost.Margin);
        Assert.IsType<global::Avalonia.Media.TranslateTransform>(filterHost.RenderTransform);

        // Sticky offset math: unstuck when naturalY >= 0, pins at top: 0 when negative, clamped to parent bottom
        Assert.Equal(0, DashboardLibrary.ComputeStickyFilterOffset(28, 900, -8, 46));
        Assert.Equal(120, DashboardLibrary.ComputeStickyFilterOffset(-120, 900, -8, 46));
        Assert.Equal(862, DashboardLibrary.ComputeStickyFilterOffset(-1200, 900, -8, 46));
    }

    [Fact]
    public void DashboardLibrary_DateRangeFilterSupportsCustomRangesAndTwoPaneCalendarPopover()
    {
        Assert.True(DashboardLibrary.TryParseCustomDateRange("2026-12-01..2026-12-09", out var f, out var t));
        Assert.Equal(new DateOnly(2026, 12, 1), f);
        Assert.Equal(new DateOnly(2026, 12, 9), t);
        Assert.Equal("Dec 1 – Dec 9, 2026", DashboardLibrary.FormatDateRangeLabel("2026-12-01..2026-12-09"));
        Assert.Equal("Dec 20, 2025 – Jan 5, 2026", DashboardLibrary.FormatDateRangeLabel("2025-12-20..2026-01-05"));

        var today = new DateOnly(2026, 12, 9);
        Assert.Equal((new DateOnly(2026, 12, 3), today), DashboardLibrary.ResolvePresetDateRange("7d", today));
        Assert.Equal((new DateOnly(2026, 1, 1), today), DashboardLibrary.ResolvePresetDateRange("ytd", today));
        Assert.Null(DashboardLibrary.ResolvePresetDateRange("q4", today));

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            $range = "2026-12-01..2026-12-09"
            root = Dashboard([
              FilterBar([
                DateRangeFilter($range, [{value: "q3", label: "Q3 2026"}, {value: "q4", label: "Q4 2026"}], "Quarter")
              ])
            ])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res.Root!, ctx));

        var texts = new HashSet<string>();
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.Contains("Quarter:", texts);
        Assert.Contains("Dec 1 – Dec 9, 2026", texts);

        var popoverBody = DashboardLibrary.CreateDateRangePopoverForTest(
            DashboardPalette.Light,
            [("q3", "Q3 2026"), ("q4", "Q4 2026")],
            "q4",
            today);
        var popTexts = new HashSet<string>();
        void WalkInto(global::Avalonia.Controls.Control ctrl, HashSet<string> sink)
        {
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                sink.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.ContentControl cc && cc.Content is global::Avalonia.Controls.Control inner)
                WalkInto(inner, sink);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                WalkInto(dc, sink);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) WalkInto(ch, sink);
        }
        WalkInto(popoverBody, popTexts);
        Assert.Contains("Q3 2026", popTexts);
        Assert.Contains("Q4 2026", popTexts);
        Assert.Contains("December 2026", popTexts);
        Assert.Contains("Mo", popTexts);
        Assert.Contains("Pick a start date", popTexts);
        Assert.Contains("Apply", popTexts);
    }

    [Fact]
    public void DashboardLibrary_WaterfallZoomsYDomainAndRendersTotalIncreaseDecreaseLegend()
    {
        var (yMin, yMax, yStep, hasNeg) = DashboardLibrary.ComputeWaterfallScale([
            ("Start MRR", 0, 420000, 420000, "total"),
            ("New Logos", 420000, 468000, 48000, "step"),
            ("Expansion", 468000, 497000, 29000, "step"),
            ("Contraction", 497000, 486000, -11000, "step"),
            ("Churn", 486000, 470000, -16000, "step"),
            ("End MRR", 0, 470000, 470000, "total")
        ]);
        Assert.False(hasNeg);
        Assert.Equal(300000, yMin);
        Assert.Equal(500000, yMax);
        Assert.Equal(50000, yStep);

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update(
            "root = Dashboard([Section(\"S\", [Row([Card(\"Bridge\", [Waterfall([\"Start MRR\", \"New Logos\", \"Churn\"], [420000, 48000, -16000], \"currency-compact\", \"End MRR\")])])])])",
            isStreaming: false);
        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res.Root!, ctx));

        var texts = new HashSet<string>();
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.Contains("Total", texts);
        Assert.Contains("Increase", texts);
        Assert.Contains("Decrease", texts);
    }

    [Fact]
    public void DashboardLibrary_SegmentedBarPadsDecimalsAndSingleSeriesBarsShowsLegend()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Mix", [
                Row([
                  Card("Product Mix", [
                    SegmentedBar(["Core SaaS", "Add-ons"], [285000, 29000], "currency-compact"),
                    Bars(["US East", "Europe"], [Series("Actual", [198000, 142000])], "currency-compact", "horizontal")
                  ], "half")
                ])
              ])
            ])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res.Root!, ctx));

        var texts = new HashSet<string>();
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        // SegmentedBar shares PartsLegend with padded 1-decimal shares ("9.2%") and formatted values
        Assert.Contains("90.8%", texts);
        Assert.Contains("9.2%", texts);
        Assert.Contains("$285K", texts);
        // Single-series Bars shows its series legend ("Actual")
        Assert.Contains("Actual", texts);
    }

    [Fact]
    public void DashboardLibrary_FloatingTooltipCardUsesOfficialChromeAndOverlayZIndex()
    {
        var canvas = new global::Avalonia.Controls.Border { Width = 300, Height = 36 };
        var host = DashboardLibrary.WithFloatingTooltip(
            canvas,
            _ => ("Core SaaS · $285K", [("Share", "59.4%", global::Avalonia.Media.Colors.Blue)]),
            DashboardPalette.Light);

        Assert.Equal(50, host.ZIndex);
        var overlay = Assert.IsType<global::Avalonia.Controls.Canvas>(host.Children[1]);
        Assert.False(overlay.IsHitTestVisible);
        var tipCard = Assert.IsType<global::Avalonia.Controls.Border>(overlay.Children[0]);
        Assert.Equal(184, tipCard.MinWidth);
        Assert.Equal(new global::Avalonia.CornerRadius(12), tipCard.CornerRadius);
        Assert.False(tipCard.IsVisible);
    }

    [Fact]
    public void DashboardLibrary_DumbbellAndIntervalsRenderOfficialLegends()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Latency & Confidence", [
                Row([
                  Card("Dumbbell", [Dumbbell(["Checkout", "Analytics"], [42.0, 68.5], [18.4, 29.1], {type: "number", suffix: " s"}, "Before", "After", "down")], "half"),
                  Card("Intervals", [Intervals(["Hero CTA", "Trial"], [4.8, -0.8], [2.4, -2.5], [7.2, 0.9], {type: "number", suffix: "%"}, 0, "Zero lift", "up")], "half")
                ])
              ])
            ])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res.Root!, ctx));

        var texts = new HashSet<string>();
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.Contains("Before", texts);
        Assert.Contains("After", texts);
        Assert.Contains("Better", texts);
        Assert.Contains("No clear effect", texts);

        // Tooltip follows pointer vertically on Distribution-sized charts (~178px) instead of sticking at top
        var pTop = DashboardLibrary.ComputeFloatingTooltipPosition(new global::Avalonia.Point(150, 28), new global::Avalonia.Size(190, 148), new global::Avalonia.Size(500, 178));
        var pMid = DashboardLibrary.ComputeFloatingTooltipPosition(new global::Avalonia.Point(150, 104), new global::Avalonia.Size(190, 148), new global::Avalonia.Size(500, 178));
        var pBot = DashboardLibrary.ComputeFloatingTooltipPosition(new global::Avalonia.Point(150, 150), new global::Avalonia.Size(190, 148), new global::Avalonia.Size(500, 178));
        Assert.True(pMid.Y > pTop.Y);
        Assert.True(pBot.Y > pMid.Y);
        // Short strip (SegmentedBar) still floats cleanly above the strip
        var pStrip = DashboardLibrary.ComputeFloatingTooltipPosition(new global::Avalonia.Point(100, 18), new global::Avalonia.Size(190, 80), new global::Avalonia.Size(500, 36));
        Assert.Equal(-72, pStrip.Y);
    }

    [Fact]
    public void DashboardLibrary_LeaderboardUsesHoverTooltipAndTreemapPreservesGroupLegendOrder()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Hierarchy", [
                Row([
                  Card("Top Regions", [Leaderboard(["North America", "Western Europe"], [215000, 138000], "currency-compact", [192000, 126000], "up")], "half"),
                  Card("Cost Breakdown", [Treemap(["Compute", "R&D", "Sales"], [64000, 145000, 118000], "currency-compact", null, ["Infra", "Org", "GTM"])], "half")
                ])
              ])
            ])
            """, isStreaming: false);

        var ctx = new OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rootBorder = Assert.IsType<global::Avalonia.Controls.Border>(lib.Render(res.Root!, ctx));

        var texts = new List<string>();
        var tooltipOverlayCount = 0;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2 && g.Children[1] is global::Avalonia.Controls.Canvas)
                tooltipOverlayCount++;
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.ContentControl cc && cc.Content is global::Avalonia.Controls.Control inner)
                Walk(inner);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        // Both Leaderboard and Treemap wrap their interactive plot with WithFloatingTooltip
        Assert.Equal(2, tooltipOverlayCount);
        Assert.Contains("Top ↓", texts);
        var infraIdx = texts.IndexOf("Infra");
        var orgIdx = texts.IndexOf("Org");
        var gtmIdx = texts.IndexOf("GTM");
        Assert.True(infraIdx >= 0 && orgIdx > infraIdx && gtmIdx > orgIdx);
        Assert.Contains("Area is each part's share of the total", texts);
        Assert.Contains("Total", texts);
        Assert.Contains("$327K", texts);
    }

    [Fact]
    public void DashboardLibrary_TreemapSquarifyMatchesRechartsInsertionOrder()
    {
        var items = new List<DashboardLibrary.TreemapLeafInput>
        {
            new("Compute", 64000, "Infra", null),
            new("Inference GPU", 92000, "Infra", null),
            new("Storage", 28000, "Infra", null),
            new("R&D", 145000, "Org", null),
            new("Support", 44000, "Org", null),
            new("Sales", 118000, "GTM", null),
            new("Marketing", 79000, "GTM", null),
        };
        var p = DashboardPalette.Light;
        var styles = new Dictionary<string, (global::Avalonia.Media.Color, int)>
        {
            ["Infra"] = (p.SeriesAt(0), 0),
            ["Org"] = (p.SeriesAt(1), 1),
            ["GTM"] = (p.SeriesAt(2), 2),
        };

        var tiles = DashboardLibrary.ComputeTreemapLayout(
            items,
            ["Infra", "Org", "GTM"],
            styles,
            hasGroups: true,
            new global::Avalonia.Rect(0, 0, 560, 240));

        Assert.Equal(7, tiles.Count);
        var byName = tiles.ToDictionary(t => t.Label);

        // Infra spans top-left row (Compute -> Inference GPU -> Storage left-to-right)
        Assert.Equal(0, byName["Compute"].Rect.Y);
        Assert.True(byName["Compute"].Rect.X < byName["Inference GPU"].Rect.X);
        Assert.True(byName["Inference GPU"].Rect.X < byName["Storage"].Rect.X);
        Assert.Equal(119, byName["Compute"].Rect.Height);
        Assert.True(byName["Storage"].Rect.Width < 64); // narrow Storage pill hides text like Recharts

        // Org spans bottom-left row (R&D -> Support)
        Assert.Equal(119, byName["R&D"].Rect.Y);
        Assert.Equal(0, byName["R&D"].Rect.X);
        Assert.True(byName["Support"].Rect.X > byName["R&D"].Rect.X);

        // GTM occupies right full-height column (Sales -> Marketing side-by-side)
        Assert.Equal(366, byName["Sales"].Rect.X);
        Assert.Equal(0, byName["Sales"].Rect.Y);
        Assert.Equal(240, byName["Sales"].Rect.Height);
        Assert.True(byName["Marketing"].Rect.X > byName["Sales"].Rect.X);
    }

    private static void CollectNames(OpenUIValue? node, HashSet<string> seen)
    {
        switch (node)
        {
            case OpenUIElement el:
                seen.Add(el.TypeName);
                foreach (var prop in el.Props.Values) CollectNames(prop, seen);
                foreach (var arg in el.PositionalArgs) CollectNames(arg, seen);
                break;
            case OpenUIArray arr:
                foreach (var item in arr.Items) CollectNames(item, seen);
                break;
            case OpenUIObject obj:
                foreach (var val in obj.Properties.Values) CollectNames(val, seen);
                break;
        }
    }
}
