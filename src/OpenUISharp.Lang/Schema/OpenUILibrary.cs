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
    IReadOnlyList<string>? EnumValues = null,
    OpenUIValue? DefaultValue = null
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
            var opt = (p.IsRequired && p.DefaultValue is null) ? string.Empty : "?";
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

public sealed record OpenUIActionSpec(
    string Name,
    string Description,
    IReadOnlyList<OpenUIPropSpec> Params
);

public sealed record OpenUILibraryPromptOptions(
    bool InlineMode = true,
    string FenceTag = "openui",
    string? Preamble = null,
    IReadOnlyList<string>? AdditionalRules = null,
    IReadOnlyList<string>? Examples = null,
    bool ToolCalls = false,
    bool Bindings = true,
    bool BuiltinFunctions = true,
    bool EditMode = false,
    IReadOnlyList<string>? Tools = null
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
    private readonly Dictionary<string, OpenUIActionSpec> _actions = new(StringComparer.OrdinalIgnoreCase);

    public string? Id { get; init; }
    public string? RootComponent { get; set; }

    public IReadOnlyDictionary<string, OpenUIComponentSpec> Components => _components;
    public IReadOnlyDictionary<string, OpenUIFunctionSpec> Functions => _functions;
    public IReadOnlyDictionary<string, OpenUIActionSpec> Actions => _actions;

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

    public OpenUILibrary AddAction(OpenUIActionSpec spec)
    {
        _actions[spec.Name] = spec;
        return this;
    }

    public bool TryGetComponent(string name, out OpenUIComponentSpec? spec) =>
        _components.TryGetValue(name, out spec);

    public bool TryGetFunction(string name, out OpenUIFunctionSpec? spec) =>
        _functions.TryGetValue(name, out spec);

    public bool TryGetAction(string name, out OpenUIActionSpec? spec) =>
        _actions.TryGetValue(name, out spec);

    /// <summary>
    /// Export an OpenUI-compatible LibrarySpec JSON document for sharing with any backend language.
    /// </summary>
    public string ToSpecJson(bool indented = true)
    {
        var comps = new JsonObject();
        var schemaProps = new JsonObject();
        var schemaDefs = new JsonObject();
        var groupsMap = new Dictionary<string, JsonArray>(StringComparer.Ordinal);

        var usesActionExpression = false;
        foreach (var name in _componentOrder)
        {
            var c = _components[name];
            comps[name] = new JsonObject
            {
                ["signature"] = c.BuildSignature(),
                ["description"] = c.Description
            };

            schemaProps[name] = new JsonObject { ["$ref"] = $"#/$defs/{name}" };

            var defProps = new JsonObject();
            var reqArr = new JsonArray();
            foreach (var p in c.Props)
            {
                if (p.IsAction || string.Equals(p.TypeName, "ActionExpression", StringComparison.OrdinalIgnoreCase))
                    usesActionExpression = true;
                defProps[p.Name] = BuildPropJsonSchema(p);
                if (p.IsRequired && p.DefaultValue is null)
                    reqArr.Add(p.Name);
            }

            var defObj = new JsonObject
            {
                ["type"] = "object",
                ["description"] = c.Description,
                ["properties"] = defProps
            };
            if (reqArr.Count > 0) defObj["required"] = reqArr;
            schemaDefs[name] = defObj;

            var groupName = c.Group ?? "Other";
            if (!groupsMap.TryGetValue(groupName, out var gArr))
            {
                gArr = new JsonArray();
                groupsMap[groupName] = gArr;
            }
            gArr.Add(name);
        }

        if (usesActionExpression)
        {
            schemaDefs["ActionExpression"] = new JsonObject
            {
                ["anyOf"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["type"] = new JsonObject { ["const"] = "open_url" },
                            ["url"] = new JsonObject { ["type"] = "string" }
                        },
                        ["required"] = new JsonArray { "type", "url" }
                    },
                    new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["type"] = new JsonObject { ["const"] = "continue_conversation" },
                            ["context"] = new JsonObject()
                        },
                        ["required"] = new JsonArray { "type" }
                    },
                    new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["type"] = new JsonObject { ["type"] = "string" },
                            ["params"] = new JsonObject { ["type"] = "object" }
                        },
                        ["required"] = new JsonArray { "type" }
                    }
                }
            };
        }

        var componentGroups = new JsonArray();
        foreach (var (gName, gComps) in groupsMap)
        {
            componentGroups.Add(new JsonObject
            {
                ["name"] = gName,
                ["components"] = gComps
            });
        }

        var funcs = new JsonObject();
        var schemaFuncs = new JsonObject();
        foreach (var (name, f) in _functions)
        {
            var args = string.Join(", ", f.Params.Select(p => $"{p.Name}{(p.IsRequired && p.DefaultValue is null ? "" : "?")}: {p.TypeName}"));
            funcs[name] = new JsonObject
            {
                ["signature"] = $"{name}({args}) -> {f.ReturnType}",
                ["description"] = f.Description
            };
            schemaFuncs[name] = new JsonObject
            {
                ["description"] = f.Description,
                ["params"] = BuildParamsObjectSchema(f.Params),
                ["returns"] = BuildTypeJsonSchema(f.ReturnType)
            };
        }

        var actions = new JsonObject();
        var schemaActions = new JsonObject();
        foreach (var (name, a) in _actions)
        {
            var args = string.Join(", ", a.Params.Select(p => $"{p.Name}{(p.IsRequired && p.DefaultValue is null ? "" : "?")}: {p.TypeName}"));
            actions[name] = new JsonObject
            {
                ["signature"] = $"{name}({args})",
                ["description"] = a.Description
            };
            schemaActions[name] = new JsonObject
            {
                ["description"] = a.Description,
                ["params"] = BuildParamsObjectSchema(a.Params)
            };
        }

        var root = new JsonObject
        {
            ["id"] = Id ?? "openui-sharp",
            ["root"] = RootComponent,
            ["schema"] = new JsonObject
            {
                ["properties"] = schemaProps,
                ["$defs"] = schemaDefs,
                ["functions"] = schemaFuncs,
                ["actions"] = schemaActions
            },
            ["components"] = comps,
            ["componentGroups"] = componentGroups,
            ["functions"] = funcs,
            ["actions"] = actions
        };

        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = indented });
    }

    private JsonObject BuildParamsObjectSchema(IReadOnlyList<OpenUIPropSpec> parameters)
    {
        var props = new JsonObject();
        var req = new JsonArray();
        foreach (var p in parameters)
        {
            props[p.Name] = BuildPropJsonSchema(p);
            if (p.IsRequired && p.DefaultValue is null)
                req.Add(p.Name);
        }
        var obj = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = props
        };
        if (req.Count > 0) obj["required"] = req;
        return obj;
    }

    private JsonObject BuildPropJsonSchema(OpenUIPropSpec p)
    {
        var obj = (p.IsAction || string.Equals(p.TypeName, "ActionExpression", StringComparison.OrdinalIgnoreCase))
            ? new JsonObject { ["$ref"] = "#/$defs/ActionExpression" }
            : BuildTypeJsonSchema(p.TypeName);

        if (p.EnumValues is { Count: > 0 })
        {
            var eArr = new JsonArray();
            foreach (var ev in p.EnumValues) eArr.Add(ev);
            obj["type"] = "string";
            obj["enum"] = eArr;
        }
        if (p.DefaultValue is not null)
            obj["default"] = p.DefaultValue.ToJsonNode();
        if (!string.IsNullOrEmpty(p.Description))
            obj["description"] = p.Description;
        return obj;
    }

    private JsonObject BuildTypeJsonSchema(string typeExpr)
    {
        var t = typeExpr.Trim();
        if (string.IsNullOrEmpty(t) || string.Equals(t, "any", StringComparison.OrdinalIgnoreCase))
            return new JsonObject();

        if (t.Contains('|'))
        {
            var anyOf = new JsonArray();
            foreach (var part in t.Split('|'))
                anyOf.Add(BuildTypeJsonSchema(part));
            return new JsonObject { ["anyOf"] = anyOf };
        }

        if (t.EndsWith("[]", StringComparison.Ordinal))
        {
            return new JsonObject
            {
                ["type"] = "array",
                ["items"] = BuildTypeJsonSchema(t[..^2])
            };
        }

        if (t.StartsWith('"') && t.EndsWith('"') && t.Length >= 2)
            return new JsonObject { ["const"] = t[1..^1] };

        if (t.StartsWith('{') && t.EndsWith('}'))
            return new JsonObject { ["type"] = "object" };

        if (string.Equals(t, "ActionExpression", StringComparison.OrdinalIgnoreCase))
            return new JsonObject { ["$ref"] = "#/$defs/ActionExpression" };

        if (string.Equals(t, "Component", StringComparison.Ordinal))
        {
            if (_componentOrder.Count == 0)
                return new JsonObject();
            var anyOf = new JsonArray();
            foreach (var compName in _componentOrder)
                anyOf.Add(new JsonObject { ["$ref"] = $"#/$defs/{compName}" });
            return new JsonObject { ["anyOf"] = anyOf };
        }

        if (_components.ContainsKey(t))
            return new JsonObject { ["$ref"] = $"#/$defs/{t}" };

        return t switch
        {
            "string" or "number" or "boolean" or "object" => new JsonObject { ["type"] = t },
            _ => new JsonObject()
        };
    }

    /// <summary>
    /// Generate a ready-to-use OpenUI Lang system prompt for an LLM.
    /// </summary>
    public string Prompt(OpenUILibraryPromptOptions? options = null)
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
        var enableBindings = options.Bindings || options.ToolCalls;
        var enableTools = options.ToolCalls || options.Tools is { Count: > 0 };

        sb.AppendLine("5. Expressions support `+ - * / % == != > < >= <= && || ! ? :` and dot/index access (`rows.amount`, `items[0]`).");
        if (enableBindings)
            sb.AppendLine("6. Reactive state variables start with `$` (e.g., `$count = 1`). Pass `$var` to bindable props for two-way binding.");
        if (options.BuiltinFunctions || enableTools || enableBindings)
            sb.AppendLine("7. Built-in functions: `@Count`, `@First`, `@Last`, `@Sum`, `@Avg`, `@Min`, `@Max`, `@Filter`, `@Sort`, `@Round`, `@Abs`, `@Floor`, `@Ceil`, `@Each`, `@Format`, `@Percent`, `@Clamp`, `@Default`, `@Join`.");
        var actionSteps = new List<string> { "@ToAssistant(msg, ctx?)", "@OpenUrl(url)" };
        if (enableBindings) { actionSteps.Insert(0, "@Reset($var)"); actionSteps.Insert(0, "@Set($var, expr)"); }
        if (enableTools) actionSteps.Add("@Run(ref)");
        if (_actions.Count > 0)
            actionSteps.AddRange(_actions.Values.Select(a => $"@{a.Name}({string.Join(", ", a.Params.Select(p => p.Name))})"));
        sb.AppendLine($"8. Actions: {string.Join(", ", actionSteps)}. Combine multiple actions with `Action([...])`.");
        if (enableTools)
            sb.AppendLine("9. Tools: declare `q = Query(tool, args, defaults, refreshSeconds?)` (auto-runs) or `m = Mutation(tool, args)` (triggered via `@Run(m)`).");
        if (options.EditMode)
            sb.AppendLine("10. Edit mode: output only changed statements; write `name = null` to delete a statement.");
        if (options.Tools is { Count: > 0 })
            sb.AppendLine("11. Available tools: " + string.Join(", ", options.Tools) + ".");
        sb.AppendLine();

        sb.AppendLine("## Available Components");
        foreach (var group in _componentOrder.Select(n => _components[n]).GroupBy(c => c.Group ?? "Other"))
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
