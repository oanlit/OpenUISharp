using System.Runtime.CompilerServices;
using Avalonia.Controls;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Rendering;

/// <summary>
/// Tracks validation delegates for inputs nested inside a `Form` component.
/// </summary>
public sealed class FormScope(string formName, Control? scopeRoot = null)
{
    public string FormName { get; } = formName;
    private readonly WeakReference<Control>? _scopeRoot = scopeRoot is not null ? new WeakReference<Control>(scopeRoot) : null;
    private readonly List<Func<bool>> _validators = [];
    private readonly Dictionary<string, (WeakReference<Control>? Owner, Func<bool> Validator)> _keyedValidators = new(StringComparer.Ordinal);

    public void RegisterValidator(Func<bool> validator) => _validators.Add(validator);

    public void RegisterValidator(string key, Func<bool> validator) => _keyedValidators[key] = (null, validator);

    public void RegisterValidator(string key, Control owner, Func<bool> validator) =>
        _keyedValidators[key] = (new WeakReference<Control>(owner), validator);

    public void UnregisterValidator(string key) => _keyedValidators.Remove(key);

    public bool ValidateAll()
    {
        var allValid = true;
        foreach (var v in _validators)
        {
            if (!v()) allValid = false;
        }
        Control? root = null;
        _scopeRoot?.TryGetTarget(out root);

        List<string>? staleKeys = null;
        foreach (var (key, entry) in _keyedValidators)
        {
            if (entry.Owner is not null)
            {
                if (!entry.Owner.TryGetTarget(out var ctrl) || !IsMountedInScope(ctrl, root))
                {
                    staleKeys ??= [];
                    staleKeys.Add(key);
                    continue;
                }
            }
            if (!entry.Validator()) allValid = false;
        }
        if (staleKeys is not null)
        {
            foreach (var k in staleKeys)
                _keyedValidators.Remove(k);
        }
        return allValid;
    }

    private static bool IsMountedInScope(Control ctrl, Control? scopeRoot)
    {
        if (ctrl.Parent is null)
            return false;

        if (scopeRoot is null)
            return true;

        var current = ctrl.Parent;
        while (current is not null)
        {
            if (ReferenceEquals(current, scopeRoot))
                return true;
            current = current.Parent;
        }
        return false;
    }
}

/// <summary>
/// Optional in-place patch delegate attached to a rendered Avalonia control.
/// Returns true if the control updated itself to match <paramref name="nextElement"/> without replacement.
/// </summary>
public delegate bool OpenUIControlPatcher(OpenUINode nextElement, OpenUIRenderContext context);

/// <summary>
/// Context passed to every Avalonia component renderer.
/// Provides child rendering, incremental tree reconciliation, `$state` two-way binding helpers,
/// form scope, and action execution.
/// </summary>
public sealed class OpenUIRenderContext
{
    internal sealed class RenderedNodeMeta
    {
        public required OpenUIValue LastValue { get; set; }
        public required OpenUITheme Theme { get; set; }
        public required bool IsStreaming { get; set; }
        public object? LibraryKey { get; set; }
        public OpenUIControlPatcher? Patcher { get; set; }
    }

    private static readonly ConditionalWeakTable<Control, RenderedNodeMeta> NodeMetadata = new();

    private readonly Func<OpenUIValue, OpenUIRenderContext, Control?> _renderValue;
    private readonly Func<OpenUIActionPlan, string?, Task> _executeAction;

    public OpenUIEngine Engine { get; }
    public bool IsStreaming { get; }
    public OpenUITheme Theme { get; }
    public bool IsDarkTheme => Theme.IsDark;
    public FormScope? CurrentForm { get; }
    public object? LibraryKey { get; }

    public OpenUIRenderContext(
        OpenUIEngine engine,
        bool isStreaming,
        OpenUITheme theme,
        Func<OpenUIValue, OpenUIRenderContext, Control?> renderValue,
        Func<OpenUIActionPlan, string?, Task> executeAction,
        FormScope? currentForm = null,
        object? libraryKey = null)
    {
        Engine = engine;
        IsStreaming = isStreaming;
        Theme = theme;
        _renderValue = renderValue;
        _executeAction = executeAction;
        CurrentForm = currentForm;
        LibraryKey = libraryKey;
    }

    public OpenUIRenderContext WithForm(FormScope scope) =>
        new(Engine, IsStreaming, Theme, _renderValue, _executeAction, scope, LibraryKey);

    /// <summary>
    /// Attaches an in-place update delegate to <paramref name="control"/> so subsequent evaluations
    /// with the same component type can patch properties or children without tearing down the visual tree.
    /// </summary>
    public static T WithPatcher<T>(T control, OpenUIControlPatcher patcher) where T : Control
    {
        var meta = NodeMetadata.GetOrCreateValue(control);
        meta.Patcher = patcher;
        return control;
    }

    public Control? RenderChild(OpenUIValue? value) =>
        value is null or OpenUINull ? null : ReconcileChild(value, existing: null);

    /// <summary>
    /// Reconciles <paramref name="value"/> against an <paramref name="existing"/> Avalonia control.
    /// Reuses unchanged subtrees untouched, invokes attached in-place patchers where supported,
    /// and only allocates new controls when structural changes occur.
    /// </summary>
    public Control? ReconcileChild(OpenUIValue? value, Control? existing)
    {
        if (value is null or OpenUINull) return null;

        if (existing is not null &&
            NodeMetadata.TryGetValue(existing, out var meta) &&
            ReferenceEquals(meta.LibraryKey, LibraryKey) &&
            ReferenceEquals(meta.Theme, Theme) &&
            meta.IsStreaming == IsStreaming)
        {
            if (OpenUIValueComparer.DeepEquals(meta.LastValue, value))
                return existing;

            if (value is OpenUINode nextEl &&
                meta.LastValue is OpenUINode prevEl &&
                string.Equals(nextEl.TypeName, prevEl.TypeName, StringComparison.Ordinal) &&
                meta.Patcher is { } patcher &&
                patcher(nextEl, this))
            {
                meta.LastValue = nextEl;
                return existing;
            }

            if (value is OpenUIString or OpenUINumber or OpenUIBool &&
                meta.LastValue is OpenUIString or OpenUINumber or OpenUIBool &&
                existing is TextBlock scalarTb)
            {
                scalarTb.Text = value.ToDisplayString();
                meta.LastValue = value;
                return scalarTb;
            }
        }

        var created = _renderValue(value, this);
        if (created is not null)
        {
            if (NodeMetadata.TryGetValue(created, out var createdMeta))
            {
                createdMeta.LastValue = value;
                createdMeta.Theme = Theme;
                createdMeta.IsStreaming = IsStreaming;
                createdMeta.LibraryKey = LibraryKey;
            }
            else
            {
                NodeMetadata.Add(created, new RenderedNodeMeta
                {
                    LastValue = value,
                    Theme = Theme,
                    IsStreaming = IsStreaming,
                    LibraryKey = LibraryKey
                });
            }
        }
        return created;
    }

    public IEnumerable<Control> RenderChildren(OpenUIValue? value)
    {
        if (value is null or OpenUINull) yield break;

        if (value is OpenUIArray arr)
        {
            foreach (var item in arr.Items)
            {
                foreach (var ctrl in RenderChildren(item))
                    yield return ctrl;
            }
            yield break;
        }

        var single = RenderChild(value);
        if (single is not null) yield return single;
    }

    /// <summary>Flattens nested OpenUI arrays into renderable leaf values (skipping nulls).</summary>
    public static List<OpenUIValue> FlattenValues(OpenUIValue? value)
    {
        var list = new List<OpenUIValue>();
        AppendFlattened(value, list);
        return list;
    }

    private static void AppendFlattened(OpenUIValue? value, List<OpenUIValue> target)
    {
        if (value is null or OpenUINull) return;
        if (value is OpenUIArray arr)
        {
            foreach (var item in arr.Items) AppendFlattened(item, target);
            return;
        }
        target.Add(value);
    }

    /// <summary>
    /// Reconciles children of a <see cref="Panel"/> in-place against <paramref name="rawChildren"/>,
    /// preserving untouched child instances and animations across partial state updates while safely
    /// handling null/conditional slots and index shifts.
    /// </summary>
    public void ReconcilePanel(Panel panel, OpenUIValue? rawChildren, Action<Control, int, int>? configureSlot = null)
    {
        var values = FlattenValues(rawChildren);
        var rendered = new List<Control>(values.Count);

        for (var i = 0; i < values.Count; i++)
        {
            var existing = i < panel.Children.Count ? panel.Children[i] : null;
            var next = ReconcileChild(values[i], existing);
            if (next is not null) rendered.Add(next);
        }

        var total = rendered.Count;

        // Find the first index where the existing children diverge from `rendered`
        var firstDiff = 0;
        var minCount = Math.Min(panel.Children.Count, total);
        while (firstDiff < minCount && ReferenceEquals(panel.Children[firstDiff], rendered[firstDiff]))
        {
            configureSlot?.Invoke(panel.Children[firstDiff], firstDiff, total);
            firstDiff++;
        }

        // Fast path: exact same child instances, just trim any trailing extra items
        if (firstDiff == total)
        {
            while (panel.Children.Count > total)
                panel.Children.RemoveAt(panel.Children.Count - 1);
            return;
        }

        // Detach the diverged suffix first so a reused Control (e.g. shifted when a sibling became null)
        // is never inserted at index `i` while still sitting at index `j > i` in `panel.Children`.
        while (panel.Children.Count > firstDiff)
            panel.Children.RemoveAt(panel.Children.Count - 1);

        for (var i = firstDiff; i < total; i++)
        {
            var ctrl = rendered[i];
            if (ctrl.Parent is Panel otherParent)
                otherParent.Children.Remove(ctrl);
            panel.Children.Add(ctrl);
            configureSlot?.Invoke(ctrl, i, total);
        }
    }

    public void SetState(string stateName, OpenUIValue value) => Engine.State.Set(stateName, value);

    public void SetFormField(string fieldName, OpenUIValue value, string componentType) =>
        Engine.State.SetFormField(CurrentForm?.FormName, fieldName, value, componentType);

    public Task TriggerActionAsync(OpenUIActionPlan? plan, string? defaultMessage = null)
    {
        if (IsStreaming) return Task.CompletedTask;

        if (CurrentForm is not null && !CurrentForm.ValidateAll())
            return Task.CompletedTask;

        if (plan is not null && plan.Steps.Count > 0)
            return _executeAction(plan, CurrentForm?.FormName);

        if (!string.IsNullOrWhiteSpace(defaultMessage))
        {
            var fallbackPlan = new OpenUIActionPlan([
                new OpenUIActionStep("ToAssistant", [new Lang.Ast.StringLiteralExpr(defaultMessage)])
            ]);
            return _executeAction(fallbackPlan, CurrentForm?.FormName);
        }

        return Task.CompletedTask;
    }
}

public delegate Control? AvaloniaComponentRenderer(OpenUINode element, OpenUIRenderContext context);
