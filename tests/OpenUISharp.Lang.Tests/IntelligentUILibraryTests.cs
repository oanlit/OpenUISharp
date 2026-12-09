using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;
using Xunit;

namespace OpenUISharp.Lang.Tests;

[Collection("AvaloniaUI")]
public sealed class IntelligentUILibraryTests
{
    private static readonly string[] Expected52Components =
    [
        // Layout (9)
        "Col", "Row", "Box", "Grid", "Card", "Carousel", "Popover", "Divider", "Spacer",
        // Text (12)
        "Title", "Text", "Caption", "Label", "Badge", "Link", "List", "ListItem", "Markdown", "Quote", "Code", "Math",
        // Inputs (13)
        "Button", "IconButton", "Pressable", "Input", "TextArea", "Select", "SegmentedControl",
        "Slider", "Checkbox", "RadioGroup", "DatePicker", "Timer", "Form",
        // Media and data (5)
        "Image", "Icon", "Table", "Chart", "YouTube",
        // Play (2)
        "Flashcard", "Celebration",
        // Drawing (11)
        "Svg", "Circle", "Ellipse", "Rect", "Line", "Path", "Polyline", "Polygon", "SvgText", "G", "HtmlView"
    ];

    [Fact]
    public void IntelligentUILibrary_RegistersAll52ComponentsAnd59Functions()
    {
        var lib = IntelligentUILibrary.Create();

        Assert.Equal(52, Expected52Components.Length);
        Assert.Equal(52, lib.Schema.Components.Count);
        foreach (var name in Expected52Components)
        {
            Assert.True(lib.Schema.Components.ContainsKey(name), $"Missing official component: {name}");
        }

        Assert.Equal(59, lib.Schema.Functions.Count);
        var prompt = lib.GenerateSystemPrompt();
        Assert.Contains("Svg(", prompt);
        Assert.Contains("Flashcard(", prompt);
        Assert.Contains("Celebration(", prompt);
        Assert.Contains("@Payment", prompt);
        Assert.Contains("@Stats", prompt);
    }

    [Fact]
    public void ListFunctions_WorkAsExpected()
    {
        var engine = new OpenUIEngine(IntelligentUILibrary.Create().Schema);
        var res = engine.Update("""
            root = Box([
              Text(@Join(@Append([1, 2], 3), ",")),
              Text(@Join(@Prepend([2, 3], 1), ",")),
              Text(@Join(@Concat([1, 2], [3, 4]), ",")),
              Text(@Join(@Remove(["a", "b", "a"], "a"), ",")),
              Text(@Join(@RemoveAt(["a", "b", "c"], 1), ",")),
              Text(@First(@Update([{ id: 1, name: "old" }], "id", 1, "name", "new")).name),
              Text(@Join(@Toggle(["x", "y"], "x"), ",")),
              Text(@Includes(["a", "b"], "b")),
              Text(@IndexOf(["a", "b", "c"], "c")),
              Text(@Join(@Take([10, 20, 30, 40], 2), ",")),
              Text(@Join(@Slice([10, 20, 30, 40], 1, 3), ",")),
              Text(@Join(@Unique([1, 2, 1, 3, 2]), ",")),
              Text(@Join(@Reverse([1, 2, 3]), ",")),
              Text(@Join(@Range(1, 5, 2), ",")),
              Text(@Join(@Flatten([[1, 2], [3], 4]), ",")),
              Text(@Count(@Chunk([1, 2, 3, 4, 5], 2)))
            ])
            """);

        Assert.Empty(res.Errors);
        var children = Assert.IsType<OpenUIArray>(res.Root!.GetProp("children")).Items;
        string At(int i) => ((OpenUIElement)children[i]).GetString("text")!;

        Assert.Equal("1,2,3", At(0));
        Assert.Equal("1,2,3", At(1));
        Assert.Equal("1,2,3,4", At(2));
        Assert.Equal("b", At(3));
        Assert.Equal("a,c", At(4));
        Assert.Equal("new", At(5));
        Assert.Equal("y", At(6));
        Assert.Equal("true", At(7));
        Assert.Equal("2", At(8));
        Assert.Equal("10,20", At(9));
        Assert.Equal("20,30", At(10));
        Assert.Equal("1,2,3", At(11));
        Assert.Equal("3,2,1", At(12));
        Assert.Equal("1,3", At(13));
        Assert.Equal("1,2,3,4", At(14));
        Assert.Equal("3", At(15));
    }

    [Fact]
    public void MathFinanceAndColorFunctions_WorkAsExpected()
    {
        var engine = new OpenUIEngine(IntelligentUILibrary.Create().Schema);
        var res = engine.Update("""
            root = Box([
              Text(@Pow(2, 8)),
              Text(@Sqrt(81)),
              Text(@Clamp(150, 0, 100)),
              Text(@Percent(25, 200)),
              Text(@Lerp(10, 20, 0.25)),
              Text(@Join(@Allocate(100, [50, 30, 20]), ",")),
              Text(@Round(@Payment(200000, 6 / 12, 360), 2)),
              Text(@Round(@Convert(100, "c", "f"), 1)),
              Text(@Round(@Convert(1, "km", "m"), 0)),
              Text(@MixColor("#000000", "#FFFFFF", 0.5))
            ])
            """);

        Assert.Empty(res.Errors);
        var children = Assert.IsType<OpenUIArray>(res.Root!.GetProp("children")).Items;
        string At(int i) => ((OpenUIElement)children[i]).GetString("text")!;

        Assert.Equal("256", At(0));
        Assert.Equal("9", At(1));
        Assert.Equal("100", At(2));
        Assert.Equal("12.5", At(3));
        Assert.Equal("12.5", At(4));
        Assert.Equal("50,30,20", At(5));
        Assert.Equal("1199.1", At(6));
        Assert.Equal("212", At(7));
        Assert.Equal("1000", At(8));
        Assert.Equal("#808080", At(9));
    }

    [Fact]
    public void StringAndDateFunctions_WorkAsExpected()
    {
        var engine = new OpenUIEngine(IntelligentUILibrary.Create().Schema);
        var res = engine.Update("""
            root = Box([
              Text(@Format(1234.5, "currency", "USD")),
              Text(@Format(2500000, "compact")),
              Text(@Plural(3, "item")),
              Text(@Pad("7", 3, "0")),
              Text(@Upper("abc")),
              Text(@Lower("XYZ")),
              Text(@Trim("  hi  ")),
              Text(@Capitalize("openui")),
              Text(@Join(@Split("a-b-c", "-"), "|")),
              Text(@Replace("foo bar foo", "foo", "baz")),
              Text(@Duration(3665)),
              Text(@Default("", "fallback")),
              Text(@AddDays("2026-01-10", 5)),
              Text(@AddMonths("2026-01-15", 2)),
              Text(@DaysBetween("2026-01-01", "2026-01-11")),
              Text(@StartOf("2026-03-18", "month"))
            ])
            """);

        Assert.Empty(res.Errors);
        var children = Assert.IsType<OpenUIArray>(res.Root!.GetProp("children")).Items;
        string At(int i) => ((OpenUIElement)children[i]).GetString("text")!;

        Assert.Equal("$1,234.50", At(0));
        Assert.Equal("2.5M", At(1));
        Assert.Equal("3 items", At(2));
        Assert.Equal("007", At(3));
        Assert.Equal("ABC", At(4));
        Assert.Equal("xyz", At(5));
        Assert.Equal("hi", At(6));
        Assert.Equal("Openui", At(7));
        Assert.Equal("a|b|c", At(8));
        Assert.Equal("baz bar baz", At(9));
        Assert.Equal("1h 1m 5s", At(10));
        Assert.Equal("fallback", At(11));
        Assert.Equal("2026-01-15", At(12));
        Assert.Equal("2026-03-15", At(13));
        Assert.Equal("10", At(14));
        Assert.Equal("2026-03-01", At(15));
    }

    [Fact]
    public void AnalyticsFunctions_WorkAsExpected()
    {
        var engine = new OpenUIEngine(IntelligentUILibrary.Create().Schema);
        var res = engine.Update("""
            sales = [
              { region: "NA", rev: 100, date: "2026-01-05" },
              { region: "APAC", rev: 200, date: "2026-01-18" },
              { region: "NA", rev: 150, date: "2026-02-02" }
            ]
            grouped = @GroupBy(sales, "region", "rev", "sum")
            top1 = @Top(grouped, "value", 1)
            cum = @Cumulative([10, 20, 30])
            ma = @MovingAvg([10, 20, 30, 40], "", 2)
            chg = @Change(120, 100)
            st = @Stats([10, 20, 30, 40])
            bkt = @Bucket(sales, "date", "month", "rev", "sum")
            hist = @Histogram([1, 2, 3, 8, 9, 10], 2)

            root = Box([
              Text(@First(top1).key + ":" + @First(top1).value),
              Text(@Join(cum, ",")),
              Text(@Join(ma, ",")),
              Text(chg),
              Text(st.count + "/" + st.mean + "/" + st.median),
              Text(@First(bkt).key + ":" + @First(bkt).value),
              Text(@Count(hist))
            ])
            """);

        Assert.Empty(res.Errors);
        var children = Assert.IsType<OpenUIArray>(res.Root!.GetProp("children")).Items;
        string At(int i) => ((OpenUIElement)children[i]).GetString("text")!;

        Assert.Equal("NA:250", At(0));
        Assert.Equal("10,30,60", At(1));
        Assert.Equal("10,15,25,35", At(2));
        Assert.Equal("20", At(3));
        Assert.Equal("4/25/25", At(4));
        Assert.Equal("2026-01:300", At(5));
        Assert.Equal("2", At(6));
    }

    [Fact]
    public void IntelligentUI_SvgChartAndPlayBindings_EvaluateCleanly()
    {
        var engine = new OpenUIEngine(IntelligentUILibrary.Create().Schema);
        var res = engine.Update("""
            $level = 50
            $ans = "ok"
            root = Col([
              Svg([Circle(50, 50, $level / 2, "accent")], "0 0 100 100"),
              Slider($level, 0, 100, 5, "Level", "%"),
              Celebration($ans == "ok")
            ])
            """);

        Assert.Empty(res.Errors);
        var children = Assert.IsType<OpenUIArray>(res.Root!.GetProp("children")).Items;

        var svg = Assert.IsType<OpenUIElement>(children[0]);
        Assert.Equal("Svg", svg.TypeName);
        var circle = Assert.IsType<OpenUIElement>(Assert.IsType<OpenUIArray>(svg.GetProp("children")).Items[0]);
        Assert.Equal(25d, circle.GetNumber("r"));

        var slider = Assert.IsType<OpenUIElement>(children[1]);
        var binding = Assert.IsType<OpenUIBinding>(slider.GetProp("value"));
        Assert.Equal("$level", binding.StateName);
        Assert.Equal(50d, binding.CurrentValue.ToNumber());

        var celebration = Assert.IsType<OpenUIElement>(children[2]);
        Assert.True(celebration.GetBool("when"));
    }

    [Fact]
    public void AllSharedDemoPresets_ParseAndEvaluateWithZeroErrors()
    {
        var presetsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples", "shared-presets.json"));
        Assert.True(File.Exists(presetsPath), $"Expected shared presets at {presetsPath}");

        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(presetsPath));
        var schema = IntelligentUILibrary.Create().Schema;
        var seenComponents = new HashSet<string>(StringComparer.Ordinal);
        var count = 0;

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var name = item.GetProperty("name").GetString()!;
            var code = item.GetProperty("code").GetString()!;
            var engine = new OpenUIEngine(schema);
            var res = engine.Update(code, isStreaming: false);

            Assert.True(res.Errors.Count == 0, $"Preset '{name}' had errors: {string.Join("; ", res.Errors.Select(e => e.Message))}");
            Assert.NotNull(res.Root);
            CollectComponentNames(res.Root, seenComponents);
            count++;
        }

        Assert.Equal(7, count);
        foreach (var expected in Expected52Components)
        {
            Assert.True(seenComponents.Contains(expected), $"Expected component '{expected}' to be showcased in shared-presets.json");
        }
    }

    private static void CollectComponentNames(OpenUIValue? node, HashSet<string> seen)
    {
        switch (node)
        {
            case OpenUIElement el:
                seen.Add(el.TypeName);
                foreach (var prop in el.Props.Values)
                {
                    CollectComponentNames(prop, seen);
                }
                foreach (var arg in el.PositionalArgs)
                {
                    CollectComponentNames(arg, seen);
                }
                break;
            case OpenUIArray arr:
                foreach (var item in arr.Items)
                {
                    CollectComponentNames(item, seen);
                }
                break;
            case OpenUIObject obj:
                foreach (var value in obj.Properties.Values)
                {
                    CollectComponentNames(value, seen);
                }
                break;
        }
    }

    [Fact]
    public void PartialStateChange_PreservesStructuralEqualityOfUnrelatedSubtrees()
    {
        var schema = IntelligentUILibrary.Create().Schema;
        var engine = new OpenUIEngine(schema);
        const string source = """
            $seconds = 90
            root = Col([
              Flashcard("Front", "Back", "Hint"),
              Card([Timer($seconds, "Sprint"), Caption("Left: " + @Duration($seconds))])
            ])
            """;

        var first = engine.Update(source);
        engine.State.Set("$seconds", OpenUIValue.FromNumber(89));
        var second = engine.CurrentResult;

        var firstChildren = Assert.IsType<OpenUIArray>(first.Root!.GetProp("children")).Items;
        var secondChildren = Assert.IsType<OpenUIArray>(second.Root!.GetProp("children")).Items;

        // Unrelated Flashcard subtree remains structurally identical -> skipped during reconciliation
        Assert.True(OpenUIValueComparer.DeepEquals(firstChildren[0], secondChildren[0]));
        // Timer card changed -> reconciled selectively
        Assert.False(OpenUIValueComparer.DeepEquals(firstChildren[1], secondChildren[1]));
    }

    [Fact]
    public void ReconcilePanel_HandlesShiftedChildrenWhenSiblingBecomesNullWithoutParentError()
    {
        var lib = IntelligentUILibrary.Create();
        var engine = new OpenUIEngine(lib.Schema);

        // Simulate switching from 5 cards (none null) to 5 entries where slot 3 (Celebration) renders null
        var panel = new global::Avalonia.Controls.StackPanel();
        var ctx = new OpenUISharp.Avalonia.Rendering.OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUISharp.Avalonia.Theming.OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? lib.Render(el, c) : null,
            (_, _) => Task.CompletedTask);

        // Step 1: 5 elements, all non-null
        var res1 = engine.Update("""
            $show = true
            root = Col([
              Card([Title("A")]),
              Card([Title("B")]),
              Card([Title("C")]),
              Celebration($show),
              Card([Title("E")])
            ])
            """);
        ctx.ReconcilePanel(panel, res1.Root!.GetProp("children"));
        Assert.Equal(5, panel.Children.Count);

        // Step 2: Slot 3 becomes null -> slot 4 shifts into position 3 without throwing visual parent error
        engine.State.Set("$show", OpenUIValue.False);
        var res2 = engine.CurrentResult;
        ctx.ReconcilePanel(panel, res2.Root!.GetProp("children"));
        Assert.Equal(4, panel.Children.Count);
    }

    [Fact]
    public void MinimalScrollBarTheme_SyncsBothWheelOffsetAndThumbDrag()
    {
        var view = new OpenUISharp.Avalonia.Controls.OpenUIView();
        var theme = (global::Avalonia.Styling.ControlTheme)view.Styles
            .OfType<global::Avalonia.Styling.Style>()
            .SelectMany(s => s.Setters.OfType<global::Avalonia.Styling.Setter>())
            .First(s => s.Value is global::Avalonia.Styling.ControlTheme)
            .Value!;

        var sb = new global::Avalonia.Controls.Primitives.ScrollBar
        {
            Orientation = global::Avalonia.Layout.Orientation.Vertical,
            Minimum = 0,
            Maximum = 1000,
            ViewportSize = 200
        };
        // Stand-in for ScrollViewer.Offset observable bound at Template priority in ScrollBar.AttachToScrollViewer
        var hostRange = new global::Avalonia.Controls.Slider { Minimum = 0, Maximum = 1000 };

        using var sub = sb.Bind(
            global::Avalonia.Controls.Primitives.RangeBase.ValueProperty,
            global::Avalonia.AvaloniaObjectExtensions.GetObservable(
                hostRange,
                global::Avalonia.Controls.Primitives.RangeBase.ValueProperty),
            global::Avalonia.Data.BindingPriority.Template);

        sb.Theme = theme;
        sb.Template = (global::Avalonia.Controls.Templates.IControlTemplate)theme.Setters
            .OfType<global::Avalonia.Styling.Setter>()
            .First(s => s.Property == global::Avalonia.Controls.Primitives.TemplatedControl.TemplateProperty)
            .Value!;
        sb.ApplyTemplate();

        var track = typeof(global::Avalonia.Controls.Primitives.ScrollBar)
            .GetProperty("Track", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(sb) as global::Avalonia.Controls.Primitives.Track;
        Assert.NotNull(track);

        // 1. Wheel / offset change propagates host -> ScrollBar -> Track
        hostRange.Value = 240;
        Assert.Equal(240, sb.Value);
        Assert.Equal(240, track!.Value);

        // 2. Thumb drag on Track updates ScrollBar.Value via SetCurrentValue (does NOT clobber Template binding)
        track.SetCurrentValue(global::Avalonia.Controls.Primitives.Track.ValueProperty, 600.0);
        Assert.Equal(600, sb.Value);

        // 3. Subsequent wheel / offset change STILL updates ScrollBar -> Track
        hostRange.Value = 480;
        Assert.Equal(480, sb.Value);
        Assert.Equal(480, track.Value);
    }

    [Fact]
    public void Row_ShrinksAndWrapsLongColBesideIcon_WithoutClipping()
    {
        var library = IntelligentUILibrary.Create();
        var engine = new OpenUIEngine(library.Schema);
        var eval = engine.Update("""root = Row([], 3, "center")""", isStreaming: false);
        Assert.Empty(eval.Errors);

        var ctx = new OpenUISharp.Avalonia.Rendering.OpenUIRenderContext(
            engine,
            isStreaming: false,
            OpenUISharp.Avalonia.Theming.OpenUITheme.Light,
            (val, c) => val is OpenUIElement el ? library.Render(el, c) : null,
            (_, _) => Task.CompletedTask);
        var rowPanel = Assert.IsAssignableFrom<global::Avalonia.Controls.Panel>(library.Render(eval.Root!, ctx));

        var iconBox = new global::Avalonia.Controls.Border { Width = 24, Height = 24 };
        var wrappingContent = new WrappingStubControl(naturalWidth: 235, singleLineHeight: 16, wrappedHeight: 34, wrapThreshold: 215);
        var colStack = new global::Avalonia.Controls.StackPanel
        {
            Orientation = global::Avalonia.Layout.Orientation.Vertical,
            Children = { wrappingContent }
        };
        rowPanel.Children.Add(iconBox);
        rowPanel.Children.Add(colStack);

        // Card inner width = 224: fixed icon (24) + gap (12) leaves 188px (< 215 threshold),
        // so OpenUIRowPanel must shrink & re-measure Col to wrap cleanly instead of clipping horizontally.
        rowPanel.Measure(new global::Avalonia.Size(224, 1000));
        rowPanel.Arrange(new global::Avalonia.Rect(0, 0, 224, rowPanel.DesiredSize.Height));

        Assert.True(colStack.Bounds.Width <= 188.5, $"Expected Col to shrink <= 188px beside icon, got {colStack.Bounds.Width}");
        Assert.Equal(34, rowPanel.DesiredSize.Height);
        Assert.Equal(34, colStack.Bounds.Height);
    }

    [Fact]
    public void MediaAndSvgPreset_HasAlignedIconsNeutralInfoWashAndViewBox()
    {
        // 1. All icons used in header/modeGrid/Link have crisp 24x24 Lucide vector paths (no ◆ fallback)
        Assert.True(OpenUIControlChrome.HasLucideIcon("rotate-cw"));
        Assert.True(OpenUIControlChrome.HasLucideIcon("refresh-cw"));
        Assert.True(OpenUIControlChrome.HasLucideIcon("sparkles"));
        Assert.True(OpenUIControlChrome.HasLucideIcon("globe"));
        Assert.True(OpenUIControlChrome.HasLucideIcon("arrow-up-right"));

        // 2. "info" background resolves to neutral 6% ink wash matching tokens.infoSoft (not blue InfoBg)
        var lightInfoBg = OpenUISharp.Avalonia.Theming.OpenUITheme.Light.ResolveBackgroundColor("info", global::Avalonia.Media.Colors.Transparent);
        Assert.Equal(global::Avalonia.Media.Color.FromArgb(15, 0x17, 0x17, 0x17), lightInfoBg);

        // 3. Preset 7 Svg & SvgText & Pressable evaluate cleanly with exact ViewBox/SvgText positional args
        var presetsPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "samples", "shared-presets.json"));
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(presetsPath));
        var preset = doc.RootElement.EnumerateArray().Last();
        var code = preset.GetProperty("code").GetString()!;

        var library = IntelligentUILibrary.Create();
        var engine = new OpenUIEngine(library.Schema);
        var eval = engine.Update(code, isStreaming: false);
        Assert.Empty(eval.Errors);

        var svgNode = FindFirstElement(eval.Root!, "Svg");
        Assert.NotNull(svgNode);
        Assert.Equal("0 0 320 144", svgNode!.GetString("viewBox"));

        var svgTextNode = FindFirstElement(svgNode, "SvgText");
        Assert.NotNull(svgTextNode);
        Assert.Equal("0 deg", svgTextNode!.GetString("text"));
        Assert.Equal(160, svgTextNode.GetNumber("x"));
        Assert.Equal(124, svgTextNode.GetNumber("y"));

        // 4. AsyncImageControl computes responsive height from available width / aspectRatio (and defaults invalid/missing ratio to 1.5)
        var widescreen = new AsyncImageControl(string.Empty, "Preview", 1.78, OpenUISharp.Avalonia.Theming.OpenUITheme.Light.RadiusMd, "cover", OpenUISharp.Avalonia.Theming.OpenUITheme.Light);
        widescreen.Measure(new global::Avalonia.Size(267, 1000));
        Assert.Equal(267, widescreen.DesiredSize.Width, precision: 2);
        Assert.Equal(150, widescreen.DesiredSize.Height, precision: 2);

        var defaultRatio = new AsyncImageControl(string.Empty, "Fallback", null, OpenUISharp.Avalonia.Theming.OpenUITheme.Light.RadiusLg, "cover", OpenUISharp.Avalonia.Theming.OpenUITheme.Light);
        defaultRatio.Measure(new global::Avalonia.Size(300, 1000));
        Assert.Equal(300, defaultRatio.DesiredSize.Width, precision: 2);
        Assert.Equal(200, defaultRatio.DesiredSize.Height, precision: 2);
    }

    private sealed class WrappingStubControl(double naturalWidth, double singleLineHeight, double wrappedHeight, double wrapThreshold)
        : global::Avalonia.Controls.Control
    {
        protected override global::Avalonia.Size MeasureOverride(global::Avalonia.Size availableSize)
        {
            if (availableSize.Width < wrapThreshold)
                return new global::Avalonia.Size(Math.Max(0, availableSize.Width), wrappedHeight);
            return new global::Avalonia.Size(Math.Min(naturalWidth, availableSize.Width), singleLineHeight);
        }
    }

    private static OpenUIElement? FindFirstElement(OpenUIValue? node, string typeName)
    {
        switch (node)
        {
            case OpenUIElement el:
                if (el.TypeName == typeName) return el;
                foreach (var prop in el.Props.Values)
                {
                    if (FindFirstElement(prop, typeName) is { } found) return found;
                }
                foreach (var arg in el.PositionalArgs)
                {
                    if (FindFirstElement(arg, typeName) is { } found) return found;
                }
                break;
            case OpenUIArray arr:
                foreach (var item in arr.Items)
                {
                    if (FindFirstElement(item, typeName) is { } found) return found;
                }
                break;
            case OpenUIObject obj:
                foreach (var val in obj.Properties.Values)
                {
                    if (FindFirstElement(val, typeName) is { } found) return found;
                }
                break;
        }
        return null;
    }
}
