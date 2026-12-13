using Lattice.Designer.History.Interfaces;
using Lattice.Designer.Operations;
using Lattice.Designer.Services;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Designer.Components.Hierarchy;

public partial class ComponentHierarchy : IAsyncDisposable
{
    [Inject] public IDesignerState DesignerState { get; set; } = default!;
    [Inject] public IDesignerHistory History { get; set; } = default!;
    [Inject] public ComponentRegistry Registry { get; set; } = default!;
    [Inject] public ComponentTreeService ComponentTree { get; set; } = default!;
    [Inject] public IJSRuntime JS { get; set; } = default!;

    [Parameter] public EventCallback<string> OnMessage { get; set; }

    private ElementReference _hierarchyRoot;
    private IJSObjectReference? _interactionModule;
    private DotNetObjectReference<ComponentHierarchy>? _dotNetReference;

    protected override void OnInitialized()
    {
        DesignerState.StateChanged += HandleStateChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        try
        {
            _interactionModule = await JS.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Lattice.Designer/designerCanvas.js");
            _dotNetReference = DotNetObjectReference.Create(this);
            await _interactionModule.InvokeVoidAsync(
                "attachHierarchy", _hierarchyRoot, _dotNetReference);
        }
        catch (JSException)
        {
            // Keyboard ordering remains available if browser drag interop is unavailable.
        }
        catch (InvalidOperationException)
        {
            // JavaScript interop is unavailable during static prerendering.
        }
    }

    private Task SelectComponent(string componentId)
    {
        DesignerState.SelectComponent(componentId);
        return Task.CompletedTask;
    }

    [JSInvokable]
    public bool ValidateHierarchyDrop(string sourceId, string targetId, bool dropInside, bool insertAfter)
    {
        var screen = DesignerState.CurrentScreen;
        return screen is not null && ComponentDropResolver.TryResolve(
            screen.Root, Registry, ComponentTree, sourceId, null,
            targetId, dropInside, insertAfter, out _, out _);
    }

    [JSInvokable]
    public async Task<bool> HandleHierarchyDrop(
        string sourceId,
        string targetId,
        bool dropInside,
        bool insertAfter)
    {
        var screen = DesignerState.CurrentScreen;
        if (screen is null)
        {
            await OnMessage.InvokeAsync("Create a screen before moving components.");
            return false;
        }

        if (!ComponentDropResolver.TryResolve(
                screen.Root, Registry, ComponentTree, sourceId, null,
                targetId, dropInside, insertAfter, out var destination, out var error) ||
            destination is null)
        {
            await OnMessage.InvokeAsync(string.IsNullOrWhiteSpace(error)
                ? "The hierarchy drop could not be applied."
                : error);
            return false;
        }

        if (destination.IsNoOp)
            return true;

        try
        {
            History.Execute(new MoveComponentOperation(
                DesignerState, Registry, sourceId, destination.ParentId,
                destination.SlotName, destination.Index));
            DesignerState.SelectComponent(sourceId);
            return true;
        }
        catch (Exception exception)
        {
            await OnMessage.InvokeAsync($"Could not move component: {exception.Message}");
            return false;
        }
    }

    private void HandleStateChanged() => _ = InvokeAsync(StateHasChanged);

    public async ValueTask DisposeAsync()
    {
        DesignerState.StateChanged -= HandleStateChanged;
        if (_interactionModule is not null)
        {
            try { await _interactionModule.InvokeVoidAsync("detachHierarchy", _hierarchyRoot); }
            catch (JSDisconnectedException) { }
            catch (InvalidOperationException) { }
            try { await _interactionModule.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
        _dotNetReference?.Dispose();
    }
}
