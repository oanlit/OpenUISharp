using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using OpenUISharp.Avalonia.BuiltIn;
using OpenUISharp.Avalonia.Rendering;
using OpenUISharp.Avalonia.Theming;
using OpenUISharp.Lang.Runtime;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Avalonia.Controls;

/// <summary>
/// Native Avalonia control that parses, evaluates, and progressively renders streamed OpenUI Lang.
/// Supports live `$state` reactivity, focus preservation during typing/dragging, form validation,
/// theme variant adaptation, and `@ToAssistant` / `@OpenUrl` host action events.
/// </summary>
public sealed class OpenUIView : ContentControl, IDisposable
{
    public static readonly StyledProperty<string?> ResponseProperty =
        AvaloniaProperty.Register<OpenUIView, string?>(nameof(Response));

    public static readonly StyledProperty<bool> IsStreamingProperty =
        AvaloniaProperty.Register<OpenUIView, bool>(nameof(IsStreaming));

    public static readonly StyledProperty<AvaloniaOpenUILibrary?> LibraryProperty =
        AvaloniaProperty.Register<OpenUIView, AvaloniaOpenUILibrary?>(nameof(Library));

    public static readonly StyledProperty<OpenUITheme?> OpenUIThemeProperty =
        AvaloniaProperty.Register<OpenUIView, OpenUITheme?>(nameof(OpenUITheme));

    private readonly AvaloniaOpenUILibrary _defaultLibrary;
    private readonly OpenUIEngine _engine;
    private readonly Action<OpenUIActionEvent> _engineActionHandler;
    private int _renderScheduled;
    private bool _disposed;

    public string? Response
    {
        get => GetValue(ResponseProperty);
        set => SetValue(ResponseProperty, value);
    }

    public bool IsStreaming
    {
        get => GetValue(IsStreamingProperty);
        set => SetValue(IsStreamingProperty, value);
    }

    public AvaloniaOpenUILibrary? Library
    {
        get => GetValue(LibraryProperty);
        set => SetValue(LibraryProperty, value);
    }

    /// <summary>
    /// Optional explicit OpenUI theme override. When null, automatically follows Avalonia's
    /// `ActualThemeVariant` using `OpenUITheme.Light` or `OpenUITheme.Dark`.
    /// </summary>
    public OpenUITheme? OpenUITheme
    {
        get => GetValue(OpenUIThemeProperty);
        set => SetValue(OpenUIThemeProperty, value);
    }

    public OpenUIEngine Engine => _engine;

    public event EventHandler<OpenUIActionEvent>? OnAction;
    public event EventHandler<IReadOnlyList<OpenUIError>>? ErrorsChanged;
    public event EventHandler<OpenUIEvaluationResult>? Evaluated;

    public OpenUIView()
    {
        _defaultLibrary = StandardLibrary.Create();
        _engine = new OpenUIEngine(_defaultLibrary.Schema);
        Library = _defaultLibrary;
        OpenUIControlChrome.ApplyMinimalScrollBars(Styles);

        _engineActionHandler = evt => Dispatcher.UIThread.Post(() =>
        {
            if (!_disposed)
                OnAction?.Invoke(this, evt);
        });
        _engine.Updated += OnEngineUpdated;
        _engine.OnAction += _engineActionHandler;
        ActualThemeVariantChanged += (_, _) => ScheduleRender(_engine.CurrentResult);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _engine.Updated -= OnEngineUpdated;
        _engine.OnAction -= _engineActionHandler;
        _engine.Dispose();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _engine.CancelPendingQueries();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!_disposed && !string.IsNullOrEmpty(Response))
        {
            _engine.ResumeQueries();
            ScheduleRender(_engine.CurrentResult);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_disposed) return;

        if (change.Property == LibraryProperty)
        {
            Content = null;
            _engine.Library = (Library ?? _defaultLibrary).Schema;
            RefreshFromResponse();
        }
        else if (change.Property == ResponseProperty || change.Property == IsStreamingProperty)
        {
            RefreshFromResponse();
        }
        else if (change.Property == OpenUIThemeProperty)
        {
            ScheduleRender(_engine.CurrentResult);
        }
    }

    private void RefreshFromResponse()
    {
        if (_disposed) return;
        _engine.Update(Response, IsStreaming);
    }

    private void OnEngineUpdated(OpenUIEvaluationResult result)
    {
        ScheduleRender(result);
    }

    private void ScheduleRender(OpenUIEvaluationResult result)
    {
        if (_disposed) return;
        if (Interlocked.Exchange(ref _renderScheduled, 1) == 1) return;

        Dispatcher.UIThread.Post(() =>
        {
            Volatile.Write(ref _renderScheduled, 0);
            if (_disposed) return;

            var snapshot = _engine.CurrentResult;
            RenderTree(snapshot);
            ErrorsChanged?.Invoke(this, snapshot.Errors);
            Evaluated?.Invoke(this, snapshot);
        }, DispatcherPriority.Render);
    }

    private void RenderTree(OpenUIEvaluationResult result)
    {
        // Preserve focus & caret position ONLY when the focused control is actually replaced during reconciliation.
        Control? previouslyFocused = null;
        string? focusedTag = null;
        int? caretIndex = null;
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Control focused &&
            this.IsVisualAncestorOf(focused))
        {
            previouslyFocused = focused;
            focusedTag = focused.Tag as string;
            if (focused is TextBox focusedTb)
                caretIndex = focusedTb.CaretIndex;
        }

        if (result.Root is null)
        {
            Content = null;
            return;
        }

        var lib = Library ?? _defaultLibrary;
        var resolvedTheme = OpenUITheme ?? Theming.OpenUITheme.Resolve(ActualThemeVariant == ThemeVariant.Dark);

        var ctx = new OpenUIRenderContext(
            _engine,
            IsStreaming,
            resolvedTheme,
            renderValue: (val, currentCtx) => RenderValue(val, lib, currentCtx),
            executeAction: (plan, formName) => _engine.ExecuteActionAsync(plan, formName),
            libraryKey: lib);

        try
        {
            var nextRoot = ctx.ReconcileChild(result.Root, Content as Control);
            if (!ReferenceEquals(Content, nextRoot))
                Content = nextRoot;
        }
        catch (Exception ex)
        {
            Content = new Border
            {
                Padding = new Thickness(12),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.Parse("#EF4444")),
                Child = new TextBlock
                {
                    Text = $"OpenUI render error: {ex.Message}",
                    Foreground = new SolidColorBrush(Color.Parse("#EF4444")),
                    TextWrapping = TextWrapping.Wrap
                }
            };
        }

        // Only restore focus when the previously focused control was detached/replaced;
        // if it stayed mounted in-place, leave focus, selection, and caret untouched.
        if (previouslyFocused is not null &&
            !this.IsVisualAncestorOf(previouslyFocused) &&
            !string.IsNullOrEmpty(focusedTag))
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_disposed) return;
                var target = this.GetVisualDescendants()
                    .OfType<Control>()
                    .FirstOrDefault(c => string.Equals(c.Tag as string, focusedTag, StringComparison.Ordinal));
                if (target is not null)
                {
                    target.Focus();
                    if (target is TextBox tb && caretIndex.HasValue)
                    {
                        tb.CaretIndex = Math.Clamp(caretIndex.Value, 0, tb.Text?.Length ?? 0);
                    }
                }
            }, DispatcherPriority.Input);
        }
    }

    private static Control? RenderValue(OpenUIValue value, AvaloniaOpenUILibrary lib, OpenUIRenderContext ctx)
    {
        return value switch
        {
            OpenUINull => null,
            OpenUINode el => lib.Render(el, ctx),
            OpenUIBinding b => RenderValue(b.CurrentValue, lib, ctx),
            OpenUIString or OpenUINumber or OpenUIBool => new TextBlock
            {
                Text = value.ToDisplayString(),
                TextWrapping = TextWrapping.Wrap
            },
            _ => null
        };
    }
}
