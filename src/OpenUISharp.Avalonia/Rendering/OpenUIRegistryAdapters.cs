using System.Collections;
using Avalonia.Controls;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;
using OpenUISharp.Register.Interface;

namespace OpenUISharp.Avalonia.Rendering;

internal static class OpenUIRegistryAdapters
{
    public static OpenUIThemeTokens ToTokens(this OpenUITheme t)
    {
        static OpenUIColor C(global::Avalonia.Media.Color c) => new(c.A, c.R, c.G, c.B);
        return new OpenUIThemeTokens
        {
            IsDark = t.IsDark,
            Surface = C(t.Surface),
            SurfaceSunk = C(t.SurfaceSunk),
            BorderDefault = C(t.BorderDefault),
            BorderInteractive = C(t.BorderInteractive),
            TextPrimary = C(t.TextPrimary),
            TextSecondary = C(t.TextSecondary),
            TextMuted = C(t.TextMuted),
            PrimaryActionBg = C(t.PrimaryActionBg),
            PrimaryActionFg = C(t.PrimaryActionFg),
            Accent = C(t.Accent),
            InfoBg = C(t.InfoBg),
            InfoFg = C(t.InfoFg),
            WarningBg = C(t.WarningBg),
            WarningFg = C(t.WarningFg),
            DangerBg = C(t.DangerBg),
            DangerFg = C(t.DangerFg),
            RadiusMd = t.RadiusMd.TopLeft,
            RadiusLg = t.RadiusLg.TopLeft
        };
    }

    public static OpenUIValue ToOpenUIValue(object? value) => value switch
    {
        null => OpenUIValue.Null,
        OpenUIValue v => v,
        bool b => OpenUIValue.FromBool(b),
        int i => OpenUIValue.FromNumber(i),
        long l => OpenUIValue.FromNumber(l),
        float f => OpenUIValue.FromNumber(f),
        double d => OpenUIValue.FromNumber(d),
        decimal m => OpenUIValue.FromNumber((double)m),
        string s => OpenUIValue.FromString(s),
        IReadOnlyDictionary<string, object?> dict => new OpenUIObject(dict.ToDictionary(kv => kv.Key, kv => ToOpenUIValue(kv.Value), StringComparer.Ordinal)),
        IDictionary rawDict => ConvertDictionary(rawDict),
        IEnumerable list => ConvertEnumerable(list),
        _ => OpenUIValue.FromString(value.ToString() ?? string.Empty)
    };

    private static OpenUIObject ConvertDictionary(IDictionary rawDict)
    {
        var map = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in rawDict)
        {
            if (entry.Key is null) continue;
            map[entry.Key.ToString() ?? string.Empty] = ToOpenUIValue(entry.Value);
        }
        return new OpenUIObject(map);
    }

    private static OpenUIArray ConvertEnumerable(IEnumerable list)
    {
        var items = new List<OpenUIValue>();
        foreach (var item in list)
            items.Add(ToOpenUIValue(item));
        return new OpenUIArray(items);
    }

    public static object? FromOpenUIValue(OpenUIValue? value) => value switch
    {
        null or OpenUINull => null,
        OpenUIBool b => b.Value,
        OpenUINumber n => n.Value,
        OpenUIString s => s.Value,
        OpenUIBinding bind => FromOpenUIValue(bind.CurrentValue),
        OpenUIArray arr => arr.Items.Select(FromOpenUIValue).ToList(),
        OpenUIObject obj => obj.Properties.ToDictionary(kv => kv.Key, kv => FromOpenUIValue(kv.Value), StringComparer.Ordinal),
        _ => value
    };

    public static OpenUIPropSpec ToPropSpec(OpenUIPropDescriptor prop) =>
        new(
            prop.Name,
            prop.TypeName,
            IsRequired: prop.IsRequired,
            IsBindable: prop.IsBindable,
            IsAction: prop.IsAction,
            Description: prop.Description,
            EnumValues: prop.EnumValues,
            DefaultValue: prop.DefaultValue is not null ? ToOpenUIValue(prop.DefaultValue) : null);
}

internal sealed class OpenUINodePropsAdapter(OpenUINode node) : IOpenUIProps
{
    internal OpenUINode Node { get; } = node;

    public string? GetString(string name)
    {
        var raw = Unwrap(Node.GetProp(name));
        return raw is null or OpenUINull ? null : raw.ToDisplayString();
    }

    public bool GetBool(string name, bool defaultValue = false)
    {
        var raw = Unwrap(Node.GetProp(name));
        return raw is null or OpenUINull ? defaultValue : raw.ToBool();
    }

    public double? GetDouble(string name)
    {
        var raw = Unwrap(Node.GetProp(name));
        return raw is OpenUINumber n ? n.Value : null;
    }

    public int? GetInt(string name)
    {
        var d = GetDouble(name);
        if (!d.HasValue || !double.IsFinite(d.Value))
            return null;
        return (int)Math.Clamp(Math.Round(d.Value), int.MinValue, int.MaxValue);
    }

    public IReadOnlyList<object?>? GetList(string name)
    {
        var raw = Unwrap(Node.GetProp(name));
        return raw is OpenUIArray arr
            ? arr.Items.Select(OpenUIRegistryAdapters.FromOpenUIValue).ToList()
            : null;
    }

    public IReadOnlyDictionary<string, object?>? GetDictionary(string name)
    {
        var raw = Unwrap(Node.GetProp(name));
        return raw is OpenUIObject obj
            ? obj.Properties.ToDictionary(kv => kv.Key, kv => OpenUIRegistryAdapters.FromOpenUIValue(kv.Value), StringComparer.Ordinal)
            : null;
    }

    public string? GetBoundStateName(string name) => Node.GetBinding(name)?.StateName;

    public bool HasAction(string name) => Node.GetAction(name) is { Steps.Count: > 0 };

    public object? GetRaw(string name) => Node.GetProp(name);

    private static OpenUIValue? Unwrap(OpenUIValue? v) => v is OpenUIBinding b ? b.CurrentValue : v;
}

internal sealed class AvaloniaRenderContextAdapter(OpenUIRenderContext inner, OpenUINode node) : IOpenUIRenderContext<Control>
{
    public bool IsStreaming => inner.IsStreaming;
    public bool IsDarkTheme => inner.IsDarkTheme;
    public OpenUIThemeTokens Theme => inner.Theme.ToTokens();

    public void SetState(string stateName, object? value) =>
        inner.SetState(stateName, OpenUIRegistryAdapters.ToOpenUIValue(value));

    public void SetFormField(string fieldName, object? value, string componentType) =>
        inner.SetFormField(fieldName, OpenUIRegistryAdapters.ToOpenUIValue(value), componentType);

    public Task TriggerActionAsync(string propName, string? fallbackMessage = null) =>
        inner.TriggerActionAsync(node.GetAction(propName), fallbackMessage);

    public Control? RenderChild(object? rawValue) =>
        rawValue is OpenUIValue val ? inner.RenderChild(val) : null;

    public IReadOnlyList<Control> RenderChildren(object? rawValue)
    {
        if (rawValue is not OpenUIValue val) return [];
        var values = OpenUIRenderContext.FlattenValues(val);
        var result = new List<Control>(values.Count);
        foreach (var item in values)
        {
            var ctrl = inner.RenderChild(item);
            if (ctrl is not null) result.Add(ctrl);
        }
        return result;
    }

    public Control WithPatcher(Control view, Func<IOpenUIProps, IOpenUIRenderContext<Control>, bool> patcher) =>
        OpenUIRenderContext.WithPatcher(view, (nextEl, nextCtx) =>
            patcher(new OpenUINodePropsAdapter(nextEl), new AvaloniaRenderContextAdapter(nextCtx, nextEl)));
}
