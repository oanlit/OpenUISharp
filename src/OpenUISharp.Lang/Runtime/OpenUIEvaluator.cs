using OpenUISharp.Lang.Ast;
using OpenUISharp.Lang.Parser;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Lang.Runtime;

public sealed record OpenUIEvaluationResult(
    OpenUINode? Root,
    IReadOnlyList<OpenUIError> Errors,
    IReadOnlyList<string> Unresolved,
    IReadOnlyList<string> Orphans,
    bool IsIncomplete,
    IReadOnlyDictionary<string, OpenUIStatement> Statements
);

/// <summary>
/// Full OpenUI Lang evaluator implementing hoisting, cycle protection, ECMA-262 operators,
/// array plucking, built-in &amp; custom `@` functions, `@Each`, `$state` bindings, action plans,
/// and error recovery (spec sections 2, 3, 5, 6, and 8).
/// </summary>
public sealed class OpenUIEvaluator
{
    private static readonly HashSet<string> BuiltinActionNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Set", "Reset", "Run", "ToAssistant", "OpenUrl"
    };

    private readonly OpenUILibrary? _library;
    private readonly OpenUIStateStore _state;
    private readonly IReadOnlyDictionary<string, OpenUIValue> _toolResults;

    public OpenUIEvaluator(
        OpenUILibrary? library,
        OpenUIStateStore state,
        IReadOnlyDictionary<string, OpenUIValue>? toolResults = null)
    {
        _library = library;
        _state = state;
        _toolResults = toolResults ?? new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
    }

    public OpenUIEvaluationResult Evaluate(OpenUIProgram program, bool isStreaming = false)
    {
        var statements = new Dictionary<string, OpenUIStatement>(StringComparer.Ordinal);
        var order = new List<string>();

        foreach (var stmt in program.Statements)
        {
            if (!statements.ContainsKey(stmt.Name)) order.Add(stmt.Name);
            statements[stmt.Name] = stmt;
        }

        var errors = new List<OpenUIError>();
        if (program.Diagnostics is { Count: > 0 })
        {
            foreach (var diag in program.Diagnostics)
            {
                errors.Add(new OpenUIError("parser", diag.Code, $"Line {diag.Line}: {diag.Message}"));
            }
        }
        var unresolved = new HashSet<string>(StringComparer.Ordinal);
        var reachable = new HashSet<string>(StringComparer.Ordinal);
        var memo = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);

        // 1. Initialize `$state` declarations in declaration order (spec 5.1)
        foreach (var name in order)
        {
            var stmt = statements[name];
            if (stmt.Kind != StatementKind.State) continue;

            var visiting = new HashSet<string>(StringComparer.Ordinal) { stmt.Name };
            var val = EvalExpr(stmt.Expression, statements, visiting, null, stmt.Name, isValuePosition: false, isStreaming, errors, unresolved, reachable, memo);
            _state.DeclareDefault(stmt.Name, val);
        }

        // 2. Find entry statement (spec 2.2)
        OpenUIStatement? entry = null;
        var usedFallbackEntry = false;

        if (statements.TryGetValue("root", out var rootStmt))
        {
            entry = rootStmt;
        }
        else if (!string.IsNullOrEmpty(_library?.RootComponent))
        {
            foreach (var name in order)
            {
                var stmt = statements[name];
                if (stmt.Kind == StatementKind.Value &&
                    stmt.Expression is CallExpr { IsFunction: false } call &&
                    string.Equals(call.Callee, _library.RootComponent, StringComparison.Ordinal))
                {
                    entry = stmt;
                    usedFallbackEntry = true;
                    break;
                }
            }
        }

        if (entry is null)
        {
            if (!isStreaming && program.Statements.Count > 0)
            {
                errors.Add(new OpenUIError("parser", "no-root", "Program has no `root` statement or matching root component."));
            }
            return new OpenUIEvaluationResult(null, errors, unresolved.ToList(), [], program.IsIncomplete, statements);
        }

        if (usedFallbackEntry && !isStreaming)
        {
            errors.Add(new OpenUIError("parser", "no-root", $"No `root` statement found; rendering fallback `{entry.Name}`.", entry.Name, Severity: "warning"));
        }

        // 3. Evaluate entry tree
        reachable.Add(entry.Name);
        var entryVal = EvalExpr(entry.Expression, statements, new HashSet<string>(StringComparer.Ordinal) { entry.Name }, null, entry.Name, isValuePosition: true, isStreaming, errors, unresolved, reachable, memo);

        OpenUINode? rootElement = entryVal as OpenUINode;
        if (rootElement is null && !isStreaming)
        {
            errors.Add(new OpenUIError("runtime", "no-root", $"Entry statement `{entry.Name}` did not evaluate to a component.", entry.Name));
        }

        // Mark query & mutation argument dependencies as reachable
        foreach (var stmt in statements.Values)
        {
            if (stmt.Kind is StatementKind.Query or StatementKind.Mutation)
            {
                reachable.Add(stmt.Name);
                foreach (var r in EditMerger.CollectReferences(stmt.Expression))
                    reachable.Add(r);
            }
        }

        var orphans = order
            .Where(n => statements[n].Kind == StatementKind.Value && !reachable.Contains(n))
            .ToList();

        return new OpenUIEvaluationResult(
            rootElement,
            errors,
            unresolved.ToList(),
            orphans,
            program.IsIncomplete,
            statements);
    }

    public OpenUIValue EvaluateExpressionStandalone(
        ExprNode expr,
        IReadOnlyDictionary<string, OpenUIStatement> statements,
        IReadOnlyDictionary<string, OpenUIValue>? locals = null,
        List<OpenUIError>? errors = null)
    {
        return EvalExpr(
            expr,
            statements,
            new HashSet<string>(StringComparer.Ordinal),
            locals,
            statementId: null,
            isValuePosition: false,
            isStreaming: false,
            errors: errors ?? [],
            unresolved: new HashSet<string>(StringComparer.Ordinal),
            reachable: new HashSet<string>(StringComparer.Ordinal),
            memo: null);
    }

    private OpenUIValue EvalExpr(
        ExprNode expr,
        IReadOnlyDictionary<string, OpenUIStatement> statements,
        HashSet<string> visiting,
        IReadOnlyDictionary<string, OpenUIValue>? locals,
        string? statementId,
        bool isValuePosition,
        bool isStreaming,
        List<OpenUIError> errors,
        HashSet<string> unresolved,
        HashSet<string> reachable,
        Dictionary<string, OpenUIValue>? memo)
    {
        try
        {
            switch (expr)
            {
                case NullLiteralExpr:
                    return OpenUIValue.Null;

                case BoolLiteralExpr b:
                    return OpenUIValue.FromBool(b.Value);

                case NumberLiteralExpr n:
                    return OpenUIValue.FromNumber(n.Value);

                case StringLiteralExpr s:
                    return OpenUIValue.FromString(s.Value);

                case StateRefExpr st:
                    return _state.Get(st.StateName);

                case IdentifierExpr id:
                    if (locals is not null && locals.TryGetValue(id.Name, out var localVal))
                        return localVal;

                    if (!statements.TryGetValue(id.Name, out var target))
                    {
                        unresolved.Add(id.Name);
                        return OpenUIValue.Null;
                    }

                    reachable.Add(id.Name);

                    if (target.Kind is StatementKind.Query or StatementKind.Mutation)
                        return ResolveToolStatement(target, statements, visiting, locals, isStreaming, errors, unresolved, reachable, memo);

                    if (locals is null && memo is not null && memo.TryGetValue(id.Name, out var cachedVal))
                        return cachedVal;

                    if (!visiting.Add(id.Name))
                    {
                        unresolved.Add(id.Name);
                        return OpenUIValue.Null;
                    }

                    try
                    {
                        var evaluated = EvalExpr(target.Expression, statements, visiting, locals, target.Name, isValuePosition, isStreaming, errors, unresolved, reachable, memo);
                        if (locals is null && memo is not null)
                            memo[id.Name] = evaluated;
                        return evaluated;
                    }
                    finally
                    {
                        visiting.Remove(id.Name);
                    }

                case ArrayExpr arr:
                {
                    var items = new List<OpenUIValue>(arr.Elements.Count);
                    foreach (var elem in arr.Elements)
                    {
                        var isExplicitNull = elem is NullLiteralExpr;
                        var isRef = elem is IdentifierExpr;
                        var wasUnresolved = isRef && !statements.ContainsKey(((IdentifierExpr)elem).Name) &&
                                            !(locals?.ContainsKey(((IdentifierExpr)elem).Name) ?? false);
                        if (wasUnresolved)
                        {
                            unresolved.Add(((IdentifierExpr)elem).Name);
                            continue; // spec 2.3: unresolved references in arrays are omitted
                        }

                        var val = EvalExpr(elem, statements, visiting, locals, statementId, isValuePosition, isStreaming, errors, unresolved, reachable, memo);
                        if (val is OpenUINull && !isExplicitNull && elem is CallExpr { IsFunction: false })
                            continue; // dropped invalid component omitted from arrays
                        items.Add(val);
                    }
                    return new OpenUIArray(items);
                }

                case ObjectExpr obj:
                {
                    var dict = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
                    foreach (var entry in obj.Entries)
                    {
                        dict[entry.Key] = EvalExpr(entry.Value, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
                    }
                    return new OpenUIObject(dict);
                }

                case UnaryExpr un:
                {
                    var operand = EvalExpr(un.Operand, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
                    return un.Operator switch
                    {
                        "!" => OpenUIValue.FromBool(!operand.ToBool()),
                        "-" => OpenUIValue.FromNumber(-operand.ToNumber()),
                        _ => operand
                    };
                }

                case BinaryExpr bin:
                    return EvalBinary(bin, statements, visiting, locals, statementId, isStreaming, errors, unresolved, reachable, memo);

                case TernaryExpr tern:
                {
                    var cond = EvalExpr(tern.Condition, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
                    var branch = cond.ToBool() ? tern.Consequent : tern.Alternate;
                    return EvalExpr(branch, statements, visiting, locals, statementId, isValuePosition, isStreaming, errors, unresolved, reachable, memo);
                }

                case MemberExpr mem:
                {
                    var targetVal = EvalExpr(mem.Target, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
                    return EvalMemberAccess(targetVal, mem.Field);
                }

                case IndexExpr idx:
                {
                    var targetVal = EvalExpr(idx.Target, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
                    var indexVal = EvalExpr(idx.Index, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
                    return EvalIndexAccess(targetVal, indexVal);
                }

                case CallExpr call:
                    return EvalCall(call, statements, visiting, locals, statementId, isValuePosition, isStreaming, errors, unresolved, reachable, memo);

                default:
                    return OpenUIValue.Null;
            }
        }
        catch (Exception ex)
        {
            errors.Add(new OpenUIError("runtime", "runtime-error", ex.Message, statementId));
            return OpenUIValue.Null;
        }
    }

    private OpenUIValue ResolveToolStatement(
        OpenUIStatement stmt,
        IReadOnlyDictionary<string, OpenUIStatement> statements,
        HashSet<string> visiting,
        IReadOnlyDictionary<string, OpenUIValue>? locals,
        bool isStreaming,
        List<OpenUIError> errors,
        HashSet<string> unresolved,
        HashSet<string> reachable,
        Dictionary<string, OpenUIValue>? memo)
    {
        if (_toolResults.TryGetValue(stmt.Name, out var cached))
            return cached;

        if (stmt.Kind == StatementKind.Query && stmt.Expression is CallExpr call && call.Arguments.Count >= 3)
        {
            // Return 3rd argument (defaults) until query fetches
            return EvalExpr(call.Arguments[2], statements, visiting, locals, stmt.Name, false, isStreaming, errors, unresolved, reachable, memo);
        }

        if (stmt.Kind == StatementKind.Mutation)
        {
            return new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
            {
                ["status"] = OpenUIValue.FromString("idle"),
                ["data"] = OpenUIValue.Null,
                ["error"] = OpenUIValue.Null
            });
        }

        return OpenUIValue.Null;
    }

    private OpenUIValue EvalBinary(
        BinaryExpr bin,
        IReadOnlyDictionary<string, OpenUIStatement> statements,
        HashSet<string> visiting,
        IReadOnlyDictionary<string, OpenUIValue>? locals,
        string? statementId,
        bool isStreaming,
        List<OpenUIError> errors,
        HashSet<string> unresolved,
        HashSet<string> reachable,
        Dictionary<string, OpenUIValue>? memo)
    {
        if (bin.Operator == "&&")
        {
            var left = EvalExpr(bin.Left, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
            return !left.ToBool() ? left : EvalExpr(bin.Right, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
        }

        if (bin.Operator == "||")
        {
            var left = EvalExpr(bin.Left, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
            return left.ToBool() ? left : EvalExpr(bin.Right, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
        }

        var l = EvalExpr(bin.Left, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
        var r = EvalExpr(bin.Right, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);

        switch (bin.Operator)
        {
            case "+":
                if (l is OpenUIString || r is OpenUIString)
                    return OpenUIValue.FromString(l.ToDisplayString() + r.ToDisplayString());
                return OpenUIValue.FromNumber(l.ToNumber() + r.ToNumber());
            case "-":
                return OpenUIValue.FromNumber(l.ToNumber() - r.ToNumber());
            case "*":
                return OpenUIValue.FromNumber(l.ToNumber() * r.ToNumber());
            case "/":
            {
                var denom = r.ToNumber();
                return OpenUIValue.FromNumber(denom == 0d ? 0d : l.ToNumber() / denom);
            }
            case "%":
            {
                var denom = r.ToNumber();
                return OpenUIValue.FromNumber(denom == 0d ? 0d : l.ToNumber() % denom);
            }
            case "==":
                return OpenUIValue.FromBool(OpenUIValue.LooselyEquals(l, r));
            case "!=":
                return OpenUIValue.FromBool(!OpenUIValue.LooselyEquals(l, r));
            case ">":
                return OpenUIValue.FromBool(l.ToNumber() > r.ToNumber());
            case "<":
                return OpenUIValue.FromBool(l.ToNumber() < r.ToNumber());
            case ">=":
                return OpenUIValue.FromBool(l.ToNumber() >= r.ToNumber());
            case "<=":
                return OpenUIValue.FromBool(l.ToNumber() <= r.ToNumber());
            default:
                return OpenUIValue.Null;
        }
    }

    private static OpenUIValue EvalMemberAccess(OpenUIValue target, string field)
    {
        return target switch
        {
            OpenUIObject obj => obj.Get(field),
            OpenUIArray arr when field == "length" => OpenUIValue.FromNumber(arr.Items.Count),
            OpenUIArray arr => new OpenUIArray(arr.Items.Select(item => EvalMemberAccess(item, field)).ToList()),
            _ => OpenUIValue.Null
        };
    }

    private static OpenUIValue EvalIndexAccess(OpenUIValue target, OpenUIValue index)
    {
        if (target is OpenUINull || index is OpenUINull) return OpenUIValue.Null;

        if (target is OpenUIArray arr)
        {
            var i = (int)index.ToNumber();
            return i >= 0 && i < arr.Items.Count ? arr.Items[i] : OpenUIValue.Null;
        }

        if (target is OpenUIObject obj)
            return obj.Get(index.ToDisplayString());

        return OpenUIValue.Null;
    }

    private OpenUIValue EvalCall(
        CallExpr call,
        IReadOnlyDictionary<string, OpenUIStatement> statements,
        HashSet<string> visiting,
        IReadOnlyDictionary<string, OpenUIValue>? locals,
        string? statementId,
        bool isValuePosition,
        bool isStreaming,
        List<OpenUIError> errors,
        HashSet<string> unresolved,
        HashSet<string> reachable,
        Dictionary<string, OpenUIValue>? memo)
    {
        // Reserved Query / Mutation inside expression position -> inline-reserved (spec 2.1)
        if (!call.IsFunction && (call.Callee == "Query" || call.Callee == "Mutation"))
        {
            errors.Add(new OpenUIError("parser", "inline-reserved", $"`{call.Callee}` is only valid as a top-level statement.", statementId));
            return OpenUIValue.Null;
        }

        // Action([...]) wrapper (with or without `@`)
        if (string.Equals(call.Callee, "Action", StringComparison.OrdinalIgnoreCase))
        {
            var steps = new List<OpenUIActionStep>();
            if (call.Arguments.Count > 0 && call.Arguments[0] is ArrayExpr arr)
            {
                foreach (var item in arr.Elements)
                {
                    if (item is CallExpr { IsFunction: true } stepCall)
                    {
                        steps.Add(new OpenUIActionStep(stepCall.Callee, stepCall.Arguments, CloneLocals(locals)));
                    }
                    else if (!isStreaming)
                    {
                        errors.Add(new OpenUIError(
                            "runtime",
                            "invalid-action-step",
                            "Action([...]) steps must be `@` function calls (e.g. `@OpenUrl(...)` or `@ToAssistant(...)`).",
                            statementId));
                    }
                }
            }
            return new OpenUIActionPlan(steps);
        }

        // `@Each(array, varName, template)` deferred iteration (spec 3.5)
        if (call.IsFunction && string.Equals(call.Callee, "Each", StringComparison.OrdinalIgnoreCase))
        {
            if (call.Arguments.Count < 3) return OpenUIArray.Empty;
            var sourceVal = EvalExpr(call.Arguments[0], statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo);
            if (sourceVal is not OpenUIArray sourceArr) return OpenUIArray.Empty;

            var varName = EvalExpr(call.Arguments[1], statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo).ToDisplayString();
            var templateExpr = call.Arguments[2];

            var output = new List<OpenUIValue>(sourceArr.Items.Count);
            foreach (var item in sourceArr.Items)
            {
                var nextLocals = locals is not null
                    ? new Dictionary<string, OpenUIValue>(locals, StringComparer.Ordinal)
                    : new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
                nextLocals[varName] = item;
                output.Add(EvalExpr(templateExpr, statements, visiting, nextLocals, statementId, isValuePosition, isStreaming, errors, unresolved, reachable, memo));
            }
            return new OpenUIArray(output);
        }

        // Built-in action call (`@ToAssistant`, `@Set`, `@Reset`, `@Run`, `@OpenUrl`) -> 1-step ActionPlan (spec 6.3)
        if (call.IsFunction && BuiltinActionNames.Contains(call.Callee))
        {
            return new OpenUIActionPlan([new OpenUIActionStep(call.Callee, call.Arguments, CloneLocals(locals))]);
        }

        // `@Function` call (library custom function overrides built-in functions)
        if (call.IsFunction)
        {
            var evalArgs = call.Arguments
                .Select(a => EvalExpr(a, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, memo))
                .ToList();

            if (_library is not null && _library.TryGetFunction(call.Callee, out var customFn) && customFn is not null)
                return customFn.Handler(evalArgs);

            if (BuiltinFunctions.TryInvoke(call.Callee, evalArgs, out var builtInVal))
                return builtInVal;

            if (!isStreaming)
            {
                errors.Add(new OpenUIError("parser", "unknown-function", $"Unknown function `@{call.Callee}`.", statementId));
            }
            return OpenUIValue.Null;
        }

        // Component call
        OpenUIComponentSpec? compSpec = null;
        if (_library is not null && _library.Components.Count > 0)
        {
            if (!_library.TryGetComponent(call.Callee, out compSpec))
            {
                if (!isStreaming)
                {
                    errors.Add(new OpenUIError(
                        "parser",
                        "unknown-component",
                        $"Unknown component `{call.Callee}`.",
                        statementId,
                        call.Callee,
                        Hint: $"Available: {string.Join(", ", _library.Components.Keys)}"));
                }
                return OpenUIValue.Null;
            }
        }

        var positional = new List<OpenUIValue>(call.Arguments.Count);
        var namedProps = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);

        for (var i = 0; i < call.Arguments.Count; i++)
        {
            var argExpr = call.Arguments[i];
            var propSpec = compSpec is not null && i < compSpec.Props.Count ? compSpec.Props[i] : null;

            OpenUIValue argVal;
            if (propSpec is { IsBindable: true } && argExpr is StateRefExpr stateRef)
            {
                argVal = new OpenUIBinding(stateRef.StateName, _state.Get(stateRef.StateName));
            }
            else
            {
                argVal = EvalExpr(argExpr, statements, visiting, locals, statementId, isValuePosition: true, isStreaming, errors, unresolved, reachable, memo);
            }

            positional.Add(argVal);
            if (propSpec is not null)
            {
                namedProps[propSpec.Name] = argVal;
            }
        }

        // Check excess args & missing required props (spec 8.2)
        if (compSpec is not null && !isStreaming)
        {
            if (call.Arguments.Count > compSpec.Props.Count)
            {
                errors.Add(new OpenUIError(
                    "parser",
                    "excess-args",
                    $"Component `{call.Callee}` received {call.Arguments.Count} arguments, expected at most {compSpec.Props.Count}.",
                    statementId,
                    call.Callee,
                    Hint: $"Signature: {compSpec.BuildSignature()}"));
            }

            for (var i = 0; i < compSpec.Props.Count; i++)
            {
                var prop = compSpec.Props[i];
                if (!prop.IsRequired) continue;
                if (i >= positional.Count)
                {
                    errors.Add(new OpenUIError(
                        "parser",
                        "missing-required",
                        $"Missing required prop `{prop.Name}` on `{call.Callee}`.",
                        statementId,
                        call.Callee,
                        $"/{prop.Name}",
                        $"Signature: {compSpec.BuildSignature()}"));
                }
                else if (positional[i] is OpenUINull)
                {
                    errors.Add(new OpenUIError(
                        "parser",
                        "null-required",
                        $"Required prop `{prop.Name}` on `{call.Callee}` is null.",
                        statementId,
                        call.Callee,
                        $"/{prop.Name}",
                        $"Signature: {compSpec.BuildSignature()}"));
                }
            }
        }

        return new OpenUINode(call.Callee, namedProps, positional, statementId);
    }

    private static IReadOnlyDictionary<string, OpenUIValue>? CloneLocals(IReadOnlyDictionary<string, OpenUIValue>? locals) =>
        locals is null ? null : new Dictionary<string, OpenUIValue>(locals, StringComparer.Ordinal);
}
