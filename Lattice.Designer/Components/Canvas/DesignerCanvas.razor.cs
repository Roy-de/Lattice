using System.Runtime.CompilerServices;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Component;
using Lattice.Shared.Rendering;
using Microsoft.AspNetCore.Components;

namespace Lattice.Designer.Components.Canvas;

public partial class DesignerCanvas : IDisposable
{
    [Inject]
    public IDesignerState DesignerState { get; set; } = default!;
    
    [Parameter]
    public EventCallback<ComponentDescriptor> OnComponentSelected { get; set; }
    
    private SduiRenderContext RenderContext => new()
    {
        IsDesignMode = true,
        SelectedComponentId = DesignerState.SelectedComponentId,
        OnNodeSelected = SelectNodeAsync
    };


    protected override void OnInitialized()
    {
        DesignerState.StateChanged += HandleStateChanged;
    }

    private Task SelectNodeAsync(string componentId)
    {
        DesignerState.SelectComponent(componentId);
        return Task.CompletedTask;
    }

    private void HandleStateChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        DesignerState.StateChanged -= HandleStateChanged;
    }
}