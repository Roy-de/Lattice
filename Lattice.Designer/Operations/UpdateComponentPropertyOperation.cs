using System.Text.Json.Nodes;
using Lattice.Designer.Operations.Interfaces;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Definitions.Components;

namespace Lattice.Designer.Operations;

public sealed class UpdateComponentPropertyOperation : IDesignerOperation
{
    private readonly IDesignerState _state;
    private readonly string _componentId;
    private readonly string _propertyName;
    private readonly JsonNode? _newValue;
    private readonly string? _emptyContentSlotToClear;

    private JsonNode? _previousValue;
    private ComponentSlot? _previousEmptySlot;
    private bool _propertyExisted;
    private bool _emptySlotRemoved;
    private bool _executed;

    public string Description =>
        $"Update {_propertyName}";

    public UpdateComponentPropertyOperation(
        IDesignerState state,
        string componentId,
        string propertyName,
        JsonNode? newValue,
        string? emptyContentSlotToClear = null)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));

        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);

        _componentId = componentId;
        _propertyName = propertyName;
        _emptyContentSlotToClear = emptyContentSlotToClear;

        // Prevent the operation from sharing mutable JsonNode instances
        // with the caller.
        _newValue = newValue?.DeepClone();
    }

    public void Execute()
    {
        if (_executed)
        {
            throw new InvalidOperationException(
                "This operation has already been executed.");
        }

        var screen = _state.CurrentScreen
            ?? throw new InvalidOperationException(
                "There is no active screen.");

        var component = FindNode(screen.Root, _componentId)
            ?? throw new InvalidOperationException(
                $"Component '{_componentId}' was not found.");

        _propertyExisted = component.Properties.TryGetValue(
            _propertyName,
            out var existingValue);

        _previousValue = existingValue?.DeepClone();

        component.Properties[_propertyName] = _newValue?.DeepClone();

        _emptySlotRemoved = false;
        _previousEmptySlot = null;
        if (!string.IsNullOrWhiteSpace(_emptyContentSlotToClear) &&
            component.Slots.TryGetValue(_emptyContentSlotToClear, out var contentSlot) &&
            string.IsNullOrWhiteSpace(contentSlot.TextContent) &&
            contentSlot.Children.Count == 0)
        {
            _emptySlotRemoved = component.Slots.Remove(_emptyContentSlotToClear);
            if (_emptySlotRemoved)
                _previousEmptySlot = contentSlot;
        }

        _executed = true;

        _state.NotifyChanged();
    }

    public void Undo()
    {
        if (!_executed)
        {
            throw new InvalidOperationException(
                "This operation has not been executed.");
        }

        var screen = _state.CurrentScreen
            ?? throw new InvalidOperationException(
                "There is no active screen.");

        var component = FindNode(screen.Root, _componentId)
            ?? throw new InvalidOperationException(
                $"Component '{_componentId}' was not found.");

        if (_propertyExisted)
        {
            component.Properties[_propertyName] =
                _previousValue?.DeepClone();
        }
        else
        {
            component.Properties.Remove(_propertyName);
        }

        if (_emptySlotRemoved && _previousEmptySlot is not null && _emptyContentSlotToClear is not null)
            component.Slots[_emptyContentSlotToClear] = _previousEmptySlot;

        _executed = false;

        _state.NotifyChanged();
    }

    private static ComponentNode? FindNode(
        ComponentNode current,
        string componentId)
    {
        if (current.Id == componentId)
            return current;

        foreach (var slot in current.Slots.Values)
        {
            foreach (var child in slot.Children)
            {
                var result = FindNode(child, componentId);

                if (result is not null)
                    return result;
            }
        }

        return null;
    }
}
