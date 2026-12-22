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

    public OpenUIEvaluationResult Evaluate(OpenUIProgram program, bool isStreaming = false, bool initializeStateDefaults = true)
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
                if (string.Equals(diag.Code, "max-depth", StringComparison.Ordinal))
                    errors.Add(new OpenUIError("parser", diag.Code, diag.Message));
            }
        }
        if (!isStreaming && program.Statements.Count == 0 && program.HasNonEmptyInput && errors.Count == 0)
        {
            errors.Add(new OpenUIError("parser", "parse-failed", "Response contained text but yielded no valid statements."));
        }
        var unresolved = new HashSet<string>(StringComparer.Ordinal);
        var reachable = new HashSet<string>(StringComparer.Ordinal);

        // 1. Initialize `$state` declarations once on parse in declaration order (spec 5.1)
        if (initializeStateDefaults)
        {
            InitializeStateDefaults(program);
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
        var entryVal = EvalExpr(entry.Expression, statements, new HashSet<string>(StringComparer.Ordinal) { entry.Name }, null, entry.Name, isValuePosition: true, isStreaming, errors, unresolved, reachable);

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

    /// <summary>
    /// Evaluates `$state` default expressions once at parse time per spec §5.1:
    /// - Reads only defaults of states declared earlier (later states read as null).
    /// - Runs built-in functions; library custom functions, actions, and Query/Mutation results read as null.
    /// </summary>
    public void InitializeStateDefaults(OpenUIProgram program, Dictionary<string, string>? initializedCompletedStates = null)
    {
        var statements = new Dictionary<string, OpenUIStatement>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (var stmt in program.Statements)
        {
            if (!statements.ContainsKey(stmt.Name)) order.Add(stmt.Name);
            statements[stmt.Name] = stmt;
        }

        var declaredSoFar = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
        var dummyErrors = new List<OpenUIError>();
        var dummyUnresolved = new HashSet<string>(StringComparer.Ordinal);
        var dummyReachable = new HashSet<string>(StringComparer.Ordinal);

        foreach (var name in order)
        {
            var stmt = statements[name];
            if (stmt.Kind != StatementKind.State) continue;

            var key = stmt.Name.StartsWith('$') ? stmt.Name : $"${stmt.Name}";
            if (initializedCompletedStates is not null &&
                !stmt.IsPending &&
                !stmt.WasImplicitlyClosed &&
                initializedCompletedStates.TryGetValue(stmt.Name, out var prevRaw) &&
                string.Equals(prevRaw, stmt.RawText, StringComparison.Ordinal))
            {
                declaredSoFar[key] = _state.Get(stmt.Name);
                continue;
            }

            var visiting = new HashSet<string>(StringComparer.Ordinal) { stmt.Name };
            var val = EvalExpr(
                stmt.Expression,
                statements,
                visiting,
                locals: null,
                statementId: stmt.Name,
                isValuePosition: false,
                isStreaming: false,
                errors: dummyErrors,
                unresolved: dummyUnresolved,
                reachable: dummyReachable,
                defaultInitStates: declaredSoFar);

            declaredSoFar[key] = val;
            _state.DeclareDefault(stmt.Name, val);

            if (initializedCompletedStates is not null && !stmt.IsPending && !stmt.WasImplicitlyClosed)
                initializedCompletedStates[stmt.Name] = stmt.RawText;
        }
    }

    /// <summary>
    /// Applies a two-way reactive assignment (`$target = expr`) when a bound component value changes.
    /// </summary>
    public OpenUIValue EvaluateReactiveAssign(
        OpenUIReactiveAssign assign,
        OpenUIValue newValue,
        IReadOnlyDictionary<string, OpenUIStatement> statements)
    {
        var locals = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
        {
            ["$value"] = newValue
        };
        var evaluated = EvaluateExpressionStandalone(assign.Expression, statements, locals);
        _state.Set(assign.Target, evaluated);
        return evaluated;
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
            defaultInitStates: null);
    }

    private const int MaxEvalDepth = 128;
    private const int MaxEvalSteps = 200_000;
    private int _evalDepth;
    private int _evalSteps;
    private bool _evalLimitReported;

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
        IReadOnlyDictionary<string, OpenUIValue>? defaultInitStates = null)
    {
        if (_evalDepth >= MaxEvalDepth || ++_evalSteps > MaxEvalSteps)
        {
            if (!_evalLimitReported)
            {
                _evalLimitReported = true;
                errors.Add(new OpenUIError("runtime", "resource-limit",
                    "Expression evaluation exceeded safety depth or step limit.", statementId));
            }
            return OpenUIValue.Null;
        }

        _evalDepth++;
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
                    if (locals is not null && locals.TryGetValue(st.StateName, out var localStateVal))
                        return localStateVal;
                    if (defaultInitStates is not null)
                    {
                        var key = st.StateName.StartsWith('$') ? st.StateName : $"${st.StateName}";
                        return defaultInitStates.TryGetValue(key, out var initVal) ? initVal : OpenUIValue.Null;
                    }
                    return _state.Get(st.StateName);

                case AssignExpr assign:
                    return new OpenUIReactiveAssign(assign.Target, assign.Value);

                case IdentifierExpr id:
                    if (locals is not null && locals.TryGetValue(id.Name, out var localVal))
                        return localVal;

                    if (!statements.TryGetValue(id.Name, out var target))
                    {
                        unresolved.Add(id.Name);
                        return OpenUIValue.Null;
                    }

                    reachable.Add(id.Name);

                    if (!visiting.Add(id.Name))
                    {
                        unresolved.Add(id.Name);
                        return OpenUIValue.Null;
                    }

                    try
                    {
                        if (target.Kind is StatementKind.Query or StatementKind.Mutation)
                        {
                            if (defaultInitStates is not null)
                                return OpenUIValue.Null;
                            return ResolveToolStatement(target, statements, visiting, locals, isStreaming, errors, unresolved, reachable);
                        }

                        // Spec §2.3: A statement referenced from two places is evaluated separately at each.
                        return EvalExpr(target.Expression, statements, visiting, locals, target.Name, isValuePosition, isStreaming, errors, unresolved, reachable, defaultInitStates);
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

                        var val = EvalExpr(elem, statements, visiting, locals, statementId, isValuePosition: true, isStreaming, errors, unresolved, reachable, defaultInitStates);
                        if (val is OpenUINull && !isExplicitNull && IsComponentExprOrRef(elem, statements))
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
                        dict[entry.Key] = EvalExpr(entry.Value, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
                    }
                    return new OpenUIObject(dict);
                }

                case UnaryExpr un:
                {
                    var operand = EvalExpr(un.Operand, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
                    return un.Operator switch
                    {
                        "!" => OpenUIValue.FromBool(!operand.ToBool()),
                        "-" => OpenUIValue.FromNumber(-operand.ToNumber()),
                        _ => operand
                    };
                }

                case BinaryExpr bin:
                    return EvalBinary(bin, statements, visiting, locals, statementId, isStreaming, errors, unresolved, reachable, defaultInitStates);

                case TernaryExpr tern:
                {
                    var cond = EvalExpr(tern.Condition, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
                    var branch = cond.ToBool() ? tern.Consequent : tern.Alternate;
                    return EvalExpr(branch, statements, visiting, locals, statementId, isValuePosition: false, isStreaming, errors, unresolved, reachable, defaultInitStates);
                }

                case MemberExpr mem:
                {
                    var targetVal = EvalExpr(mem.Target, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
                    return EvalMemberAccess(targetVal, mem.Field);
                }

                case IndexExpr idx:
                {
                    var targetVal = EvalExpr(idx.Target, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
                    var indexVal = EvalExpr(idx.Index, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
                    return EvalIndexAccess(targetVal, indexVal);
                }

                case CallExpr call:
                    return EvalCall(call, statements, visiting, locals, statementId, isValuePosition, isStreaming, errors, unresolved, reachable, defaultInitStates);

                default:
                    return OpenUIValue.Null;
            }
        }
        catch (Exception ex)
        {
            errors.Add(new OpenUIError("runtime", "runtime-error", ex.Message, statementId));
            return OpenUIValue.Null;
        }
        finally
        {
            _evalDepth--;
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
        HashSet<string> reachable)
    {
        if (_toolResults.TryGetValue(stmt.Name, out var cached))
            return cached;

        if (stmt.Kind == StatementKind.Query && stmt.Expression is CallExpr call && call.Arguments.Count >= 3)
        {
            // Return 3rd argument (defaults) until query fetches
            return EvalExpr(call.Arguments[2], statements, visiting, locals, stmt.Name, false, isStreaming, errors, unresolved, reachable);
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
        IReadOnlyDictionary<string, OpenUIValue>? defaultInitStates)
    {
        if (bin.Operator == "&&")
        {
            var left = EvalExpr(bin.Left, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
            return !left.ToBool() ? left : EvalExpr(bin.Right, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
        }

        if (bin.Operator == "||")
        {
            var left = EvalExpr(bin.Left, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
            return left.ToBool() ? left : EvalExpr(bin.Right, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
        }

        var l = EvalExpr(bin.Left, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
        var r = EvalExpr(bin.Right, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);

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
        IReadOnlyDictionary<string, OpenUIValue>? defaultInitStates)
    {
        // Reserved Query / Mutation inside expression position:
        // Value position reports `inline-reserved`; computed expression returns null with no error (spec §2.1).
        if (!call.IsFunction && (call.Callee == "Query" || call.Callee == "Mutation"))
        {
            if (isValuePosition && !isStreaming)
                errors.Add(new OpenUIError("parser", "inline-reserved", $"`{call.Callee}` is only valid as a top-level statement.", statementId));
            return OpenUIValue.Null;
        }

        // Action([...]) wrapper (with or without `@`)
        if (string.Equals(call.Callee, "Action", StringComparison.OrdinalIgnoreCase))
        {
            if (defaultInitStates is not null)
                return OpenUIValue.Null;

            var steps = new List<OpenUIActionStep>();
            if (call.Arguments.Count > 0 && call.Arguments[0] is ArrayExpr arr)
            {
                foreach (var item in arr.Elements)
                {
                    if (item is CallExpr { IsFunction: true } stepCall)
                    {
                        if (_library is not null && _library.TryGetAction(stepCall.Callee, out var stepActionSpec) && stepActionSpec is not null)
                            ValidateCustomActionLiterals(stepActionSpec, stepCall.Arguments, statementId, isStreaming, errors);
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
            var sourceVal = EvalExpr(call.Arguments[0], statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates);
            if (sourceVal is not OpenUIArray sourceArr) return OpenUIArray.Empty;

            var varName = EvalExpr(call.Arguments[1], statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates).ToDisplayString();
            var templateExpr = call.Arguments[2];

            var output = new List<OpenUIValue>(sourceArr.Items.Count);
            foreach (var item in sourceArr.Items)
            {
                var nextLocals = locals is not null
                    ? new Dictionary<string, OpenUIValue>(locals, StringComparer.Ordinal)
                    : new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
                nextLocals[varName] = item;

                if (templateExpr is IdentifierExpr idExpr &&
                    !statements.ContainsKey(idExpr.Name) &&
                    !nextLocals.ContainsKey(idExpr.Name))
                {
                    unresolved.Add(idExpr.Name);
                    continue;
                }

                var evaluatedItem = EvalExpr(templateExpr, statements, visiting, nextLocals, statementId, isValuePosition, isStreaming, errors, unresolved, reachable, defaultInitStates);
                if (evaluatedItem is OpenUINull && templateExpr is not NullLiteralExpr && templateExpr is CallExpr { IsFunction: false })
                    continue;
                output.Add(evaluatedItem);
            }
            return new OpenUIArray(output);
        }

        // Built-in or library custom action call -> 1-step ActionPlan (spec §2.5, §6.3)
        if (call.IsFunction && BuiltinActionNames.Contains(call.Callee))
        {
            if (defaultInitStates is not null) return OpenUIValue.Null;
            return new OpenUIActionPlan([new OpenUIActionStep(call.Callee, call.Arguments, CloneLocals(locals))]);
        }

        if (call.IsFunction && _library is not null && _library.TryGetAction(call.Callee, out var customAction) && customAction is not null)
        {
            if (defaultInitStates is not null) return OpenUIValue.Null;
            ValidateCustomActionLiterals(customAction, call.Arguments, statementId, isStreaming, errors);
            return new OpenUIActionPlan([new OpenUIActionStep(customAction.Name, call.Arguments, CloneLocals(locals))]);
        }

        // `@Function` call (spec §3.6: built-ins are looked up first, then library custom functions)
        if (call.IsFunction)
        {
            var evalArgs = call.Arguments
                .Select(a => EvalExpr(a, statements, visiting, locals, statementId, false, isStreaming, errors, unresolved, reachable, defaultInitStates))
                .ToList();

            if (BuiltinFunctions.TryInvoke(call.Callee, evalArgs, out var builtInVal))
                return builtInVal;

            if (defaultInitStates is not null)
                return OpenUIValue.Null; // spec §5.1: library custom functions evaluate to null in state defaults

            if (_library is not null && _library.TryGetFunction(call.Callee, out var customFn) && customFn is not null)
            {
                if (!ValidateAndPrepareFunctionArgs(customFn, evalArgs, statementId, isStreaming, errors, out var preparedArgs))
                    return OpenUIValue.Null;

                try
                {
                    var fnResult = customFn.Handler(preparedArgs);
                    if (!string.IsNullOrWhiteSpace(customFn.ReturnType) &&
                        !MatchesPropType(fnResult, new OpenUIPropSpec("return", customFn.ReturnType, IsRequired: true), allowNull: false))
                    {
                        if (!isStreaming)
                            errors.Add(new OpenUIError("runtime", "runtime-error", $"Function `@{customFn.Name}` returned invalid type for `{customFn.ReturnType}`.", statementId));
                        return OpenUIValue.Null;
                    }
                    return fnResult;
                }
                catch (Exception ex)
                {
                    if (!isStreaming)
                        errors.Add(new OpenUIError("runtime", "runtime-error", ex.Message, statementId));
                    return OpenUIValue.Null;
                }
            }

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
                // Spec §8.4: unknown component in value position is dropped; in computed expression stays in tree for error attribution.
                return isValuePosition
                    ? OpenUIValue.Null
                    : new OpenUINode(call.Callee, new Dictionary<string, OpenUIValue>(StringComparer.Ordinal), [], statementId);
            }
        }

        var positional = new List<OpenUIValue>(call.Arguments.Count);
        var namedProps = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
        var dropComponent = false;
        var failedProps = compSpec is not null ? new bool[compSpec.Props.Count] : null;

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
                argVal = EvalExpr(argExpr, statements, visiting, locals, statementId, isValuePosition: true, isStreaming, errors, unresolved, reachable, defaultInitStates);
            }

            if (propSpec is not null)
            {
                argVal = ValidateComponentPropValue(
                    argVal, propSpec, call.Callee, compSpec!, statementId, isStreaming, errors, ref dropComponent, out var typeFailed);
                if (typeFailed && failedProps is not null && i < failedProps.Length)
                    failedProps[i] = true;
            }

            positional.Add(argVal);
            if (propSpec is not null)
            {
                namedProps[propSpec.Name] = argVal;
            }
        }

        // Check excess args, defaults & missing required props (spec §8.2, §8.4)
        if (compSpec is not null)
        {
            if (!isStreaming && call.Arguments.Count > compSpec.Props.Count)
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
                if (i >= positional.Count)
                {
                    if (prop.DefaultValue is not null)
                    {
                        namedProps[prop.Name] = prop.DefaultValue;
                    }
                    else if (prop.IsRequired && !isStreaming)
                    {
                        errors.Add(new OpenUIError(
                            "parser",
                            "missing-required",
                            $"Missing required prop `{prop.Name}` on `{call.Callee}`.",
                            statementId,
                            call.Callee,
                            $"/{prop.Name}",
                            $"Signature: {compSpec.BuildSignature()}"));
                        dropComponent = true;
                    }
                }
                else if (positional[i] is OpenUINull && !(failedProps is not null && failedProps[i]))
                {
                    if (prop.DefaultValue is not null)
                    {
                        positional[i] = prop.DefaultValue;
                        namedProps[prop.Name] = prop.DefaultValue;
                    }
                    else if (prop.IsRequired && !isStreaming)
                    {
                        errors.Add(new OpenUIError(
                            "parser",
                            "null-required",
                            $"Required prop `{prop.Name}` on `{call.Callee}` is null.",
                            statementId,
                            call.Callee,
                            $"/{prop.Name}",
                            $"Signature: {compSpec.BuildSignature()}"));
                        dropComponent = true;
                    }
                }
            }
        }

        if (dropComponent)
            return OpenUIValue.Null;

        return new OpenUINode(call.Callee, namedProps, positional, statementId);
    }

    private static OpenUIValue ValidateComponentPropValue(
        OpenUIValue argVal,
        OpenUIPropSpec propSpec,
        string componentName,
        OpenUIComponentSpec compSpec,
        string? statementId,
        bool isStreaming,
        List<OpenUIError> errors,
        ref bool dropComponent,
        out bool typeFailed)
    {
        typeFailed = false;
        if (argVal is OpenUINull or OpenUIBinding or OpenUIReactiveAssign)
            return argVal;

        if (!MatchesPropType(argVal, propSpec))
        {
            typeFailed = true;
            if (!isStreaming || IsScalarTypeMismatch(argVal, propSpec))
            {
                errors.Add(new OpenUIError(
                    "parser",
                    "type-mismatch",
                    $"Prop `{propSpec.Name}` on `{componentName}` expected `{propSpec.TypeName}`.",
                    statementId,
                    componentName,
                    $"/{propSpec.Name}",
                    $"Signature: {compSpec.BuildSignature()}"));
            }

            if (propSpec.DefaultValue is not null)
                return propSpec.DefaultValue;

            if (propSpec.IsRequired && !isStreaming)
                dropComponent = true;

            return OpenUIValue.Null;
        }

        // Spec §8.4: validate typed array elements (`T[]`) and omit invalid items
        if (argVal is OpenUIArray arr && propSpec.TypeName.Trim().EndsWith("[]", StringComparison.Ordinal))
        {
            var elemType = propSpec.TypeName.Trim()[..^2].Trim();
            if (!string.IsNullOrEmpty(elemType) && !string.Equals(elemType, "any", StringComparison.OrdinalIgnoreCase))
            {
                var filtered = new List<OpenUIValue>(arr.Items.Count);
                var reportedItemMismatch = false;
                foreach (var item in arr.Items)
                {
                    if (item is OpenUINull || MatchesTypeExpr(item, elemType))
                    {
                        filtered.Add(item);
                    }
                    else
                    {
                        if (!isStreaming && !reportedItemMismatch)
                        {
                            reportedItemMismatch = true;
                            errors.Add(new OpenUIError(
                                "parser",
                                "type-mismatch",
                                $"Array item in prop `{propSpec.Name}` on `{componentName}` expected `{elemType}`.",
                                statementId,
                                componentName,
                                $"/{propSpec.Name}",
                                $"Signature: {compSpec.BuildSignature()}"));
                        }
                    }
                }
                if (reportedItemMismatch)
                    return new OpenUIArray(filtered);
            }
        }

        return argVal;
    }

    private static bool ValidateAndPrepareFunctionArgs(
        OpenUIFunctionSpec fn,
        List<OpenUIValue> rawArgs,
        string? statementId,
        bool isStreaming,
        List<OpenUIError> errors,
        out List<OpenUIValue> prepared)
    {
        prepared = new List<OpenUIValue>(fn.Params.Count);
        if (!isStreaming && rawArgs.Count > fn.Params.Count)
        {
            errors.Add(new OpenUIError("parser", "excess-args", $"Function `@{fn.Name}` received {rawArgs.Count} arguments, expected at most {fn.Params.Count}.", statementId));
        }

        for (var i = 0; i < fn.Params.Count; i++)
        {
            var p = fn.Params[i];
            var val = i < rawArgs.Count ? rawArgs[i] : OpenUIValue.Null;

            if (val is OpenUINull)
            {
                if (p.DefaultValue is not null)
                {
                    prepared.Add(p.DefaultValue);
                    continue;
                }
                if (p.IsRequired)
                {
                    if (i >= rawArgs.Count && !isStreaming)
                        errors.Add(new OpenUIError("parser", "missing-required", $"Missing required parameter `{p.Name}` on `@{fn.Name}`.", statementId));
                    return false;
                }
                prepared.Add(OpenUIValue.Null);
                continue;
            }

            if (!MatchesPropType(val, p))
            {
                if (!isStreaming)
                    errors.Add(new OpenUIError("parser", "type-mismatch", $"Parameter `{p.Name}` on `@{fn.Name}` expected `{p.TypeName}`.", statementId));
                if (p.DefaultValue is not null)
                {
                    prepared.Add(p.DefaultValue);
                    continue;
                }
                if (p.IsRequired) return false;
                prepared.Add(OpenUIValue.Null);
                continue;
            }

            if (val is OpenUIArray fnArr && p.TypeName.Trim().EndsWith("[]", StringComparison.Ordinal))
            {
                var elemType = p.TypeName.Trim()[..^2].Trim();
                if (!string.IsNullOrEmpty(elemType) && !string.Equals(elemType, "any", StringComparison.OrdinalIgnoreCase))
                {
                    var filtered = new List<OpenUIValue>(fnArr.Items.Count);
                    var reported = false;
                    foreach (var item in fnArr.Items)
                    {
                        if (item is OpenUINull || MatchesTypeExpr(item, elemType))
                            filtered.Add(item);
                        else if (!isStreaming && !reported)
                        {
                            reported = true;
                            errors.Add(new OpenUIError("parser", "type-mismatch", $"Array item in parameter `{p.Name}` on `@{fn.Name}` expected `{elemType}`.", statementId));
                        }
                    }
                    if (reported) val = new OpenUIArray(filtered);
                }
            }

            prepared.Add(val);
        }

        return true;
    }

    private static bool IsComponentExprOrRef(ExprNode expr, IReadOnlyDictionary<string, OpenUIStatement> statements) => expr switch
    {
        CallExpr { IsFunction: false } => true,
        IdentifierExpr id when statements.TryGetValue(id.Name, out var stmt) && stmt.Kind == StatementKind.Value =>
            stmt.Expression is CallExpr { IsFunction: false },
        _ => false
    };

    private static void ValidateCustomActionLiterals(
        OpenUIActionSpec actionSpec,
        IReadOnlyList<ExprNode> rawArgs,
        string? statementId,
        bool isStreaming,
        List<OpenUIError> errors)
    {
        if (isStreaming) return;
        if (rawArgs.Count > actionSpec.Params.Count)
        {
            errors.Add(new OpenUIError("parser", "excess-args", $"Action `@{actionSpec.Name}` received {rawArgs.Count} arguments, expected at most {actionSpec.Params.Count}.", statementId));
        }

        for (var i = 0; i < actionSpec.Params.Count; i++)
        {
            var p = actionSpec.Params[i];
            if (i >= rawArgs.Count)
            {
                if (p.IsRequired && p.DefaultValue is null)
                    errors.Add(new OpenUIError("parser", "missing-required", $"Missing required argument `{p.Name}` on `@{actionSpec.Name}`.", statementId));
                continue;
            }

            OpenUIValue? litVal = rawArgs[i] switch
            {
                NullLiteralExpr => OpenUIValue.Null,
                BoolLiteralExpr b => OpenUIValue.FromBool(b.Value),
                NumberLiteralExpr n => OpenUIValue.FromNumber(n.Value),
                StringLiteralExpr s => OpenUIValue.FromString(s.Value),
                _ => null
            };

            if (litVal is not null && !MatchesPropType(litVal, p))
            {
                errors.Add(new OpenUIError("parser", "type-mismatch", $"Argument `{p.Name}` on `@{actionSpec.Name}` expected `{p.TypeName}`.", statementId));
            }
        }
    }

    private static bool IsScalarTypeMismatch(OpenUIValue val, OpenUIPropSpec prop) =>
        val is OpenUIString or OpenUINumber or OpenUIBool && prop.EnumValues is not { Count: > 0 };

    internal static bool MatchesPropType(OpenUIValue val, OpenUIPropSpec prop, bool allowNull = true)
    {
        if (val is OpenUINull) return allowNull || string.Equals(prop.TypeName.Trim(), "any", StringComparison.OrdinalIgnoreCase);
        if (val is OpenUIBinding or OpenUIReactiveAssign) return true;
        if (prop.IsAction || string.Equals(prop.TypeName, "ActionExpression", StringComparison.OrdinalIgnoreCase))
            return val is OpenUIActionPlan;

        if (prop.EnumValues is { Count: > 0 })
            return val is OpenUIString s && prop.EnumValues.Contains(s.Value, StringComparer.Ordinal);

        return MatchesTypeExpr(val, prop.TypeName);
    }

    private static bool MatchesTypeExpr(OpenUIValue val, string typeExpr)
    {
        var t = typeExpr.Trim();
        if (string.IsNullOrEmpty(t) || string.Equals(t, "any", StringComparison.OrdinalIgnoreCase))
            return true;

        if (t.Contains('|'))
        {
            foreach (var part in t.Split('|'))
            {
                if (MatchesSingleType(val, part.Trim()))
                    return true;
            }
            return false;
        }

        return MatchesSingleType(val, t);
    }

    private static bool MatchesSingleType(OpenUIValue val, string typeName)
    {
        if (typeName.StartsWith('"') && typeName.EndsWith('"') && typeName.Length >= 2)
            return val is OpenUIString s && string.Equals(s.Value, typeName[1..^1], StringComparison.Ordinal);

        if (typeName.EndsWith("[]", StringComparison.Ordinal))
            return val is OpenUIArray;

        if (typeName.StartsWith('{') && typeName.EndsWith('}'))
            return val is OpenUIObject;

        return typeName switch
        {
            "string" => val is OpenUIString or OpenUINumber or OpenUIBool, // Spec §3.2: primitives render as text
            "number" => val is OpenUINumber,
            "boolean" => val is OpenUIBool,
            "object" => val is OpenUIObject,
            "Component" => val is OpenUINode,
            _ => true
        };
    }

    private static IReadOnlyDictionary<string, OpenUIValue>? CloneLocals(IReadOnlyDictionary<string, OpenUIValue>? locals) =>
        locals is null ? null : new Dictionary<string, OpenUIValue>(locals, StringComparer.Ordinal);
}
