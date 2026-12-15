using System.Globalization;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Lang.Runtime;

/// <summary>
/// Built-in `@` functions defined in OpenUI Lang spec section 3.4, plus commonly used
/// helper functions from OpenUI's Intelligent UI library (`@Format`, `@Percent`, `@Clamp`,
/// `@Default`, `@Join`, `@Includes`, `@Toggle`, `@Append`, `@Remove`, `@Range`, `@Plural`).
/// </summary>
public static class BuiltinFunctions
{
    private static readonly Dictionary<string, string> CanonicalNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Count"] = "Count",
        ["First"] = "First",
        ["Last"] = "Last",
        ["Sum"] = "Sum",
        ["Avg"] = "Avg",
        ["Min"] = "Min",
        ["Max"] = "Max",
        ["Filter"] = "Filter",
        ["Sort"] = "Sort",
        ["Round"] = "Round",
        ["Abs"] = "Abs",
        ["Floor"] = "Floor",
        ["Ceil"] = "Ceil"
    };

    public static bool TryInvoke(string name, IReadOnlyList<OpenUIValue> args, out OpenUIValue result)
    {
        result = OpenUIValue.Null;
        var canonical = CanonicalNames.TryGetValue(name, out var mapped) ? mapped : name;

        switch (canonical)
        {
            case "Count":
                result = OpenUIValue.FromNumber(args.Count > 0 && args[0] is OpenUIArray arrCount ? arrCount.Items.Count : 0);
                return true;

            case "First":
                result = args.Count > 0 && args[0] is OpenUIArray arrFirst && arrFirst.Items.Count > 0
                    ? arrFirst.Items[0]
                    : OpenUIValue.Null;
                return true;

            case "Last":
                result = args.Count > 0 && args[0] is OpenUIArray arrLast && arrLast.Items.Count > 0
                    ? arrLast.Items[^1]
                    : OpenUIValue.Null;
                return true;

            case "Sum":
                result = OpenUIValue.FromNumber(
                    args.Count > 0 && args[0] is OpenUIArray arrSum
                        ? arrSum.Items.Sum(x => x.ToNumber())
                        : 0d);
                return true;

            case "Avg":
                result = OpenUIValue.FromNumber(
                    args.Count > 0 && args[0] is OpenUIArray arrAvg && arrAvg.Items.Count > 0
                        ? arrAvg.Items.Average(x => x.ToNumber())
                        : 0d);
                return true;

            case "Min":
                result = OpenUIValue.FromNumber(
                    args.Count > 0 && args[0] is OpenUIArray arrMin && arrMin.Items.Count > 0
                        ? arrMin.Items.Min(x => x.ToNumber())
                        : 0d);
                return true;

            case "Max":
                result = OpenUIValue.FromNumber(
                    args.Count > 0 && args[0] is OpenUIArray arrMax && arrMax.Items.Count > 0
                        ? arrMax.Items.Max(x => x.ToNumber())
                        : 0d);
                return true;

            case "Filter":
                result = EvalFilter(args);
                return true;

            case "Sort":
                result = EvalSort(args);
                return true;

            case "Round":
            {
                var decimals = args.Count > 1 ? (int)args[1].ToNumber() : 0;
                result = MapScalarOrList(args.Count > 0 ? args[0] : OpenUIValue.Null, n => JsRound(n, decimals));
                return true;
            }

            case "Abs":
                result = MapScalarOrList(args.Count > 0 ? args[0] : OpenUIValue.Null, Math.Abs);
                return true;

            case "Floor":
                result = MapScalarOrList(args.Count > 0 ? args[0] : OpenUIValue.Null, Math.Floor);
                return true;

            case "Ceil":
                result = MapScalarOrList(args.Count > 0 ? args[0] : OpenUIValue.Null, Math.Ceiling);
                return true;

            default:
                return IntelligentFunctions.TryInvoke(name, args, out result);
        }
    }

    private static OpenUIValue EvalFilter(IReadOnlyList<OpenUIValue> args)
    {
        if (args.Count == 0 || args[0] is not OpenUIArray arr)
            return OpenUIArray.Empty;

        var field = args.Count > 1 ? args[1].ToDisplayString() : string.Empty;
        var op = args.Count > 2 && args[2] is not OpenUINull ? args[2].ToDisplayString() : "==";
        var target = args.Count > 3 ? args[3] : OpenUIValue.Null;

        var kept = new List<OpenUIValue>();
        foreach (var item in arr.Items)
        {
            var actual = ResolveDotPath(item, field);
            var matched = op switch
            {
                "==" => OpenUIValue.LooselyEquals(actual, target),
                "!=" => !OpenUIValue.LooselyEquals(actual, target),
                ">" => actual.ToNumber() > target.ToNumber(),
                "<" => actual.ToNumber() < target.ToNumber(),
                ">=" => actual.ToNumber() >= target.ToNumber(),
                "<=" => actual.ToNumber() <= target.ToNumber(),
                "contains" => actual.ToDisplayString().Contains(target.ToDisplayString(), StringComparison.Ordinal),
                _ => false
            };
            if (matched) kept.Add(item);
        }

        return new OpenUIArray(kept);
    }

    private static OpenUIValue EvalSort(IReadOnlyList<OpenUIValue> args)
    {
        if (args.Count == 0 || args[0] is not OpenUIArray arr)
            return args.Count > 0 ? args[0] : OpenUIValue.Null;

        var field = args.Count > 1 ? args[1].ToDisplayString() : string.Empty;
        var desc = args.Count > 2 && string.Equals(args[2].ToDisplayString(), "desc", StringComparison.Ordinal);

        var indexed = arr.Items.Select((item, idx) => (Item: item, Index: idx, Key: ResolveDotPath(item, field))).ToList();
        indexed.Sort((a, b) =>
        {
            var cmp = CompareSortValues(a.Key, b.Key);
            if (cmp != 0) return desc ? -cmp : cmp;
            return a.Index.CompareTo(b.Index); // stable sort
        });

        return new OpenUIArray(indexed.Select(x => x.Item).ToList());
    }

    private static int CompareSortValues(OpenUIValue a, OpenUIValue b)
    {
        if (TryAsSortNumber(a, out var na) && TryAsSortNumber(b, out var nb))
            return na.CompareTo(nb);

        var sa = a is OpenUINull ? string.Empty : a.ToDisplayString();
        var sb = b is OpenUINull ? string.Empty : b.ToDisplayString();
        return string.Compare(sa, sb, StringComparison.CurrentCulture);
    }

    private static bool TryAsSortNumber(OpenUIValue v, out double num)
    {
        if (v is OpenUINumber n) { num = n.Value; return true; }
        if (v is OpenUIString s && !string.IsNullOrWhiteSpace(s.Value) &&
            double.TryParse(s.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out num))
            return true;
        num = 0;
        return false;
    }

    public static OpenUIValue ResolveDotPath(OpenUIValue value, string dotPath)
    {
        if (string.IsNullOrEmpty(dotPath)) return value;
        var current = value;
        foreach (var part in dotPath.Split('.'))
        {
            if (current is OpenUIObject obj)
                current = obj.Get(part);
            else
                return OpenUIValue.Null;
        }
        return current;
    }

    private static OpenUIValue MapScalarOrList(OpenUIValue value, Func<double, double> fn)
    {
        if (value is OpenUIArray arr)
            return new OpenUIArray(arr.Items.Select(item => MapScalarOrList(item, fn)).ToList());
        return OpenUIValue.FromNumber(fn(value.ToNumber()));
    }

    /// <summary>JavaScript Math.round semantics (half rounds toward +Infinity).</summary>
    private static double JsRound(double value, int decimals)
    {
        var factor = Math.Pow(10, Math.Clamp(decimals, 0, 12));
        var scaled = value * factor;
        return Math.Floor(scaled + 0.5) / factor;
    }
}
