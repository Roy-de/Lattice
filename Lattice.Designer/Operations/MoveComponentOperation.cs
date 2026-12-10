
using Lattice.Designer.Operations.Interfaces;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;

namespace Lattice.Designer.Operations;

public sealed class MoveComponentOperation : IDesignerOperation
{
    private readonly IDesignerState _state;
    private readonly ComponentRegistry _registry;

    private readonly string _componentId;
    private readonly string _destinationParentId;
    private readonly string _destinationSlotName;
    private readonly int? _destinationIndex;

    private ComponentNode? _component;

    private ComponentNode? _sourceParent;
    private ComponentSlot? _sourceSlot;
    private string? _sourceSlotName;
    private int _sourceIndex;

    private ComponentNode? _destinationParent;
    private ComponentSlot? _destinationSlot;
    private bool _destinationSlotCreated;
    private int _insertedIndex;

    private bool _executed;

    public string Description => "Move component";

    public MoveComponentOperation(
        IDesignerState state,
        ComponentRegistry registry,
        string componentId,
        string destinationParentId,
        string destinationSlotName,
        int? destinationIndex = null)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));

        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationParentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationSlotName);

        _componentId = componentId;
        _destinationParentId = destinationParentId;
        _destinationSlotName = destinationSlotName;
        _destinationIndex = destinationIndex;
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
                "The root component cannot be moved.");
        }

        var source = FindParent(screen.Root, _componentId)
            ?? throw new InvalidOperationException(
                $"Component '{_componentId}' was not found.");

        var destinationParent = FindNode(
            screen.Root,
            _destinationParentId)
            ?? throw new InvalidOperationException(
                $"Destination parent '{_destinationParentId}' was not found.");

        var component = source.Slot.Children[source.Index];

        // A component cannot become a descendant of itself.
        if (ContainsComponent(component, destinationParent.Id))
        {
            throw new InvalidOperationException(
                "A component cannot be moved into itself or one of its descendants.");
        }

        // Validate that the destination slot is a real content parameter.
        var descriptor = _registry.Get(destinationParent.Component);

        var contentParameter = descriptor.Parameters.FirstOrDefault(
            parameter =>
                parameter.Kind == ComponentParameterKind.Content &&
                string.Equals(
                    parameter.Name,
                    _destinationSlotName,
                    StringComparison.OrdinalIgnoreCase));

        if (contentParameter is null)
        {
            throw new InvalidOperationException(
                $"Component '{destinationParent.Component}' does not expose " +
                $"content slot '{_destinationSlotName}'.");
        }

        var destinationSlotExists = destinationParent.Slots.TryGetValue(
            _destinationSlotName,
            out var destinationSlot);

        destinationSlot ??= new ComponentSlot();

        // Calculate the number of destination children after removal.
        var sameSlot = ReferenceEquals(source.Slot, destinationSlot);

        var destinationCountAfterRemoval =
            destinationSlot.Children.Count - (sameSlot ? 1 : 0);

        var insertAt = _destinationIndex ?? destinationCountAfterRemoval;

        if (insertAt < 0 || insertAt > destinationCountAfterRemoval)
        {
            throw new ArgumentOutOfRangeException(
                nameof(_destinationIndex),
                $"Destination index {insertAt} is outside the valid range.");
        }

        // Capture source information before modifying the tree.
        _component = component;

        _sourceParent = source.Parent;
        _sourceSlot = source.Slot;
        _sourceSlotName = source.SlotName;
        _sourceIndex = source.Index;

        _destinationParent = destinationParent;
        _destinationSlot = destinationSlot;
        _destinationSlotCreated = !destinationSlotExists;

        // Perform the move.
        _sourceSlot.Children.RemoveAt(_sourceIndex);

        if (_destinationSlotCreated)
        {
            _destinationParent.Slots[_destinationSlotName] =
                _destinationSlot;
        }

        _destinationSlot.Children.Insert(insertAt, _component);

        _insertedIndex = insertAt;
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

        if (_component is null ||
            _sourceParent is null ||
            _sourceSlot is null ||
            _sourceSlotName is null ||
            _destinationParent is null ||
            _destinationSlot is null)
        {
            throw new InvalidOperationException(
                "The original component location could not be restored.");
        }

        // Confirm the component is still in the expected destination.
        var currentIndex = _destinationSlot.Children.FindIndex(
            child => child.Id == _componentId);

        if (currentIndex < 0)
        {
            throw new InvalidOperationException(
                $"Component '{_componentId}' could not be found at its destination.");
        }

        _destinationSlot.Children.RemoveAt(currentIndex);

        // Restore the original source slot.
        _sourceParent.Slots[_sourceSlotName] = _sourceSlot;

        _sourceSlot.Children.Insert(
            _sourceIndex,
            _component);

        // Remove a slot that was created solely for this move.
        if (_destinationSlotCreated &&
            _destinationSlot.Children.Count == 0)
        {
            _destinationParent.Slots.Remove(_destinationSlotName);
        }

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
                    return result;
            }
        }

        return null;
    }

    private static bool ContainsComponent(
        ComponentNode node,
        string componentId)
    {
        return FindNode(node, componentId) is not null;
    }
}
