
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Tooltip.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Tooltip;

[LatticeComponent(
    Name = "Tooltip",
    Description = "Displays contextual information or provides interactive, step-by-step guidance.",
    Category = "Overlays",
    Icon = "message-circle-question")]
public partial class Tooltip : LatticeComponentBase, IAsyncDisposable
{
    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    // =========================================================
    // STANDARD CONTENT
    // =========================================================

    [Parameter, LatticeParameter("Renders the content that triggers the tooltip.")]
    public RenderFragment? TriggerContent { get; set; }

    [Parameter, LatticeParameter("Renders the tooltip content.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the tooltip color scheme.")]
    public TooltipVariant Variant { get; set; } = TooltipVariant.Default;

    [Parameter, LatticeParameter("Sets the preferred side of the tooltip.")]
    public TooltipSide Side { get; set; } = TooltipSide.Top;

    [Parameter, LatticeParameter("Sets the tooltip alignment.")]
    public TooltipAlignment Alignment { get; set; } = TooltipAlignment.Center;

    [Parameter, LatticeParameter("Sets the delay before the tooltip opens.")]
    public int Delay { get; set; } = 100;

    [Parameter, LatticeParameter("Sets the delay before dismissal begins.")]
    public int CloseDelay { get; set; } = 180;

    [Parameter, LatticeParameter("Determines whether an arrow is displayed.")]
    public bool ShowArrow { get; set; } = true;

    [Parameter, LatticeParameter("Prevents the tooltip from opening.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Enables interactive tooltip content.")]
    public bool Interactive { get; set; }

    [Parameter, LatticeParameter("Sets the tooltip's accessible label.")]
    public string? AriaLabel { get; set; }

    // =========================================================
    // VISUAL OVERRIDES
    // =========================================================

    [Parameter, LatticeParameter("Sets the tooltip background color.")]
    public string? BackgroundColor { get; set; }

    [Parameter, LatticeParameter("Sets the tooltip text color.")]
    public string? TextColor { get; set; }

    [Parameter, LatticeParameter("Sets the tooltip border color.")]
    public string? BorderColor { get; set; }

    [Parameter, LatticeParameter("Sets the tooltip shadow.")]
    public string? Shadow { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the tooltip root.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline styles on the tooltip root.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the tooltip root.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    // =========================================================
    // MODE
    // =========================================================

    [Parameter, LatticeParameter("Determines whether the component operates as a standard tooltip or guided experience.")]
    public TooltipMode Mode { get; set; } = TooltipMode.Standard;

    // =========================================================
    // GUIDE CONFIGURATION
    // =========================================================

    [Parameter, LatticeParameter("Defines the steps displayed during a guided experience.")]
    public IReadOnlyList<TooltipStep> Steps { get; set; } = [];

    [Parameter, LatticeParameter("Sets the currently active guide step index.")]
    public int CurrentStep { get; set; }

    [Parameter, LatticeParameter("Notifies the parent when the active guide step changes.")]
    public EventCallback<int> CurrentStepChanged { get; set; }

    [Parameter, LatticeParameter("Identifies guide steps completed by the application.")]
    public IReadOnlyCollection<string> CompletedStepIds { get; set; } = [];

    [Parameter, LatticeParameter("Notifies the application when a required interaction occurs.")]
    public EventCallback<TooltipInteractionEventArgs> OnStepInteraction { get; set; }

    [Parameter, LatticeParameter("Notifies the application when the guide is completed.")]
    public EventCallback OnCompleted { get; set; }

    [Parameter, LatticeParameter("Notifies the application when the guide is dismissed.")]
    public EventCallback OnGuideDismiss { get; set; }

    [Parameter, LatticeParameter("Notifies the parent when the guide lifecycle state changes.")]
    public EventCallback<TooltipGuideState> GuideStateChanged { get; set; }

    // =========================================================
    // GUIDE LABELS
    // =========================================================

    [Parameter, LatticeParameter("Sets the Continue button label.")]
    public string ContinueLabel { get; set; } = "Continue";

    [Parameter, LatticeParameter("Sets the Back button label.")]
    public string BackLabel { get; set; } = "Back";

    [Parameter, LatticeParameter("Sets the Skip button label.")]
    public string SkipLabel { get; set; } = "Skip tour";

    [Parameter, LatticeParameter("Sets the Finish button label.")]
    public string FinishLabel { get; set; } = "Finish";

    [Parameter, LatticeParameter("Sets the guide completion heading.")]
    public string CompletedTitle { get; set; } = "You're all set.";

    [Parameter, LatticeParameter("Sets the guide completion description.")]
    public string CompletedDescription { get; set; } = "All steps completed.";

    // =========================================================
    // ELEMENT REFERENCES
    // =========================================================

    private readonly string TooltipId = $"tooltip-{Guid.NewGuid():N}";

    private ElementReference _rootElement;
    private ElementReference _tooltipElement;
    private ElementReference _spotlightElement;

    private IJSObjectReference? _module;
    private DotNetObjectReference<Tooltip>? _dotNetReference;

    // =========================================================
    // LIFECYCLE STATE
    // =========================================================

    private CancellationTokenSource? _lifecycleCts;

    private bool _pointerInside;
    private bool _focusInside;
    private bool _isActive;
    private bool _disposed;
    private bool _initialized;

    private bool _stepTransitioning;

    private string Phase { get; set; } = "hidden";
    private bool TextVisible { get; set; }

    // =========================================================
    // RESOLVED STATE
    // =========================================================

    private bool IsGuide => Mode == TooltipMode.Guide;

    private bool IsInteractive => Interactive || IsGuide;

    private bool IsActive => _isActive && !Disabled;

    private TooltipGuideState _guideState = TooltipGuideState.Idle;

    private TooltipStep? ActiveStep =>
        IsGuide &&
        CurrentStep >= 0 &&
        CurrentStep < Steps.Count
            ? Steps[CurrentStep]
            : null;

    private bool IsFirstStep => CurrentStep <= 0;

    private bool IsLastStep => Steps.Count > 0 &&
                               CurrentStep >= Steps.Count - 1;

    private bool CanContinue
    {
        get
        {
            var step = ActiveStep;

            if (step is null)
                return false;

            if (!step.RequiresInteraction)
                return true;

            return CompletedStepIds.Contains(step.Id);
        }
    }

    private double ProgressPercentage =>
        Steps.Count == 0
            ? 0
            : Math.Clamp(
                ((CurrentStep + 1d) / Steps.Count) * 100d,
                0,
                100);

    private bool StepTransitioning => _stepTransitioning;

    // =========================================================
    // ROOT CSS
    // =========================================================

    private string RootClass
    {
        get
        {
            var classes = new List<string>
            {
                "tooltip",
                $"tooltip--{Side.ToString().ToLowerInvariant()}",
                $"tooltip--align-{Alignment.ToString().ToLowerInvariant()}"
            };

            if (IsActive)
                classes.Add("tooltip--open");

            if (Disabled)
                classes.Add("tooltip--disabled");

            if (IsGuide)
                classes.Add("tooltip--guide");

            classes.Add($"tooltip--{Variant.ToString().ToLowerInvariant()}");

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);

            return string.Join(" ", classes);
        }
    }

    private string RootStyle
    {
        get
        {
            var styles = new List<string>();

            AddCssVariable(styles, "--tooltip-background", BackgroundColor);
            AddCssVariable(styles, "--tooltip-text", TextColor);
            AddCssVariable(styles, "--tooltip-border", BorderColor);
            AddCssVariable(styles, "--tooltip-shadow", Shadow);

            if (!string.IsNullOrWhiteSpace(Style))
                styles.Add(Style.Trim().TrimEnd(';'));

            return string.Join("; ", styles);
        }
    }

    private static void AddCssVariable(
        ICollection<string> styles,
        string name,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            styles.Add($"{name}: {value.Trim()}");
    }

    // =========================================================
    // PARAMETER LIFECYCLE
    // =========================================================

    protected override void OnParametersSet()
    {
        if (Disabled)
        {
            _pointerInside = false;
            _focusInside = false;

            CancelLifecycle();

            _isActive = false;
            TextVisible = false;
            Phase = "hidden";

            return;
        }

        if (IsGuide && Steps.Count == 0)
        {
            _isActive = false;
            TextVisible = false;
            Phase = "hidden";
        }
    }

    // =========================================================
    // JAVASCRIPT INITIALIZATION
    // =========================================================

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        _module = await Js.InvokeAsync<IJSObjectReference>(
            "import",
            "./_content/Lattice.Shared/DesignSystem/Components/Tooltip/Tooltip.razor.js");

        _dotNetReference = DotNetObjectReference.Create(this);

        await _module.InvokeVoidAsync(
            "initialize",
            _rootElement,
            _tooltipElement,
            _dotNetReference);

        _initialized = true;
    }

    // =========================================================
    // POSITIONING
    // =========================================================

    private async Task PreparePositionAsync()
    {
        if (!_initialized || _module is null)
            return;

        await _module.InvokeVoidAsync(
            "prepare",
            _rootElement,
            _tooltipElement,
            Side.ToString().ToLowerInvariant(),
            Alignment.ToString().ToLowerInvariant());
    }

    private async Task PrepareGuidePositionAsync()
    {
        var step = ActiveStep;

        if (!_initialized || _module is null || step is null)
            return;

        var resolvedSide = step.Side ?? Side;
        var resolvedAlignment = step.Alignment ?? Alignment;

        await _module.InvokeVoidAsync(
            "prepareGuide",
            _rootElement,
            _tooltipElement,
            _spotlightElement,
            step.Target,
            resolvedSide.ToString().ToLowerInvariant(),
            resolvedAlignment.ToString().ToLowerInvariant());
    }

    // =========================================================
    // STANDARD TOOLTIP EVENTS
    // =========================================================

    [JSInvokable]
    public Task HandlePointerEnterAsync()
    {
        _pointerInside = true;

        if (IsGuide)
            return Task.CompletedTask;

        return OpenWithDelayAsync();
    }

    [JSInvokable]
    public Task HandlePointerLeaveAsync()
    {
        _pointerInside = false;

        if (IsGuide)
            return Task.CompletedTask;

        return TryCloseAsync();
    }

    [JSInvokable]
    public Task HandleFocusEnterAsync()
    {
        _focusInside = true;

        if (IsGuide)
            return Task.CompletedTask;

        return OpenWithDelayAsync();
    }

    [JSInvokable]
    public Task HandleFocusLeaveAsync()
    {
        _focusInside = false;

        if (IsGuide)
            return Task.CompletedTask;

        return TryCloseAsync();
    }

    [JSInvokable]
    public Task HandleEscapeAsync()
    {
        _pointerInside = false;
        _focusInside = false;

        return IsGuide
            ? DismissGuideAsync()
            : BeginDismissAsync();
    }

    // =========================================================
    // REQUIRED GUIDE INTERACTION
    // =========================================================

    [JSInvokable]
    public async Task HandleGuideInteractionAsync(
        string target,
        string trigger)
    {
        var step = ActiveStep;

        if (!IsGuide ||
            step is null ||
            !step.RequiresInteraction)
            return;

        if (!Enum.TryParse<TooltipInteractionTrigger>(
                trigger,
                true,
                out var interactionTrigger))
            return;

        if (interactionTrigger != step.InteractionTrigger)
            return;

        var expectedTarget = step.InteractionTarget ?? step.Target;

        if (!string.Equals(
                target,
                expectedTarget,
                StringComparison.Ordinal))
            return;

        await OnStepInteraction.InvokeAsync(
            new TooltipInteractionEventArgs
            {
                StepId = step.Id,
                InteractionKey = step.InteractionKey,
                Target = target,
                Trigger = interactionTrigger
            });
    }

    // =========================================================
    // STANDARD OPEN LIFECYCLE
    // =========================================================

    private async Task OpenWithDelayAsync()
    {
        if (Disabled || IsGuide || _disposed)
            return;

        CancelLifecycle();

        var cts = new CancellationTokenSource();
        _lifecycleCts = cts;

        var token = cts.Token;

        try
        {
            if (!_isActive && Delay > 0)
                await Task.Delay(Delay, token);

            if (token.IsCancellationRequested ||
                Disabled ||
                (!_pointerInside && !_focusInside))
                return;

            if (!_isActive)
                await PreparePositionAsync();

            if (token.IsCancellationRequested ||
                Disabled ||
                (!_pointerInside && !_focusInside))
                return;

            _isActive = true;
            Phase = "entering";
            TextVisible = false;

            await InvokeAsync(StateHasChanged);

            await Task.Delay(100, token);

            if (token.IsCancellationRequested)
                return;

            TextVisible = true;

            await InvokeAsync(StateHasChanged);

            await Task.Delay(380, token);

            if (token.IsCancellationRequested)
                return;

            Phase = "visible";

            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // A newer interaction superseded this transition.
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit disconnected.
        }
        finally
        {
            if (ReferenceEquals(_lifecycleCts, cts))
                _lifecycleCts = null;

            cts.Dispose();
        }
    }

    // =========================================================
    // STANDARD CLOSE LIFECYCLE
    // =========================================================

    private async Task TryCloseAsync()
    {
        if (IsGuide || _pointerInside || _focusInside)
            return;

        if (!_isActive)
        {
            CancelLifecycle();
            return;
        }

        CancelLifecycle();

        var cts = new CancellationTokenSource();
        _lifecycleCts = cts;

        var token = cts.Token;

        try
        {
            if (CloseDelay > 0)
                await Task.Delay(CloseDelay, token);

            if (token.IsCancellationRequested ||
                _pointerInside ||
                _focusInside)
                return;

            await BeginDismissAsync();
        }
        catch (OperationCanceledException)
        {
            // The user returned to the tooltip.
        }
        finally
        {
            if (ReferenceEquals(_lifecycleCts, cts))
                _lifecycleCts = null;

            cts.Dispose();
        }
    }

    // =========================================================
    // SHARED DISMISS ANIMATION
    // =========================================================

    private async Task BeginDismissAsync()
    {
        CancelLifecycle();

        if (!_isActive || _disposed)
            return;

        var cts = new CancellationTokenSource();
        _lifecycleCts = cts;

        var token = cts.Token;

        try
        {
            Phase = "text-exiting";
            TextVisible = false;

            await InvokeAsync(StateHasChanged);

            await Task.Delay(120, token);

            if (token.IsCancellationRequested)
                return;

            Phase = "exiting";

            await InvokeAsync(StateHasChanged);

            await Task.Delay(260, token);

            if (token.IsCancellationRequested)
                return;

            _isActive = false;
            Phase = "hidden";

            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // Re-entry reverses the dismissal.
        }
        finally
        {
            if (ReferenceEquals(_lifecycleCts, cts))
                _lifecycleCts = null;

            cts.Dispose();
        }
    }

    // =========================================================
    // GUIDE START
    // =========================================================

    public async Task StartGuideAsync()
    {
        if (!IsGuide ||
            Disabled ||
            _disposed ||
            Steps.Count == 0)
            return;

        if (CurrentStep < 0 || CurrentStep >= Steps.Count)
        {
            CurrentStep = 0;
            await CurrentStepChanged.InvokeAsync(CurrentStep);
        }

        CancelLifecycle();

        _guideState = TooltipGuideState.Active;
        _isActive = false;
        TextVisible = false;
        Phase = "hidden";

        await NotifyGuideStateChangedAsync();

        // Position the shell before making it visible.
        await PrepareGuidePositionAsync();

        _isActive = true;
        Phase = "entering";

        await InvokeAsync(StateHasChanged);

        await Task.Delay(100);

        if (_disposed)
            return;

        TextVisible = true;

        await InvokeAsync(StateHasChanged);

        await Task.Delay(380);

        if (_disposed)
            return;

        Phase = "visible";

        await InvokeAsync(StateHasChanged);
    }

    // =========================================================
    // GUIDE NAVIGATION
    // =========================================================

    private async Task NextStepAsync()
    {
        if (!IsGuide ||
            !CanContinue ||
            IsLastStep ||
            _disposed)
            return;

        await TransitionToStepAsync(CurrentStep + 1);
    }

    private async Task PreviousStepAsync()
    {
        if (!IsGuide ||
            IsFirstStep ||
            _disposed)
            return;

        await TransitionToStepAsync(CurrentStep - 1);
    }

    private async Task TransitionToStepAsync(int nextIndex)
    {
        if (nextIndex < 0 || nextIndex >= Steps.Count)
            return;

        CancelLifecycle();

        _guideState = TooltipGuideState.Transitioning;
        _stepTransitioning = true;

        await NotifyGuideStateChangedAsync();

        await InvokeAsync(StateHasChanged);

        // Allow the current content to exit.
        await Task.Delay(160);

        if (_disposed)
            return;

        CurrentStep = nextIndex;

        await CurrentStepChanged.InvokeAsync(CurrentStep);

        // Reposition against the next target.
        await PrepareGuidePositionAsync();

        _stepTransitioning = false;
        _guideState = TooltipGuideState.Active;

        await NotifyGuideStateChangedAsync();

        await InvokeAsync(StateHasChanged);
    }

    // =========================================================
    // GUIDE COMPLETION
    // =========================================================

    private async Task CompleteGuideAsync()
    {
        if (!IsGuide ||
            !IsLastStep ||
            !CanContinue ||
            _disposed)
            return;

        _guideState = TooltipGuideState.Completed;

        TextVisible = false;

        await NotifyGuideStateChangedAsync();

        await InvokeAsync(StateHasChanged);

        // Reveal the completion content.
        await Task.Delay(100);

        if (_disposed)
            return;

        TextVisible = true;

        await InvokeAsync(StateHasChanged);

        await OnCompleted.InvokeAsync();
    }

    private async Task FinishGuideAsync()
    {
        if (_guideState != TooltipGuideState.Completed)
            return;

        CancelLifecycle();

        Phase = "text-exiting";
        TextVisible = false;

        await InvokeAsync(StateHasChanged);

        await Task.Delay(120);

        if (_disposed)
            return;

        Phase = "exiting";

        await InvokeAsync(StateHasChanged);

        await Task.Delay(260);

        if (_disposed)
            return;

        _isActive = false;
        Phase = "hidden";

        await InvokeAsync(StateHasChanged);
    }

    // =========================================================
    // GUIDE DISMISSAL
    // =========================================================

    private async Task DismissGuideAsync()
    {
        if (!IsGuide || _disposed)
            return;

        CancelLifecycle();

        if (_isActive)
            await BeginDismissAsync();

        _guideState = TooltipGuideState.Dismissed;

        await NotifyGuideStateChangedAsync();

        await InvokeAsync(StateHasChanged);

        await OnGuideDismiss.InvokeAsync();
    }

    // =========================================================
    // GUIDE STATE NOTIFICATION
    // =========================================================

    private Task NotifyGuideStateChangedAsync()
    {
        return GuideStateChanged.InvokeAsync(_guideState);
    }

    // =========================================================
    // LIFECYCLE CANCELLATION
    // =========================================================

    private void CancelLifecycle()
    {
        var cts = _lifecycleCts;

        _lifecycleCts = null;

        cts?.Cancel();
    }

    // =========================================================
    // DISPOSAL
    // =========================================================

    public async ValueTask DisposeAsync()
    {
        _disposed = true;

        CancelLifecycle();

        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync(
                    "dispose",
                    _rootElement);

                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The Blazor circuit is already disconnected.
            }
        }

        _dotNetReference?.Dispose();
    }
}
