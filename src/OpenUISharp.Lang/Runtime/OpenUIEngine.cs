using OpenUISharp.Lang.Ast;
using OpenUISharp.Lang.Parser;
using OpenUISharp.Lang.Schema;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Lang.Runtime;

public delegate Task<OpenUIValue> OpenUIToolHandler(OpenUIObject args, CancellationToken ct);

/// <summary>
/// High-level headless runtime engine for OpenUI Lang.
/// Connects parsing, incremental streaming, reactive `$state`, Query/Mutation tools,
/// and sequential ActionPlan execution.
/// </summary>
public sealed class OpenUIEngine
{
    private readonly Dictionary<string, OpenUIValue> _toolResults = new(StringComparer.Ordinal);
    private readonly Dictionary<string, OpenUIToolHandler> _tools = new(StringComparer.Ordinal);
    private OpenUIProgram _program = new([], false);
    private OpenUIEvaluationResult _lastResult;
    private string _rawSource = string.Empty;
    private bool _isStreaming;

    public OpenUILibrary? Library { get; set; }
    public OpenUIStateStore State { get; } = new();
    public OpenUIEvaluationResult CurrentResult => _lastResult;

    public event Action<OpenUIEvaluationResult>? Updated;
    public event Action<OpenUIActionEvent>? ActionTriggered;

    public OpenUIEngine(OpenUILibrary? library = null)
    {
        Library = library;
        _lastResult = new OpenUIEvaluationResult(
            null, [], [], [], false, new Dictionary<string, OpenUIStatement>(StringComparer.Ordinal));
        State.StateChanged += (_, _) => Reevaluate();
    }

    public OpenUIEngine RegisterTool(string name, OpenUIToolHandler handler)
    {
        _tools[name] = handler;
        return this;
    }

    public OpenUIEvaluationResult Update(string? source, bool isStreaming = false)
    {
        var wasStreaming = _isStreaming;
        _rawSource = source ?? string.Empty;
        _isStreaming = isStreaming;
        _program = OpenUIParser.Parse(_rawSource, isStreaming);

        var result = Reevaluate();

        // Trigger Query statements once streaming ends (spec 6.1)
        if (!isStreaming && (wasStreaming || _program.Statements.Any(s => s.Kind == StatementKind.Query)))
        {
            _ = RunAllQueriesAsync();
        }

        return result;
    }

    public OpenUIEvaluationResult ApplyPatch(string patchSource)
    {
        var merged = EditMerger.Merge(_rawSource, patchSource);
        return Update(merged, isStreaming: false);
    }

    public OpenUIEvaluationResult Reevaluate()
    {
        var evaluator = new OpenUIEvaluator(Library, State, _toolResults);
        _lastResult = evaluator.Evaluate(_program, _isStreaming);
        Updated?.Invoke(_lastResult);
        return _lastResult;
    }

    public async Task ExecuteActionAsync(OpenUIActionPlan plan, string? formName = null, CancellationToken ct = default)
    {
        var evaluator = new OpenUIEvaluator(Library, State, _toolResults);

        foreach (var step in plan.Steps)
        {
            ct.ThrowIfCancellationRequested();

            if (string.Equals(step.ActionName, "Set", StringComparison.OrdinalIgnoreCase))
            {
                if (step.RawArgs.Count >= 2 && step.RawArgs[0] is StateRefExpr stateRef)
                {
                    var val = evaluator.EvaluateExpressionStandalone(step.RawArgs[1], _lastResult.Statements, step.CapturedLocals);
                    State.Set(stateRef.StateName, val);
                }
                continue;
            }

            if (string.Equals(step.ActionName, "Reset", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var arg in step.RawArgs)
                {
                    if (arg is StateRefExpr stateRef)
                        State.Reset(stateRef.StateName);
                }
                continue;
            }

            if (string.Equals(step.ActionName, "Run", StringComparison.OrdinalIgnoreCase))
            {
                if (step.RawArgs.Count >= 1 && step.RawArgs[0] is IdentifierExpr id)
                {
                    var ok = await RunToolStatementAsync(id.Name, ct);
                    if (!ok) break; // spec 6.3: failed mutation stops remaining actions
                }
                continue;
            }

            if (string.Equals(step.ActionName, "ToAssistant", StringComparison.OrdinalIgnoreCase))
            {
                var msg = step.RawArgs.Count >= 1
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[0], _lastResult.Statements, step.CapturedLocals).ToDisplayString()
                    : string.Empty;
                var ctxVal = step.RawArgs.Count >= 2
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[1], _lastResult.Statements, step.CapturedLocals)
                    : OpenUIValue.Null;

                var eventParams = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
                if (ctxVal is not OpenUINull) eventParams["context"] = ctxVal;

                ActionTriggered?.Invoke(new OpenUIActionEvent(
                    Type: "continue_conversation",
                    HumanFriendlyMessage: msg,
                    Params: eventParams,
                    FormName: formName,
                    FormState: State.SnapshotFormState(formName)));
                continue;
            }

            if (string.Equals(step.ActionName, "OpenUrl", StringComparison.OrdinalIgnoreCase))
            {
                var url = step.RawArgs.Count >= 1
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[0], _lastResult.Statements, step.CapturedLocals).ToDisplayString()
                    : string.Empty;

                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                    (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                     uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)))
                {
                    ActionTriggered?.Invoke(new OpenUIActionEvent(
                        Type: "open_url",
                        HumanFriendlyMessage: string.Empty,
                        Params: new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                        {
                            ["url"] = OpenUIValue.FromString(uri.ToString())
                        },
                        FormName: formName,
                        FormState: State.SnapshotFormState(formName)));
                }
                continue;
            }

            // Custom host action
            var customParams = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
            for (var i = 0; i < step.RawArgs.Count; i++)
            {
                customParams[$"arg{i}"] = evaluator.EvaluateExpressionStandalone(step.RawArgs[i], _lastResult.Statements, step.CapturedLocals);
            }
            ActionTriggered?.Invoke(new OpenUIActionEvent(
                Type: step.ActionName,
                HumanFriendlyMessage: string.Empty,
                Params: customParams,
                FormName: formName,
                FormState: State.SnapshotFormState(formName)));
        }
    }

    private async Task RunAllQueriesAsync(CancellationToken ct = default)
    {
        foreach (var stmt in _lastResult.Statements.Values)
        {
            if (stmt.Kind == StatementKind.Query)
                await RunToolStatementAsync(stmt.Name, ct);
        }
    }

    private async Task<bool> RunToolStatementAsync(string statementName, CancellationToken ct)
    {
        if (!_lastResult.Statements.TryGetValue(statementName, out var stmt)) return true;
        if (stmt.Expression is not CallExpr call || call.Arguments.Count < 1) return true;

        var evaluator = new OpenUIEvaluator(Library, State, _toolResults);
        var toolName = evaluator.EvaluateExpressionStandalone(call.Arguments[0], _lastResult.Statements).ToDisplayString();
        var argsObj = call.Arguments.Count >= 2 &&
                      evaluator.EvaluateExpressionStandalone(call.Arguments[1], _lastResult.Statements) is OpenUIObject obj
            ? obj
            : OpenUIObject.Empty;

        if (!_tools.TryGetValue(toolName, out var handler))
        {
            if (stmt.Kind == StatementKind.Mutation)
            {
                _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                {
                    ["status"] = OpenUIValue.FromString("error"),
                    ["data"] = OpenUIValue.Null,
                    ["error"] = OpenUIValue.FromString($"Unknown tool `{toolName}`.")
                });
                Reevaluate();
                return false;
            }
            return true;
        }

        if (stmt.Kind == StatementKind.Mutation)
        {
            _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
            {
                ["status"] = OpenUIValue.FromString("loading"),
                ["data"] = OpenUIValue.Null,
                ["error"] = OpenUIValue.Null
            });
            Reevaluate();
        }

        try
        {
            var data = await handler(argsObj, ct);
            _toolResults[statementName] = stmt.Kind == StatementKind.Mutation
                ? new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                {
                    ["status"] = OpenUIValue.FromString("success"),
                    ["data"] = data,
                    ["error"] = OpenUIValue.Null
                })
                : data;
            Reevaluate();
            return true;
        }
        catch (Exception ex)
        {
            if (stmt.Kind == StatementKind.Mutation)
            {
                _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                {
                    ["status"] = OpenUIValue.FromString("error"),
                    ["data"] = OpenUIValue.Null,
                    ["error"] = OpenUIValue.FromString(ex.Message)
                });
                Reevaluate();
                return false;
            }
            return true;
        }
    }
}
