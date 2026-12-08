using Avalonia.Controls;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Rendering;

/// <summary>
/// Tracks validation delegates for inputs nested inside a `Form` component.
/// </summary>
public sealed class FormScope(string formName)
{
    public string FormName { get; } = formName;
    private readonly List<Func<bool>> _validators = [];

    public void RegisterValidator(Func<bool> validator) => _validators.Add(validator);

    public bool ValidateAll()
    {
        var allValid = true;
        foreach (var v in _validators)
        {
            if (!v()) allValid = false;
        }
        return allValid;
    }
}

/// <summary>
/// Context passed to every Avalonia component renderer.
/// Provides child rendering, `$state` two-way binding helpers, form scope, and action execution.
/// </summary>
public sealed class OpenUIRenderContext
{
    private readonly Func<OpenUIValue, OpenUIRenderContext, Control?> _renderValue;
    private readonly Func<OpenUIActionPlan, string?, Task> _executeAction;

    public OpenUIEngine Engine { get; }
    public bool IsStreaming { get; }
    public OpenUITheme Theme { get; }
    public bool IsDarkTheme => Theme.IsDark;
    public FormScope? CurrentForm { get; }

    public OpenUIRenderContext(
        OpenUIEngine engine,
        bool isStreaming,
        OpenUITheme theme,
        Func<OpenUIValue, OpenUIRenderContext, Control?> renderValue,
        Func<OpenUIActionPlan, string?, Task> executeAction,
        FormScope? currentForm = null)
    {
        Engine = engine;
        IsStreaming = isStreaming;
        Theme = theme;
        _renderValue = renderValue;
        _executeAction = executeAction;
        CurrentForm = currentForm;
    }

    public OpenUIRenderContext WithForm(FormScope scope) =>
        new(Engine, IsStreaming, Theme, _renderValue, _executeAction, scope);

    public Control? RenderChild(OpenUIValue? value) =>
        value is null or OpenUINull ? null : _renderValue(value, this);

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

public delegate Control? AvaloniaComponentRenderer(OpenUIElement element, OpenUIRenderContext context);
