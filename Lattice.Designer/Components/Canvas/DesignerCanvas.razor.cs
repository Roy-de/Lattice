using Lattice.Designer.Documents.Interfaces;
using Lattice.Designer.History.Interfaces;
using Lattice.Designer.Operations;
using Lattice.Designer.Services;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;
using Lattice.Shared.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lattice.Designer.Components.Canvas;

public partial class DesignerCanvas : IAsyncDisposable
{
    private sealed record LayoutOverlay(string Id, string Name, string? ParentId);
    [Inject] public IJSRuntime JS { get; set; } = default!;
    [Inject] public IDesignerState DesignerState { get; set; } = default!;
    [Inject] public IDesignerDocumentService DocumentService { get; set; } = default!;
    [Inject] public IDesignerHistory History { get; set; } = default!;
    [Inject] public ComponentRegistry Registry { get; set; } = default!;
    [Inject] public ComponentTreeService ComponentTree { get; set; } = default!;
    [Parameter] public string LayoutHighlightMode { get; set; } = "automatic";

    [Parameter] public int ZoomPercent { get; set; } = 100;
    [Parameter] public ComponentDescriptor? DraggedComponent { get; set; }
    [Parameter] public EventCallback<int> OnZoomChanged { get; set; }
    [Parameter] public EventCallback<string> OnMessage { get; set; }

    private ElementReference _canvasRoot;
    private IJSObjectReference? _canvasModule;
    private DotNetObjectReference<DesignerCanvas>? _dotNetReference;
    private bool _fitAfterRender;
    private int _lastDeviceWidth;
    private int _lastDeviceHeight;

    private SduiRenderContext RenderContext => new()
    {
        IsDesignMode = true,
        SelectedComponentId = DesignerState.SelectedComponentId,
        OnNodeSelected = SelectNodeAsync
    };

    private string ArtboardStyle => DocumentService.CurrentDevice is { } device
        ? $"--designer-device-width: {device.Width}px; --designer-device-height: {device.Height}px; --designer-zoom: {ZoomPercent / 100d};"
        : string.Empty;

    private string ScaledFrameStyle => DocumentService.CurrentDevice is { } device
        ? $"width: {Math.Ceiling(device.Width * ZoomPercent / 100d)}px; height: {Math.Ceiling(device.Height * ZoomPercent / 100d)}px;"
        : string.Empty;

    protected override void OnInitialized()
    {
        DesignerState.StateChanged += HandleStateChanged;
        DocumentService.DocumentChanged += HandleDocumentChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                _canvasModule = await JS.InvokeAsync<IJSObjectReference>(
                    "import", "./_content/Lattice.Designer/designerCanvas.js");
                _dotNetReference = DotNetObjectReference.Create(this);
                await _canvasModule.InvokeVoidAsync("attach", _canvasRoot, _dotNetReference);
                _fitAfterRender = true;
            }
            catch (JSException)
            {
                // Interactive browser interop may be unavailable during prerendering.
            }
            catch (InvalidOperationException)
            {
                // JavaScript interop is unavailable during static prerendering.
            }
        }

        if (_fitAfterRender && DocumentService.CurrentDevice is { } device)
        {
            _fitAfterRender = false;
            _lastDeviceWidth = device.Width;
            _lastDeviceHeight = device.Height;
            await FitToViewportAsync();
        }

        if (_canvasModule is not null && DesignerState.CurrentScreen is { } screen)
        {
            var selectedId = DesignerState.SelectedComponentId;
            var ancestors = GetSelectedLayoutAncestors(screen.Root, selectedId);
            var overlays = GetLayoutOverlays(screen.Root);
            var contentTargets = GetContentTargetIds(screen.Root);
            try
            {
                await _canvasModule.InvokeVoidAsync(
                    "syncLayoutHighlights", _canvasRoot, overlays, contentTargets,
                    LayoutHighlightMode, selectedId, ancestors, screen.Root.Id);
            }
            catch (JSException)
            {
                // Keep the rendered screen usable if the browser disconnects.
            }
        }
    }

    public async Task FitToViewportAsync()
    {
        if (_canvasModule is null || DocumentService.CurrentDevice is not { } device)
            return;

        try
        {
            var zoom = await _canvasModule.InvokeAsync<int>(
                "calculateFitZoom", _canvasRoot, device.Width, device.Height);
            await OnZoomChanged.InvokeAsync(Math.Clamp(zoom, 25, 200));
        }
        catch (JSException)
        {
            // Retain the current zoom if browser interop is unavailable.
        }
    }

    [JSInvokable]
    public bool ValidateCanvasDrop(
        string componentName,
        string componentId,
        string targetId,
        bool insertAfter,
        bool dropInside)
    {
        var screen = DesignerState.CurrentScreen;
        if (screen is null)
            return false;

        if (string.IsNullOrWhiteSpace(componentName) && string.IsNullOrWhiteSpace(componentId))
            componentName = DraggedComponent?.Name ?? string.Empty;

        return ComponentDropResolver.TryResolve(
            screen.Root, Registry, ComponentTree, componentId, componentName,
            targetId, dropInside, insertAfter, out _, out _);
    }

    [JSInvokable]
    public async Task<bool> HandleCanvasDrop(
        string componentName,
        string componentId,
        string targetId,
        bool insertAfter,
        bool dropInside)
    {
        if (string.IsNullOrWhiteSpace(componentName) && string.IsNullOrWhiteSpace(componentId))
            componentName = DraggedComponent?.Name ?? string.Empty;

        var screen = DesignerState.CurrentScreen;
        if (screen is null)
            return false;

        if (!ComponentDropResolver.TryResolve(
                screen.Root, Registry, ComponentTree, componentId, componentName,
                targetId, dropInside, insertAfter, out var destination, out var error) ||
            destination is null)
        {
            await OnMessage.InvokeAsync(error);
            return false;
        }

        if (destination.IsNoOp)
            return true;

        try
        {
            if (!string.IsNullOrWhiteSpace(componentId))
            {
                History.Execute(new MoveComponentOperation(
                    DesignerState, Registry, componentId, destination.ParentId,
                    destination.SlotName, destination.Index));
                DesignerState.SelectComponent(componentId);
            }
            else if (!string.IsNullOrWhiteSpace(componentName) &&
                     Registry.TryGet(componentName, out var descriptor) && descriptor is not null)
            {
                var added = new ComponentNode
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Component = descriptor.Name
                };
                History.Execute(new AddComponentOperation(
                    DesignerState, Registry, destination.ParentId,
                    destination.SlotName, added, destination.Index));
                DesignerState.SelectComponent(added.Id);
            }
        }
        catch (Exception exception)
        {
            await OnMessage.InvokeAsync($"Could not drop component: {exception.Message}");
            return false;
        }
        return true;
    }

    private List<LayoutOverlay> GetLayoutOverlays(ComponentNode root)
    {
        var overlays = new List<LayoutOverlay>();
        Visit(root, null);
        return overlays;

        void Visit(ComponentNode node, string? parentLayoutId)
        {
            if (!Registry.TryGet(node.Component, out var descriptor) || descriptor is null)
                return;
            var layout = ComponentDropResolver.IsLayout(descriptor);
            var currentParentId = parentLayoutId;
            if (layout)
            {
                overlays.Add(new LayoutOverlay(node.Id, node.Component, parentLayoutId));
                currentParentId = node.Id;
            }

            foreach (var child in node.Slots.Values.SelectMany(slot => slot.Children))
                Visit(child, currentParentId);
        }
    }

    private List<string> GetContentTargetIds(ComponentNode root)
    {
        var ids = new List<string>();
        Visit(root);
        return ids;

        void Visit(ComponentNode node)
        {
            if (!Registry.TryGet(node.Component, out var descriptor) || descriptor is null)
                return;
            if (ComponentDropResolver.GetPreferredContentSlot(descriptor) is not null)
                ids.Add(node.Id);
            foreach (var child in node.Slots.Values.SelectMany(slot => slot.Children))
                Visit(child);
        }
    }

    private List<string> GetSelectedLayoutAncestors(ComponentNode root, string? selectedId)
    {
        var result = new List<string>();
        var location = string.IsNullOrWhiteSpace(selectedId)
            ? null
            : ComponentTree.FindLocation(root, selectedId);
        var parent = location?.Parent;
        while (parent is not null)
        {
            if (Registry.TryGet(parent.Component, out var descriptor) && descriptor is not null &&
                ComponentDropResolver.IsLayout(descriptor))
            {
                result.Add(parent.Id);
            }
            parent = ComponentTree.FindLocation(root, parent.Id)?.Parent;
        }
        return result;
    }

    private Task SelectNodeAsync(string componentId)
    {
        DesignerState.SelectComponent(componentId);
        return Task.CompletedTask;
    }

    private void HandleStateChanged() => _ = InvokeAsync(StateHasChanged);

    private void HandleDocumentChanged()
    {
        if (DocumentService.CurrentDevice is { } device &&
            (device.Width != _lastDeviceWidth || device.Height != _lastDeviceHeight))
        {
            _lastDeviceWidth = device.Width;
            _lastDeviceHeight = device.Height;
            _fitAfterRender = true;
        }
        _ = InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        DesignerState.StateChanged -= HandleStateChanged;
        DocumentService.DocumentChanged -= HandleDocumentChanged;
        if (_canvasModule is not null)
        {
            try { await _canvasModule.InvokeVoidAsync("detach", _canvasRoot); }
            catch (JSDisconnectedException) { }
            catch (InvalidOperationException) { }
            try { await _canvasModule.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
        _dotNetReference?.Dispose();
    }
}
