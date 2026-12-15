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
public sealed class OpenUIEngine : IDisposable
{
    private readonly object _sync = new();
    private readonly Dictionary<string, OpenUIValue> _toolResults = new(StringComparer.Ordinal);
    private readonly Dictionary<string, OpenUIError> _toolErrors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _queryFingerprints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _inFlightQueryFingerprints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, OpenUIToolHandler> _tools = new(StringComparer.Ordinal);
    private OpenUIProgram _program = new([], false);
    private OpenUIEvaluationResult _lastResult;
    private string _rawSource = string.Empty;
    private bool _isStreaming;
    private long _programVersion;
    private CancellationTokenSource? _queryCts;
    private bool _isEvaluating;
    private bool _pendingReevaluate;
    private bool _disposed;

    public OpenUILibrary? Library { get; set; }
    public OpenUIStateStore State { get; } = new();
    public OpenUIEvaluationResult CurrentResult
    {
        get
        {
            lock (_sync)
                return _lastResult;
        }
    }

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
        lock (_sync)
        {
            _tools[name] = handler;
        }
        return this;
    }

    public void Dispose()
    {
        CancellationTokenSource? ctsToDispose;
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _programVersion++;
            ctsToDispose = _queryCts;
            _queryCts = null;
            _inFlightQueryFingerprints.Clear();
        }

        if (ctsToDispose is not null)
        {
            ctsToDispose.Cancel();
            ctsToDispose.Dispose();
        }
    }

    public OpenUIEvaluationResult Update(string? source, bool isStreaming = false)
    {
        CancellationTokenSource? oldCts;
        var parsed = OpenUIParser.Parse(source ?? string.Empty, isStreaming);

        lock (_sync)
        {
            if (_disposed) return _lastResult;

            _programVersion++;
            oldCts = _queryCts;
            _queryCts = null;
            _inFlightQueryFingerprints.Clear();

            _rawSource = source ?? string.Empty;
            _isStreaming = isStreaming;
            _program = parsed;

            if (!isStreaming)
            {
                var activeTools = new HashSet<string>(StringComparer.Ordinal);
                foreach (var stmt in _program.Statements)
                {
                    if (stmt.Kind is StatementKind.Query or StatementKind.Mutation)
                        activeTools.Add(stmt.Name);
                }

                // Spec §5.1 & §7: Parsing again never deletes a key from the state store.
                foreach (var key in _toolResults.Keys.Where(k => !activeTools.Contains(k)).ToList())
                {
                    _toolResults.Remove(key);
                    _queryFingerprints.Remove(key);
                }
                foreach (var key in _toolErrors.Keys.Where(k => !activeTools.Contains(k)).ToList())
                {
                    _toolErrors.Remove(key);
                }
            }
        }

        if (oldCts is not null)
        {
            oldCts.Cancel();
            oldCts.Dispose();
        }

        return Reevaluate();
    }

    public OpenUIEvaluationResult ApplyPatch(string patchSource)
    {
        string rawCopy;
        lock (_sync)
        {
            rawCopy = _rawSource;
        }
        var merged = EditMerger.Merge(rawCopy, patchSource);
        return Update(merged, isStreaming: false);
    }

    public OpenUIEvaluationResult Reevaluate()
    {
        lock (_sync)
        {
            if (_disposed) return _lastResult;
            if (_isEvaluating)
            {
                _pendingReevaluate = true;
                return _lastResult;
            }
            _isEvaluating = true;
        }

        OpenUIEvaluationResult latestResult;
        try
        {
            while (true)
            {
                OpenUILibrary? lib;
                OpenUIProgram prog;
                bool streaming;
                Dictionary<string, OpenUIValue> toolResultsCopy;

                lock (_sync)
                {
                    _pendingReevaluate = false;
                    lib = Library;
                    prog = _program;
                    streaming = _isStreaming;
                    toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
                }

                var evaluator = new OpenUIEvaluator(lib, State, toolResultsCopy);
                var evaluated = evaluator.Evaluate(prog, streaming);

                lock (_sync)
                {
                    if (_toolErrors.Count > 0)
                    {
                        var mergedErrors = new List<OpenUIError>(evaluated.Errors.Count + _toolErrors.Count);
                        mergedErrors.AddRange(evaluated.Errors);
                        mergedErrors.AddRange(_toolErrors.Values);
                        evaluated = evaluated with { Errors = mergedErrors };
                    }
                    _lastResult = evaluated;
                    latestResult = evaluated;
                }

                Updated?.Invoke(evaluated);

                lock (_sync)
                {
                    if (!_pendingReevaluate || _disposed)
                    {
                        _isEvaluating = false;
                        break;
                    }
                }
            }
        }
        finally
        {
            lock (_sync)
            {
                _isEvaluating = false;
            }
        }

        TriggerPendingQueriesIfNeeded();
        return latestResult;
    }

    public async Task ExecuteActionAsync(OpenUIActionPlan plan, string? formName = null, CancellationToken ct = default)
    {
        OpenUILibrary? lib;
        IReadOnlyDictionary<string, OpenUIStatement> statements;
        Dictionary<string, OpenUIValue> toolResultsCopy;
        long version;

        lock (_sync)
        {
            if (_disposed) return;
            lib = Library;
            statements = _lastResult.Statements;
            toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
            version = _programVersion;
        }

        var evaluator = new OpenUIEvaluator(lib, State, toolResultsCopy);
        var actionErrors = new List<OpenUIError>();

        foreach (var step in plan.Steps)
        {
            ct.ThrowIfCancellationRequested();

            if (string.Equals(step.ActionName, "Set", StringComparison.OrdinalIgnoreCase))
            {
                if (step.RawArgs.Count >= 2 && step.RawArgs[0] is StateRefExpr stateRef)
                {
                    var val = evaluator.EvaluateExpressionStandalone(step.RawArgs[1], statements, step.CapturedLocals, actionErrors);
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
                    var ok = await RunToolStatementAsync(id.Name, version, ct);
                    if (!ok) break; // spec 6.3: failed mutation stops remaining actions
                }
                continue;
            }

            if (string.Equals(step.ActionName, "ToAssistant", StringComparison.OrdinalIgnoreCase))
            {
                var msg = step.RawArgs.Count >= 1
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[0], statements, step.CapturedLocals, actionErrors).ToDisplayString()
                    : string.Empty;
                var ctxVal = step.RawArgs.Count >= 2
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[1], statements, step.CapturedLocals, actionErrors)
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
                    ? evaluator.EvaluateExpressionStandalone(step.RawArgs[0], statements, step.CapturedLocals, actionErrors).ToDisplayString()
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
                customParams[$"arg{i}"] = evaluator.EvaluateExpressionStandalone(step.RawArgs[i], statements, step.CapturedLocals, actionErrors);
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

    private sealed record PendingQueryCall(
        string StatementName,
        OpenUIObject Args,
        string Fingerprint,
        OpenUIToolHandler Handler);

    private void TriggerPendingQueriesIfNeeded()
    {
        List<PendingQueryCall>? pending = null;
        var toolErrorsChanged = false;
        long version = 0;
        CancellationToken ct = default;

        lock (_sync)
        {
            if (_disposed || _isStreaming)
                return;

            var statements = _lastResult.Statements;
            if (statements.Count == 0)
                return;

            var toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
            var evaluator = new OpenUIEvaluator(Library, State, toolResultsCopy);

            foreach (var stmt in statements.Values)
            {
                if (stmt.Kind != StatementKind.Query) continue;
                if (stmt.Expression is not CallExpr call || call.Arguments.Count < 1) continue;

                var toolName = evaluator.EvaluateExpressionStandalone(call.Arguments[0], statements).ToDisplayString();
                if (!_tools.TryGetValue(toolName, out var handler))
                {
                    var notFoundErr = new OpenUIError(
                        "query",
                        "tool-not-found",
                        $"Unknown tool `{toolName}`.",
                        stmt.Name,
                        Hint: $"Available tools: {string.Join(", ", _tools.Keys)}");
                    if (!_toolErrors.TryGetValue(stmt.Name, out var prevErr) || prevErr != notFoundErr)
                    {
                        _toolErrors[stmt.Name] = notFoundErr;
                        toolErrorsChanged = true;
                    }
                    continue;
                }

                if (_toolErrors.Remove(stmt.Name))
                    toolErrorsChanged = true;

                var argsObj = call.Arguments.Count >= 2 &&
                              evaluator.EvaluateExpressionStandalone(call.Arguments[1], statements) is OpenUIObject obj
                    ? obj
                    : OpenUIObject.Empty;

                var fingerprint = $"{toolName}\0{argsObj.ToJsonNode().ToJsonString()}";

                if (_queryFingerprints.TryGetValue(stmt.Name, out var cachedFp) &&
                    string.Equals(cachedFp, fingerprint, StringComparison.Ordinal) &&
                    _toolResults.ContainsKey(stmt.Name))
                {
                    continue;
                }

                // Spec §6.1: While a fetch for changed arguments is in flight, the previous result stays visible.
                if (_inFlightQueryFingerprints.TryGetValue(stmt.Name, out var inFlightFp) &&
                    string.Equals(inFlightFp, fingerprint, StringComparison.Ordinal))
                {
                    continue;
                }

                _inFlightQueryFingerprints[stmt.Name] = fingerprint;
                pending ??= [];
                pending.Add(new PendingQueryCall(stmt.Name, argsObj, fingerprint, handler));
            }

            if (pending is { Count: > 0 })
            {
                if (_queryCts is null || _queryCts.IsCancellationRequested)
                    _queryCts = new CancellationTokenSource();

                version = _programVersion;
                ct = _queryCts.Token;
            }
        }

        if (toolErrorsChanged)
            Reevaluate();

        if (pending is { Count: > 0 })
            _ = ObserveQueriesAsync(RunPendingQueriesAsync(pending, version, ct));
    }

    private static async Task ObserveQueriesAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Expected when a newer Update or Dispose cancels in-flight queries.
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OpenUIEngine background query error: {ex}");
        }
    }

    private async Task RunPendingQueriesAsync(List<PendingQueryCall> pending, long version, CancellationToken ct)
    {
        foreach (var item in pending)
        {
            if (ct.IsCancellationRequested) return;

            try
            {
                var data = await item.Handler(item.Args, ct);
                var shouldReevaluate = false;
                lock (_sync)
                {
                    if (!_disposed &&
                        !ct.IsCancellationRequested &&
                        version == _programVersion &&
                        _inFlightQueryFingerprints.TryGetValue(item.StatementName, out var activeFp) &&
                        string.Equals(activeFp, item.Fingerprint, StringComparison.Ordinal))
                    {
                        _queryFingerprints[item.StatementName] = item.Fingerprint;
                        _toolResults[item.StatementName] = data;
                        shouldReevaluate = true;
                    }
                }

                if (shouldReevaluate)
                    Reevaluate();
            }
            catch (OperationCanceledException)
            {
                // Ignored; cleaned up in finally
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OpenUIEngine query `{item.StatementName}` error: {ex}");
            }
            finally
            {
                lock (_sync)
                {
                    if (_inFlightQueryFingerprints.TryGetValue(item.StatementName, out var activeFp) &&
                        string.Equals(activeFp, item.Fingerprint, StringComparison.Ordinal))
                    {
                        _inFlightQueryFingerprints.Remove(item.StatementName);
                    }
                }
            }
        }
    }

    private async Task<bool> RunToolStatementAsync(string statementName, long version, CancellationToken ct)
    {
        OpenUIStatement? stmt;
        OpenUILibrary? lib;
        IReadOnlyDictionary<string, OpenUIStatement> statements;
        Dictionary<string, OpenUIValue> toolResultsCopy;

        lock (_sync)
        {
            if (_disposed || ct.IsCancellationRequested || version != _programVersion) return true;
            statements = _lastResult.Statements;
            if (!statements.TryGetValue(statementName, out stmt)) return true;
            lib = Library;
            toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
        }

        if (stmt.Expression is not CallExpr call || call.Arguments.Count < 1) return true;

        var evaluator = new OpenUIEvaluator(lib, State, toolResultsCopy);
        var toolName = evaluator.EvaluateExpressionStandalone(call.Arguments[0], statements).ToDisplayString();
        var argsObj = call.Arguments.Count >= 2 &&
                      evaluator.EvaluateExpressionStandalone(call.Arguments[1], statements) is OpenUIObject obj
            ? obj
            : OpenUIObject.Empty;

        var fingerprint = $"{toolName}\0{argsObj.ToJsonNode().ToJsonString()}";
        OpenUIToolHandler? handler;

        lock (_sync)
        {
            if (_disposed || ct.IsCancellationRequested || version != _programVersion) return true;

            // Spec §6.2: While a Mutation is loading, a second run is rejected.
            if (stmt.Kind == StatementKind.Mutation &&
                _toolResults.TryGetValue(statementName, out var existingMut) &&
                existingMut is OpenUIObject mutObj &&
                string.Equals(mutObj.Get("status").ToDisplayString(), "loading", StringComparison.Ordinal))
            {
                return false;
            }

            if (!_tools.TryGetValue(toolName, out handler))
            {
                _toolErrors[statementName] = new OpenUIError(
                    stmt.Kind == StatementKind.Mutation ? "mutation" : "query",
                    "tool-not-found",
                    $"Unknown tool `{toolName}`.",
                    statementName,
                    Hint: $"Available tools: {string.Join(", ", _tools.Keys)}");

                if (stmt.Kind == StatementKind.Mutation)
                {
                    _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                    {
                        ["status"] = OpenUIValue.FromString("error"),
                        ["data"] = OpenUIValue.Null,
                        ["error"] = OpenUIValue.FromString($"Unknown tool `{toolName}`.")
                    });
                }
            }
            else
            {
                _toolErrors.Remove(statementName);
                if (stmt.Kind == StatementKind.Mutation)
                {
                    _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                    {
                        ["status"] = OpenUIValue.FromString("loading"),
                        ["data"] = OpenUIValue.Null,
                        ["error"] = OpenUIValue.Null
                    });
                }
            }
        }

        if (handler is null)
        {
            Reevaluate();
            return stmt.Kind != StatementKind.Mutation;
        }

        if (stmt.Kind == StatementKind.Mutation)
            Reevaluate();

        try
        {
            var data = await handler(argsObj, ct);
            var shouldReevaluate = false;
            lock (_sync)
            {
                if (!_disposed && !ct.IsCancellationRequested && version == _programVersion)
                {
                    _queryFingerprints[statementName] = fingerprint;
                    _toolResults[statementName] = stmt.Kind == StatementKind.Mutation
                        ? new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                        {
                            ["status"] = OpenUIValue.FromString("success"),
                            ["data"] = data,
                            ["error"] = OpenUIValue.Null
                        })
                        : data;
                    shouldReevaluate = true;
                }
            }

            if (shouldReevaluate)
                Reevaluate();
            return true;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
        catch (Exception ex)
        {
            var shouldReevaluate = false;
            lock (_sync)
            {
                if (!_disposed && !ct.IsCancellationRequested && version == _programVersion && stmt.Kind == StatementKind.Mutation)
                {
                    _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                    {
                        ["status"] = OpenUIValue.FromString("error"),
                        ["data"] = OpenUIValue.Null,
                        ["error"] = OpenUIValue.FromString(ex.Message)
                    });
                    shouldReevaluate = true;
                }
            }

            if (shouldReevaluate)
            {
                Reevaluate();
                return false;
            }
            return true;
        }
    }
}
