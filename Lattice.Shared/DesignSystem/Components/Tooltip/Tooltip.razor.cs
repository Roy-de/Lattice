using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Tooltip.Models;

namespace Lattice.Shared.DesignSystem.Components.Tooltip;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Tooltip",
    Description = "Displays brief explanatory content when a trigger is focused or hovered.",
    Category = "Overlays",
    Icon = "message-circle-question")]
public partial class Tooltip : LatticeComponentBase, IDisposable
{
    [Parameter, LatticeParameter("Renders the content that triggers the tooltip.")] public RenderFragment? TriggerContent { get; set; }

    [Parameter, LatticeParameter("Renders the tooltip's explanatory content.")] public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Sets the preferred side of the tooltip.")] public TooltipSide Side { get; set; } = TooltipSide.Top;

    [Parameter, LatticeParameter("Sets the tooltip's alignment relative to its trigger.")] public TooltipAlignment Alignment { get; set; }
        = TooltipAlignment.Center;

    [Parameter, LatticeParameter("Sets the delay in milliseconds before the tooltip opens.")] public int Delay { get; set; } = 500;

    [Parameter, LatticeParameter("Sets the delay in milliseconds before the tooltip closes.")] public int CloseDelay { get; set; } = 100;

    [Parameter, LatticeParameter("Determines whether an arrow is shown on the tooltip.")] public bool ShowArrow { get; set; } = true;

    [Parameter, LatticeParameter("Prevents the tooltip from opening.")] public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the tooltip root element.")] public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the tooltip root element.")] public string? Style { get; set; }

    [Parameter, LatticeParameter("Sets the accessible label for the tooltip.")] public string? AriaLabel { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the tooltip root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private readonly string TooltipId = $"tooltip-{Guid.NewGuid():N}";

    private CancellationTokenSource? _delayCts;
    private bool _isOpen;

    private bool IsOpen => _isOpen && !Disabled;
    
    protected override void OnParametersSet()
    {
        if (!Disabled)
            return;

        _isOpen = false;
        _isPointerOver = false;
        _isFocused = false;

        CancelPendingDelay();
    }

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

            if (IsOpen)
                classes.Add("tooltip--open");

            if (Disabled)
                classes.Add("tooltip--disabled");

            if (!string.IsNullOrWhiteSpace(Class))
                classes.Add(Class);

            return string.Join(" ", classes);
        }
    }

    private string TooltipClass =>
        "tooltip__surface";

    private bool _isPointerOver;
    private bool _isFocused;

    private async Task HandlePointerEnterAsync()
    {
        _isPointerOver = true;
        await OpenWithDelayAsync();
    }

    private async Task HandlePointerLeaveAsync()
    {
        _isPointerOver = false;

        if (!_isFocused)
            await CloseWithDelayAsync();
    }

    private async Task HandleFocusEnterAsync()
    {
        _isFocused = true;
        await OpenWithDelayAsync();
    }

    private async Task HandleFocusLeaveAsync()
    {
        _isFocused = false;

        if (!_isPointerOver)
            await CloseWithDelayAsync();
    }

    private async Task OpenWithDelayAsync()
    {
        if (Disabled)
            return;

        CancelPendingDelay();

        if (IsOpen)
            return;

        _delayCts = new CancellationTokenSource();
        var token = _delayCts.Token;

        try
        {
            if (Delay > 0)
                await Task.Delay(Delay, token);

            if (token.IsCancellationRequested || Disabled)
                return;

            await InvokeAsync(() =>
            {
                _isOpen = true;
                StateHasChanged();
            });
        }
        catch (OperationCanceledException)
        {
            // Interaction was superseded.
        }
    }

    private async Task CloseWithDelayAsync()
    {
        if (_isPointerOver || _isFocused)
            return;

        if (!IsOpen)
        {
            CancelPendingDelay();
            return;
        }

        CancelPendingDelay();

        _delayCts = new CancellationTokenSource();
        var token = _delayCts.Token;

        try
        {
            if (CloseDelay > 0)
                await Task.Delay(CloseDelay, token);

            if (token.IsCancellationRequested ||
                _isPointerOver ||
                _isFocused)
                return;

            await InvokeAsync(() =>
            {
                _isOpen = false;
                StateHasChanged();
            });
        }
        catch (OperationCanceledException)
        {
            // Interaction was superseded.
        }
    }

    private void CancelPendingDelay()
    {
        _delayCts?.Cancel();
        _delayCts?.Dispose();
        _delayCts = null;
    }

    public void Dispose()
    {
        CancelPendingDelay();
    }
}