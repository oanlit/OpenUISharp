using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Media;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.BuiltIn;

internal sealed class DashboardPalette
{
    public bool IsDark { get; }
    public Color Page { get; }
    public Color Surface { get; }
    public Color SurfaceSubtle { get; }
    public Color Border { get; }
    public Color BorderStrong { get; }
    public Color Ink { get; }
    public Color InkSecondary { get; }
    public Color InkMuted { get; }
    public Color GridLine { get; }
    public Color Accent { get; }
    public Color AccentInk { get; }
    public Color MutedMark { get; }
    public Color Good { get; }
    public Color GoodMark { get; }
    public Color Bad { get; }
    public Color BadMark { get; }
    public Color Warning { get; }
    public Color WarningSoft { get; }
    public Color WarningMark { get; }
    public Color Info { get; }
    public Color NeutralSoft { get; }
    public Color MapLand { get; }
    public Color[] Series { get; }
    public Color[] Seq { get; }
    public Color[] SeqInk { get; }
    public Color[] Div { get; }
    public Color[] DivInk { get; }

    public Color SeriesAt(int index) => Series[Math.Abs(index) % Series.Length];

    private DashboardPalette(bool isDark)
    {
        IsDark = isDark;
        if (isDark)
        {
            Page = Color.Parse("#141414");
            Surface = Color.Parse("#151515");
            SurfaceSubtle = Color.Parse("#0AFFFFFF");
            Border = Color.Parse("#14FFFFFF");
            BorderStrong = Color.Parse("#1FFFFFFF");
            Ink = Color.Parse("#FAFAFA");
            InkSecondary = Color.Parse("#9EFAFAFA");
            InkMuted = Color.Parse("#80FAFAFA");
            GridLine = Color.Parse("#0AFFFFFF");
            Accent = Color.Parse("#FAFAFA");
            AccentInk = Color.Parse("#0D0D0D");
            MutedMark = Color.Parse("#4DFAFAFA");
            Good = Color.Parse("#7FE0B1");
            GoodMark = Color.Parse("#2CE98A");
            Bad = Color.Parse("#F1838C");
            BadMark = Color.Parse("#EA4E58");
            Warning = Color.Parse("#FFD84D");
            WarningSoft = Color.Parse("#29FFC700");
            WarningMark = Color.Parse("#FFC700");
            Info = Color.Parse("#8FBCF7");
            NeutralSoft = Color.Parse("#0FFFFFFF");
            MapLand = Color.Parse("#232323");
            Series =
            [
                Color.Parse("#7B72F2"), Color.Parse("#16B76F"), Color.Parse("#FFC700"), Color.Parse("#DF507B"),
                Color.Parse("#3894FF"), Color.Parse("#FF8000"), Color.Parse("#B8693A"), Color.Parse("#00CBD9")
            ];
            Seq =
            [
                Color.Parse("#1B1C34"), Color.Parse("#2C2E4E"), Color.Parse("#3E4069"),
                Color.Parse("#515484"), Color.Parse("#6568A1"), Color.Parse("#7A7EBD"),
                Color.Parse("#8F94D9"), Color.Parse("#A6ABF4"), Color.Parse("#BDC3FF")
            ];
            SeqInk = [Ink, Ink, Ink, Ink, Ink, Color.Parse("#0D0D0D"), Color.Parse("#0D0D0D"), Color.Parse("#0D0D0D"), Color.Parse("#0D0D0D")];
            Div =
            [
                Color.Parse("#EB7D98"), Color.Parse("#C2687E"), Color.Parse("#995565"),
                Color.Parse("#73414D"), Color.Parse("#3A3A3C"), Color.Parse("#4B4E79"),
                Color.Parse("#6366A1"), Color.Parse("#7B7FCC"), Color.Parse("#9599F9")
            ];
            DivInk = [Color.Parse("#0D0D0D"), Color.Parse("#0D0D0D"), Ink, Ink, Ink, Ink, Ink, Color.Parse("#0D0D0D"), Color.Parse("#0D0D0D")];
        }
        else
        {
            Page = Color.Parse("#FFFFFF");
            Surface = Color.Parse("#FFFFFF");
            SurfaceSubtle = Color.Parse("#0A000000");
            Border = Color.Parse("#0F000000");
            BorderStrong = Color.Parse("#1A000000");
            Ink = Color.Parse("#0D0D0D");
            InkSecondary = Color.Parse("#A30D0D0D");
            InkMuted = Color.Parse("#850D0D0D");
            GridLine = Color.Parse("#F1F1F1");
            Accent = Color.Parse("#0E0E0E");
            AccentInk = Color.Parse("#FFFFFF");
            MutedMark = Color.Parse("#B4B4B4");
            Good = Color.Parse("#079455");
            GoodMark = Color.Parse("#16B76F");
            Bad = Color.Parse("#C82C37");
            BadMark = Color.Parse("#D03348");
            Warning = Color.Parse("#CD8200");
            WarningSoft = Color.Parse("#1FFFC700");
            WarningMark = Color.Parse("#FFC700");
            Info = Color.Parse("#317CE6");
            NeutralSoft = Color.Parse("#0A000000");
            MapLand = Color.Parse("#EFEFEF");
            Series =
            [
                Color.Parse("#6155E8"), Color.Parse("#16B76F"), Color.Parse("#FFC700"), Color.Parse("#DF507B"),
                Color.Parse("#3894FF"), Color.Parse("#FF8000"), Color.Parse("#A0522D"), Color.Parse("#00CBD9")
            ];
            Seq =
            [
                Color.Parse("#F5F6FF"), Color.Parse("#D9DDFF"), Color.Parse("#C0C5F9"),
                Color.Parse("#A7ACF1"), Color.Parse("#9094E8"), Color.Parse("#797CDD"),
                Color.Parse("#6563D2"), Color.Parse("#5248C6"), Color.Parse("#4229BA")
            ];
            SeqInk = [Ink, Ink, Ink, Ink, Ink, Ink, Colors.White, Colors.White, Colors.White];
            Div =
            [
                Color.Parse("#B32F5B"), Color.Parse("#CA647E"), Color.Parse("#DD92A2"),
                Color.Parse("#EEBFC9"), Color.Parse("#E7E7E7"), Color.Parse("#C6CAF2"),
                Color.Parse("#9FA4E5"), Color.Parse("#7B7ED7"), Color.Parse("#5A56C7")
            ];
            DivInk = [Colors.White, Ink, Ink, Ink, Ink, Ink, Ink, Ink, Colors.White];
        }
    }

    public static readonly DashboardPalette Light = new(false);
    public static readonly DashboardPalette Dark = new(true);
    public static DashboardPalette Resolve(OpenUITheme t) => t.IsDark ? Dark : Light;

    public Color ToneColor(string? tone) => (tone ?? "neutral").ToLowerInvariant() switch
    {
        "good" => Good,
        "bad" => Bad,
        "warning" => Warning,
        "info" => Info,
        _ => InkSecondary
    };

    public Color ToneMarkColor(string? state) => (state ?? string.Empty).ToLowerInvariant() switch
    {
        "good" => GoodMark,
        "warning" => WarningMark,
        "bad" => BadMark,
        _ => BorderStrong
    };

    public Color DeltaColor(string direction, string? goodWhen)
    {
        if (direction == "flat") return InkMuted;
        var gw = (goodWhen ?? "up").ToLowerInvariant();
        if (gw == "neutral") return InkSecondary;
        var isPositive = direction == "up";
        return (gw == "down" ? !isPositive : isPositive) ? Good : Bad;
    }

    public Color SeqColor(double value, double min, double max) =>
        SeqColors(value, min, max).Bg;

    public (Color Bg, Color Fg) SeqColors(double value, double min, double max)
    {
        if (max <= min) return (Seq[4], SeqInk[4]);
        var t = Math.Clamp((value - min) / (max - min), 0, 1);
        var idx = Math.Min(Seq.Length - 1, (int)(t * (Seq.Length - 1) + 0.5));
        return (Seq[idx], SeqInk[idx]);
    }

    public Color DivColor(double value, double midpoint, double maxAbs) =>
        DivColors(value, midpoint, maxAbs).Bg;

    public (Color Bg, Color Fg) DivColors(double value, double midpoint, double maxAbs)
    {
        if (maxAbs <= 0) return (Div[4], DivInk[4]);
        var t = Math.Clamp((value - midpoint) / maxAbs, -1, 1);
        var idx = Math.Clamp((int)Math.Round((t + 1) * 0.5 * (Div.Length - 1)), 0, Div.Length - 1);
        return (Div[idx], DivInk[idx]);
    }
}

internal readonly record struct DashboardFormatSpec(string Type, string Currency, int? Decimals, string Prefix, string Suffix);

internal static class DashboardFormat
{
    public static DashboardFormatSpec Parse(OpenUIValue? val)
    {
        if (val is null or OpenUINull)
            return new("number", "USD", null, "", "");

        if (val is OpenUIString s)
            return new(s.Value.Trim().ToLowerInvariant(), "USD", null, "", "");

        if (val is OpenUIObject obj)
        {
            var type = obj.Get("type") is OpenUINull ? "number" : obj.Get("type").ToDisplayString().Trim().ToLowerInvariant();
            var currency = obj.Get("currency") is OpenUINull ? "USD" : obj.Get("currency").ToDisplayString().Trim().ToUpperInvariant();
            var decVal = obj.Get("decimals");
            int? decimals = decVal is OpenUINumber dn ? (int)Math.Clamp(dn.Value, 0, 6) : null;
            var prefix = obj.Get("prefix") is OpenUINull ? "" : obj.Get("prefix").ToDisplayString();
            var suffix = obj.Get("suffix") is OpenUINull ? "" : obj.Get("suffix").ToDisplayString();
            return new(type, string.IsNullOrWhiteSpace(currency) ? "USD" : currency, decimals, prefix, suffix);
        }

        return new("number", "USD", null, "", "");
    }

    public static string CurrencySymbol(string currency) => currency switch
    {
        "USD" => "$",
        "EUR" => "€",
        "GBP" => "£",
        "JPY" or "CNY" => "¥",
        "INR" => "₹",
        _ => currency + " "
    };

    public static string FormatValue(OpenUIValue? raw, OpenUIValue? formatProp, bool axis = false)
    {
        if (raw is null or OpenUINull) return "—";
        if (raw is OpenUIString s)
        {
            if (string.IsNullOrWhiteSpace(s.Value)) return "—";
            return double.TryParse(s.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? FormatNumber(parsed, Parse(formatProp), axis)
                : s.Value;
        }
        if (raw is OpenUINumber n) return FormatNumber(n.Value, Parse(formatProp), axis);
        return raw.ToDisplayString();
    }

    public static string FormatNumber(double value, OpenUIValue? formatProp, bool axis = false) =>
        FormatNumber(value, Parse(formatProp), axis);

    public static string FormatNumber(double value, DashboardFormatSpec f, bool axis = false)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return "—";
        if (Math.Abs(value) < 1e-12) value = 0;

        string text = f.Type switch
        {
            "compact" => FormatCompact(value, f.Decimals),
            "currency" => axis
                ? FormatCurrencyCompact(value, 1, f.Currency)
                : FormatCurrencyExact(value, f.Decimals ?? 0, f.Currency),
            "currency-compact" => FormatCurrencyCompact(value, CompactDigits(value, f.Decimals), f.Currency),
            "currency-precise" => FormatCurrencyExact(value, axis ? 0 : (f.Decimals ?? 2), f.Currency),
            "percent" => FormatPercent(value, f.Decimals, axis),
            "ratio" => FormatPercent(value * 100, f.Decimals, axis),
            "multiplier" => value.ToString($"F{f.Decimals ?? (axis ? 0 : 1)}", CultureInfo.InvariantCulture) + "x",
            "duration" => axis ? FormatAxisDuration(value) : FormatDuration(value),
            "ms" => FormatMs(value, axis),
            "days" => value.ToString($"0.{new string('#', f.Decimals ?? 1)}", CultureInfo.InvariantCulture) + "d",
            _ => FormatDefaultNumber(value, f.Decimals, axis)
        };

        return $"{f.Prefix}{text}{f.Suffix}";
    }

    public static bool IsRateFormat(DashboardFormatSpec f) =>
        f.Type is "percent" or "ratio" || (f.Type == "number" && f.Suffix.Trim() == "%");

    public static (string Text, string Direction)? ComputeDelta(double current, double previous, OpenUIValue? formatProp)
    {
        if (double.IsNaN(current) || double.IsNaN(previous) || double.IsInfinity(current) || double.IsInfinity(previous))
            return null;

        var f = Parse(formatProp);
        if (IsRateFormat(f))
        {
            var scale = f.Type == "ratio" ? 100.0 : 1.0;
            var diff = (current - previous) * scale;
            var digits = Math.Abs(diff) < 0.1 ? 2 : 1;
            var dir = Math.Abs(diff) < 0.005 ? "flat" : diff > 0 ? "up" : "down";
            var sign = diff > 0 ? "+" : diff < 0 ? "-" : "";
            return ($"{sign}{Math.Abs(diff).ToString($"0.{new string('#', digits)}", CultureInfo.InvariantCulture)} pts", dir);
        }

        if (Math.Abs(previous) < 1e-12) return null;

        if (previous < 0 || (current != 0 && Math.Sign(current) != Math.Sign(previous)))
        {
            var diff = current - previous;
            var dir = Math.Abs(diff) < 1e-9 ? "flat" : diff > 0 ? "up" : "down";
            return ($"{(diff > 0 ? "+" : "")}{FormatNumber(diff, f)}", dir);
        }

        var pct = ((current - previous) / Math.Abs(previous)) * 100.0;
        var direction = Math.Abs(pct) < 0.005 ? "flat" : pct > 0 ? "up" : "down";
        var prefix = pct > 0 ? "+" : pct < 0 ? "-" : "";
        return ($"{prefix}{Math.Abs(pct).ToString("0.#", CultureInfo.InvariantCulture)}%", direction);
    }

    private static int CompactDigits(double v, int? explicitDec)
    {
        if (explicitDec.HasValue) return explicitDec.Value;
        var abs = Math.Abs(v);
        if ((abs is >= 1e6 and < 1e7) || (abs is >= 1e9 and < 1e10)) return 2;
        return abs >= 1000 ? 1 : 0;
    }

    private static string FormatCompact(double value, int? explicitDec)
    {
        var sign = value < 0 ? "-" : "";
        var abs = Math.Abs(value);
        var digits = CompactDigits(abs, explicitDec);
        var fmt = digits > 0 ? $"#,##0.{new string('#', digits)}" : "#,##0";
        if (abs >= 1e9) return $"{sign}{(abs / 1e9).ToString(fmt, CultureInfo.InvariantCulture)}B";
        if (abs >= 1e6) return $"{sign}{(abs / 1e6).ToString(fmt, CultureInfo.InvariantCulture)}M";
        if (abs >= 1e3) return $"{sign}{(abs / 1e3).ToString(fmt, CultureInfo.InvariantCulture)}K";
        return $"{sign}{abs.ToString("#,##0.##", CultureInfo.InvariantCulture)}";
    }

    private static string FormatCurrencyExact(double value, int decimals, string currency)
    {
        var sign = value < 0 ? "-" : "";
        var sym = CurrencySymbol(currency);
        var fmt = decimals > 0 ? $"N{decimals}" : "N0";
        return $"{sign}{sym}{Math.Abs(value).ToString(fmt, CultureInfo.InvariantCulture)}";
    }

    private static string FormatCurrencyCompact(double value, int digits, string currency)
    {
        var sign = value < 0 ? "-" : "";
        var sym = CurrencySymbol(currency);
        return $"{sign}{sym}{FormatCompact(Math.Abs(value), digits)}";
    }

    private static string FormatPercent(double pct, int? decimals, bool axis)
    {
        if (decimals.HasValue)
            return pct.ToString($"#,##0.{new string('#', decimals.Value)}", CultureInfo.InvariantCulture) + "%";
        var abs = Math.Abs(pct);
        if (axis)
            return pct.ToString(abs >= 1000 ? "#,##0" : "#,##0.##", CultureInfo.InvariantCulture) + "%";
        if (abs >= 1000) return pct.ToString("#,##0", CultureInfo.InvariantCulture) + "%";
        if (pct != 0 && abs < 0.05) return $"{(pct < 0 ? "-" : "")}<0.1%";
        if (abs is < 100 and >= 99.95) return pct.ToString("0.###", CultureInfo.InvariantCulture) + "%";
        return pct.ToString("#,##0.#", CultureInfo.InvariantCulture) + "%";
    }

    private static string FormatDuration(double seconds)
    {
        var sign = seconds < 0 ? "-" : "";
        var abs = Math.Abs(seconds);
        if (abs > 0 && abs < 0.1) return $"{sign}{Math.Round(abs * 1000)}ms";
        if (abs < 10) return $"{sign}{abs.ToString("0.#", CultureInfo.InvariantCulture)}s";
        var s = (int)Math.Round(abs);
        if (s < 60) return $"{sign}{s}s";
        if (s >= 172800)
        {
            var totalHours = (int)Math.Round(s / 3600.0);
            var d = totalHours / 24;
            var hrs = totalHours - d * 24;
            return hrs > 0 ? $"{sign}{d}d {hrs}h" : $"{sign}{d}d";
        }
        var h = s / 3600;
        s -= h * 3600;
        var m = s / 60;
        s -= m * 60;
        if (h > 0) return m > 0 ? $"{sign}{h}h {m}m" : $"{sign}{h}h";
        return s > 0 ? $"{sign}{m}m {s}s" : $"{sign}{m}m";
    }

    private static string FormatAxisDuration(double seconds)
    {
        var abs = Math.Abs(seconds);
        if (abs < 60) return $"{seconds:0.#}s";
        if (abs < 3600) return $"{(seconds / 60):0.#}m";
        if (abs < 86400 * 2) return $"{(seconds / 3600):0.#}h";
        return $"{(seconds / 86400):0.#}d";
    }

    private static string FormatMs(double value, bool axis)
    {
        if (Math.Abs(value) >= 1000)
        {
            var s = value / 1000.0;
            return $"{s.ToString(axis ? "0.#" : "0.##", CultureInfo.InvariantCulture)}{(axis ? "s" : " s")}";
        }
        return $"{Math.Round(value)}{(axis ? "ms" : " ms")}";
    }

    private static string FormatDefaultNumber(double value, int? decimals, bool axis)
    {
        var digits = decimals ?? 2;
        var smallest = Math.Pow(10, -digits);
        if (!axis && value != 0 && Math.Abs(value) < smallest / 2)
            return $"<{smallest.ToString($"0.{new string('#', digits)}", CultureInfo.InvariantCulture)}";
        if (axis && Math.Abs(value) >= 10_000)
            return FormatCompact(value, 1);
        return value.ToString($"#,##0.{new string('#', digits)}", CultureInfo.InvariantCulture);
    }

    /// <summary>Pads all numeric strings in a column to share the widest decimal precision seen.</summary>
    public static List<string> PadColumnDecimals(IReadOnlyList<string> texts)
    {
        var maxDec = 0;
        var parsed = new (bool Matched, string Prefix, string Whole, string Dec, string Suffix)[texts.Count];
        for (var i = 0; i < texts.Count; i++)
        {
            var s = texts[i];
            if (string.IsNullOrWhiteSpace(s) || s.StartsWith('<'))
            {
                parsed[i] = (false, s, "", "", "");
                continue;
            }
            var m = global::System.Text.RegularExpressions.Regex.Match(s, @"^(.*?)(\d[\d,]*)(?:\.(\d+))?([A-Za-z%]+)?$");
            if (!m.Success)
            {
                parsed[i] = (false, s, "", "", "");
                continue;
            }
            var dec = m.Groups[3].Value;
            if (dec.Length > maxDec) maxDec = dec.Length;
            parsed[i] = (true, m.Groups[1].Value, m.Groups[2].Value, dec, m.Groups[4].Value);
        }

        if (maxDec == 0) return [.. texts];
        var result = new List<string>(texts.Count);
        foreach (var item in parsed)
        {
            if (!item.Matched)
            {
                result.Add(item.Prefix);
                continue;
            }
            result.Add($"{item.Prefix}{item.Whole}.{item.Dec.PadRight(maxDec, '0')}{item.Suffix}");
        }
        return result;
    }
}

internal static class DashboardHelpers
{
    internal const string CompareStateKey = "$__openui_dashboard_compare";

    public static bool IsCompareEnabled(Rendering.OpenUIRenderContext ctx)
    {
        var raw = ctx.Engine.State.Get(CompareStateKey);
        if (raw is OpenUINull) return false;
        var s = raw.ToDisplayString();
        return !string.Equals(s, "off", StringComparison.OrdinalIgnoreCase);
    }

    public static string CompareLabel(Rendering.OpenUIRenderContext ctx)
    {
        var raw = ctx.Engine.State.Get("$__openui_dashboard_compare_label");
        return raw is OpenUINull ? "Previous period" : raw.ToDisplayString();
    }

    public static List<string> ToStrings(OpenUIValue? val)
    {
        if (val is not OpenUIArray arr) return [];
        return arr.Items.Select(x => x is OpenUINull ? string.Empty : x.ToDisplayString()).ToList();
    }

    public static List<double?> ToNullableNumbers(OpenUIValue? val)
    {
        if (val is not OpenUIArray arr) return [];
        var list = new List<double?>(arr.Items.Count);
        foreach (var item in arr.Items)
        {
            if (item is OpenUINumber n && double.IsFinite(n.Value)) list.Add(n.Value);
            else if (item is OpenUIString s && double.TryParse(s.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d)) list.Add(d);
            else list.Add(null);
        }
        return list;
    }

    public static List<double> ToNumbers(OpenUIValue? val, double fallback = 0) =>
        ToNullableNumbers(val).Select(x => x ?? fallback).ToList();

    public static (List<string> Rows, List<string> Columns, T?[,] Cells) ToGrid<T>(
        IReadOnlyList<string> rowKeys,
        IReadOnlyList<string> colKeys,
        IReadOnlyList<T?> values)
    {
        var rows = new List<string>();
        var rowIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        var cols = new List<string>();
        var colIndex = new Dictionary<string, int>(StringComparer.Ordinal);

        var n = Math.Min(Math.Min(rowKeys.Count, colKeys.Count), values.Count);
        for (var i = 0; i < n; i++)
        {
            if (!rowIndex.ContainsKey(rowKeys[i]))
            {
                rowIndex[rowKeys[i]] = rows.Count;
                rows.Add(rowKeys[i]);
            }
            if (!colIndex.ContainsKey(colKeys[i]))
            {
                colIndex[colKeys[i]] = cols.Count;
                cols.Add(colKeys[i]);
            }
        }

        var grid = new T?[rows.Count, cols.Count];
        for (var i = 0; i < n; i++)
        {
            var r = rowIndex[rowKeys[i]];
            var c = colIndex[colKeys[i]];
            grid[r, c] = values[i];
        }
        return (rows, cols, grid);
    }

    public static List<(string Value, string Label)> ParseOptions(OpenUIValue? raw)
    {
        var list = new List<(string, string)>();
        if (raw is not OpenUIArray arr) return list;
        foreach (var item in arr.Items)
        {
            if (item is OpenUIObject obj)
            {
                var v = obj.Get("value");
                var l = obj.Get("label");
                var vs = v is OpenUINull ? (l is OpenUINull ? "" : l.ToDisplayString()) : v.ToDisplayString();
                var ls = l is OpenUINull ? vs : l.ToDisplayString();
                if (!string.IsNullOrEmpty(vs) || !string.IsNullOrEmpty(ls))
                    list.Add((vs, ls));
            }
            else if (item is not OpenUINull)
            {
                var s = item.ToDisplayString();
                list.Add((s, s));
            }
        }
        return list;
    }

    // ── GeoMap & PointMap helpers ──

    private static readonly Dictionary<string, string> CountryAliases = new(StringComparer.Ordinal)
    {
        ["us"] = "United States of America", ["usa"] = "United States of America", ["unitedstates"] = "United States of America",
        ["uk"] = "United Kingdom", ["gb"] = "United Kingdom", ["gbr"] = "United Kingdom", ["greatbritain"] = "United Kingdom", ["england"] = "United Kingdom",
        ["de"] = "Germany", ["deu"] = "Germany", ["fr"] = "France", ["fra"] = "France",
        ["ca"] = "Canada", ["can"] = "Canada", ["au"] = "Australia", ["aus"] = "Australia",
        ["in"] = "India", ["ind"] = "India", ["br"] = "Brazil", ["bra"] = "Brazil",
        ["jp"] = "Japan", ["jpn"] = "Japan", ["cn"] = "China", ["chn"] = "China",
        ["es"] = "Spain", ["esp"] = "Spain", ["it"] = "Italy", ["ita"] = "Italy",
        ["nl"] = "Netherlands", ["nld"] = "Netherlands", ["se"] = "Sweden", ["swe"] = "Sweden",
        ["no"] = "Norway", ["nor"] = "Norway", ["dk"] = "Denmark", ["dnk"] = "Denmark",
        ["fi"] = "Finland", ["fin"] = "Finland", ["ie"] = "Ireland", ["irl"] = "Ireland",
        ["pl"] = "Poland", ["pol"] = "Poland", ["pt"] = "Portugal", ["prt"] = "Portugal",
        ["ch"] = "Switzerland", ["che"] = "Switzerland", ["at"] = "Austria", ["aut"] = "Austria",
        ["be"] = "Belgium", ["bel"] = "Belgium", ["mx"] = "Mexico", ["mex"] = "Mexico",
        ["ar"] = "Argentina", ["arg"] = "Argentina", ["co"] = "Colombia", ["col"] = "Colombia",
        ["cl"] = "Chile", ["chl"] = "Chile", ["za"] = "South Africa", ["zaf"] = "South Africa",
        ["ng"] = "Nigeria", ["nga"] = "Nigeria", ["eg"] = "Egypt", ["egy"] = "Egypt",
        ["ke"] = "Kenya", ["ken"] = "Kenya", ["sg"] = "Singapore", ["sgp"] = "Singapore",
        ["id"] = "Indonesia", ["idn"] = "Indonesia", ["ph"] = "Philippines", ["phl"] = "Philippines",
        ["vn"] = "Vietnam", ["vnm"] = "Vietnam", ["th"] = "Thailand", ["tha"] = "Thailand",
        ["my"] = "Malaysia", ["mys"] = "Malaysia", ["kr"] = "South Korea", ["kor"] = "South Korea", ["korea"] = "South Korea", ["southkorea"] = "South Korea",
        ["tw"] = "China", ["twn"] = "China", ["taiwan"] = "China", ["il"] = "Israel", ["isr"] = "Israel",
        ["tr"] = "Turkey", ["tur"] = "Turkey", ["turkiye"] = "Turkey",
        ["ae"] = "United Arab Emirates", ["are"] = "United Arab Emirates", ["uae"] = "United Arab Emirates",
        ["sa"] = "Saudi Arabia", ["sau"] = "Saudi Arabia", ["ru"] = "Russia", ["rus"] = "Russia", ["russianfederation"] = "Russia",
        ["ua"] = "Ukraine", ["ukr"] = "Ukraine", ["nz"] = "New Zealand", ["nzl"] = "New Zealand",
        ["cz"] = "Czechia", ["cze"] = "Czechia", ["czechrepublic"] = "Czechia",
        ["ro"] = "Romania", ["rou"] = "Romania", ["hu"] = "Hungary", ["hun"] = "Hungary",
        ["gr"] = "Greece", ["grc"] = "Greece", ["pk"] = "Pakistan", ["pak"] = "Pakistan",
        ["bd"] = "Bangladesh", ["bgd"] = "Bangladesh", ["pe"] = "Peru", ["per"] = "Peru"
    };

    private static readonly Dictionary<string, string> UsStates = new(StringComparer.Ordinal)
    {
        ["al"] = "Alabama", ["ak"] = "Alaska", ["az"] = "Arizona", ["ar"] = "Arkansas", ["ca"] = "California",
        ["co"] = "Colorado", ["ct"] = "Connecticut", ["de"] = "Delaware", ["dc"] = "District of Columbia",
        ["fl"] = "Florida", ["ga"] = "Georgia", ["hi"] = "Hawaii", ["id"] = "Idaho", ["il"] = "Illinois",
        ["in"] = "Indiana", ["ia"] = "Iowa", ["ks"] = "Kansas", ["ky"] = "Kentucky", ["la"] = "Louisiana",
        ["me"] = "Maine", ["md"] = "Maryland", ["ma"] = "Massachusetts", ["mi"] = "Michigan", ["mn"] = "Minnesota",
        ["ms"] = "Mississippi", ["mo"] = "Missouri", ["mt"] = "Montana", ["ne"] = "Nebraska", ["nv"] = "Nevada",
        ["nh"] = "New Hampshire", ["nj"] = "New Jersey", ["nm"] = "New Mexico", ["ny"] = "New York",
        ["nc"] = "North Carolina", ["nd"] = "North Dakota", ["oh"] = "Ohio", ["ok"] = "Oklahoma",
        ["or"] = "Oregon", ["pa"] = "Pennsylvania", ["ri"] = "Rhode Island", ["sc"] = "South Carolina",
        ["sd"] = "South Dakota", ["tn"] = "Tennessee", ["tx"] = "Texas", ["ut"] = "Utah", ["vt"] = "Vermont",
        ["va"] = "Virginia", ["wa"] = "Washington", ["wv"] = "West Virginia", ["wi"] = "Wisconsin", ["wy"] = "Wyoming"
    };

    public static string NormalizeGeo(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (ch is >= 'a' and <= 'z') sb.Append(ch);
            else if (ch is >= 'A' and <= 'Z') sb.Append((char)(ch + 32));
        }
        return sb.ToString();
    }

    public static string ShapeName(string label, string region)
    {
        var k = NormalizeGeo(label);
        return region == "us"
            ? (UsStates.TryGetValue(k, out var st) ? st : label)
            : (CountryAliases.TryGetValue(k, out var c) ? c : label);
    }

    public static string DisplayGeoName(string label, string region)
    {
        var name = ShapeName(label, region);
        if (name == label) return label;
        return name == "United States of America" ? "United States" : name;
    }

    /// <summary>Matches d3-geo naturalEarth1 fitted to [760, 380].</summary>
    public static Point ProjectWorldNaturalEarth(double lat, double lon, double scale, double tx, double ty)
    {
        var phi = lat * Math.PI / 180.0;
        var lambda = lon * Math.PI / 180.0;
        var phi2 = phi * phi;
        var phi4 = phi2 * phi2;
        var x = lambda * (0.8707 + phi2 * (-0.131979 + phi2 * (-0.013791 + phi4 * phi2 * (0.003971 - 0.001529 * phi2))));
        var y = phi * (1.007226 + phi2 * (0.015085 + phi4 * (-0.044475 + 0.028874 * phi2 - 0.005916 * phi4)));
        return new Point(tx + scale * x, ty - scale * y);
    }

    /// <summary>Matches d3-geo albersUsa (Lower 48 + Alaska &amp; Hawaii insets) fitted to [760, 440].</summary>
    public static Point? ProjectUsAlbers(double lat, double lon, double scale, double tx, double ty)
    {
        // Alaska
        if (lon < -129 && lat > 50)
            return ConicEqualArea(lat, lon, -156.0, 58.5, 55.0, 65.0, scale * 0.35, tx - 0.307 * scale, ty + 0.201 * scale);
        // Hawaii
        if (lon < -154 && lat < 25)
            return ConicEqualArea(lat, lon, -160.0, 19.9, 8.0, 18.0, scale * 1.0, tx - 0.205 * scale, ty + 0.212 * scale);
        // Lower 48
        return ConicEqualArea(lat, lon, -96.6, 38.7, 29.5, 45.5, scale, tx, ty);
    }

    private static Point ConicEqualArea(
        double lat, double lon,
        double centerLon, double centerLat,
        double phi1Deg, double phi2Deg,
        double scale, double tx, double ty)
    {
        const double r = Math.PI / 180.0;
        var phi1 = phi1Deg * r;
        var phi2 = phi2Deg * r;
        var sy0 = Math.Sin(phi1);
        var n = (sy0 + Math.Sin(phi2)) / 2.0;
        var c = Math.Cos(phi1) * Math.Cos(phi1) + 2.0 * n * sy0;
        var r0 = Math.Sqrt(c) / n;

        static (double X, double Y) Raw(double l, double p, double n, double c, double r0)
        {
            var rVal = Math.Sqrt(Math.Max(0, c - 2.0 * n * Math.Sin(p))) / n;
            return (rVal * Math.Sin(l * n), r0 - rVal * Math.Cos(l * n));
        }

        var (cx, cy) = Raw(0, centerLat * r, n, c, r0);
        var dLon = ((lon - centerLon + 540) % 360 - 180) * r;
        var (px, py) = Raw(dLon, lat * r, n, c, r0);
        return new Point(tx + scale * (px - cx), ty - scale * (py - cy));
    }

    public sealed record MapShapeData(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("d")] string D);

    public sealed record MapRegionAtlas(
        [property: JsonPropertyName("width")] double Width,
        [property: JsonPropertyName("height")] double Height,
        [property: JsonPropertyName("scale")] double Scale,
        [property: JsonPropertyName("translate")] double[] Translate,
        [property: JsonPropertyName("shapes")] MapShapeData[] Shapes);

    public sealed record DashboardMapsAtlas(
        [property: JsonPropertyName("world")] MapRegionAtlas World,
        [property: JsonPropertyName("us")] MapRegionAtlas Us);

    private static readonly Lazy<DashboardMapsAtlas?> LazyAtlas = new(() =>
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("OpenUISharp.Avalonia.Dashboard.Assets.dashboard-maps.json");
            return stream is null ? null : JsonSerializer.Deserialize<DashboardMapsAtlas>(stream);
        }
        catch
        {
            return null;
        }
    });

    public static DashboardMapsAtlas? Atlas => LazyAtlas.Value;
}
