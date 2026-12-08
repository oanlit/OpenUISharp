using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Lang.Schema;

public sealed record OpenUIPropSpec(
    string Name,
    string TypeName,
    bool IsRequired = false,
    bool IsBindable = false,
    bool IsAction = false,
    string? Description = null,
    IReadOnlyList<string>? EnumValues = null
);

public sealed record OpenUIComponentSpec(
    string Name,
    string Description,
    IReadOnlyList<OpenUIPropSpec> Props,
    string? Group = null
)
{
    public string BuildSignature()
    {
        var args = Props.Select(p =>
        {
            var typeExpr = p.EnumValues is { Count: > 0 }
                ? string.Join(" | ", p.EnumValues.Select(v => $"\"{v}\""))
                : p.IsBindable
                    ? $"$binding<{p.TypeName}>"
                    : p.TypeName;
            var opt = p.IsRequired ? string.Empty : "?";
            return $"{p.Name}{opt}: {typeExpr}";
        });
        return $"{Name}({string.Join(", ", args)})";
    }
}

public sealed record OpenUIFunctionSpec(
    string Name,
    string Description,
    IReadOnlyList<OpenUIPropSpec> Params,
    string ReturnType,
    Func<IReadOnlyList<OpenUIValue>, OpenUIValue> Handler
);

public sealed record OpenUILibraryPromptOptions(
    bool InlineMode = true,
    string FenceTag = "openui",
    string? Preamble = null,
    IReadOnlyList<string>? AdditionalRules = null,
    IReadOnlyList<string>? Examples = null
);

/// <summary>
/// Declarative registry of components, custom `@Functions`, and root entry metadata.
/// Exports standard OpenUI LibrarySpec JSON and generates LLM system prompts.
/// </summary>
public sealed class OpenUILibrary
{
    private readonly Dictionary<string, OpenUIComponentSpec> _components = new(StringComparer.Ordinal);
    private readonly List<string> _componentOrder = [];
    private readonly Dictionary<string, OpenUIFunctionSpec> _functions = new(StringComparer.OrdinalIgnoreCase);

    public string? Id { get; init; }
    public string? RootComponent { get; set; }

    public IReadOnlyDictionary<string, OpenUIComponentSpec> Components => _components;
    public IReadOnlyDictionary<string, OpenUIFunctionSpec> Functions => _functions;

    public OpenUILibrary AddComponent(OpenUIComponentSpec spec)
    {
        if (!_components.ContainsKey(spec.Name))
            _componentOrder.Add(spec.Name);
        _components[spec.Name] = spec;
        return this;
    }

    public OpenUILibrary AddFunction(OpenUIFunctionSpec spec)
    {
        _functions[spec.Name] = spec;
        return this;
    }

    public bool TryGetComponent(string name, out OpenUIComponentSpec? spec) =>
        _components.TryGetValue(name, out spec);

    public bool TryGetFunction(string name, out OpenUIFunctionSpec? spec) =>
        _functions.TryGetValue(name, out spec);

    /// <summary>
    /// Export an OpenUI-compatible LibrarySpec JSON document for sharing with any backend language.
    /// </summary>
    public string ToSpecJson(bool indented = true)
    {
        var comps = new JsonObject();
        foreach (var name in _componentOrder)
        {
            var c = _components[name];
            comps[name] = new JsonObject
            {
                ["signature"] = c.BuildSignature(),
                ["description"] = c.Description
            };
        }

        var funcs = new JsonObject();
        foreach (var (name, f) in _functions)
        {
            var args = string.Join(", ", f.Params.Select(p => $"{p.Name}{(p.IsRequired ? "" : "?")}: {p.TypeName}"));
            funcs[name] = new JsonObject
            {
                ["signature"] = $"{name}({args}) -> {f.ReturnType}",
                ["description"] = f.Description
            };
        }

        var root = new JsonObject
        {
            ["id"] = Id ?? "openui-sharp",
            ["root"] = RootComponent,
            ["components"] = comps,
            ["functions"] = funcs
        };

        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = indented });
    }

    /// <summary>
    /// Generate a ready-to-use OpenUI Lang system prompt for an LLM.
    /// </summary>
    public string GenerateSystemPrompt(OpenUILibraryPromptOptions? options = null)
    {
        options ??= new OpenUILibraryPromptOptions();
        var sb = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(options.Preamble))
        {
            sb.AppendLine(options.Preamble.Trim());
        }
        else if (options.InlineMode)
        {
            sb.AppendLine("You can render live interactive native UI using OpenUI Lang inside fenced code blocks tagged ```" + options.FenceTag + ".");
            sb.AppendLine("Use normal Markdown for plain conversation and wrap OpenUI Lang programs inside ```" + options.FenceTag + " ... ``` whenever interactive controls, charts, KPI cards, tables, or forms improve the answer.");
        }
        else
        {
            sb.AppendLine("Respond using OpenUI Lang, a compact line-oriented declarative UI language. Your entire response must be valid OpenUI Lang statements.");
        }

        sb.AppendLine();
        sb.AppendLine("## Syntax Rules");
        sb.AppendLine("1. One statement per line: `name = Expression`.");
        sb.AppendLine($"2. `root` is the entry statement{(RootComponent is not null ? $" (typically `root = {RootComponent}([...])`)" : "")}.");
        sb.AppendLine("3. Components use PascalCase and positional arguments in exact signature order. Use `null` to skip an optional middle argument.");
        sb.AppendLine("4. Forward references are supported: write `root` first and define referenced statements below it.");
        sb.AppendLine("5. Reactive state variables start with `$` (e.g., `$count = 1`). Pass `$var` to bindable props for two-way binding.");
        sb.AppendLine("6. Expressions support `+ - * / % == != > < >= <= && || ! ? :` and dot/index access (`rows.amount`, `items[0]`).");
        sb.AppendLine("7. Built-in functions: `@Count`, `@First`, `@Last`, `@Sum`, `@Avg`, `@Min`, `@Max`, `@Filter`, `@Sort`, `@Round`, `@Abs`, `@Floor`, `@Ceil`, `@Each`, `@Format`, `@Percent`, `@Clamp`, `@Default`, `@Join`.");
        sb.AppendLine("8. Built-in actions: `@Set($var, expr)`, `@Reset($var)`, `@ToAssistant(msg, ctx?)`, `@OpenUrl(url)`, `@Run(ref)`. Combine multiple actions with `Action([...])`.");
        sb.AppendLine();

        sb.AppendLine("## Available Components");
        foreach (var group in _componentOrder.Select(n => _components[n]).GroupBy(c => c.Group ?? "General"))
        {
            sb.AppendLine($"### {group.Key}");
            foreach (var c in group)
            {
                sb.AppendLine($"- `{c.BuildSignature()}` — {c.Description}");
            }
            sb.AppendLine();
        }

        if (_functions.Count > 0)
        {
            sb.AppendLine("## Custom Functions");
            foreach (var f in _functions.Values)
            {
                var args = string.Join(", ", f.Params.Select(p => $"{p.Name}{(p.IsRequired ? "" : "?")}: {p.TypeName}"));
                sb.AppendLine($"- `@{f.Name}({args}) -> {f.ReturnType}` — {f.Description}");
            }
            sb.AppendLine();
        }

        if (options.AdditionalRules is { Count: > 0 })
        {
            sb.AppendLine("## Additional Rules");
            foreach (var rule in options.AdditionalRules)
                sb.AppendLine($"- {rule}");
            sb.AppendLine();
        }

        if (options.Examples is { Count: > 0 })
        {
            sb.AppendLine("## Examples");
            foreach (var ex in options.Examples)
            {
                sb.AppendLine("```" + options.FenceTag);
                sb.AppendLine(ex.Trim());
                sb.AppendLine("```");
            }
        }

        return sb.ToString().TrimEnd();
    }
}
