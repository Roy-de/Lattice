using Microsoft.AspNetCore.Components;
using Lattice.Shared.DesignSystem.Components.Tooltip.Models;

namespace Lattice.Shared.DesignSystem.Components.Tooltip;

public partial class Tooltip : ComponentBase, IDisposable
{
    [Parameter] public RenderFragment? TriggerContent { get; set; }

    [Parameter] public RenderFragment? ChildContent { get; set; }

    [Parameter] public TooltipSide Side { get; set; } = TooltipSide.Top;

    [Parameter] public TooltipAlignment Alignment { get; set; }
        = TooltipAlignment.Center;

    [Parameter] public int Delay { get; set; } = 500;

    [Parameter] public int CloseDelay { get; set; } = 100;

    [Parameter] public bool ShowArrow { get; set; } = true;

    [Parameter] public bool Disabled { get; set; }

    [Parameter] public string? Class { get; set; }

    [Parameter] public string? Style { get; set; }

    [Parameter] public string? AriaLabel { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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