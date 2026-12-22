using System.Globalization;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Lang.Runtime;

/// <summary>
/// Complete C# port of all 59 `@functions` from `@openuidev/intelligent-ui-library`:
/// List (19), Math/Finance/Unit/Color (10), String (11), Date (8), and Analytics (11).
/// </summary>
public static class IntelligentFunctions
{
    public static bool TryInvoke(string name, IReadOnlyList<OpenUIValue> args, out OpenUIValue result)
    {
        result = OpenUIValue.Null;
        var canonical = CanonicalNames.TryGetValue(name, out var mapped) ? mapped : name;

        switch (canonical)
        {
            // ── List (19) ────────────────────────────────────────────────────
            case "Append":
            {
                var list = AsList(args, 0);
                if (args.Count > 1) list.Add(args[1]);
                result = new OpenUIArray(list);
                return true;
            }
            case "Prepend":
            {
                var list = AsList(args, 0);
                if (args.Count > 1) list.Insert(0, args[1]);
                result = new OpenUIArray(list);
                return true;
            }
            case "Concat":
            {
                var list = AsList(args, 0);
                list.AddRange(AsList(args, 1));
                result = new OpenUIArray(list);
                return true;
            }
            case "Remove":
            {
                var list = AsList(args, 0);
                if (args.Count == 2)
                {
                    list.RemoveAll(x => OpenUIValue.LooselyEquals(x, args[1]));
                }
                else if (args.Count >= 3)
                {
                    var field = args[1].ToDisplayString();
                    var target = args[2];
                    list.RemoveAll(x => OpenUIValue.LooselyEquals(BuiltinFunctions.ResolveDotPath(x, field), target));
                }
                result = new OpenUIArray(list);
                return true;
            }
            case "RemoveAt":
            {
                var list = AsList(args, 0);
                if (args.Count > 1 && list.Count > 0)
                {
                    var idx = (int)args[1].ToNumber();
                    if (idx < 0) idx = list.Count + idx;
                    if (idx >= 0 && idx < list.Count) list.RemoveAt(idx);
                }
                result = new OpenUIArray(list);
                return true;
            }
            case "Update":
            {
                var list = AsList(args, 0);
                if (args.Count >= 5)
                {
                    var field = args[1].ToDisplayString();
                    var matchVal = args[2];
                    var setField = args[3].ToDisplayString();
                    var setVal = args[4];
                    for (var i = 0; i < list.Count; i++)
                    {
                        if (list[i] is OpenUIObject obj &&
                            OpenUIValue.LooselyEquals(BuiltinFunctions.ResolveDotPath(obj, field), matchVal))
                        {
                            var copy = new Dictionary<string, OpenUIValue>(obj.Properties, StringComparer.Ordinal)
                            {
                                [setField] = setVal
                            };
                            list[i] = new OpenUIObject(copy);
                        }
                    }
                }
                result = new OpenUIArray(list);
                return true;
            }
            case "Toggle":
            {
                var list = AsList(args, 0);
                var target = Arg(args, 1);
                var idx = list.FindIndex(x => OpenUIValue.LooselyEquals(x, target));
                if (idx >= 0) list.RemoveAt(idx);
                else list.Add(target);
                result = new OpenUIArray(list);
                return true;
            }
            case "Includes":
            {
                if (args.Count < 2) { result = OpenUIValue.False; return true; }
                result = args[0] switch
                {
                    OpenUIArray arr => OpenUIValue.FromBool(arr.Items.Any(x => OpenUIValue.LooselyEquals(x, args[1]))),
                    OpenUIString s => OpenUIValue.FromBool(s.Value.Contains(args[1].ToDisplayString(), StringComparison.Ordinal)),
                    _ => OpenUIValue.False
                };
                return true;
            }
            case "Find":
            {
                var list = AsList(args, 0);
                var field = Arg(args, 1).ToDisplayString();
                var target = Arg(args, 2);
                result = list.FirstOrDefault(x => OpenUIValue.LooselyEquals(BuiltinFunctions.ResolveDotPath(x, field), target))
                         ?? OpenUIValue.Null;
                return true;
            }
            case "IndexOf":
            {
                var list = AsList(args, 0);
                var target = Arg(args, 1);
                result = OpenUIValue.FromNumber(list.FindIndex(x => OpenUIValue.LooselyEquals(x, target)));
                return true;
            }
            case "Take":
            {
                var list = AsList(args, 0);
                var n = (int)Arg(args, 1).ToNumber();
                if (n >= 0)
                    result = new OpenUIArray(list.Take(n).ToList());
                else
                    result = new OpenUIArray(list.Skip(Math.Max(0, list.Count + n)).ToList());
                return true;
            }
            case "Slice":
            {
                if (args.Count == 0) { result = OpenUIArray.Empty; return true; }
                var start = (int)Arg(args, 1).ToNumber();
                if (args[0] is OpenUIString str)
                {
                    var len = str.Value.Length;
                    var s = start < 0 ? Math.Max(0, len + start) : Math.Min(len, start);
                    var e = args.Count > 2 && args[2] is not OpenUINull
                        ? ((int)args[2].ToNumber() is var rawEnd && rawEnd < 0 ? Math.Max(0, len + rawEnd) : Math.Min(len, rawEnd))
                        : len;
                    result = OpenUIValue.FromString(e <= s ? string.Empty : str.Value[s..e]);
                    return true;
                }
                var list = AsList(args, 0);
                var count = list.Count;
                var si = start < 0 ? Math.Max(0, count + start) : Math.Min(count, start);
                var ei = args.Count > 2 && args[2] is not OpenUINull
                    ? ((int)args[2].ToNumber() is var re && re < 0 ? Math.Max(0, count + re) : Math.Min(count, re))
                    : count;
                result = ei <= si ? OpenUIArray.Empty : new OpenUIArray(list.GetRange(si, ei - si));
                return true;
            }
            case "Unique":
            {
                var list = AsList(args, 0);
                var distinct = new List<OpenUIValue>();
                foreach (var item in list)
                {
                    if (!distinct.Any(x => OpenUIValue.LooselyEquals(x, item)))
                        distinct.Add(item);
                }
                result = new OpenUIArray(distinct);
                return true;
            }
            case "Reverse":
            {
                var list = AsList(args, 0);
                list.Reverse();
                result = new OpenUIArray(list);
                return true;
            }
            case "Range":
            {
                var start = Arg(args, 0).ToNumber();
                var end = Arg(args, 1).ToNumber();
                var step = args.Count > 2 && args[2] is not OpenUINull ? args[2].ToNumber() : 1d;
                if (step == 0d) { result = OpenUIArray.Empty; return true; }
                var items = new List<OpenUIValue>();
                const int limit = 2000;
                if (step > 0)
                {
                    for (var v = start; v < end && items.Count < limit; v += step)
                        items.Add(OpenUIValue.FromNumber(Math.Round(v, 10)));
                }
                else
                {
                    for (var v = start; v > end && items.Count < limit; v += step)
                        items.Add(OpenUIValue.FromNumber(Math.Round(v, 10)));
                }
                result = new OpenUIArray(items);
                return true;
            }
            case "Pick":
            {
                var list = AsList(args, 0);
                result = list.Count == 0 ? OpenUIValue.Null : list[Random.Shared.Next(list.Count)];
                return true;
            }
            case "Shuffle":
            {
                var list = AsList(args, 0);
                for (var i = list.Count - 1; i > 0; i--)
                {
                    var j = Random.Shared.Next(i + 1);
                    (list[i], list[j]) = (list[j], list[i]);
                }
                result = new OpenUIArray(list);
                return true;
            }
            case "Flatten":
            {
                var list = AsList(args, 0);
                var flat = new List<OpenUIValue>();
                foreach (var item in list)
                {
                    if (item is OpenUIArray sub) flat.AddRange(sub.Items);
                    else flat.Add(item);
                }
                result = new OpenUIArray(flat);
                return true;
            }
            case "Chunk":
            {
                var list = AsList(args, 0);
                var size = Math.Max(1, (int)Arg(args, 1).ToNumber());
                var chunks = new List<OpenUIValue>();
                for (var i = 0; i < list.Count; i += size)
                {
                    chunks.Add(new OpenUIArray(list.GetRange(i, Math.Min(size, list.Count - i))));
                }
                result = new OpenUIArray(chunks);
                return true;
            }

            // ── Math / Finance / Units / Color (10) ──────────────────────────
            case "Pow":
                result = OpenUIValue.FromNumber(Math.Pow(Arg(args, 0).ToNumber(), Arg(args, 1).ToNumber()));
                return true;

            case "Sqrt":
            {
                var v = Arg(args, 0).ToNumber();
                result = v < 0 ? OpenUIValue.Null : OpenUIValue.FromNumber(Math.Sqrt(v));
                return true;
            }

            case "Random":
            {
                var min = Arg(args, 0).ToNumber();
                var max = Arg(args, 1).ToNumber();
                var integer = args.Count > 2 && args[2].ToBool();
                if (max < min) (min, max) = (max, min);
                result = integer
                    ? OpenUIValue.FromNumber(Random.Shared.Next((int)Math.Ceiling(min), (int)Math.Floor(max) + 1))
                    : OpenUIValue.FromNumber(min + Random.Shared.NextDouble() * (max - min));
                return true;
            }

            case "Clamp":
            {
                var v = Arg(args, 0).ToNumber();
                var lo = Arg(args, 1).ToNumber();
                var hi = args.Count > 2 ? args[2].ToNumber() : lo;
                result = OpenUIValue.FromNumber(Math.Clamp(v, lo, hi));
                return true;
            }

            case "Percent":
            {
                var part = Arg(args, 0).ToNumber();
                var total = Arg(args, 1).ToNumber();
                result = OpenUIValue.FromNumber(total == 0d ? 0d : part / total * 100d);
                return true;
            }

            case "Lerp":
            {
                var a = Arg(args, 0).ToNumber();
                var b = Arg(args, 1).ToNumber();
                var t = Arg(args, 2).ToNumber();
                result = OpenUIValue.FromNumber(a + (b - a) * t);
                return true;
            }

            case "Allocate":
                result = EvalAllocate(args);
                return true;

            case "Payment":
            {
                var principal = Arg(args, 0).ToNumber();
                var ratePct = Arg(args, 1).ToNumber();
                var periods = Arg(args, 2).ToNumber();
                if (periods <= 0d) { result = OpenUIValue.FromNumber(0d); return true; }
                var r = ratePct / 100d;
                if (Math.Abs(r) < 1e-12)
                {
                    result = OpenUIValue.FromNumber(principal / periods);
                    return true;
                }
                var pmt = principal * (r * Math.Pow(1 + r, periods)) / (Math.Pow(1 + r, periods) - 1);
                result = OpenUIValue.FromNumber(pmt);
                return true;
            }

            case "Convert":
                result = EvalConvert(args);
                return true;

            case "MixColor":
                result = EvalMixColor(args);
                return true;

            // ── String & Formatting (11) ─────────────────────────────────────
            case "Format":
                result = EvalFormat(args);
                return true;

            case "Join":
            {
                var list = AsList(args, 0);
                var sep = args.Count > 1 && args[1] is not OpenUINull ? args[1].ToDisplayString() : ", ";
                var field = args.Count > 2 && args[2] is not OpenUINull ? args[2].ToDisplayString() : string.Empty;
                var parts = list
                    .Select(x => string.IsNullOrEmpty(field) ? x : BuiltinFunctions.ResolveDotPath(x, field))
                    .Where(x => x is not OpenUINull)
                    .Select(x => x.ToDisplayString());
                result = OpenUIValue.FromString(string.Join(sep, parts));
                return true;
            }

            case "Plural":
            {
                var n = Arg(args, 0).ToNumber();
                var singular = Arg(args, 1).ToDisplayString();
                var plural = args.Count > 2 && args[2] is not OpenUINull ? args[2].ToDisplayString() : singular + "s";
                result = OpenUIValue.FromString($"{OpenUIValue.FormatJsNumber(n)} {(Math.Abs(n - 1d) < 1e-12 ? singular : plural)}");
                return true;
            }

            case "Pad":
            {
                var val = Arg(args, 0).ToDisplayString();
                var rawLen = Arg(args, 1).ToNumber();
                var length = double.IsFinite(rawLen) ? (int)Math.Clamp(rawLen, 0, 10_000) : 0;
                var ch = args.Count > 2 && args[2].ToDisplayString().Length > 0 ? args[2].ToDisplayString()[0] : '0';
                result = OpenUIValue.FromString(val.PadLeft(length, ch));
                return true;
            }

            case "Upper":
                result = OpenUIValue.FromString(Arg(args, 0).ToDisplayString().ToUpperInvariant());
                return true;

            case "Lower":
                result = OpenUIValue.FromString(Arg(args, 0).ToDisplayString().ToLowerInvariant());
                return true;

            case "Trim":
                result = OpenUIValue.FromString(Arg(args, 0).ToDisplayString().Trim());
                return true;

            case "Capitalize":
            {
                var text = Arg(args, 0).ToDisplayString();
                var words = text.Split(' ', StringSplitOptions.None)
                    .Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..]);
                result = OpenUIValue.FromString(string.Join(' ', words));
                return true;
            }

            case "Split":
            {
                var text = Arg(args, 0).ToDisplayString();
                var sep = args.Count > 1 && args[1] is not OpenUINull ? args[1].ToDisplayString() : ",";
                var parts = text.Split(sep, StringSplitOptions.None)
                    .Select(p => p.Trim())
                    .Where(p => p.Length > 0)
                    .Select(OpenUIValue.FromString)
                    .Cast<OpenUIValue>()
                    .ToList();
                result = new OpenUIArray(parts);
                return true;
            }

            case "Replace":
            {
                var text = Arg(args, 0).ToDisplayString();
                var find = Arg(args, 1).ToDisplayString();
                var rep = Arg(args, 2).ToDisplayString();
                result = OpenUIValue.FromString(string.IsNullOrEmpty(find) ? text : text.Replace(find, rep, StringComparison.Ordinal));
                return true;
            }

            case "Duration":
                result = EvalDuration(args);
                return true;

            case "Default":
            {
                var v = Arg(args, 0);
                var fallback = Arg(args, 1);
                var missing = v is OpenUINull || (v is OpenUIString s && string.IsNullOrWhiteSpace(s.Value)) ||
                              (v is OpenUINumber n && double.IsNaN(n.Value));
                result = missing ? fallback : v;
                return true;
            }

            // ── Date (8) ─────────────────────────────────────────────────────
            case "Now":
                result = OpenUIValue.FromString(DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                return true;

            case "Today":
                result = OpenUIValue.FromString(DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                return true;

            case "FormatDate":
                result = EvalFormatDate(args);
                return true;

            case "AddDays":
            {
                if (!TryParseDate(Arg(args, 0), out var dt)) { result = OpenUIValue.Null; return true; }
                var days = (int)Math.Round(Arg(args, 1).ToNumber());
                result = OpenUIValue.FromString(dt.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                return true;
            }

            case "AddMonths":
            {
                if (!TryParseDate(Arg(args, 0), out var dt)) { result = OpenUIValue.Null; return true; }
                var months = (int)Math.Round(Arg(args, 1).ToNumber());
                result = OpenUIValue.FromString(dt.AddMonths(months).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                return true;
            }

            case "DaysBetween":
            {
                if (!TryParseDate(Arg(args, 0), out var from) || !TryParseDate(Arg(args, 1), out var to))
                {
                    result = OpenUIValue.FromNumber(0);
                    return true;
                }
                result = OpenUIValue.FromNumber((to.Date - from.Date).TotalDays);
                return true;
            }

            case "MonthsBetween":
            {
                if (!TryParseDate(Arg(args, 0), out var from) || !TryParseDate(Arg(args, 1), out var to))
                {
                    result = OpenUIValue.FromNumber(0);
                    return true;
                }
                var months = (to.Year - from.Year) * 12 + (to.Month - from.Month);
                if (months > 0 && to.Day < from.Day) months--;
                else if (months < 0 && to.Day > from.Day) months++;
                result = OpenUIValue.FromNumber(months);
                return true;
            }

            case "StartOf":
            {
                if (!TryParseDate(Arg(args, 0), out var dt)) { result = OpenUIValue.Null; return true; }
                var unit = Arg(args, 1).ToDisplayString().ToLowerInvariant();
                var target = unit switch
                {
                    "week" => dt.Date.AddDays(-(((int)dt.DayOfWeek + 6) % 7)), // Monday
                    "month" => new DateTime(dt.Year, dt.Month, 1),
                    "year" => new DateTime(dt.Year, 1, 1),
                    _ => dt.Date
                };
                result = OpenUIValue.FromString(target.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                return true;
            }

            // ── Analytics (11) ───────────────────────────────────────────────
            case "GroupBy":
                result = EvalGroupBy(args);
                return true;

            case "Pivot":
                result = EvalPivot(args);
                return true;

            case "Top":
            {
                var list = AsList(args, 0);
                var field = Arg(args, 1).ToDisplayString();
                var n = Math.Max(0, (int)Arg(args, 2).ToNumber());
                var dir = args.Count > 3 && string.Equals(args[3].ToDisplayString(), "asc", StringComparison.OrdinalIgnoreCase) ? "asc" : "desc";
                BuiltinFunctions.TryInvoke("Sort", [new OpenUIArray(list), OpenUIValue.FromString(field), OpenUIValue.FromString(dir)], out var sorted);
                result = sorted is OpenUIArray sa ? new OpenUIArray(sa.Items.Take(n).ToList()) : OpenUIArray.Empty;
                return true;
            }

            case "Between":
                result = EvalBetween(args);
                return true;

            case "Bucket":
                result = EvalBucket(args);
                return true;

            case "Cumulative":
                result = EvalCumulative(args);
                return true;

            case "MovingAvg":
                result = EvalMovingAvg(args);
                return true;

            case "Change":
            {
                var cur = Arg(args, 0).ToNumber();
                var prev = Arg(args, 1).ToNumber();
                result = prev == 0d ? OpenUIValue.Null : OpenUIValue.FromNumber((cur - prev) / prev * 100d);
                return true;
            }

            case "Histogram":
                result = EvalHistogram(args);
                return true;

            case "Stats":
                result = EvalStats(args);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Register metadata for all 59 Intelligent UI functions on an OpenUILibrary for prompt/spec export.</summary>
    public static void RegisterMetadata(OpenUILibrary library)
    {
        foreach (var (name, sigDesc) in FunctionDocs)
        {
            var capturedName = name;
            library.AddFunction(new OpenUIFunctionSpec(
                capturedName,
                sigDesc.Description,
                sigDesc.Params,
                sigDesc.ReturnType,
                fnArgs => TryInvoke(capturedName, fnArgs, out var v) ? v : OpenUIValue.Null));
        }
    }

    private static OpenUIValue Arg(IReadOnlyList<OpenUIValue> args, int idx) =>
        idx < args.Count ? args[idx] : OpenUIValue.Null;

    private static List<OpenUIValue> AsList(IReadOnlyList<OpenUIValue> args, int idx) =>
        idx < args.Count && args[idx] is OpenUIArray arr ? arr.Items.ToList() : [];

    private static OpenUIValue EvalAllocate(IReadOnlyList<OpenUIValue> args)
    {
        var total = Arg(args, 0).ToNumber();
        var weights = AsList(args, 1).Select(x => Math.Max(0d, x.ToNumber())).ToList();
        var decimals = args.Count > 2 && args[2] is not OpenUINull ? Math.Clamp((int)args[2].ToNumber(), 0, 8) : 2;
        if (weights.Count == 0) return OpenUIArray.Empty;

        var weightSum = weights.Sum();
        if (weightSum <= 0d)
            return new OpenUIArray(weights.Select(_ => (OpenUIValue)OpenUIValue.FromNumber(0d)).ToList());

        var scale = Math.Pow(10, decimals);
        var totalUnits = (long)Math.Round(total * scale, MidpointRounding.AwayFromZero);
        var exact = weights.Select(w => totalUnits * (w / weightSum)).ToList();
        var floored = exact.Select(x => (long)Math.Floor(x)).ToArray();
        var remainder = totalUnits - floored.Sum();

        var order = exact
            .Select((v, i) => (Idx: i, Frac: v - floored[i]))
            .OrderByDescending(x => x.Frac)
            .ThenBy(x => x.Idx)
            .ToList();

        for (var k = 0; k < Math.Abs(remainder) && k < order.Count; k++)
            floored[order[k].Idx] += remainder > 0 ? 1 : -1;

        return new OpenUIArray(floored.Select(u => (OpenUIValue)OpenUIValue.FromNumber(u / scale)).ToList());
    }

    private static OpenUIValue EvalConvert(IReadOnlyList<OpenUIValue> args)
    {
        var value = Arg(args, 0).ToNumber();
        var from = Arg(args, 1).ToDisplayString().Trim().ToLowerInvariant();
        var to = Arg(args, 2).ToDisplayString().Trim().ToLowerInvariant();
        if (from == to) return OpenUIValue.FromNumber(value);

        // Temperature
        if (from is "c" or "f" or "k" && to is "c" or "f" or "k")
        {
            var c = from switch { "f" => (value - 32d) * 5d / 9d, "k" => value - 273.15, _ => value };
            var res = to switch { "f" => c * 9d / 5d + 32d, "k" => c + 273.15, _ => c };
            return OpenUIValue.FromNumber(res);
        }

        // Linear factor tables (category -> base unit)
        if (TryConvertLinear(value, from, to, LengthToMeters, out var len)) return OpenUIValue.FromNumber(len);
        if (TryConvertLinear(value, from, to, MassToGrams, out var mass)) return OpenUIValue.FromNumber(mass);
        if (TryConvertLinear(value, from, to, VolumeToMl, out var vol)) return OpenUIValue.FromNumber(vol);
        if (TryConvertLinear(value, from, to, SpeedToMps, out var spd)) return OpenUIValue.FromNumber(spd);
        if (TryConvertLinear(value, from, to, AreaToM2, out var area)) return OpenUIValue.FromNumber(area);

        return OpenUIValue.FromNumber(value);
    }

    private static bool TryConvertLinear(double val, string from, string to, Dictionary<string, double> table, out double output)
    {
        if (table.TryGetValue(from, out var f) && table.TryGetValue(to, out var t))
        {
            output = val * f / t;
            return true;
        }
        output = 0;
        return false;
    }

    private static readonly Dictionary<string, double> LengthToMeters = new()
    {
        ["mm"] = 0.001, ["cm"] = 0.01, ["m"] = 1, ["km"] = 1000,
        ["in"] = 0.0254, ["ft"] = 0.3048, ["yd"] = 0.9144, ["mi"] = 1609.344
    };
    private static readonly Dictionary<string, double> MassToGrams = new()
    {
        ["mg"] = 0.001, ["g"] = 1, ["kg"] = 1000,
        ["oz"] = 28.349523125, ["lb"] = 453.59237, ["st"] = 6350.29318
    };
    private static readonly Dictionary<string, double> VolumeToMl = new()
    {
        ["ml"] = 1, ["l"] = 1000, ["tsp"] = 4.92892159375, ["tbsp"] = 14.78676478125,
        ["floz"] = 29.5735295625, ["cup"] = 236.5882365, ["pt"] = 473.176473, ["qt"] = 946.352946, ["gal"] = 3785.411784
    };
    private static readonly Dictionary<string, double> SpeedToMps = new()
    {
        ["m/s"] = 1, ["km/h"] = 1.0 / 3.6, ["mph"] = 0.44704, ["kn"] = 1852.0 / 3600.0
    };
    private static readonly Dictionary<string, double> AreaToM2 = new()
    {
        ["m2"] = 1, ["km2"] = 1_000_000, ["ft2"] = 0.09290304, ["ha"] = 10_000, ["acre"] = 4046.8564224
    };

    private static OpenUIValue EvalMixColor(IReadOnlyList<OpenUIValue> args)
    {
        var from = Arg(args, 0).ToDisplayString().Trim();
        var to = Arg(args, 1).ToDisplayString().Trim();
        var t = Math.Clamp(Arg(args, 2).ToNumber(), 0d, 1d);

        if (!TryParseHexRgb(from, out var r1, out var g1, out var b1) ||
            !TryParseHexRgb(to, out var r2, out var g2, out var b2))
            return OpenUIValue.FromString(from);

        var r = (int)Math.Round(r1 + (r2 - r1) * t);
        var g = (int)Math.Round(g1 + (g2 - g1) * t);
        var b = (int)Math.Round(b1 + (b2 - b1) * t);
        return OpenUIValue.FromString($"#{r:X2}{g:X2}{b:X2}".ToLowerInvariant());
    }

    private static bool TryParseHexRgb(string hex, out int r, out int g, out int b)
    {
        r = g = b = 0;
        var s = hex.StartsWith('#') ? hex[1..] : hex;
        if (s.Length == 3) s = $"{s[0]}{s[0]}{s[1]}{s[1]}{s[2]}{s[2]}";
        if (s.Length != 6) return false;
        return int.TryParse(s[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r)
            && int.TryParse(s[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g)
            && int.TryParse(s[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b);
    }

    private static OpenUIValue EvalFormat(IReadOnlyList<OpenUIValue> args)
    {
        var num = Arg(args, 0).ToNumber();
        var kind = args.Count > 1 && args[1] is not OpenUINull ? args[1].ToDisplayString().ToLowerInvariant() : "number";

        // Support both official Format(val, kind, decimals?, currency?) and shorthand Format(val, "currency", "USD")
        int? decimals = null;
        string? currency = null;
        if (args.Count > 2 && args[2] is not OpenUINull)
        {
            if (args[2] is OpenUIString s && !double.TryParse(s.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                currency = s.Value;
            else
                decimals = Math.Clamp((int)args[2].ToNumber(), 0, 8);
        }
        if (args.Count > 3 && args[3] is not OpenUINull)
            currency = args[3].ToDisplayString();

        var currSymbol = (currency ?? "USD").ToUpperInvariant() switch
        {
            "CNY" or "RMB" => "¥",
            "EUR" => "€",
            "GBP" => "£",
            "JPY" => "¥",
            _ => "$"
        };

        return kind switch
        {
            "currency" => OpenUIValue.FromString(
                $"{(num < 0 ? "-" : "")}{currSymbol}{Math.Abs(num).ToString($"N{decimals ?? (currency?.Equals("JPY", StringComparison.OrdinalIgnoreCase) == true ? 0 : 2)}", CultureInfo.InvariantCulture)}"),
            "percent" => OpenUIValue.FromString(
                $"{num.ToString(decimals.HasValue ? $"F{decimals.Value}" : "0.#", CultureInfo.InvariantCulture)}%"),
            "compact" => OpenUIValue.FromString(
                (currency is not null ? currSymbol : string.Empty) + Math.Abs(num) switch
                {
                    >= 1_000_000_000 => $"{(num < 0 ? "-" : "")}{Math.Abs(num) / 1_000_000_000:0.#}B",
                    >= 1_000_000 => $"{(num < 0 ? "-" : "")}{Math.Abs(num) / 1_000_000:0.#}M",
                    >= 1_000 => $"{(num < 0 ? "-" : "")}{Math.Abs(num) / 1_000:0.#}K",
                    _ => OpenUIValue.FormatJsNumber(num)
                }),
            _ => OpenUIValue.FromString(
                decimals.HasValue
                    ? num.ToString($"N{decimals.Value}", CultureInfo.InvariantCulture)
                    : num.ToString("#,##0.##", CultureInfo.InvariantCulture))
        };
    }

    private static OpenUIValue EvalDuration(IReadOnlyList<OpenUIValue> args)
    {
        var totalSec = Math.Max(0, (long)Math.Round(Arg(args, 0).ToNumber()));
        var style = args.Count > 1 ? args[1].ToDisplayString().ToLowerInvariant() : "short";
        var h = totalSec / 3600;
        var m = (totalSec % 3600) / 60;
        var s = totalSec % 60;

        if (style == "clock")
            return OpenUIValue.FromString(h > 0 ? $"{h}:{m:D2}:{s:D2}" : $"{m}:{s:D2}");

        if (h > 0) return OpenUIValue.FromString(s > 0 ? $"{h}h {m}m {s}s" : $"{h}h {m}m");
        if (m > 0) return OpenUIValue.FromString(s > 0 ? $"{m}m {s:D2}s" : $"{m}m");
        return OpenUIValue.FromString($"{s}s");
    }

    private static bool TryParseDate(OpenUIValue val, out DateTime dt)
    {
        if (val is OpenUINumber num)
        {
            var ms = num.Value > 1e11 ? (long)num.Value : (long)(num.Value * 1000);
            dt = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
            return true;
        }
        var str = val.ToDisplayString().Trim();
        if (DateTime.TryParseExact(str, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            return true;
        if (DateTimeOffset.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto))
        {
            dt = dto.LocalDateTime;
            return true;
        }
        return DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
    }

    private static OpenUIValue EvalFormatDate(IReadOnlyList<OpenUIValue> args)
    {
        if (!TryParseDate(Arg(args, 0), out var dt))
            return OpenUIValue.FromString(Arg(args, 0).ToDisplayString());

        var style = args.Count > 1 && args[1] is not OpenUINull ? args[1].ToDisplayString().ToLowerInvariant() : "date";
        var ci = CultureInfo.InvariantCulture;
        return OpenUIValue.FromString(style switch
        {
            "short" => dt.ToString("MMM d", ci),
            "long" => dt.ToString("dddd, MMMM d, yyyy", ci),
            "weekday" => dt.ToString("ddd", ci),
            "month" => dt.ToString("MMM yyyy", ci),
            "time" => dt.ToString("h:mm tt", ci),
            "datetime" => dt.ToString("MMM d, yyyy h:mm tt", ci),
            "iso" => dt.ToString("yyyy-MM-dd", ci),
            _ => dt.ToString("MMM d, yyyy", ci)
        });
    }

    private static double AggregateNumbers(List<double> values, string agg)
    {
        if (agg == "count") return values.Count;
        if (values.Count == 0) return 0d;
        return agg switch
        {
            "avg" => values.Average(),
            "min" => values.Min(),
            "max" => values.Max(),
            _ => values.Sum()
        };
    }

    private static OpenUIValue EvalGroupBy(IReadOnlyList<OpenUIValue> args)
    {
        var rows = AsList(args, 0);
        var keyField = Arg(args, 1).ToDisplayString();
        var valueField = args.Count > 2 && args[2] is not OpenUINull ? args[2].ToDisplayString() : string.Empty;
        var agg = args.Count > 3 && args[3] is not OpenUINull
            ? args[3].ToDisplayString().ToLowerInvariant()
            : (string.IsNullOrEmpty(valueField) ? "count" : "sum");

        var groups = new Dictionary<string, (OpenUIValue KeyVal, List<double> Vals)>(StringComparer.Ordinal);
        var order = new List<string>();

        foreach (var row in rows)
        {
            var kv = BuiltinFunctions.ResolveDotPath(row, keyField);
            var ks = kv.ToDisplayString();
            if (!groups.TryGetValue(ks, out var entry))
            {
                entry = (kv, []);
                groups[ks] = entry;
                order.Add(ks);
            }
            entry.Vals.Add(string.IsNullOrEmpty(valueField) ? 1d : BuiltinFunctions.ResolveDotPath(row, valueField).ToNumber());
        }

        var result = new List<OpenUIValue>(order.Count);
        foreach (var ks in order)
        {
            var g = groups[ks];
            result.Add(new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
            {
                ["key"] = g.KeyVal,
                ["value"] = OpenUIValue.FromNumber(AggregateNumbers(g.Vals, agg))
            }));
        }
        return new OpenUIArray(result);
    }

    private static OpenUIValue EvalPivot(IReadOnlyList<OpenUIValue> args)
    {
        var rows = AsList(args, 0);
        var rowKey = Arg(args, 1).ToDisplayString();
        var colKey = Arg(args, 2).ToDisplayString();
        var field = args.Count > 3 && args[3] is not OpenUINull ? args[3].ToDisplayString() : string.Empty;
        var agg = args.Count > 4 && args[4] is not OpenUINull
            ? args[4].ToDisplayString().ToLowerInvariant()
            : (string.IsNullOrEmpty(field) ? "count" : "sum");

        var rowOrder = new List<string>();
        var colSet = new List<string>();
        var table = new Dictionary<string, (OpenUIValue KeyVal, Dictionary<string, List<double>> Cols)>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            var rv = BuiltinFunctions.ResolveDotPath(row, rowKey);
            var rk = rv.ToDisplayString();
            var ck = BuiltinFunctions.ResolveDotPath(row, colKey).ToDisplayString();
            if (!colSet.Contains(ck)) colSet.Add(ck);

            if (!table.TryGetValue(rk, out var rEntry))
            {
                rEntry = (rv, new Dictionary<string, List<double>>(StringComparer.Ordinal));
                table[rk] = rEntry;
                rowOrder.Add(rk);
            }
            if (!rEntry.Cols.TryGetValue(ck, out var vals))
            {
                vals = [];
                rEntry.Cols[ck] = vals;
            }
            vals.Add(string.IsNullOrEmpty(field) ? 1d : BuiltinFunctions.ResolveDotPath(row, field).ToNumber());
        }

        var output = new List<OpenUIValue>(rowOrder.Count);
        foreach (var rk in rowOrder)
        {
            var rEntry = table[rk];
            var obj = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
            {
                ["key"] = rEntry.KeyVal
            };
            foreach (var ck in colSet)
            {
                var val = rEntry.Cols.TryGetValue(ck, out var vals) ? AggregateNumbers(vals, agg) : 0d;
                obj[ck] = OpenUIValue.FromNumber(val);
            }
            output.Add(new OpenUIObject(obj));
        }
        return new OpenUIArray(output);
    }

    private static OpenUIValue EvalBetween(IReadOnlyList<OpenUIValue> args)
    {
        var rows = AsList(args, 0);
        var field = Arg(args, 1).ToDisplayString();
        var minVal = Arg(args, 2);
        var maxVal = Arg(args, 3);
        var hasMin = minVal is not OpenUINull;
        var hasMax = maxVal is not OpenUINull;

        var kept = new List<OpenUIValue>();
        foreach (var row in rows)
        {
            var actual = BuiltinFunctions.ResolveDotPath(row, field);
            if (actual is OpenUINull) continue;

            if (actual is OpenUINumber || minVal is OpenUINumber || maxVal is OpenUINumber)
            {
                var n = actual.ToNumber();
                if (hasMin && n < minVal.ToNumber()) continue;
                if (hasMax && n > maxVal.ToNumber()) continue;
                kept.Add(row);
                continue;
            }

            if (TryParseDate(actual, out var d))
            {
                if (hasMin && TryParseDate(minVal, out var dMin) && d.Date < dMin.Date) continue;
                if (hasMax && TryParseDate(maxVal, out var dMax) && d.Date > dMax.Date) continue;
                kept.Add(row);
                continue;
            }

            var s = actual.ToDisplayString();
            if (hasMin && string.Compare(s, minVal.ToDisplayString(), StringComparison.Ordinal) < 0) continue;
            if (hasMax && string.Compare(s, maxVal.ToDisplayString(), StringComparison.Ordinal) > 0) continue;
            kept.Add(row);
        }
        return new OpenUIArray(kept);
    }

    private static OpenUIValue EvalBucket(IReadOnlyList<OpenUIValue> args)
    {
        var rows = AsList(args, 0);
        var dateField = Arg(args, 1).ToDisplayString();
        var unit = Arg(args, 2).ToDisplayString().ToLowerInvariant();
        var field = args.Count > 3 && args[3] is not OpenUINull ? args[3].ToDisplayString() : string.Empty;
        var agg = args.Count > 4 && args[4] is not OpenUINull
            ? args[4].ToDisplayString().ToLowerInvariant()
            : (string.IsNullOrEmpty(field) ? "count" : "sum");

        var buckets = new SortedDictionary<string, List<double>>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            if (!TryParseDate(BuiltinFunctions.ResolveDotPath(row, dateField), out var dt)) continue;
            var key = unit switch
            {
                "month" => dt.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                "week" => dt.Date.AddDays(-(((int)dt.DayOfWeek + 6) % 7)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                _ => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            };
            if (!buckets.TryGetValue(key, out var list))
            {
                list = [];
                buckets[key] = list;
            }
            list.Add(string.IsNullOrEmpty(field) ? 1d : BuiltinFunctions.ResolveDotPath(row, field).ToNumber());
        }

        return new OpenUIArray(buckets.Select(kv => (OpenUIValue)new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
        {
            ["key"] = OpenUIValue.FromString(kv.Key),
            ["value"] = OpenUIValue.FromNumber(AggregateNumbers(kv.Value, agg))
        })).ToList());
    }

    private static OpenUIValue EvalCumulative(IReadOnlyList<OpenUIValue> args)
    {
        var rows = AsList(args, 0);
        var field = Arg(args, 1).ToDisplayString();
        var running = 0d;
        var result = new List<OpenUIValue>(rows.Count);

        foreach (var row in rows)
        {
            if (string.IsNullOrEmpty(field))
            {
                running += row.ToNumber();
                result.Add(OpenUIValue.FromNumber(running));
            }
            else if (row is OpenUIObject obj)
            {
                running += BuiltinFunctions.ResolveDotPath(obj, field).ToNumber();
                var copy = new Dictionary<string, OpenUIValue>(obj.Properties, StringComparer.Ordinal)
                {
                    [field] = OpenUIValue.FromNumber(running)
                };
                result.Add(new OpenUIObject(copy));
            }
        }
        return new OpenUIArray(result);
    }

    private static OpenUIValue EvalMovingAvg(IReadOnlyList<OpenUIValue> args)
    {
        var rows = AsList(args, 0);
        var field = Arg(args, 1).ToDisplayString();
        var window = Math.Max(1, (int)Arg(args, 2).ToNumber());
        var nums = rows.Select(r => string.IsNullOrEmpty(field) ? r.ToNumber() : BuiltinFunctions.ResolveDotPath(r, field).ToNumber()).ToList();

        var result = new List<OpenUIValue>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var start = Math.Max(0, i - window + 1);
            var slice = nums.GetRange(start, i - start + 1);
            var avg = slice.Average();
            if (string.IsNullOrEmpty(field))
            {
                result.Add(OpenUIValue.FromNumber(avg));
            }
            else if (rows[i] is OpenUIObject obj)
            {
                var copy = new Dictionary<string, OpenUIValue>(obj.Properties, StringComparer.Ordinal)
                {
                    [field] = OpenUIValue.FromNumber(avg)
                };
                result.Add(new OpenUIObject(copy));
            }
        }
        return new OpenUIArray(result);
    }

    private static OpenUIValue EvalHistogram(IReadOnlyList<OpenUIValue> args)
    {
        var values = AsList(args, 0).Select(x => x.ToNumber()).ToList();
        var bins = Math.Clamp((int)Arg(args, 1).ToNumber(), 1, 100);
        if (values.Count == 0) return OpenUIArray.Empty;

        var min = args.Count > 2 && args[2] is not OpenUINull ? args[2].ToNumber() : values.Min();
        var max = args.Count > 3 && args[3] is not OpenUINull ? args[3].ToNumber() : values.Max();
        var span = max - min;
        if (span <= 0d) span = 1d;
        var width = span / bins;

        var counts = new int[bins];
        foreach (var v in values)
        {
            if (v < min || v > max) continue;
            var idx = (int)Math.Floor((v - min) / width);
            if (idx >= bins) idx = bins - 1;
            if (idx >= 0) counts[idx]++;
        }

        var result = new List<OpenUIValue>(bins);
        for (var i = 0; i < bins; i++)
        {
            var start = Math.Round(min + i * width, 2);
            result.Add(new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
            {
                ["key"] = OpenUIValue.FromString(OpenUIValue.FormatJsNumber(start)),
                ["value"] = OpenUIValue.FromNumber(counts[i])
            }));
        }
        return new OpenUIArray(result);
    }

    private static OpenUIValue EvalStats(IReadOnlyList<OpenUIValue> args)
    {
        var values = AsList(args, 0).Select(x => x.ToNumber()).OrderBy(x => x).ToList();
        if (values.Count == 0)
        {
            return new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
            {
                ["count"] = OpenUIValue.FromNumber(0),
                ["min"] = OpenUIValue.FromNumber(0),
                ["max"] = OpenUIValue.FromNumber(0),
                ["mean"] = OpenUIValue.FromNumber(0),
                ["median"] = OpenUIValue.FromNumber(0),
                ["stdev"] = OpenUIValue.FromNumber(0)
            });
        }

        var count = values.Count;
        var mean = values.Average();
        var median = count % 2 == 1 ? values[count / 2] : (values[count / 2 - 1] + values[count / 2]) / 2d;
        var variance = values.Sum(v => (v - mean) * (v - mean)) / count;

        return new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
        {
            ["count"] = OpenUIValue.FromNumber(count),
            ["min"] = OpenUIValue.FromNumber(values[0]),
            ["max"] = OpenUIValue.FromNumber(values[^1]),
            ["mean"] = OpenUIValue.FromNumber(mean),
            ["median"] = OpenUIValue.FromNumber(median),
            ["stdev"] = OpenUIValue.FromNumber(Math.Sqrt(variance))
        });
    }

    private static readonly (string Name, (string Description, OpenUIPropSpec[] Params, string ReturnType) Meta)[] FunctionDocs =
    [
        ("Append", ("Copy of list with item added at end", [new("list", "any[]", true), new("item", "any", true)], "any[]")),
        ("Prepend", ("Copy of list with item added at start", [new("list", "any[]", true), new("item", "any", true)], "any[]")),
        ("Concat", ("Joins two lists", [new("list", "any[]", true), new("more", "any[]", true)], "any[]")),
        ("Remove", ("Copy without items matching field == value", [new("list", "any[]", true), new("field", "string", true), new("value", "any", true)], "any[]")),
        ("RemoveAt", ("Copy without item at index", [new("list", "any[]", true), new("index", "number", true)], "any[]")),
        ("Update", ("Copy updating setField where field == value", [new("list", "any[]", true), new("field", "string", true), new("value", "any", true), new("setField", "string", true), new("setValue", "any", true)], "any[]")),
        ("Toggle", ("Toggle item presence in list", [new("list", "any[]", true), new("item", "any", true)], "any[]")),
        ("Includes", ("True if list or string contains item", [new("list", "any[] | string", true), new("item", "any", true)], "boolean")),
        ("Find", ("First item where field == value", [new("list", "any[]", true), new("field", "string", true), new("value", "any", true)], "any")),
        ("IndexOf", ("Index of item in list or -1", [new("list", "any[]", true), new("item", "any", true)], "number")),
        ("Take", ("First n items (negative: last n)", [new("list", "any[]", true), new("n", "number", true)], "any[]")),
        ("Slice", ("Slice list or string from start to end", [new("list", "any[] | string", true), new("start", "number", true), new("end", "number")], "any[] | string")),
        ("Unique", ("Distinct items in first-seen order", [new("list", "any[]", true)], "any[]")),
        ("Reverse", ("Copy in reverse order", [new("list", "any[]", true)], "any[]")),
        ("Range", ("Numbers from start up to end by step", [new("start", "number", true), new("end", "number", true), new("step", "number")], "number[]")),
        ("Pick", ("Random item from list", [new("list", "any[]", true)], "any")),
        ("Shuffle", ("Copy in random order", [new("list", "any[]", true)], "any[]")),
        ("Flatten", ("Flatten one level of nested lists", [new("list", "any[]", true)], "any[]")),
        ("Chunk", ("Split list into chunks of size", [new("list", "any[]", true), new("size", "number", true)], "any[][]")),
        ("Pow", ("base raised to exponent", [new("base", "number", true), new("exponent", "number", true)], "number")),
        ("Sqrt", ("Square root; null for negative", [new("number", "number", true)], "number")),
        ("Random", ("Random number between min and max", [new("min", "number", true), new("max", "number", true), new("integer", "boolean")], "number")),
        ("Clamp", ("Clamp number between min and max", [new("number", "number", true), new("min", "number", true), new("max", "number", true)], "number")),
        ("Percent", ("part / total * 100", [new("part", "number", true), new("total", "number", true)], "number")),
        ("Lerp", ("Linear interpolation from a to b by t", [new("a", "number", true), new("b", "number", true), new("t", "number", true)], "number")),
        ("Allocate", ("Split total proportionally to weights summing exactly to total", [new("total", "number", true), new("weights", "number[]", true), new("decimals", "number")], "number[]")),
        ("Payment", ("Periodic loan payment", [new("principal", "number", true), new("rate", "number", true), new("periods", "number", true)], "number")),
        ("Convert", ("Convert value across length/mass/volume/speed/area/temperature units", [new("value", "number", true), new("from", "string", true), new("to", "string", true)], "number")),
        ("Format", ("Format number as number/currency/percent/compact", [new("value", "number", true), new("kind", "string"), new("decimals", "number"), new("currency", "string")], "string")),
        ("Join", ("Join list items into string", [new("list", "any[]", true), new("sep", "string"), new("field", "string")], "string")),
        ("Plural", ("Format count + singular/plural word", [new("n", "number", true), new("word", "string", true), new("plural", "string")], "string")),
        ("Pad", ("Pad start of value to length", [new("value", "string | number", true), new("length", "number", true), new("char", "string")], "string")),
        ("Upper", ("Uppercase text", [new("text", "string", true)], "string")),
        ("Lower", ("Lowercase text", [new("text", "string", true)], "string")),
        ("Trim", ("Trim surrounding whitespace", [new("text", "string", true)], "string")),
        ("Capitalize", ("Capitalize each word", [new("text", "string", true)], "string")),
        ("Split", ("Split text by separator", [new("text", "string", true), new("sep", "string")], "string[]")),
        ("Replace", ("Replace occurrences in text", [new("text", "string", true), new("find", "string", true), new("replacement", "string", true)], "string")),
        ("Duration", ("Format seconds as short or clock duration", [new("seconds", "number", true), new("style", "string")], "string")),
        ("Default", ("Fallback when value is null/empty/NaN", [new("value", "any"), new("fallback", "any", true)], "any")),
        ("MixColor", ("Interpolate between two hex colors", [new("from", "string", true), new("to", "string", true), new("t", "number", true)], "string")),
        ("Now", ("Current UTC ISO timestamp", [], "string")),
        ("Today", ("Today's YYYY-MM-DD date", [], "string")),
        ("FormatDate", ("Format date string/timestamp", [new("date", "string | number", true), new("style", "string")], "string")),
        ("AddDays", ("Add days to date", [new("date", "string | number", true), new("days", "number", true)], "string")),
        ("AddMonths", ("Add months to date", [new("date", "string | number", true), new("months", "number", true)], "string")),
        ("DaysBetween", ("Calendar days between two dates", [new("from", "string | number", true), new("to", "string | number", true)], "number")),
        ("MonthsBetween", ("Whole months between two dates", [new("from", "string | number", true), new("to", "string | number", true)], "number")),
        ("StartOf", ("Start of week/month/year", [new("date", "string | number", true), new("unit", "string", true)], "string")),
        ("GroupBy", ("Group rows by key and aggregate field", [new("rows", "any[]", true), new("key", "string", true), new("field", "string"), new("agg", "string")], "{key, value}[]")),
        ("Pivot", ("Pivot rows into columns by colKey", [new("rows", "any[]", true), new("rowKey", "string", true), new("colKey", "string", true), new("field", "string"), new("agg", "string")], "Record[]")),
        ("Top", ("Top n rows ordered by field", [new("rows", "any[]", true), new("field", "string", true), new("n", "number", true), new("direction", "string")], "any[]")),
        ("Between", ("Filter rows with field between min and max", [new("rows", "any[]", true), new("field", "string", true), new("min", "any"), new("max", "any")], "any[]")),
        ("Bucket", ("Group rows into day/week/month date buckets", [new("rows", "any[]", true), new("dateField", "string", true), new("unit", "string", true), new("field", "string"), new("agg", "string")], "{key, value}[]")),
        ("Cumulative", ("Running total of field across rows", [new("rows", "any[]", true), new("field", "string", true)], "any[]")),
        ("MovingAvg", ("Rolling average of field over window", [new("rows", "any[]", true), new("field", "string", true), new("window", "number", true)], "any[]")),
        ("Change", ("Percent change from previous to current", [new("current", "number", true), new("previous", "number", true)], "number")),
        ("Histogram", ("Bin numeric values into equal-width histogram buckets", [new("values", "number[]", true), new("bins", "number", true), new("min", "number"), new("max", "number")], "{key, value}[]")),
        ("Stats", ("Summary statistics (count/min/max/mean/median/stdev)", [new("values", "number[]", true)], "{count, min, max, mean, median, stdev}"))
    ];

    private static readonly Dictionary<string, string> CanonicalNames =
        FunctionDocs.ToDictionary(x => x.Name, x => x.Name, StringComparer.OrdinalIgnoreCase);
}
