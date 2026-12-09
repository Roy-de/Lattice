using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Service;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.Rendering;

public partial class SduiComponent : ComponentBase
{
    [Inject]
    public ComponentRegistry Registry { get; set; } = default!;

    [Inject]
    public ComponentTypeResolver TypeResolver { get; set; } = default!;

    [Inject]
    public ComponentParameterConverter ParameterConverter { get; set; } = default!;

    [Parameter, EditorRequired]
    public ComponentNode Node { get; set; } = default!;

    private Type? _componentType;

    private IDictionary<string, object> _parameters =
        new Dictionary<string, object>();

    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Node);

        if (!Registry.TryGet(Node.Component, out var descriptor))
        {
            throw new InvalidOperationException(
                $"Component '{Node.Component}' is not registered. " +
                $"Node ID: '{Node.Id}'.");
        }

        _componentType = TypeResolver.Resolve(descriptor, Node);

        _parameters = ParameterConverter.Convert(
            descriptor,
            Node,
            _componentType);
    }
}