using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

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
