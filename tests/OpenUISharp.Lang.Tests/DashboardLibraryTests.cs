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

        // Taiwan is unified into China in both world atlas geometry and alias mapping
        Assert.DoesNotContain(atlas.World.Shapes, s => string.Equals(s.Name, "Taiwan", StringComparison.OrdinalIgnoreCase));
        var chinaShape = Assert.Single(atlas.World.Shapes, s => string.Equals(s.Name, "China", StringComparison.Ordinal));
        Assert.Contains("M632.9,158.1", chinaShape.D, StringComparison.Ordinal);
        Assert.Equal("China", DashboardHelpers.ShapeName("TW", "world"));
        Assert.Equal("China", DashboardHelpers.ShapeName("TWN", "world"));
        Assert.Equal("China", DashboardHelpers.ShapeName("Taiwan", "world"));
        Assert.Equal("China", DashboardHelpers.DisplayGeoName("Taiwan", "world"));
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
        var hasSortToggleButton = false;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Button btn &&
                string.Equals(global::Avalonia.Automation.AutomationProperties.GetName(btn), "Highest first. Switch to lowest first", StringComparison.Ordinal))
                hasSortToggleButton = true;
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
        Assert.True(hasSortToggleButton);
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

    [Fact]
    public void DashboardLibrary_FunnelSupportsSteppedColumnsColumnPrecisionAndBiggestDrop()
    {
        double[] values = [48000, 19200, 11520, 4608, 2140];
        Assert.Equal(1, DashboardLibrary.ComputeFunnelBiggestDropIndex(values)); // first 40.0% drop at "Signed Up"
        Assert.Equal(
            ["40.0%", "60.0%", "40.0%", "46.4%"],
            DashboardLibrary.FormatFunnelPercentColumn([40.0, 60.0, 40.0, 2140.0 / 4608.0 * 100.0]));
        Assert.Equal("\u221228,800", DashboardLibrary.FormatFunnelDelta(-28800, OpenUIValue.FromString("number")));

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Conversion", [
                Row([
                  Card("Signup Funnel", [
                    Funnel(["Visited", "Signed Up", "Activated", "Invited Team", "Paid"], [48000, 19200, 11520, 4608, 2140], "number", [44000, 17100, 9900, 3850, 1790], "funnel", null, "step")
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

        var tooltipOverlays = 0;
        var cardHeaders = 0;
        global::Avalonia.Controls.Control? funnelPlot = null;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is DashboardLibrary.DashboardCardHost)
                cardHeaders++;
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2 && g.Children[1] is global::Avalonia.Controls.Canvas)
            {
                tooltipOverlays++;
                funnelPlot = g.Children[0];
            }
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.Equal(1, cardHeaders);
        Assert.Equal(1, tooltipOverlays);
        Assert.NotNull(funnelPlot);
        funnelPlot!.Measure(new global::Avalonia.Size(560, double.PositiveInfinity));
        Assert.Equal(412, funnelPlot.DesiredSize.Height);
    }

    [Fact]
    public void DashboardLibrary_FlowSankeyPinsExitsRightMatchesColorsAndLinkHover()
    {
        var links = new List<DashboardLibrary.SankeyLinkInput>
        {
            new("Organic", "Docs", 14200, null),
            new("Organic", "Playground", 8400, null),
            new("Paid Ads", "Playground", 9600, null),
            new("Paid Ads", "Pricing", 4200, null),
            new("Docs", "Signup", 7800, null),
            new("Playground", "Signup", 11400, null),
        };
        var p = DashboardPalette.Light;
        var (nodes, linkLayouts, entered) = DashboardLibrary.ComputeSankeyLayout(links, p, 520, 412);

        Assert.Equal(36400, entered);
        Assert.Equal(6, nodes.Count);
        var byName = nodes.ToDictionary(n => n.Name);

        // Entry nodes take categorical hues p.SeriesAt(1), p.SeriesAt(2); later steps take p.SeriesAt(0)
        Assert.Equal(p.SeriesAt(1), byName["Organic"].Color);
        Assert.Equal(p.SeriesAt(2), byName["Paid Ads"].Color);
        Assert.Equal(p.SeriesAt(0), byName["Docs"].Color);
        Assert.Equal(p.SeriesAt(0), byName["Playground"].Color);
        Assert.Equal(p.SeriesAt(0), byName["Signup"].Color);
        Assert.Equal(p.SeriesAt(0), byName["Pricing"].Color);

        // All terminal nodes (Signup and Pricing) pin to the rightmost column
        Assert.True(byName["Pricing"].IsExit);
        Assert.True(byName["Signup"].IsExit);
        Assert.Equal(byName["Signup"].Rect.X, byName["Pricing"].Rect.X);
        Assert.True(byName["Signup"].Rect.Y < byName["Pricing"].Rect.Y);
        Assert.Equal(6, byName["Organic"].Rect.Width);
        Assert.Equal(6, linkLayouts.Count);

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("User Flow", [
                Row([
                  Card("Journey Paths", [
                    Flow(
                      ["Organic", "Organic", "Paid Ads", "Paid Ads", "Docs", "Playground"],
                      ["Docs", "Playground", "Playground", "Pricing", "Signup", "Signup"],
                      [14200, 8400, 9600, 4200, 7800, 11400],
                      "number"
                    )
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

        global::Avalonia.Controls.Control? flowPlot = null;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2)
                flowPlot = g.Children[0];
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.NotNull(flowPlot);
        flowPlot!.Measure(new global::Avalonia.Size(520, double.PositiveInfinity));
        Assert.Equal(412, flowPlot.DesiredSize.Height);
    }

    [Fact]
    public void DashboardLibrary_CohortsRendersWeightedSummaryRowRampKeyAndColumnDecimals()
    {
        var cohortsRaw = new[] { "Aug", "Aug", "Aug", "Aug", "Sep", "Sep", "Sep", "Oct", "Oct" };
        var periodsRaw = new[] { "Month 0", "Month 1", "Month 2", "Month 3", "Month 0", "Month 1", "Month 2", "Month 0", "Month 1" };
        var valuesRaw = new double?[] { 100, 74, 62, 55, 100, 78, 67, 100, 81 };
        var (rows, cols, grid) = DashboardHelpers.ToGrid(cohortsRaw, periodsRaw, valuesRaw);
        var summary = DashboardLibrary.ComputeCohortsSummary(rows, cols, grid, [420.0, 510.0, 615.0], OpenUIValue.FromString("percent"));

        Assert.True(summary.Sized);
        Assert.Equal(1545, summary.TotalSize);
        Assert.Equal(55, summary.MinAfterPeriod0);
        Assert.Equal(81, summary.MaxAfterPeriod0);
        Assert.Equal([100.0, 78.1, 64.7, 55.0], summary.AllAverages);
        Assert.Equal(["100%", "78.1%", "64.7%", "55%"], summary.AllPaddedPercentTexts.Select(s => s ?? string.Empty).ToArray());
        Assert.Equal("74.0%", summary.PaddedPercentTexts[0, 1]);
        Assert.Equal("62.0%", summary.PaddedPercentTexts[0, 2]);
        Assert.Equal("81.0%", summary.PaddedPercentTexts[2, 1]);

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Retention", [
                Row([
                  Card("Monthly Retention", [
                    Cohorts(
                      ["Aug", "Aug", "Aug", "Aug", "Sep", "Sep", "Sep", "Oct", "Oct"],
                      ["Month 0", "Month 1", "Month 2", "Month 3", "Month 0", "Month 1", "Month 2", "Month 0", "Month 1"],
                      [100, 74, 62, 55, 100, 78, 67, 100, 81],
                      [420, 420, 420, 420, 510, 510, 510, 615, 615],
                      "percent",
                      "percent",
                      true
                    )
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
        var tooltipOverlays = 0;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2 && g.Children[1] is global::Avalonia.Controls.Canvas)
                tooltipOverlays++;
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
        Assert.Equal(1, tooltipOverlays);
        Assert.Contains("All cohorts", texts);
        Assert.Contains("1,545", texts);
        Assert.Contains("78.1%", texts);
        Assert.Contains("64.7%", texts);
        Assert.Contains("81.0%", texts);
        Assert.Contains("55%", texts);
        Assert.Contains("81%", texts);
    }

    [Fact]
    public void DashboardLibrary_HeatmapSupportsDynamicViewModesRampKeyAndTooltips()
    {
        var rowsRaw = new[] { "Mon", "Mon", "Mon", "Wed", "Wed", "Wed", "Fri", "Fri", "Fri" };
        var colsRaw = new[] { "09:00", "13:00", "17:00", "09:00", "13:00", "17:00", "09:00", "13:00", "17:00" };
        var valsRaw = new double?[] { 140, 320, 210, 185, 410, 295, 160, 365, 240 };
        var (rows, cols, grid) = DashboardHelpers.ToGrid(rowsRaw, colsRaw, valsRaw);

        var countModel = DashboardLibrary.ComputeHeatmapModel(rows, cols, grid, OpenUIValue.FromString("number"), false, 0, "count");
        Assert.True(countModel.Switchable);
        Assert.Equal(140, countModel.MinReading);
        Assert.Equal(410, countModel.MaxReading);

        var rowModel = DashboardLibrary.ComputeHeatmapModel(rows, cols, grid, OpenUIValue.FromString("number"), false, 0, "row");
        Assert.True(rowModel.Readings[0, 1] > rowModel.Readings[1, 1]); // Mon 13:00 (47.8%) > Wed 13:00 (46.1%)
        Assert.Equal("47.8%", rowModel.PaddedTexts[0, 1]);

        var divModel = DashboardLibrary.ComputeHeatmapModel(rows, cols, grid, OpenUIValue.FromString("number"), true, 250, "row");
        Assert.False(divModel.Switchable);
        Assert.Equal(160, divModel.Spread); // max(|410 - 250|, |140 - 250|)

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Activity", [
                Row([
                  Card("Traffic Intensity", [
                    Heatmap(
                      ["Mon", "Mon", "Mon", "Wed", "Wed", "Wed", "Fri", "Fri", "Fri"],
                      ["09:00", "13:00", "17:00", "09:00", "13:00", "17:00", "09:00", "13:00", "17:00"],
                      [140, 320, 210, 185, 410, 295, 160, 365, 240],
                      "number",
                      true,
                      null,
                      "count"
                    )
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
        var tooltipOverlays = 0;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2 && g.Children[1] is global::Avalonia.Controls.Canvas)
                tooltipOverlays++;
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
        Assert.Equal(1, tooltipOverlays);
        Assert.Contains("140", texts);
        Assert.Contains("410", texts);
        Assert.Contains("295", texts);
    }

    [Fact]
    public void DashboardLibrary_ScatterSupportsShapesSizeKeyReferenceChipAndTooltips()
    {
        var p = DashboardPalette.Light;
        var (groups, sizeSteps, lo, hi) = DashboardLibrary.PrepareScatterModel(
            ["Checkout", "Search", "AI Chat", "Exports", "Reports", "Billing"],
            [42.0, 68.0, 135.0, 92.0, 54.0, 28.0],
            [88.0, 76.0, 94.0, 41.0, 63.0, 91.0],
            [120.0, 85.0, 210.0, 45.0, 70.0, 95.0],
            ["Core", "Core", "AI", "Batch", "Batch", "Core"],
            p,
            out var pts);

        Assert.Equal(6, pts.Count);
        Assert.Equal([("Core", p.SeriesAt(0), "circle"), ("AI", p.SeriesAt(1), "square"), ("Batch", p.SeriesAt(2), "triangle")], groups);
        Assert.Equal([45.0, 95.0, 210.0], sizeSteps);
        Assert.Equal(45.0, lo);
        Assert.Equal(210.0, hi);
        Assert.Equal(60.0, DashboardLibrary.ComputeScatterArea(45, 45, 210));
        Assert.Equal(520.0, DashboardLibrary.ComputeScatterArea(210, 45, 210));
        Assert.True(DashboardLibrary.ComputeScatterDotFillOpacity(60) > DashboardLibrary.ComputeScatterDotFillOpacity(520));

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Scatter", [
                Row([
                  Card("Latency vs Adoption", [
                    Scatter(
                      ["Checkout", "Search", "AI Chat", "Exports", "Reports", "Billing"],
                      [42, 68, 135, 92, 54, 28],
                      [88, 76, 94, 41, 63, 91],
                      "p95 Latency (ms)",
                      "Satisfaction (%)",
                      {type: "number", suffix: " ms"},
                      "percent",
                      [120, 85, 210, 45, 70, 95],
                      ["Core", "Core", "AI", "Batch", "Batch", "Core"],
                      [Reference("Latency SLA", 100, "x")],
                      "Requests (k)"
                    )
                  ], "third")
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
        var tooltipOverlays = 0;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2 && g.Children[1] is global::Avalonia.Controls.Canvas)
                tooltipOverlays++;
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.Equal(1, tooltipOverlays);
        Assert.Contains("Core", texts);
        Assert.Contains("AI", texts);
        Assert.Contains("Batch", texts);
        Assert.Contains("Latency SLA", texts);
        Assert.Contains("Requests (k)", texts);
        Assert.Contains("45", texts);
        Assert.Contains("95", texts);
        Assert.Contains("210", texts);
        Assert.Contains("Satisfaction (%)", texts);
    }

    [Fact]
    public void DashboardLibrary_SmallMultiplesAndStatusTimelineMatchOfficialStructure()
    {
        List<DashboardLibrary.SeriesSpec> series =
        [
            new("US-East", [420, 460, 495, 510, 540], [], null, [], []),
            new("EU-West", [310, 330, 345, 360, 375], [], null, [], []),
            new("AP-South", [180, 205, 230, 250, 285], [], null, [], [])
        ];
        var (areaMin, areaMax) = DashboardLibrary.ComputeSmallMultiplesDomain(series, "area", false);
        Assert.Equal(0, areaMin);
        Assert.Equal(600, areaMax);

        var (lineMin, lineMax) = DashboardLibrary.ComputeSmallMultiplesDomain(series, "line", false);
        Assert.True(lineMin >= 100);
        Assert.Equal(600, lineMax);

        Assert.Equal(75.0, DashboardLibrary.ComputeStatusTimelineUptime(["good", "good", "warning", "good", null]));
        Assert.Equal(50.0, DashboardLibrary.ComputeStatusTimelineUptime(["good", "bad", "warning", "good"]));

        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Multiples & Uptime", [
                Row([
                  Card("Regional Requests", [
                    SmallMultiples(
                      ["Mon", "Tue", "Wed", "Thu", "Fri"],
                      [
                        Series("US-East", [420, 460, 495, 510, 540]),
                        Series("EU-West", [310, 330, 345, 360, 375]),
                        Series("AP-South", [180, 205, 230, 250, 285])
                      ],
                      "area",
                      "number",
                      3
                    )
                  ], "half"),
                  Card("Service Uptime", [
                    StatusTimeline(
                      ["API Gateway", "API Gateway", "API Gateway", "API Gateway", "Auth", "Auth", "Auth", "Auth", "Workers", "Workers", "Workers", "Workers"],
                      ["D-3", "D-2", "D-1", "Today", "D-3", "D-2", "D-1", "Today", "D-3", "D-2", "D-1", "Today"],
                      ["good", "good", "warning", "good", "good", "good", "good", "good", "good", "bad", "warning", "good"]
                    )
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
        var tooltipOverlays = 0;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2 && g.Children[1] is global::Avalonia.Controls.Canvas)
                tooltipOverlays++;
            if (ctrl is global::Avalonia.Controls.TextBlock tb && !string.IsNullOrEmpty(tb.Text))
                texts.Add(tb.Text);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        // 3 SmallMultiples tile plots + 3 StatusTimeline service strips = 6 interactive tooltip overlays
        Assert.Equal(6, tooltipOverlays);
        Assert.Contains("Mon", texts);
        Assert.Contains("Fri", texts);
        Assert.Contains("540", texts);
        Assert.Contains("375", texts);
        Assert.Contains("285", texts);
        Assert.Contains("No data", texts);
        Assert.Contains("Uptime", texts);
        Assert.Contains("75.0%", texts);
        Assert.Contains("100.0%", texts);
        Assert.Contains("50.0%", texts);

        var belowPos = DashboardLibrary.ComputeFloatingTooltipPosition(
            new global::Avalonia.Point(80, 35),
            new global::Avalonia.Size(184, 72),
            new global::Avalonia.Size(150, 84),
            preferBelow: true);
        Assert.Equal(49, belowPos.Y);
    }

    [Fact]
    public void DashboardLibrary_BarsDefaultsToHorizontalWhenOrientationOmitted()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Tickets", [
                Row([
                  Card("Tickets by product area", [
                    Bars(["Billing", "Login", "Reports", "Integrations", "Mobile app", "Search"], [Series("Tickets", [58, 44, 37, 29, 16, 12])], "number")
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

        global::Avalonia.Controls.Control? barsPlot = null;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Grid g && g.ZIndex == 50 && g.Children.Count == 2)
                barsPlot = g.Children[0];
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);
        Assert.NotNull(barsPlot);
        barsPlot!.Measure(new global::Avalonia.Size(420, double.PositiveInfinity));
        // Horizontal default grows with label count (6 * 38 + 28 = 256) whereas explicit vertical is fixed 220
        Assert.Equal(256, barsPlot.DesiredSize.Height);

        var abovePos = DashboardLibrary.ComputeFloatingTooltipPosition(
            new global::Avalonia.Point(160, 120),
            new global::Avalonia.Size(184, 72),
            new global::Avalonia.Size(420, 256),
            preferAbove: true);
        Assert.Equal(34, abovePos.Y);
    }

    [Fact]
    public void DashboardLibrary_PointMapRendersSizeKeyInteractiveGroupsAndPlacesRankedList()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Maps", [
                Row([
                  Card("US Edge POPs (US PointMap)", [
                    PointMap(
                      "us",
                      ["Ashburn", "San Jose", "Chicago", "Dallas", "Seattle", "Miami"],
                      [39.04, 37.34, 41.88, 32.78, 47.61, 25.76],
                      [-77.49, -121.89, -87.63, -96.80, -122.33, -80.19],
                      [1240, 980, 760, 640, 590, 420],
                      "number",
                      null,
                      null,
                      ["East", "West", "Central", "Central", "West", "East"],
                      "POPs"
                    )
                  ], "full")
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
        var hasSortToggleButton = false;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Button btn &&
                string.Equals(global::Avalonia.Automation.AutomationProperties.GetName(btn), "Highest first. Switch to lowest first", StringComparison.Ordinal))
                hasSortToggleButton = true;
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

        // Dual hover tooltip overlays: PointGeoCanvas + Places RankedList
        Assert.Equal(2, tooltipOverlayCount);
        Assert.True(hasSortToggleButton);
        Assert.Contains("Places", texts);
        Assert.Contains("East", texts);
        Assert.Contains("West", texts);
        Assert.Contains("Central", texts);
        Assert.Contains("POPs", texts);
        // Graduated size key displays min, median, max formatted values
        Assert.Contains("420", texts);
        Assert.Contains("760", texts);
        Assert.Contains("1,240", texts);

        // Tooltip avoids overlapping pointer: flips left of cursor even past narrow side-panel edge
        var leftSideTip = DashboardLibrary.ComputeFloatingTooltipPosition(
            new global::Avalonia.Point(100, 32),
            new global::Avalonia.Size(184, 72),
            new global::Avalonia.Size(240, 276));
        Assert.True(leftSideTip.X + 184 <= 100);
        Assert.Equal(-98, leftSideTip.X);
    }

    [Fact]
    public void DashboardLibrary_GeoMapRendersViewSwitchRampKeyAndTopStatesRankedList()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("US Operations", [
                Row([
                  Card("Active Customers by State (US GeoMap)", [
                    GeoMap(
                      "us",
                      ["CA", "NY", "TX", "WA", "MA", "IL", "FL", "CO"],
                      [1840, 1420, 1180, 940, 780, 690, 610, 480],
                      "number",
                      [1690, 1310, 1050, 860, 740, 650, 560, 440],
                      "up",
                      8,
                      "total"
                    )
                  ], "full")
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
        var hasSortToggleButton = false;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Button btn &&
                string.Equals(global::Avalonia.Automation.AutomationProperties.GetName(btn), "Highest first. Switch to lowest first", StringComparison.Ordinal))
                hasSortToggleButton = true;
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

        // Dual hover tooltip overlays: GeoChoroplethCanvas + Top states RankedList
        Assert.Equal(2, tooltipOverlayCount);
        Assert.True(hasSortToggleButton);
        Assert.Contains("Show", texts);
        Assert.Contains("Count", texts);
        Assert.Contains("% of total", texts);
        Assert.Contains("Top states", texts);
        Assert.Contains("6.05%", texts);
        Assert.Contains("23.17%", texts);
    }

    [Fact]
    public void DashboardLibrary_TableWrapsInHorizontalScrollViewerForNarrowScreens()
    {
        var lib = DashboardLibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);
        var res = engine.Update("""
            root = Dashboard([
              Section("Account Health", [
                Row([
                  Card("Top Accounts", [
                    Table([
                      Column("Account", ["Acme Global", "Northwind Co", "Globex Inc"], "primary"),
                      Column("ARR", [124000, 92000, 68500], "number", "currency-compact", null, null, "sum"),
                      Column("Trend", [[10, 12, 14, 18], [8, 10, 12, 15], [16, 13, 11, 10]], "sparkline"),
                      Column("Health", ["good", "good", "warning"], "badge", null, { good: "good", warning: "warning" })
                    ], 10, true)
                  ], "full")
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

        global::Avalonia.Controls.ScrollViewer? tableScroll = null;
        var hasScrollLeft = false;
        var hasScrollRight = false;
        void Walk(global::Avalonia.Controls.Control ctrl)
        {
            if (ctrl is global::Avalonia.Controls.Button btn)
            {
                var name = global::Avalonia.Automation.AutomationProperties.GetName(btn);
                if (name == "Scroll left") hasScrollLeft = true;
                else if (name == "Scroll right") hasScrollRight = true;
            }
            if (ctrl is global::Avalonia.Controls.ScrollViewer sv)
                tableScroll = sv;
            if (ctrl is global::Avalonia.Controls.ContentControl cc && cc.Content is global::Avalonia.Controls.Control inner)
                Walk(inner);
            if (ctrl is global::Avalonia.Controls.Decorator dec && dec.Child is global::Avalonia.Controls.Control dc)
                Walk(dc);
            if (ctrl is global::Avalonia.Controls.Panel pnl)
                foreach (var ch in pnl.Children) Walk(ch);
        }
        Walk(rootBorder);

        Assert.NotNull(tableScroll);
        Assert.Equal(global::Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden, tableScroll!.HorizontalScrollBarVisibility);
        Assert.Equal(global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, tableScroll.VerticalScrollBarVisibility);
        Assert.True(hasScrollLeft && hasScrollRight);
        var tableGrid = Assert.IsType<global::Avalonia.Controls.Grid>(tableScroll.Content);
        Assert.Equal(4, tableGrid.ColumnDefinitions.Count);
        Assert.All(tableGrid.ColumnDefinitions, col => Assert.True(col.Width.IsAuto));
    }

    [Fact]
    public void DashboardLibrary_CardHeaderPanelWrapsControlsBelowTitleOnNarrowScreens()
    {
        var title = new global::Avalonia.Controls.Border { Width = 190, Height = 20 };
        var controls = new global::Avalonia.Controls.Border { Width = 260, Height = 28 };
        var header = new DashboardLibrary.CardHeaderPanel(title, controls);

        // Narrow (340px): 190 + 12 + 260 > 340 -> stacks vertically (20 + 8 + 28 = 56)
        header.Measure(new global::Avalonia.Size(340, double.PositiveInfinity));
        Assert.Equal(56, header.DesiredSize.Height);
        header.Arrange(new global::Avalonia.Rect(0, 0, 340, 56));
        Assert.Equal(0, title.Bounds.Y);
        Assert.Equal(28, controls.Bounds.Y);

        // Wide (640px): 190 + 12 + 260 <= 640 -> side-by-side (height = 28)
        header.Measure(new global::Avalonia.Size(640, double.PositiveInfinity));
        Assert.Equal(28, header.DesiredSize.Height);
        header.Arrange(new global::Avalonia.Rect(0, 0, 640, 28));
        Assert.Equal(640 - 260, controls.Bounds.X);
        Assert.Equal(0, controls.Bounds.Y);
    }

    [Fact]
    public void DashboardLibrary_GeoLayoutPanelStacksVerticallyOnNarrowScreens()
    {
        var mapCol = new global::Avalonia.Controls.Border { Height = 200 };
        var sidePanel = new global::Avalonia.Controls.Border
        {
            Height = 160,
            BorderThickness = new global::Avalonia.Thickness(1, 0, 0, 0),
            Padding = new global::Avalonia.Thickness(16, 0, 0, 0)
        };
        var panel = new DashboardLibrary.GeoLayoutPanel(mapCol, sidePanel, riseUnderLegend: true);

        // Narrow (360px < 560px): stacks vertically (200 + 16 + 160 = 376) and clears left border/padding/margin
        panel.Measure(new global::Avalonia.Size(360, double.PositiveInfinity));
        Assert.Equal(376, panel.DesiredSize.Height);
        panel.Arrange(new global::Avalonia.Rect(0, 0, 360, 376));
        Assert.Equal(0, mapCol.Bounds.Y);
        Assert.Equal(216, sidePanel.Bounds.Y);
        Assert.Equal(360, sidePanel.Bounds.Width);
        Assert.Equal(default, sidePanel.BorderThickness);
        Assert.Equal(default, sidePanel.Padding);
        Assert.Equal(default, sidePanel.Margin);

        // Wide (640px >= 560px): side-by-side 1.65 : 1.0 with 16px gap and restored divider/padding/negative top margin
        panel.Measure(new global::Avalonia.Size(640, double.PositiveInfinity));
        panel.Arrange(new global::Avalonia.Rect(0, 0, 640, panel.DesiredSize.Height));
        Assert.Equal(0, mapCol.Bounds.Y);
        Assert.True(sidePanel.Bounds.X > mapCol.Bounds.Right);
        Assert.Equal(new global::Avalonia.Thickness(1, 0, 0, 0), sidePanel.BorderThickness);
        Assert.Equal(new global::Avalonia.Thickness(16, 0, 0, 0), sidePanel.Padding);
        Assert.Equal(new global::Avalonia.Thickness(0, -28, 0, 0), sidePanel.Margin);
    }

    [Fact]
    public void DashboardLibrary_StandaloneControlsSupportStyledPropertiesWithoutOpenUI()
    {
        var theme = OpenUISharp.Avalonia.Theming.OpenUITheme.Resolve(false);
        var palette = DashboardPalette.Resolve(theme);

        OpenUISharp.Avalonia.Controls.DashboardControlBase[] controls =
        [
            new OpenUISharp.Avalonia.Controls.TimeSeriesChart
            {
                Labels = ["Jan", "Feb", "Mar"],
                Series = [new OpenUISharp.Avalonia.Controls.TimeSeriesItem("MRR", [100.0, 120.0, 145.0])],
                Format = "currency-compact"
            },
            new OpenUISharp.Avalonia.Controls.SmallMultiplesChart
            {
                Labels = ["W1", "W2", "W3"],
                Items = [new OpenUISharp.Avalonia.Controls.SmallMultipleItem("US", [10.0, 20.0, 30.0])]
            },
            new OpenUISharp.Avalonia.Controls.StatusTimelineChart
            {
                Labels = ["API"],
                Periods = ["Mon", "Tue"],
                States = ["up", "degraded"]
            },
            new OpenUISharp.Avalonia.Controls.HorizontalBarsChart
            {
                Labels = ["Core", "AI"],
                Series = [new OpenUISharp.Avalonia.Controls.TimeSeriesItem("Rev", [300.0, 180.0])]
            },
            new OpenUISharp.Avalonia.Controls.DistributionChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.DistributionEntry("Auth", 10, 20, 38, 60, 120)],
                Format = "duration-ms"
            },
            new OpenUISharp.Avalonia.Controls.DumbbellChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.DumbbellEntry("Checkout", 42.0, 18.4)],
                Format = "duration-sec",
                GoodWhen = "down"
            },
            new OpenUISharp.Avalonia.Controls.IntervalsChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.IntervalEntry("Hero CTA", 0.048, 0.015, 0.081)],
                Format = "percent"
            },
            new OpenUISharp.Avalonia.Controls.LeaderboardChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.RankedEntry("US", 482000, 435000)],
                Format = "currency-compact"
            },
            new OpenUISharp.Avalonia.Controls.DonutChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.SliceEntry("Direct", 120)],
                CenterLabel = "Total"
            },
            new OpenUISharp.Avalonia.Controls.SegmentedBarChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.SegmentEntry("Core", 65), new OpenUISharp.Avalonia.Controls.SegmentEntry("AI", 35)],
                Format = "percent"
            },
            new OpenUISharp.Avalonia.Controls.TreemapChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.TreemapEntry("Compute", 64000, "Infra")],
                Format = "currency-compact"
            },
            new OpenUISharp.Avalonia.Controls.WaterfallChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.WaterfallEntry("Start", 420000), new OpenUISharp.Avalonia.Controls.WaterfallEntry("New", 48000)],
                Format = "currency-compact",
                EndLabel = "End"
            },
            new OpenUISharp.Avalonia.Controls.FunnelChart
            {
                Items = [new OpenUISharp.Avalonia.Controls.FunnelEntry("Visit", 10000), new OpenUISharp.Avalonia.Controls.FunnelEntry("Signup", 2500)]
            },
            new OpenUISharp.Avalonia.Controls.FlowChart
            {
                Links = [new OpenUISharp.Avalonia.Controls.FlowLinkEntry("Organic", "Signup", 1200)]
            },
            new OpenUISharp.Avalonia.Controls.CohortsChart
            {
                Cohorts = ["Aug"],
                Periods = ["M0", "M1"],
                Values = [1.0, 0.78]
            },
            new OpenUISharp.Avalonia.Controls.HeatmapChart
            {
                Rows = ["Mon"],
                Columns = ["09:00", "13:00"],
                Values = [140.0, 320.0]
            },
            new OpenUISharp.Avalonia.Controls.ScatterChart
            {
                Points = [new OpenUISharp.Avalonia.Controls.ScatterPointEntry("Auth", 18, 42, 120, "Core")]
            },
            new OpenUISharp.Avalonia.Controls.GeoMapControl
            {
                Region = "world",
                Items = [new OpenUISharp.Avalonia.Controls.GeoMapItem("United States", 482000, 435000)],
                Format = "currency-compact"
            },
            new OpenUISharp.Avalonia.Controls.PointMapControl
            {
                Region = "us",
                Points = [new OpenUISharp.Avalonia.Controls.PointMapItem("NYC", 40.71, -74.01, 380, 355, "Hub")]
            }
        ];

        foreach (var ctrl in controls)
        {
            var built = ctrl.BuildContent(palette);
            Assert.NotNull(built);
        }

        // Verify property mutation triggers rebuild cleanly
        var waterfall = (OpenUISharp.Avalonia.Controls.WaterfallChart)controls[11];
        waterfall.Child = waterfall.BuildContent(palette);
        waterfall.EndLabel = "End MRR";
        Assert.NotNull(waterfall.Child);

        // Verify IntelligentChartControl and TimerControl parameterless AXAML construction
        var chart = new IntelligentChartControl
        {
            ChartType = "bar",
            SeriesKeys = ["revenue"],
            Rows = [new IntelligentChartRow("Q1", null, new Dictionary<string, double> { ["revenue"] = 120 })]
        };
        Assert.NotNull(chart.Content);

        var timer = new TimerControl { Seconds = 90 };
        Assert.Equal(90, timer.Seconds);
        Assert.NotNull(timer.Content);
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
