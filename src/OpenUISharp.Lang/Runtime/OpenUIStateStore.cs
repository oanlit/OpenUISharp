using System.Text.Json;
using System.Text.Json.Nodes;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Lang.Runtime;

public sealed record FormFieldEntry(OpenUIValue Value, string ComponentType);

/// <summary>
/// Reactive state store scoped to a single rendered OpenUI program (spec section 5).
/// Preserves user-modified values across re-parses and streaming updates.
/// </summary>
public sealed class OpenUIStateStore
{
    private readonly object _sync = new();
    private readonly Dictionary<string, OpenUIValue> _values = new(StringComparer.Ordinal);
    private readonly Dictionary<string, OpenUIValue> _defaults = new(StringComparer.Ordinal);
    private readonly HashSet<string> _userModified = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, FormFieldEntry>> _forms = new(StringComparer.Ordinal);

    public event Action<string, OpenUIValue>? StateChanged;

    public IReadOnlyDictionary<string, OpenUIValue> Values
    {
        get
        {
            lock (_sync)
                return new Dictionary<string, OpenUIValue>(_values, StringComparer.Ordinal);
        }
    }

    public OpenUIValue Get(string stateName)
    {
        var key = NormalizeKey(stateName);
        lock (_sync)
        {
            if (_values.TryGetValue(key, out var value)) return value;
            if (_defaults.TryGetValue(key, out var def)) return def;
            return OpenUIValue.Null;
        }
    }

    /// <summary>
    /// Declare a `$var` default value from parsing. Does not overwrite a value the user already modified.
    /// </summary>
    public void DeclareDefault(string stateName, OpenUIValue defaultValue)
    {
        var key = NormalizeKey(stateName);
        lock (_sync)
        {
            _defaults[key] = defaultValue;
            if (!_userModified.Contains(key))
            {
                _values[key] = defaultValue;
            }
        }
    }

    /// <summary>
    /// Set a `$var` value from user interaction or `@Set` action.
    /// </summary>
    public void Set(string stateName, OpenUIValue value)
    {
        var key = NormalizeKey(stateName);
        lock (_sync)
        {
            _userModified.Add(key);
            if (_values.TryGetValue(key, out var existing) && OpenUIValueComparer.DeepEquals(existing, value))
                return;

            _values[key] = value;
        }
        StateChanged?.Invoke(key, value);
    }

    /// <summary>
    /// Restore a `$var` back to its declared default (or null if undeclared) via `@Reset`.
    /// </summary>
    public void Reset(string stateName)
    {
        var key = NormalizeKey(stateName);
        OpenUIValue target;
        lock (_sync)
        {
            target = _defaults.TryGetValue(key, out var def) ? def : OpenUIValue.Null;
            _userModified.Remove(key);
            _values[key] = target;
        }
        StateChanged?.Invoke(key, target);
    }

    public void SetFormField(string? formName, string fieldName, OpenUIValue value, string componentType)
    {
        var scope = string.IsNullOrEmpty(formName) ? "__page__" : formName;
        lock (_sync)
        {
            if (!_forms.TryGetValue(scope, out var fields))
            {
                fields = new Dictionary<string, FormFieldEntry>(StringComparer.Ordinal);
                _forms[scope] = fields;
            }
            fields[fieldName] = new FormFieldEntry(value, componentType);
        }
    }

    public IReadOnlyDictionary<string, OpenUIValue> SnapshotFormState(string? formName)
    {
        var result = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
        lock (_sync)
        {
            if (!string.IsNullOrEmpty(formName))
            {
                if (_forms.TryGetValue(formName, out var fields))
                {
                    var formObj = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
                    foreach (var (field, entry) in fields)
                    {
                        formObj[field] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                        {
                            ["value"] = entry.Value,
                            ["componentType"] = OpenUIValue.FromString(entry.ComponentType)
                        });
                    }
                    result[formName] = new OpenUIObject(formObj);
                }
                return result;
            }

            // Outside a form: page `$variables` + page-level fields (spec 6.3)
            foreach (var (k, v) in _values)
                result[k] = v;

            if (_forms.TryGetValue("__page__", out var pageFields))
            {
                foreach (var (field, entry) in pageFields)
                {
                    result[field] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                    {
                        ["value"] = entry.Value,
                        ["componentType"] = OpenUIValue.FromString(entry.ComponentType)
                    });
                }
            }

            return result;
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _values.Clear();
            _defaults.Clear();
            _userModified.Clear();
            _forms.Clear();
        }
    }

    public string ToJson()
    {
        var obj = new JsonObject();
        lock (_sync)
        {
            foreach (var (k, v) in _values)
                obj[k] = v.ToJsonNode();
        }
        return obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    public void HydrateFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        JsonObject? parsed;
        try
        {
            parsed = JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return;
        }

        if (parsed is null) return;
        var hydrated = new List<(string Key, OpenUIValue Value)>(parsed.Count);
        lock (_sync)
        {
            foreach (var (k, v) in parsed)
            {
                var key = NormalizeKey(k);
                var val = OpenUIValue.FromJsonNode(v);
                _values[key] = val;
                _userModified.Add(key);
                hydrated.Add((key, val));
            }
        }

        foreach (var (key, val) in hydrated)
            StateChanged?.Invoke(key, val);
    }

    private static string NormalizeKey(string name) =>
        name.StartsWith('$') ? name : $"${name}";
}
