using Lattice.Designer.State.Interface;
using Microsoft.AspNetCore.Components;

namespace Lattice.Designer.Components.Hierarchy;

public partial class ComponentHierarchy : IDisposable
{
    [Inject]
    public IDesignerState DesignerState { get; set; } = default!;

    protected override void OnInitialized()
    {
        DesignerState.StateChanged += HandleStateChanged;
    }

    private Task SelectComponent(string componentId)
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