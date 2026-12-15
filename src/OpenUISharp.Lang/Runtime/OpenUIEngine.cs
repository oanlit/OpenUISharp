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
    private readonly Dictionary<string, string> _queryFingerprints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, OpenUIToolHandler> _tools = new(StringComparer.Ordinal);
    private OpenUIProgram _program = new([], false);
    private OpenUIEvaluationResult _lastResult;
    private string _rawSource = string.Empty;
    private bool _isStreaming;
    private long _programVersion;
    private CancellationTokenSource? _queryCts;
    private bool _isEvaluating;
    private bool _pendingReevaluate;

    public OpenUILibrary? Library { get; set; }
    public OpenUIStateStore State { get; } = new();
    public OpenUIEvaluationResult CurrentResult => _lastResult;

    public event Action<OpenUIEvaluationResult>? Updated;
    public event Action<OpenUIActionEvent>? OnAction;
    public event Action<IReadOnlyList<OpenUIError>>? ActionErrors;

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
        _programVersion++;
        _queryCts?.Cancel();
        _queryCts?.Dispose();
        _queryCts = null;

        _rawSource = source ?? string.Empty;
        _isStreaming = isStreaming;
        _program = OpenUIParser.Parse(_rawSource, isStreaming);

        if (!isStreaming)
        {
            var declaredStates = new HashSet<string>(StringComparer.Ordinal);
            var activeTools = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stmt in _program.Statements)
            {
                if (stmt.Kind == StatementKind.State)
                    declaredStates.Add(stmt.Name);
                else if (stmt.Kind is StatementKind.Query or StatementKind.Mutation)
                    activeTools.Add(stmt.Name);
            }

            State.PruneUndeclared(declaredStates);

            foreach (var key in _toolResults.Keys.Where(k => !activeTools.Contains(k)).ToList())
            {
                _toolResults.Remove(key);
                _queryFingerprints.Remove(key);
            }
        }

        var result = Reevaluate();

        // Trigger Query statements once streaming ends (spec 6.1)
        if (!isStreaming && _program.Statements.Any(s => s.Kind == StatementKind.Query))
        {
            _queryCts = new CancellationTokenSource();
            _ = ObserveQueriesAsync(RunAllQueriesAsync(_programVersion, _queryCts.Token));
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
        if (_isEvaluating)
        {
            _pendingReevaluate = true;
            return _lastResult;
        }

        _isEvaluating = true;
        try
        {
            do
            {
                _pendingReevaluate = false;
                var evaluator = new OpenUIEvaluator(Library, State, _toolResults);
                _lastResult = evaluator.Evaluate(_program, _isStreaming);
                Updated?.Invoke(_lastResult);
            } while (_pendingReevaluate);

            return _lastResult;
        }
        finally
        {
            _isEvaluating = false;
        }
    }

    public async Task ExecuteActionAsync(OpenUIActionPlan plan, string? formName = null, CancellationToken ct = default)
    {
        var evaluator = new OpenUIEvaluator(Library, State, _toolResults);
        var actionErrors = new List<OpenUIError>();

        foreach (var step in plan.Steps)
        {
            ct.ThrowIfCancellationRequested();

            if (string.Equals(step.ActionName, "Set", StringComparison.OrdinalIgnoreCase))
            {
                if (step.RawArgs.Count >= 2 && step.RawArgs[0] is StateRefExpr stateRef)
                {
                    var val = evaluator.EvaluateExpressionStandalone(step.RawArgs[1], _lastResult.Statements, step.CapturedLocals, actionErrors);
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
                    var ok = await RunToolStatementAsync(id.Name, _programVersion, ct, forceRefresh: true);
                    if (!ok) break; // spec 6.3: failed mutation stops remaining actions
                }
                continue;
            }

            if (string.Equals(step.ActionName, "ToAssistant", StringComparison.OrdinalIgnoreCase))
            {
                var msg = step.RawArgs.Count >= 1
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[0], _lastResult.Statements, step.CapturedLocals, actionErrors).ToDisplayString()
                    : string.Empty;
                var ctxVal = step.RawArgs.Count >= 2
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[1], _lastResult.Statements, step.CapturedLocals, actionErrors)
                    : OpenUIValue.Null;

                var eventParams = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
                if (ctxVal is not OpenUINull) eventParams["context"] = ctxVal;

                OnAction?.Invoke(new OpenUIActionEvent(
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
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[0], _lastResult.Statements, step.CapturedLocals, actionErrors).ToDisplayString()
                    : string.Empty;

                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                    (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                     uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)))
                {
                    OnAction?.Invoke(new OpenUIActionEvent(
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
                customParams[$"arg{i}"] = evaluator.EvaluateExpressionStandalone(step.RawArgs[i], _lastResult.Statements, step.CapturedLocals, actionErrors);
            }
            OnAction?.Invoke(new OpenUIActionEvent(
                Type: step.ActionName,
                HumanFriendlyMessage: string.Empty,
                Params: customParams,
                FormName: formName,
                FormState: State.SnapshotFormState(formName)));
        }

        if (actionErrors.Count > 0)
            ActionErrors?.Invoke(actionErrors);
    }

    private static async Task ObserveQueriesAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Expected when a newer Update cancels in-flight queries.
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OpenUIEngine background query error: {ex}");
        }
    }

    private async Task RunAllQueriesAsync(long version, CancellationToken ct)
    {
        foreach (var stmt in _lastResult.Statements.Values.ToList())
        {
            if (ct.IsCancellationRequested || version != _programVersion)
                return;
            if (stmt.Kind == StatementKind.Query)
                await RunToolStatementAsync(stmt.Name, version, ct, forceRefresh: false);
        }
    }

    private async Task<bool> RunToolStatementAsync(string statementName, long version, CancellationToken ct, bool forceRefresh)
    {
        if (ct.IsCancellationRequested || version != _programVersion) return true;
        if (!_lastResult.Statements.TryGetValue(statementName, out var stmt)) return true;
        if (stmt.Expression is not CallExpr call || call.Arguments.Count < 1) return true;

        var evaluator = new OpenUIEvaluator(Library, State, _toolResults);
        var toolName = evaluator.EvaluateExpressionStandalone(call.Arguments[0], _lastResult.Statements).ToDisplayString();
        var argsObj = call.Arguments.Count >= 2 &&
                      evaluator.EvaluateExpressionStandalone(call.Arguments[1], _lastResult.Statements) is OpenUIObject obj
            ? obj
            : OpenUIObject.Empty;

        var fingerprint = $"{toolName}\0{argsObj.ToJsonNode().ToJsonString()}";
        if (stmt.Kind == StatementKind.Query)
        {
            if (!forceRefresh &&
                _queryFingerprints.TryGetValue(statementName, out var prevFp) &&
                string.Equals(prevFp, fingerprint, StringComparison.Ordinal) &&
                _toolResults.ContainsKey(statementName))
            {
                return true;
            }

            // Invalidate stale cached result if query arguments changed
            if (_queryFingerprints.TryGetValue(statementName, out var oldFp) &&
                !string.Equals(oldFp, fingerprint, StringComparison.Ordinal))
            {
                _toolResults.Remove(statementName);
                _queryFingerprints.Remove(statementName);
                Reevaluate();
            }
        }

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
            if (ct.IsCancellationRequested || version != _programVersion)
                return true;

            _queryFingerprints[statementName] = fingerprint;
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
        catch (OperationCanceledException)
        {
            return true;
        }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested || version != _programVersion)
                return true;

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
