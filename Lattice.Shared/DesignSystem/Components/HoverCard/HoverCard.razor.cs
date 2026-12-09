using System.Globalization;
using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Lattice.Shared.DesignSystem.Components.HoverCard.Models;

namespace Lattice.Shared.DesignSystem.Components.HoverCard;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "HoverCard",
    Description = "Reveals contextual content when its trigger is hovered or focused.",
    Category = "Overlays",
    Icon = "panel-top")]
public partial class HoverCard :LatticeComponentBase, IAsyncDisposable
{
    private ElementReference _rootElement;
    private ElementReference _triggerElement;
    private ElementReference _panelElement;

    private IJSObjectReference? _module;
    private DotNetObjectReference<HoverCard>? _dotNetReference;

    private bool _initialized;
    private bool _internalOpen;
    private bool _disposed;

    private readonly string _panelId =
        $"hover-card-{Guid.NewGuid():N}";

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    // Content

    [Parameter, LatticeParameter("Renders the content that triggers the hover card.")]
    public RenderFragment? TriggerContent { get; set; }

    [Parameter, LatticeParameter("Renders the hover card's panel content.")]
    public RenderFragment? ChildContent { get; set; }

    // Visibility

    [Parameter, LatticeParameter("Sets whether the hover card is open in controlled mode.")]
    public bool? Open { get; set; }

    [Parameter, LatticeParameter("Notifies when the open state changes.")]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter, LatticeParameter("Sets the initial open state in uncontrolled mode.")]
    public bool DefaultOpen { get; set; }

    // Behavior

    [Parameter, LatticeParameter("Prevents the hover card from opening.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Closes the hover card when a click occurs outside it.")]
    public bool CloseOnOutsideClick { get; set; } = true;

    [Parameter, LatticeParameter("Closes the hover card when the Escape key is pressed.")]
    public bool CloseOnEscape { get; set; } = true;

    [Parameter, LatticeParameter("Sets the delay in milliseconds before opening.")]
    public int OpenDelay { get; set; } = 300;

    [Parameter, LatticeParameter("Sets the delay in milliseconds before closing.")]
    public int CloseDelay { get; set; } = 150;

    // Positioning

    [Parameter, LatticeParameter("Sets the preferred position of the hover card.")]
    public HoverCardPosition Position { get; set; }
        = HoverCardPosition.Auto;

    [Parameter, LatticeParameter("Sets the alignment of the hover card relative to its trigger.")]
    public HoverCardAlignment Alignment { get; set; }
        = HoverCardAlignment.Start;

    // Accessibility

    [Parameter, LatticeParameter("Sets the accessible label for the hover card.")]
    public string AriaLabel { get; set; } = "Additional information";

    // Styling

    [Parameter, LatticeParameter("Adds CSS classes to the hover card root element.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the hover card root element.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the hover card root element.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private bool IsOpen => !Disabled && (Open ?? _internalOpen);
    
    [JSInvokable]
    public Task OnTriggerKeyActivate()
    {
        return HandleTriggerClick();
    }

    private string RootClass =>
        string.Join(" ",
            new[]
            {
                "hover-card",
                Disabled ? "hover-card--disabled" : null,
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    protected override void OnParametersSet()
    {
        if (!_initialized)
        {
            _internalOpen = DefaultOpen;
            _initialized = true;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
            return;

        try
        {
            if (_module is null)
            {
                _module = await JS.InvokeAsync<IJSObjectReference>(
                    "import",
                    "./_content/Lattice.Shared/DesignSystem/Components/HoverCard/HoverCard.razor.js");

                _dotNetReference =
                    DotNetObjectReference.Create(this);

                await _module.InvokeVoidAsync(
                    "initialize",
                    _rootElement,
                    _triggerElement,
                    _panelElement,
                    _dotNetReference);
            }

            await _module.InvokeVoidAsync(
                "sync",
                _rootElement,
                _triggerElement,
                _panelElement,
                IsOpen,
                Position.ToString(),
                Alignment.ToString(),
                Disabled,
                Math.Max(0, OpenDelay),
                Math.Max(0, CloseDelay),
                CloseOnOutsideClick,
                CloseOnEscape);
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit or WebView may already be disconnected.
        }
    }

    // Trigger click

    public async Task HandleTriggerClick()
    {
        if (Disabled)
            return;

        await SetOpenAsync(!IsOpen);
    }

    // JavaScript callbacks

    [JSInvokable]
    public Task OnHoverEnter()
    {
        return SetOpenFromJavaScriptAsync(true);
    }

    [JSInvokable]
    public Task OnHoverLeave()
    {
        return SetOpenFromJavaScriptAsync(false);
    }

    [JSInvokable]
    public Task OnFocusEnter()
    {
        return SetOpenFromJavaScriptAsync(true);
    }

    [JSInvokable]
    public Task OnFocusLeave()
    {
        return SetOpenFromJavaScriptAsync(false);
    }

    [JSInvokable]
    public Task OnOutsideClick()
    {
        return SetOpenFromJavaScriptAsync(false);
    }

    [JSInvokable]
    public Task OnEscape()
    {
        return SetOpenFromJavaScriptAsync(false);
    }

    private async Task SetOpenFromJavaScriptAsync(bool value)
    {
        if (_disposed)
            return;

        await InvokeAsync(async () =>
        {
            if (Disabled && value)
                return;

            await SetOpenAsync(value);
        });
    }

    private async Task SetOpenAsync(bool value)
    {
        if (IsOpen == value)
            return;

        if (Open.HasValue)
        {
            await OpenChanged.InvokeAsync(value);
        }
        else
        {
            _internalOpen = value;
            await OpenChanged.InvokeAsync(value);
        }

        StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        _dotNetReference?.Dispose();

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
                // Ignore disposal after the JS runtime disconnects.
            }
        }
    }
}