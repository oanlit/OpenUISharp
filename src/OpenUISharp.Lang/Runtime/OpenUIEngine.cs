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
    private readonly Dictionary<string, string> _failedQueryFingerprints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StatementKind> _toolStatementKinds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (long RequestId, string Fingerprint)> _inFlightQueries = new(StringComparer.Ordinal);
    private long _nextQueryRequestId;
    private readonly Dictionary<string, (double IntervalSeconds, CancellationTokenSource LoopCts)> _refreshLoops = new(StringComparer.Ordinal);
    private readonly HashSet<string> _loadingMutations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _initializedStreamingStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, OpenUIToolHandler> _tools = new(StringComparer.Ordinal);
    private OpenUIProgram _program = new([], false);
    private OpenUIEvaluationResult _lastResult;
    private string _rawSource = string.Empty;
    private bool _isStreaming;
    private long _programVersion;
    private CancellationTokenSource? _queryCts;
    private CancellationTokenSource? _mutationCts;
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

    public bool IsQueryLoading
    {
        get
        {
            lock (_sync)
                return _inFlightQueries.Keys.Any(k => !_toolResults.ContainsKey(k));
        }
    }

    public bool IsQueryRefetching
    {
        get
        {
            lock (_sync)
                return _inFlightQueries.Keys.Any(k => _toolResults.ContainsKey(k));
        }
    }

    public bool IsQueryLoadingFor(string statementName)
    {
        lock (_sync)
            return _inFlightQueries.ContainsKey(statementName) && !_toolResults.ContainsKey(statementName);
    }

    public bool IsQueryRefetchingFor(string statementName)
    {
        lock (_sync)
            return _inFlightQueries.ContainsKey(statementName) && _toolResults.ContainsKey(statementName);
    }

    public OpenUIError? GetQueryError(string statementName)
    {
        lock (_sync)
            return _toolErrors.TryGetValue(statementName, out var err) ? err : null;
    }

    /// <summary>
    /// Host-facing reserved query metadata (`__openui_loading`, `__openui_refetching`, `__openui_errors`) per spec §6.1.
    /// </summary>
    public OpenUIObject GetQueryMeta(string statementName)
    {
        lock (_sync)
        {
            var isInFlight = _inFlightQueries.ContainsKey(statementName);
            var hasResult = _toolResults.ContainsKey(statementName);
            var hasErr = _toolErrors.TryGetValue(statementName, out var err);

            var errList = new List<OpenUIValue>();
            if (hasErr && err is not null)
            {
                errList.Add(new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                {
                    ["source"] = OpenUIValue.FromString(err.Source),
                    ["code"] = OpenUIValue.FromString(err.Code),
                    ["message"] = OpenUIValue.FromString(err.Message)
                }));
            }

            return new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
            {
                ["__openui_loading"] = OpenUIValue.FromBool(isInFlight && !hasResult),
                ["__openui_refetching"] = OpenUIValue.FromBool(isInFlight && hasResult),
                ["__openui_errors"] = new OpenUIArray(errList)
            });
        }
    }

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

    public void CancelPendingQueries()
    {
        CancellationTokenSource? oldCts;
        List<CancellationTokenSource>? oldRefreshLoops;
        lock (_sync)
        {
            oldCts = _queryCts;
            _queryCts = null;
            _inFlightQueries.Clear();
            oldRefreshLoops = DrainRefreshLoopsLocked();
        }

        CancelAndDisposeCts(oldRefreshLoops);
        if (oldCts is not null)
        {
            oldCts.Cancel();
            oldCts.Dispose();
        }
    }

    /// <summary>
    /// Re-triggers any pending queries and refresh loops (for example after a view is re-attached to the visual tree).
    /// </summary>
    public void ResumeQueries() => TriggerPendingQueriesIfNeeded();

    public void Dispose()
    {
        CancellationTokenSource? queryCtsToDispose;
        CancellationTokenSource? mutationCtsToDispose;
        List<CancellationTokenSource>? oldRefreshLoops;
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _programVersion++;
            queryCtsToDispose = _queryCts;
            _queryCts = null;
            mutationCtsToDispose = _mutationCts;
            _mutationCts = null;
            _inFlightQueries.Clear();
            _failedQueryFingerprints.Clear();
            oldRefreshLoops = DrainRefreshLoopsLocked();
            _loadingMutations.Clear();
            _initializedStreamingStates.Clear();
        }

        CancelAndDisposeCts(oldRefreshLoops);
        if (queryCtsToDispose is not null)
        {
            queryCtsToDispose.Cancel();
            queryCtsToDispose.Dispose();
        }
        if (mutationCtsToDispose is not null)
        {
            mutationCtsToDispose.Cancel();
            mutationCtsToDispose.Dispose();
        }
    }

    public OpenUIEvaluationResult Update(string? source, bool isStreaming = false)
    {
        CancellationTokenSource? oldQueryCts;
        CancellationTokenSource? oldMutationCts;
        List<CancellationTokenSource>? oldRefreshLoops;
        var parsed = OpenUIParser.Parse(source ?? string.Empty, isStreaming);
        OpenUILibrary? lib;
        Dictionary<string, OpenUIValue> toolResultsSnapshot;
        Dictionary<string, string>? streamingStatesMap = null;

        lock (_sync)
        {
            if (_disposed) return _lastResult;

            var wasStreaming = _isStreaming;
            var prevRawSource = _rawSource;
            _programVersion++;
            oldQueryCts = _queryCts;
            _queryCts = null;
            oldMutationCts = _mutationCts;
            _mutationCts = null;
            _inFlightQueries.Clear();
            _failedQueryFingerprints.Clear();
            oldRefreshLoops = DrainRefreshLoopsLocked();

            // Reset only Mutations that were actually tracked as in-flight loading (never guess from Query data)
            foreach (var mutKey in _loadingMutations)
                _toolResults.Remove(mutKey);
            _loadingMutations.Clear();

            _rawSource = source ?? string.Empty;
            _isStreaming = isStreaming;
            _program = parsed;
            lib = Library;

            if (isStreaming)
            {
                if (!wasStreaming || !_rawSource.StartsWith(prevRawSource, StringComparison.Ordinal))
                    _initializedStreamingStates.Clear();
                streamingStatesMap = _initializedStreamingStates;
            }
            else if (wasStreaming)
            {
                streamingStatesMap = _rawSource.StartsWith(prevRawSource, StringComparison.Ordinal)
                    ? new Dictionary<string, string>(_initializedStreamingStates, StringComparer.Ordinal)
                    : null;
                _initializedStreamingStates.Clear();
            }
            else
            {
                _initializedStreamingStates.Clear();
            }

            if (!isStreaming)
            {
                var activeTools = new Dictionary<string, StatementKind>(StringComparer.Ordinal);
                foreach (var stmt in _program.Statements)
                {
                    if (stmt.Kind is StatementKind.Query or StatementKind.Mutation)
                        activeTools[stmt.Name] = stmt.Kind;
                }

                // Spec §5.1 & §7: Parsing again never deletes a key from the state store.
                foreach (var key in _toolResults.Keys.Where(k =>
                             !activeTools.TryGetValue(k, out var kind) ||
                             (_toolStatementKinds.TryGetValue(k, out var prevKind) && prevKind != kind)).ToList())
                {
                    _toolResults.Remove(key);
                    _queryFingerprints.Remove(key);
                    _failedQueryFingerprints.Remove(key);
                }
                foreach (var key in _toolErrors.Keys.Where(k => !activeTools.ContainsKey(k)).ToList())
                {
                    _toolErrors.Remove(key);
                }
                _toolStatementKinds.Clear();
                foreach (var (k, v) in activeTools)
                    _toolStatementKinds[k] = v;
            }

            toolResultsSnapshot = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
            // Spec §5.1 & §4: Evaluate `$state` default expressions once when parsed under `_sync`
            // (DeclareDefault does not fire StateChanged, so running inside `_sync` is deadlock-free and thread-safe)
            new OpenUIEvaluator(lib, State, toolResultsSnapshot).InitializeStateDefaults(parsed, streamingStatesMap);
        }

        CancelAndDisposeCts(oldRefreshLoops);
        if (oldQueryCts is not null)
        {
            oldQueryCts.Cancel();
            oldQueryCts.Dispose();
        }
        if (oldMutationCts is not null)
        {
            oldMutationCts.Cancel();
            oldMutationCts.Dispose();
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

        var holdsEvalLock = true;
        try
        {
            while (true)
            {
                OpenUILibrary? lib;
                OpenUIProgram prog;
                bool streaming;
                long evalVersion;
                Dictionary<string, OpenUIValue> toolResultsCopy;

                lock (_sync)
                {
                    if (_disposed)
                    {
                        _isEvaluating = false;
                        holdsEvalLock = false;
                        return _lastResult;
                    }
                    _pendingReevaluate = false;
                    lib = Library;
                    prog = _program;
                    streaming = _isStreaming;
                    evalVersion = _programVersion;
                    toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
                }

                var evaluator = new OpenUIEvaluator(lib, State, toolResultsCopy);
                var evaluated = evaluator.Evaluate(prog, streaming, initializeStateDefaults: false);

                lock (_sync)
                {
                    if (_disposed)
                    {
                        _isEvaluating = false;
                        holdsEvalLock = false;
                        return _lastResult;
                    }
                    if (evalVersion != _programVersion)
                    {
                        _pendingReevaluate = true;
                        continue;
                    }
                    if (_toolErrors.Count > 0)
                    {
                        var mergedErrors = new List<OpenUIError>(evaluated.Errors.Count + _toolErrors.Count);
                        mergedErrors.AddRange(evaluated.Errors);
                        mergedErrors.AddRange(_toolErrors.Values);
                        evaluated = evaluated with { Errors = mergedErrors };
                    }
                    _lastResult = evaluated;
                }

                Updated?.Invoke(evaluated);

                lock (_sync)
                {
                    if (!_pendingReevaluate || _disposed)
                    {
                        _isEvaluating = false;
                        holdsEvalLock = false;
                        break;
                    }
                }
            }
        }
        finally
        {
            if (holdsEvalLock)
            {
                lock (_sync)
                {
                    _isEvaluating = false;
                }
            }
        }

        TriggerPendingQueriesIfNeeded();
        return CurrentResult;
    }

    public async Task ExecuteActionAsync(OpenUIActionPlan plan, string? formName = null, CancellationToken ct = default)
    {
        OpenUILibrary? lib;
        IReadOnlyDictionary<string, OpenUIStatement> statements;
        Dictionary<string, OpenUIValue> toolResultsCopy;
        long version;
        CancellationToken mutationEngineCt;
        CancellationToken queryEngineCt;

        lock (_sync)
        {
            if (_disposed) return;
            lib = Library;
            statements = _lastResult.Statements;
            toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
            version = _programVersion;
            if (_mutationCts is null || _mutationCts.IsCancellationRequested)
                _mutationCts = new CancellationTokenSource();
            mutationEngineCt = _mutationCts.Token;
            if (_queryCts is null || _queryCts.IsCancellationRequested)
                _queryCts = new CancellationTokenSource();
            queryEngineCt = _queryCts.Token;
        }

        using var linkedMutationCts = CancellationTokenSource.CreateLinkedTokenSource(ct, mutationEngineCt);
        var effectiveMutationCt = linkedMutationCts.Token;
        var effectiveQueryCt = queryEngineCt;

        var evaluator = new OpenUIEvaluator(lib, State, toolResultsCopy);
        var actionErrors = new List<OpenUIError>();

        foreach (var step in plan.Steps)
        {
            ct.ThrowIfCancellationRequested();
            lock (_sync)
            {
                if (_disposed || version != _programVersion) return;
            }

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
                    var isQuery = statements.TryGetValue(id.Name, out var runStmt) && runStmt.Kind == StatementKind.Query;
                    if (isQuery)
                    {
                        // Spec §6.3: @Run on a query re-fetches without waiting and never stops remaining steps
                        _ = ObserveQueriesAsync(RunToolStatementAsync(id.Name, version, effectiveQueryCt));
                    }
                    else
                    {
                        var ok = await RunToolStatementAsync(id.Name, version, effectiveMutationCt);
                        if (!ok) break; // spec 6.3: failed or cancelled mutation stops remaining actions

                        // Refresh tool results snapshot so subsequent steps observe the mutation's returned data
                        lock (_sync)
                        {
                            if (_disposed || version != _programVersion) return;
                            statements = _lastResult.Statements;
                            toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
                            lib = Library;
                        }
                        evaluator = new OpenUIEvaluator(lib, State, toolResultsCopy);
                    }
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

            // Custom host action (spec §2.5, §6.3)
            var customParams = new Dictionary<string, OpenUIValue>(StringComparer.Ordinal);
            if (lib is not null && lib.TryGetAction(step.ActionName, out var actionSpec) && actionSpec is not null)
            {
                var actionInvalid = false;
                for (var i = 0; i < actionSpec.Params.Count; i++)
                {
                    var p = actionSpec.Params[i];
                    var val = i < step.RawArgs.Count
                        ? evaluator.EvaluateExpressionStandalone(step.RawArgs[i], statements, step.CapturedLocals, actionErrors)
                        : OpenUIValue.Null;
                    if (val is OpenUINull)
                    {
                        if (p.DefaultValue is not null) val = p.DefaultValue;
                        else if (p.IsRequired) { actionInvalid = true; break; }
                    }
                    else if (!OpenUIEvaluator.MatchesPropType(val, p))
                    {
                        actionErrors.Add(new OpenUIError("runtime", "type-mismatch", $"Action `@{actionSpec.Name}` argument `{p.Name}` expected `{p.TypeName}`."));
                        actionInvalid = true;
                        break;
                    }
                    customParams[p.Name] = val;
                }
                if (actionInvalid) continue;
            }
            else
            {
                for (var i = 0; i < step.RawArgs.Count; i++)
                {
                    customParams[$"arg{i}"] = evaluator.EvaluateExpressionStandalone(step.RawArgs[i], statements, step.CapturedLocals, actionErrors);
                }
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
        long RequestId,
        string StatementName,
        OpenUIObject Args,
        string Fingerprint,
        OpenUIToolHandler Handler,
        double RefreshSeconds);

    private List<CancellationTokenSource>? DrainRefreshLoopsLocked()
    {
        if (_refreshLoops.Count == 0) return null;
        var list = new List<CancellationTokenSource>(_refreshLoops.Count);
        foreach (var entry in _refreshLoops.Values)
            list.Add(entry.LoopCts);
        _refreshLoops.Clear();
        return list;
    }

    private static void CancelAndDisposeCts(List<CancellationTokenSource>? list)
    {
        if (list is null) return;
        foreach (var cts in list)
        {
            try { cts.Cancel(); } catch { }
            try { cts.Dispose(); } catch { }
        }
    }

    private void ReconfigureRefreshLoopLocked(
        string statementName,
        double refreshSeconds,
        ref List<CancellationTokenSource>? loopsToCancel,
        ref List<(string Name, double IntervalSeconds, CancellationToken Token)>? loopsToStart)
    {
        var normalized = double.IsFinite(refreshSeconds) && refreshSeconds > 0
            ? Math.Clamp(refreshSeconds, 0.05, 86400)
            : 0d;

        if (normalized <= 0d)
        {
            if (_refreshLoops.Remove(statementName, out var oldLoop))
            {
                loopsToCancel ??= [];
                loopsToCancel.Add(oldLoop.LoopCts);
            }
            return;
        }

        if (_refreshLoops.TryGetValue(statementName, out var existing))
        {
            if (Math.Abs(existing.IntervalSeconds - normalized) < 1e-6 && !existing.LoopCts.IsCancellationRequested)
                return;

            _refreshLoops.Remove(statementName);
            loopsToCancel ??= [];
            loopsToCancel.Add(existing.LoopCts);
        }

        if (_queryCts is null || _queryCts.IsCancellationRequested)
            _queryCts = new CancellationTokenSource();

        var loopCts = CancellationTokenSource.CreateLinkedTokenSource(_queryCts.Token);
        _refreshLoops[statementName] = (normalized, loopCts);
        loopsToStart ??= [];
        loopsToStart.Add((statementName, normalized, loopCts.Token));
    }

    private void TriggerPendingQueriesIfNeeded()
    {
        List<PendingQueryCall>? pending = null;
        List<(string Name, double IntervalSeconds, CancellationToken Token)>? refreshSchedules = null;
        List<CancellationTokenSource>? loopsToCancel = null;
        var toolErrorsChanged = false;
        long version = 0;
        CancellationToken ct = default;

        lock (_sync)
        {
            if (_disposed || _isStreaming)
                return;

            var statements = _lastResult.Statements;
            if (statements.Count == 0)
            {
                loopsToCancel = DrainRefreshLoopsLocked();
            }
            else
            {
                var activeQueryNames = new HashSet<string>(StringComparer.Ordinal);
                var queryDeps = BuildQueryDependencies(statements);
                var cyclicQueries = FindCyclicQueries(queryDeps);

                foreach (var cyclicName in cyclicQueries)
                {
                    if (_toolResults.Remove(cyclicName) | _queryFingerprints.Remove(cyclicName))
                        toolErrorsChanged = true;
                    if (_refreshLoops.Remove(cyclicName, out var cyclicLoop))
                    {
                        loopsToCancel ??= [];
                        loopsToCancel.Add(cyclicLoop.LoopCts);
                    }

                    var cycleErr = new OpenUIError("parser", "query-cycle", $"Query `{cyclicName}` is part of a query dependency cycle.", cyclicName);
                    if (!_toolErrors.TryGetValue(cyclicName, out var prev) || prev != cycleErr)
                    {
                        _toolErrors[cyclicName] = cycleErr;
                        toolErrorsChanged = true;
                    }
                }

                var toolResultsCopy = new Dictionary<string, OpenUIValue>(_toolResults, StringComparer.Ordinal);
                var evaluator = new OpenUIEvaluator(Library, State, toolResultsCopy);

                foreach (var stmt in statements.Values)
                {
                    if (stmt.Kind != StatementKind.Query) continue;
                    activeQueryNames.Add(stmt.Name);
                    if (cyclicQueries.Contains(stmt.Name)) continue;
                    if (stmt.Expression is not CallExpr call || call.Arguments.Count < 1) continue;

                    // Spec §6.1: wait until upstream Query dependencies have a non-error result
                    if (queryDeps.TryGetValue(stmt.Name, out var deps) &&
                        deps.Any(d => !_toolResults.ContainsKey(d) || _toolErrors.ContainsKey(d)))
                    {
                        continue;
                    }

                    var toolName = evaluator.EvaluateExpressionStandalone(call.Arguments[0], statements).ToDisplayString();
                    if (!_tools.TryGetValue(toolName, out var handler))
                    {
                        _inFlightQueries.Remove(stmt.Name);
                        if (_refreshLoops.Remove(stmt.Name, out var oldLoop))
                        {
                            loopsToCancel ??= [];
                            loopsToCancel.Add(oldLoop.LoopCts);
                        }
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

                    var argsObj = call.Arguments.Count >= 2 &&
                                  evaluator.EvaluateExpressionStandalone(call.Arguments[1], statements) is OpenUIObject obj
                        ? obj
                        : OpenUIObject.Empty;

                    var refreshSeconds = call.Arguments.Count >= 4
                        ? evaluator.EvaluateExpressionStandalone(call.Arguments[3], statements).ToNumber()
                        : 0d;

                    // If refreshSeconds is disabled or zero, immediately stop any existing refresh loop.
                    if (!double.IsFinite(refreshSeconds) || refreshSeconds <= 0d)
                    {
                        ReconfigureRefreshLoopLocked(stmt.Name, 0d, ref loopsToCancel, ref refreshSchedules);
                    }

                    var fingerprint = $"{toolName}\0{argsObj.ToJsonNode().ToJsonString()}";

                    if (_queryFingerprints.TryGetValue(stmt.Name, out var cachedFp) &&
                        string.Equals(cachedFp, fingerprint, StringComparison.Ordinal) &&
                        _toolResults.ContainsKey(stmt.Name))
                    {
                        // Switching back to a cached argument invalidates any in-flight request
                        // for a different argument and clears any stale error from that failed argument.
                        if (_inFlightQueries.TryGetValue(stmt.Name, out var activeInFlight) &&
                            !string.Equals(activeInFlight.Fingerprint, fingerprint, StringComparison.Ordinal))
                        {
                            _inFlightQueries.Remove(stmt.Name);
                        }
                        _failedQueryFingerprints.Remove(stmt.Name);
                        if (_toolErrors.Remove(stmt.Name))
                            toolErrorsChanged = true;

                        ReconfigureRefreshLoopLocked(stmt.Name, refreshSeconds, ref loopsToCancel, ref refreshSchedules);
                        continue;
                    }

                    // Do not auto-retry the exact same failing fingerprint on unrelated state changes
                    // or sibling query completions; explicit @Run(q), argument changes, or Update() will retry.
                    if (_failedQueryFingerprints.TryGetValue(stmt.Name, out var failedFp) &&
                        string.Equals(failedFp, fingerprint, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // Spec §6.1: While a fetch for changed arguments is in flight, the previous result stays visible.
                    if (_inFlightQueries.TryGetValue(stmt.Name, out var inFlight) &&
                        string.Equals(inFlight.Fingerprint, fingerprint, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var requestId = ++_nextQueryRequestId;
                    _inFlightQueries[stmt.Name] = (requestId, fingerprint);
                    pending ??= [];
                    pending.Add(new PendingQueryCall(requestId, stmt.Name, argsObj, fingerprint, handler, refreshSeconds));
                }

                // Cancel refresh loops for any queries removed from the program.
                foreach (var key in _refreshLoops.Keys.Where(k => !activeQueryNames.Contains(k)).ToList())
                {
                    if (_refreshLoops.Remove(key, out var staleLoop))
                    {
                        loopsToCancel ??= [];
                        loopsToCancel.Add(staleLoop.LoopCts);
                    }
                }

                if (pending is { Count: > 0 } || refreshSchedules is { Count: > 0 })
                {
                    if (_queryCts is null || _queryCts.IsCancellationRequested)
                        _queryCts = new CancellationTokenSource();

                    version = _programVersion;
                    ct = _queryCts.Token;
                }
            }
        }

        CancelAndDisposeCts(loopsToCancel);

        if (toolErrorsChanged)
            Reevaluate();

        if (refreshSchedules is { Count: > 0 })
        {
            foreach (var (name, sec, loopCt) in refreshSchedules)
                _ = ObserveQueriesAsync(RefreshLoopAsync(name, sec, version, loopCt));
        }

        if (pending is { Count: > 0 })
            _ = ObserveQueriesAsync(RunPendingQueriesAsync(pending, version, ct));
    }

    private static Dictionary<string, HashSet<string>> BuildQueryDependencies(IReadOnlyDictionary<string, OpenUIStatement> statements)
    {
        var deps = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var stmt in statements.Values)
        {
            if (stmt.Kind != StatementKind.Query) continue;
            var qDeps = new HashSet<string>(StringComparer.Ordinal);
            if (stmt.Expression is CallExpr call)
            {
                var visited = new HashSet<string>(StringComparer.Ordinal) { stmt.Name };
                if (call.Arguments.Count >= 1) CollectQueryDepsInExpr(call.Arguments[0], statements, visited, qDeps);
                if (call.Arguments.Count >= 2) CollectQueryDepsInExpr(call.Arguments[1], statements, visited, qDeps);
            }
            deps[stmt.Name] = qDeps;
        }
        return deps;
    }

    private static void CollectQueryDepsInExpr(
        ExprNode expr,
        IReadOnlyDictionary<string, OpenUIStatement> statements,
        HashSet<string> visited,
        HashSet<string> queryDeps)
    {
        foreach (var refName in EditMerger.CollectReferences(expr))
        {
            if (!statements.TryGetValue(refName, out var target)) continue;
            if (target.Kind == StatementKind.Query)
            {
                queryDeps.Add(refName);
            }
            else if (visited.Add(refName))
            {
                CollectQueryDepsInExpr(target.Expression, statements, visited, queryDeps);
            }
        }
    }

    private static HashSet<string> FindCyclicQueries(Dictionary<string, HashSet<string>> deps)
    {
        var cyclic = new HashSet<string>(StringComparer.Ordinal);
        var state = new Dictionary<string, int>(StringComparer.Ordinal); // 0=unvisited, 1=visiting, 2=done
        var path = new List<string>();
        var pathIndex = new Dictionary<string, int>(StringComparer.Ordinal);

        void Dfs(string node)
        {
            if (state.TryGetValue(node, out var s))
            {
                if (s == 1 && pathIndex.TryGetValue(node, out var startIdx))
                {
                    for (var i = startIdx; i < path.Count; i++)
                        cyclic.Add(path[i]);
                }
                return;
            }

            state[node] = 1;
            pathIndex[node] = path.Count;
            path.Add(node);

            if (deps.TryGetValue(node, out var children))
            {
                foreach (var child in children)
                    Dfs(child);
            }

            path.RemoveAt(path.Count - 1);
            pathIndex.Remove(node);
            state[node] = 2;
        }

        foreach (var q in deps.Keys) Dfs(q);
        return cyclic;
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
        var tasks = pending.Select(item => RunSinglePendingQueryAsync(item, version, ct)).ToList();
        await Task.WhenAll(tasks);
    }

    private async Task RunSinglePendingQueryAsync(PendingQueryCall item, long version, CancellationToken ct)
    {
        if (ct.IsCancellationRequested) return;

        var shouldReevaluate = false;
        List<CancellationTokenSource>? loopsToCancel = null;
        List<(string Name, double IntervalSeconds, CancellationToken Token)>? loopsToStart = null;
        try
        {
            var data = await item.Handler(item.Args, ct);
            lock (_sync)
            {
                if (!_disposed &&
                    !ct.IsCancellationRequested &&
                    version == _programVersion &&
                    _inFlightQueries.TryGetValue(item.StatementName, out var active) &&
                    active.RequestId == item.RequestId)
                {
                    _inFlightQueries.Remove(item.StatementName);
                    _toolErrors.Remove(item.StatementName);
                    _failedQueryFingerprints.Remove(item.StatementName);
                    _queryFingerprints[item.StatementName] = item.Fingerprint;
                    _toolResults[item.StatementName] = data;
                    shouldReevaluate = true;
                    ReconfigureRefreshLoopLocked(item.StatementName, item.RefreshSeconds, ref loopsToCancel, ref loopsToStart);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Ignored; cleaned up in finally
        }
        catch (Exception ex)
        {
            lock (_sync)
            {
                if (!_disposed &&
                    !ct.IsCancellationRequested &&
                    version == _programVersion &&
                    _inFlightQueries.TryGetValue(item.StatementName, out var active) &&
                    active.RequestId == item.RequestId)
                {
                    _inFlightQueries.Remove(item.StatementName);
                    _failedQueryFingerprints[item.StatementName] = item.Fingerprint;
                    _toolErrors[item.StatementName] = new OpenUIError("query", "tool-error", ex.Message, item.StatementName);
                    shouldReevaluate = true;
                }
            }
        }
        finally
        {
            lock (_sync)
            {
                if (_inFlightQueries.TryGetValue(item.StatementName, out var active) &&
                    active.RequestId == item.RequestId)
                {
                    _inFlightQueries.Remove(item.StatementName);
                }
            }
        }

        CancelAndDisposeCts(loopsToCancel);
        if (shouldReevaluate)
            Reevaluate();
        if (loopsToStart is { Count: > 0 })
        {
            foreach (var (name, sec, loopCt) in loopsToStart)
                _ = ObserveQueriesAsync(RefreshLoopAsync(name, sec, version, loopCt));
        }
    }

    private async Task RefreshLoopAsync(string statementName, double refreshSeconds, long version, CancellationToken ct)
    {
        var delay = TimeSpan.FromSeconds(Math.Clamp(refreshSeconds, 0.05, 86400));
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(delay, ct);
            var canRefresh = true;
            lock (_sync)
            {
                if (_disposed || ct.IsCancellationRequested || version != _programVersion)
                    return;

                var statements = _lastResult.Statements;
                var queryDeps = BuildQueryDependencies(statements);
                var cyclicQueries = FindCyclicQueries(queryDeps);
                if (cyclicQueries.Contains(statementName) ||
                    (queryDeps.TryGetValue(statementName, out var deps) &&
                     deps.Any(d => !_toolResults.ContainsKey(d) || _toolErrors.ContainsKey(d))))
                {
                    canRefresh = false;
                }
            }
            if (canRefresh)
                await RunToolStatementAsync(statementName, version, ct);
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
        long queryRequestId = 0;

        lock (_sync)
        {
            if (_disposed || ct.IsCancellationRequested || version != _programVersion) return true;

            // Spec §6.2: While a Mutation is loading, a second run is rejected.
            if (stmt.Kind == StatementKind.Mutation && _loadingMutations.Contains(statementName))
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
                    _loadingMutations.Add(statementName);
                    _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                    {
                        ["status"] = OpenUIValue.FromString("loading"),
                        ["data"] = OpenUIValue.Null,
                        ["error"] = OpenUIValue.Null
                    });
                }
                else if (stmt.Kind == StatementKind.Query)
                {
                    queryRequestId = ++_nextQueryRequestId;
                    _inFlightQueries[statementName] = (queryRequestId, fingerprint);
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

        var shouldReevaluate = false;
        var succeeded = true;
        try
        {
            var data = await handler(argsObj, ct);
            lock (_sync)
            {
                var isCurrentQuery = stmt.Kind != StatementKind.Query ||
                    (_inFlightQueries.TryGetValue(statementName, out var active) && active.RequestId == queryRequestId);
                if (!_disposed && !ct.IsCancellationRequested && version == _programVersion && isCurrentQuery)
                {
                    if (stmt.Kind == StatementKind.Mutation)
                        _loadingMutations.Remove(statementName);
                    else if (stmt.Kind == StatementKind.Query)
                    {
                        _inFlightQueries.Remove(statementName);
                        _queryFingerprints[statementName] = fingerprint;
                        _failedQueryFingerprints.Remove(statementName);
                    }

                    _toolErrors.Remove(statementName);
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
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            lock (_sync)
            {
                if (stmt.Kind == StatementKind.Mutation && version == _programVersion)
                {
                    _loadingMutations.Remove(statementName);
                    _toolResults.Remove(statementName);
                    if (!_disposed)
                        shouldReevaluate = true;
                }
            }
            succeeded = stmt.Kind != StatementKind.Mutation;
        }
        catch (Exception ex)
        {
            lock (_sync)
            {
                var isCurrentQuery = stmt.Kind != StatementKind.Query ||
                    (_inFlightQueries.TryGetValue(statementName, out var active) && active.RequestId == queryRequestId);
                if (!_disposed && !ct.IsCancellationRequested && version == _programVersion && isCurrentQuery)
                {
                    if (stmt.Kind == StatementKind.Mutation)
                        _loadingMutations.Remove(statementName);
                    else if (stmt.Kind == StatementKind.Query)
                    {
                        _inFlightQueries.Remove(statementName);
                        _failedQueryFingerprints[statementName] = fingerprint;
                    }

                    var sourceKind = stmt.Kind == StatementKind.Mutation ? "mutation" : "query";
                    _toolErrors[statementName] = new OpenUIError(sourceKind, "tool-error", ex.Message, statementName);
                    if (stmt.Kind == StatementKind.Mutation)
                    {
                        _toolResults[statementName] = new OpenUIObject(new Dictionary<string, OpenUIValue>(StringComparer.Ordinal)
                        {
                            ["status"] = OpenUIValue.FromString("error"),
                            ["data"] = OpenUIValue.Null,
                            ["error"] = OpenUIValue.FromString(ex.Message)
                        });
                    }
                    shouldReevaluate = true;
                    succeeded = stmt.Kind != StatementKind.Mutation;
                }
            }
        }
        finally
        {
            lock (_sync)
            {
                if (stmt.Kind == StatementKind.Mutation)
                {
                    if (version == _programVersion && _loadingMutations.Remove(statementName))
                    {
                        // Handler completed/exited without updating state (e.g. ignored CancellationToken).
                        _toolResults.Remove(statementName);
                        if (!_disposed)
                            shouldReevaluate = true;
                        succeeded = false;
                    }
                }
                else if (stmt.Kind == StatementKind.Query &&
                         _inFlightQueries.TryGetValue(statementName, out var active) &&
                         active.RequestId == queryRequestId)
                {
                    _inFlightQueries.Remove(statementName);
                }
            }
        }

        if (shouldReevaluate)
            Reevaluate();
        return succeeded;
    }
}
