using System.Globalization;
using System.Text.Json.Nodes;

namespace OpenUISharp.Lang.Values;

public enum OpenUIValueKind
{
    Null,
    Bool,
    Number,
    String,
    Array,
    Object,
    Node,
    Binding,
    ReactiveAssign,
    ActionPlan
}

/// <summary>
/// Runtime value union for OpenUI Lang evaluation and rendering.
/// Follows ECMA-262 coercion rules defined in OpenUI Lang spec section 3.1.
/// </summary>
public abstract record OpenUIValue
{
    public static readonly OpenUINull Null = new();
    public static readonly OpenUIBool True = new(true);
    public static readonly OpenUIBool False = new(false);

    public abstract OpenUIValueKind Kind { get; }

    public static OpenUIBool FromBool(bool value) => value ? True : False;
    public static OpenUINumber FromNumber(double value) => new(double.IsNaN(value) || double.IsInfinity(value) ? 0 : value);
    public static OpenUIString FromString(string? value) => new(value ?? string.Empty);

    public virtual double ToNumber() => Kind switch
    {
        OpenUIValueKind.Number => ((OpenUINumber)this).Value,
        OpenUIValueKind.Bool => ((OpenUIBool)this).Value ? 1d : 0d,
        OpenUIValueKind.String => ParseJsNumber(((OpenUIString)this).Value),
        _ => 0d
    };

    public virtual bool ToBool() => Kind switch
    {
        OpenUIValueKind.Null => false,
        OpenUIValueKind.Bool => ((OpenUIBool)this).Value,
        OpenUIValueKind.Number => ((OpenUINumber)this).Value is var n && n != 0d && !double.IsNaN(n),
        OpenUIValueKind.String => ((OpenUIString)this).Value.Length > 0,
        _ => true // Array, Object, Node, Binding, ActionPlan are truthy
    };

    public virtual string ToDisplayString() => Kind switch
    {
        OpenUIValueKind.Null => string.Empty,
        OpenUIValueKind.Bool => ((OpenUIBool)this).Value ? "true" : "false",
        OpenUIValueKind.Number => FormatJsNumber(((OpenUINumber)this).Value),
        OpenUIValueKind.String => ((OpenUIString)this).Value,
        OpenUIValueKind.Binding => ((OpenUIBinding)this).CurrentValue.ToDisplayString(),
        _ => ToJsonNode()?.ToJsonString() ?? string.Empty
    };

    public static double ParseJsNumber(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length == 0) return 0d;
        if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var num) && !double.IsNaN(num) && !double.IsInfinity(num))
        {
            return num;
        }
        return 0d;
    }

    public static string FormatJsNumber(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value == 0d) return "0";
        var s = value.ToString(CultureInfo.InvariantCulture);
        return s.Replace('E', 'e');
    }

    /// <summary>ECMA-262 IsLooselyEqual (==) for OpenUI scalar and structural values.</summary>
    public static bool LooselyEquals(OpenUIValue? left, OpenUIValue? right)
    {
        left ??= Null;
        right ??= Null;

        if (left.Kind == right.Kind)
        {
            return left.Kind switch
            {
                OpenUIValueKind.Null => true,
                OpenUIValueKind.Bool => ((OpenUIBool)left).Value == ((OpenUIBool)right).Value,
                OpenUIValueKind.Number => ((OpenUINumber)left).Value == ((OpenUINumber)right).Value,
                OpenUIValueKind.String => string.Equals(((OpenUIString)left).Value, ((OpenUIString)right).Value, StringComparison.Ordinal),
                _ => ReferenceEquals(left, right) || left.Equals(right)
            };
        }

        if (left.Kind == OpenUIValueKind.Null || right.Kind == OpenUIValueKind.Null)
            return false;

        if (left.Kind == OpenUIValueKind.Bool)
            return LooselyEquals(FromNumber(((OpenUIBool)left).Value ? 1d : 0d), right);

        if (right.Kind == OpenUIValueKind.Bool)
            return LooselyEquals(left, FromNumber(((OpenUIBool)right).Value ? 1d : 0d));

        if (left.Kind == OpenUIValueKind.Number && right.Kind == OpenUIValueKind.String)
        {
            var s = ((OpenUIString)right).Value.Trim();
            if (s.Length == 0) return ((OpenUINumber)left).Value == 0d;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                && ((OpenUINumber)left).Value == parsed;
        }

        if (left.Kind == OpenUIValueKind.String && right.Kind == OpenUIValueKind.Number)
            return LooselyEquals(right, left);

        return false;
    }

    public abstract JsonNode? ToJsonNode();

    public static OpenUIValue FromJsonNode(JsonNode? node)
    {
        if (node is null) return Null;
        if (node is JsonValue jv)
        {
            if (jv.TryGetValue<bool>(out var b)) return FromBool(b);
            if (jv.TryGetValue<double>(out var d)) return FromNumber(d);
            if (jv.TryGetValue<long>(out var l)) return FromNumber(l);
            if (jv.TryGetValue<int>(out var i)) return FromNumber(i);
            if (jv.TryGetValue<decimal>(out var dec)) return FromNumber((double)dec);
            if (jv.TryGetValue<float>(out var fl)) return FromNumber(fl);
            if (jv.TryGetValue<string>(out var s)) return FromString(s);
            return Null;
        }
        if (node is JsonArray arr)
        {
            var items = new List<OpenUIValue>(arr.Count);
            foreach (var item in arr) items.Add(FromJsonNode(item));
            return new OpenUIArray(items);
        }
        if (node is JsonObject obj)
        {
            var dict = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
            foreach (var kv in obj) dict[kv.Key] = FromJsonNode(kv.Value);
            return new OpenUIObject(dict);
        }
        return Null;
    }
}

public sealed record OpenUINull : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.Null;
    public override JsonNode? ToJsonNode() => null;
}

public sealed record OpenUIBool(bool Value) : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.Bool;
    public override JsonNode? ToJsonNode() => JsonValue.Create(Value);
}

public sealed record OpenUINumber(double Value) : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.Number;
    public override JsonNode? ToJsonNode() =>
        Math.Truncate(Value) == Value && Value >= -9223372036854775808.0 && Value < 9223372036854775808.0
            ? JsonValue.Create((long)Value)
            : JsonValue.Create(Value);
}

public sealed record OpenUIString(string Value) : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.String;
    public override JsonNode? ToJsonNode() => JsonValue.Create(Value);
}

public sealed record OpenUIArray(IReadOnlyList<OpenUIValue> Items) : OpenUIValue
{
    public static readonly OpenUIArray Empty = new([]);
    public override OpenUIValueKind Kind => OpenUIValueKind.Array;

    public override JsonNode ToJsonNode()
    {
        var arr = new JsonArray();
        foreach (var item in Items) arr.Add(item.ToJsonNode());
        return arr;
    }
}

public sealed record OpenUIObject(IReadOnlyDictionary<string, OpenUIValue> Properties) : OpenUIValue
{
    public static readonly OpenUIObject Empty = new(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal));
    public override OpenUIValueKind Kind => OpenUIValueKind.Object;

    public OpenUIValue Get(string key) =>
        Properties.TryGetValue(key, out var val) ? val : Null;

    public override JsonNode ToJsonNode()
    {
        var obj = new JsonObject();
        foreach (var (k, v) in Properties) obj[k] = v.ToJsonNode();
        return obj;
    }
}

public sealed record OpenUINode(
    string TypeName,
    IReadOnlyDictionary<string, OpenUIValue> Props,
    IReadOnlyList<OpenUIValue> PositionalArgs,
    string? StatementId = null
) : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.Node;

    public OpenUIValue GetProp(string name) =>
        Props.TryGetValue(name, out var val) ? val : Null;

    public OpenUIValue GetPropOrPositional(string name, int index)
    {
        if (Props.TryGetValue(name, out var val)) return val;
        return index >= 0 && index < PositionalArgs.Count ? PositionalArgs[index] : Null;
    }

    public string? GetString(string name)
    {
        var val = GetProp(name);
        return val is OpenUINull ? null : val.ToDisplayString();
    }

    public double GetNumber(string name, double defaultValue = 0d)
    {
        var val = GetProp(name);
        return val is OpenUINull ? defaultValue : val.ToNumber();
    }

    public bool GetBool(string name, bool defaultValue = false)
    {
        var val = GetProp(name);
        return val is OpenUINull ? defaultValue : val.ToBool();
    }

    public OpenUIBinding? GetBinding(string name) => GetProp(name) as OpenUIBinding;

    public OpenUIActionPlan? GetAction(string name) => GetProp(name) as OpenUIActionPlan;

    public OpenUIObject? GetObject(string name) => GetProp(name) as OpenUIObject;

    public override JsonNode ToJsonNode()
    {
        var propsObj = new JsonObject();
        foreach (var (k, v) in Props) propsObj[k] = v.ToJsonNode();
        return new JsonObject
        {
            ["type"] = TypeName,
            ["props"] = propsObj
        };
    }
}

/// <summary>
/// Two-way state binding passed when a `$variable` is used in a bindable component prop.
/// </summary>
public sealed record OpenUIBinding(string StateName, OpenUIValue CurrentValue) : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.Binding;

    public override double ToNumber() => CurrentValue.ToNumber();
    public override bool ToBool() => CurrentValue.ToBool();

    public override JsonNode ToJsonNode() => new JsonObject
    {
        ["$binding"] = StateName
    };
}

/// <summary>
/// Reactive assignment expression (`$target = expr`) used for two-way binding transforms (spec §1.5).
/// </summary>
public sealed record OpenUIReactiveAssign(string Target, Ast.ExprNode Expression) : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.ReactiveAssign;

    public override JsonNode ToJsonNode() => new JsonObject
    {
        ["$assign"] = Target
    };
}

public sealed record OpenUIActionStep(
    string ActionName,
    IReadOnlyList<Ast.ExprNode> RawArgs,
    IReadOnlyDictionary<string, OpenUIValue>? CapturedLocals = null
);

public sealed record OpenUIActionPlan(IReadOnlyList<OpenUIActionStep> Steps) : OpenUIValue
{
    public override OpenUIValueKind Kind => OpenUIValueKind.ActionPlan;

    public override JsonNode ToJsonNode()
    {
        var arr = new JsonArray();
        foreach (var step in Steps)
        {
            arr.Add(new JsonObject
            {
                ["action"] = step.ActionName,
                ["argCount"] = step.RawArgs.Count
            });
        }
        return new JsonObject { ["actions"] = arr };
    }
}

public sealed record OpenUIError(
    string Source,
    string Code,
    string Message,
    string? StatementId = null,
    string? Component = null,
    string? Path = null,
    string? Hint = null,
    string? Severity = null
);

public sealed record OpenUIActionEvent(
    string Type,
    string HumanFriendlyMessage,
    IReadOnlyDictionary<string, OpenUIValue> Params,
    string? FormName = null,
    IReadOnlyDictionary<string, OpenUIValue>? FormState = null
);
