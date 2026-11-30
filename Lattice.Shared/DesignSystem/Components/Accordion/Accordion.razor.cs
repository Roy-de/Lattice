
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Lattice.Shared.DesignSystem.Components.Accordion.Models;
using Lattice.Shared.DesignSystem.Components.Accordion.States;

namespace Lattice.Shared.DesignSystem.Components.Accordion;

public partial class Accordion : ComponentBase, IAsyncDisposable
{
    [Inject]
    private IJSRuntime JSRuntime { get; set; } = default!;

    private ElementReference _rootElement;

    private IJSObjectReference? _jsModule;

    private AccordionState? _subscribedState;

    private readonly string _generatedId =
        $"accordion-{Guid.NewGuid():N}";

    private bool _needsSync = true;
    private bool _animateNextRender;

    [Parameter, EditorRequired]
    public AccordionState State { get; set; } = default!;

    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter]
    public RenderFragment<AccordionItem>? ItemContent { get; set; }

    [Parameter]
    public RenderFragment<AccordionItem>? ItemActions { get; set; }

    [Parameter]
    public RenderFragment<AccordionItem>? HeaderLeadingContent { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string RootId => string.IsNullOrWhiteSpace(Id)
        ? _generatedId
        : Id;

    private string RootClass =>
        string.IsNullOrWhiteSpace(Class)
            ? "accordion"
            : $"accordion {Class}";

    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(State);

        if (ReferenceEquals(_subscribedState, State))
        {
            _needsSync = true;
            return;
        }

        if (_subscribedState is not null)
        {
            _subscribedState.ItemsChanged -= HandleItemsChanged;
            _subscribedState.StateChanged -= HandleStateChanged;
        }

        _subscribedState = State;

        _subscribedState.ItemsChanged += HandleItemsChanged;
        _subscribedState.StateChanged += HandleStateChanged;

        _needsSync = true;
    }

    private void ToggleItem(string itemId)
    {
        State.Toggle(itemId);
    }

    private bool CanToggle(AccordionItem item)
    {
        if (State.Options.Disabled || item.Disabled)
            return false;

        return !State.IsExpanded(item.Id) ||
               State.Options.AllowCollapse;
    }

    private static string ToAria(bool value) =>
        value ? "true" : "false";

    private string GetTriggerId(string itemId) =>
        $"{RootId}-trigger-{EncodeId(itemId)}";

    private string GetPanelId(string itemId) =>
        $"{RootId}-panel-{EncodeId(itemId)}";

    private static string EncodeId(string value)
    {
        return Convert.ToBase64String(
                Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private void HandleItemsChanged(
        object? sender,
        EventArgs args)
    {
        _needsSync = true;
        _animateNextRender = false;

        _ = InvokeAsync(StateHasChanged);
    }

    private void HandleStateChanged(
        object? sender,
        AccordionStateChangedEventArgs args)
    {
        _needsSync = true;
        _animateNextRender =
            args.Reason == AccordionExpandReason.UserInteraction;

        _ = InvokeAsync(StateHasChanged);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_jsModule is null)
        {
            _jsModule = await JSRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/Lattice.Shared/DesignSystem/Components/Accordion/Accordion.razor.js");
        }

        if (firstRender)
        {
            await _jsModule.InvokeVoidAsync(
                "initialize",
                _rootElement,
                State.Options.AnimationDuration);

            _needsSync = false;
            _animateNextRender = false;

            return;
        }

        if (!_needsSync)
            return;

        await _jsModule.InvokeVoidAsync(
            "update",
            _rootElement,
            State.Options.AnimationDuration,
            _animateNextRender);

        _needsSync = false;
        _animateNextRender = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_subscribedState is not null)
        {
            _subscribedState.ItemsChanged -= HandleItemsChanged;
            _subscribedState.StateChanged -= HandleStateChanged;
        }

        if (_jsModule is not null)
        {
            try
            {
                await _jsModule.InvokeVoidAsync(
                    "dispose",
                    _rootElement);

                await _jsModule.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The Blazor WebView or circuit has already disconnected.
            }
        }
    }
}
