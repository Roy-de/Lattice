
using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Tooltip.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Shared.DesignSystem.Components.Tooltip;

[LatticeComponent(
    Name = "Tooltip",
    Description = "Displays explanatory or interactive content when a trigger is hovered or focused.",
    Category = "Overlays",
    Icon = "message-circle-question")]
public partial class Tooltip : LatticeComponentBase, IAsyncDisposable
{
    [Inject] private IJSRuntime Js { get; set; } = default!;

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

    [Parameter, LatticeParameter("Enables interactive content such as links.")]
    public bool Interactive { get; set; }

    [Parameter, LatticeParameter("Sets the tooltip's accessible label.")]
    public string? AriaLabel { get; set; }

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

    private readonly string TooltipId = $"tooltip-{Guid.NewGuid():N}";

    private ElementReference _rootElement;
    private ElementReference _tooltipElement;

    private IJSObjectReference? _module;
    private DotNetObjectReference<Tooltip>? _dotNetReference;

    private CancellationTokenSource? _lifecycleCts;

    private bool _pointerInside;
    private bool _focusInside;
    private bool _isActive;
    private bool _disposed;
    private bool _initialized;

    private string Phase { get; set; } = "hidden";
    private bool TextVisible { get; set; }

    private bool IsActive => _isActive && !Disabled;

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

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);
            
            classes.Add($"tooltip--{Variant.ToString().ToLowerInvariant()}");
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

    protected override void OnParametersSet()
    {
        if (!Disabled)
            return;

        _pointerInside = false;
        _focusInside = false;

        CancelLifecycle();

        _isActive = false;
        TextVisible = false;
        Phase = "hidden";
    }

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

    [JSInvokable]
    public Task HandlePointerEnterAsync()
    {
        _pointerInside = true;
        return OpenWithDelayAsync();
    }

    [JSInvokable]
    public Task HandlePointerLeaveAsync()
    {
        _pointerInside = false;
        return TryCloseAsync();
    }

    [JSInvokable]
    public Task HandleFocusEnterAsync()
    {
        _focusInside = true;
        return OpenWithDelayAsync();
    }

    [JSInvokable]
    public Task HandleFocusLeaveAsync()
    {
        _focusInside = false;
        return TryCloseAsync();
    }

    [JSInvokable]
    public Task HandleEscapeAsync()
    {
        _pointerInside = false;
        _focusInside = false;

        return BeginDismissAsync();
    }

    private async Task OpenWithDelayAsync()
    {
        if (Disabled || _disposed)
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

            // Reposition while the shell is still hidden.
            // This prevents the first visible frame from using stale coordinates.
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

            if (token.IsCancellationRequested)
                return;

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

    private async Task TryCloseAsync()
    {
        if (_pointerInside || _focusInside)
            return;

        // Cancel a pending opening if the user leaves before it starts.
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

    private void CancelLifecycle()
    {
        var cts = _lifecycleCts;
        _lifecycleCts = null;
        cts?.Cancel();
    }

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
