using Lattice.Designer.Operations.Interfaces;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;

namespace Lattice.Designer.Operations;

public sealed class AddComponentOperation : IDesignerOperation
{
    private readonly IDesignerState _state;
    private readonly string _parentId;
    private readonly string _slotName;
    private readonly ComponentNode _component;
    private readonly int? _index;
    private readonly ComponentRegistry _registry;
    private readonly string _description;

    private int _insertedIndex = -1;
    private bool _executed;

    public string Description => _description;

    public AddComponentOperation(
        IDesignerState state,
        ComponentRegistry registry,
        string parentId,
        string slotName,
        ComponentNode component,
        int? index = null,
        string? description = null)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));

        ArgumentException.ThrowIfNullOrWhiteSpace(parentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(slotName);

        _parentId = parentId;
        _slotName = slotName;
        _component = component ?? throw new ArgumentNullException(nameof(component));
        _index = index;
        _description = string.IsNullOrWhiteSpace(description)
            ? $"Add {_component.Component}"
            : description;
    }

    public void Execute()
    {
        if (_executed)
            throw new InvalidOperationException(
                "This operation has already been executed.");

        var screen = _state.CurrentScreen
            ?? throw new InvalidOperationException(
                "There is no active screen.");

        var parent = FindNode(screen.Root, _parentId)
            ?? throw new InvalidOperationException(
                $"Parent component '{_parentId}' was not found.");

        if (ContainsComponent(screen.Root, _component.Id))
        {
            throw new InvalidOperationException(
                $"A component with ID '{_component.Id}' already exists.");
        }

        var parentDescriptor = _registry.Get(parent.Component);

        var contentParameter = parentDescriptor.Parameters.FirstOrDefault(
            parameter =>
                parameter.Kind == ComponentParameterKind.Content &&
                string.Equals(
                    parameter.Name,
                    _slotName,
                    StringComparison.OrdinalIgnoreCase));

        if (contentParameter is null)
        {
            throw new InvalidOperationException(
                $"Component '{parent.Component}' does not expose content slot '{_slotName}'.");
        }

        if (!parent.Slots.TryGetValue(_slotName, out var slot))
        {
            slot = new ComponentSlot();
            parent.Slots[_slotName] = slot;
        }

        var insertAt = _index ?? slot.Children.Count;

        if (insertAt < 0 || insertAt > slot.Children.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(_index),
                $"Insertion index {insertAt} is outside the valid range.");
        }

        slot.Children.Insert(insertAt, _component);

        _insertedIndex = insertAt;
        _executed = true;

        _state.NotifyChanged();
    }

    public void Undo()
    {
        if (!_executed)
            throw new InvalidOperationException(
                "This operation has not been executed.");

        var screen = _state.CurrentScreen
            ?? throw new InvalidOperationException(
                "There is no active screen.");

        var parent = FindNode(screen.Root, _parentId)
            ?? throw new InvalidOperationException(
                $"Parent component '{_parentId}' was not found.");

        if (!parent.Slots.TryGetValue(_slotName, out var slot))
        {
            throw new InvalidOperationException(
                $"Slot '{_slotName}' no longer exists.");
        }

        var actualIndex = slot.Children.FindIndex(
            child => child.Id == _component.Id);

        if (actualIndex < 0)
        {
            throw new InvalidOperationException(
                $"Component '{_component.Id}' could not be found for undo.");
        }

        slot.Children.RemoveAt(actualIndex);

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

    private static bool ContainsComponent(
        ComponentNode current,
        string componentId)
    {
        return FindNode(current, componentId) is not null;
    }
}