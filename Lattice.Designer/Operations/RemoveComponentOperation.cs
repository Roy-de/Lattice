using Lattice.Designer.Operations.Interfaces;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Definitions.Components;

namespace Lattice.Designer.Operations;

public sealed class RemoveComponentOperation : IDesignerOperation
{
    private readonly IDesignerState _state;
    private readonly string _componentId;

    private ComponentNode? _removedComponent;
    private ComponentNode? _parent;
    private ComponentSlot? _parentSlot;
    private string? _slotName;
    private int _originalIndex;
    private string? _previousSelection;

    private bool _executed;

    public string Description => "Remove component";

    public RemoveComponentOperation(
        IDesignerState state,
        string componentId)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));

        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);

        _componentId = componentId;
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

        if (screen.Root.Id == _componentId)
        {
            throw new InvalidOperationException(
                "The root component cannot be removed.");
        }

        var location = FindParent(screen.Root, _componentId);

        if (location is null)
        {
            throw new InvalidOperationException(
                $"Component '{_componentId}' was not found.");
        }

        _parent = location.Value.Parent;
        _slotName = location.Value.SlotName;
        _parentSlot = location.Value.Slot;
        _originalIndex = location.Value.Index;
        _removedComponent = _parentSlot.Children[_originalIndex];

        _previousSelection = _state.SelectedComponentId;

        _parentSlot.Children.RemoveAt(_originalIndex);

        if (_previousSelection is not null &&
            IsInsideRemovedSubtree(_removedComponent, _previousSelection))
        {
            _state.SelectComponent(null);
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

        if (_parent is null ||
            _parentSlot is null ||
            _removedComponent is null ||
            _slotName is null)
        {
            throw new InvalidOperationException(
                "The removed component information is unavailable.");
        }

        if (_parent.Slots.TryGetValue(_slotName, out var currentSlot) &&
            !ReferenceEquals(currentSlot, _parentSlot))
        {
            throw new InvalidOperationException(
                "The original parent slot has been replaced.");
        }

        _parent.Slots[_slotName] = _parentSlot;

        _parentSlot.Children.Insert(
            _originalIndex,
            _removedComponent);

        _executed = false;

        if (_previousSelection is not null)
        {
            _state.SelectComponent(_previousSelection);
        }
        else
        {
            _state.NotifyChanged();
        }
    }

    private static (
        ComponentNode Parent,
        string SlotName,
        ComponentSlot Slot,
        int Index)? FindParent(
            ComponentNode current,
            string componentId)
    {
        foreach (var (slotName, slot) in current.Slots)
        {
            for (var index = 0; index < slot.Children.Count; index++)
            {
                var child = slot.Children[index];

                if (child.Id == componentId)
                {
                    return (current, slotName, slot, index);
                }

                var result = FindParent(child, componentId);

                if (result is not null)
                {
                    return result;
                }
            }
        }

        return null;
    }

    private static bool IsInsideRemovedSubtree(
        ComponentNode node,
        string componentId)
    {
        if (node.Id == componentId)
            return true;

        foreach (var slot in node.Slots.Values)
        {
            foreach (var child in slot.Children)
            {
                if (IsInsideRemovedSubtree(child, componentId))
                    return true;
            }
        }

        return false;
    }
}