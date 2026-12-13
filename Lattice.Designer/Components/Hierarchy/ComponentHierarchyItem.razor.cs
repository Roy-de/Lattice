using Lattice.SDUI.Definitions.Components;
using Microsoft.AspNetCore.Components;

using Lattice.Designer.History.Interfaces;
using Lattice.Designer.Operations;
using Lattice.Designer.Services;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Service;

namespace Lattice.Designer.Components.Hierarchy;

public partial class ComponentHierarchyItem
{
    [Parameter, EditorRequired]
    public ComponentNode Node { get; set; } = default!;

    [Parameter]
    public string? SelectedComponentId { get; set; }

    [Parameter]
    public EventCallback<string> OnSelected { get; set; }

    [Parameter]
    public int Depth { get; set; }

    [Inject]
    public IDesignerState DesignerState { get; set; } = default!;

    [Inject]
    public IDesignerHistory History { get; set; } = default!;

    [Inject]
    public ComponentTreeService ComponentTree { get; set; } = default!;

    [Inject]
    public ComponentRegistry Registry { get; set; } = default!;

    private bool _isExpanded = true;
    private ComponentNodeLocation? _location;

    private bool IsRoot => DesignerState.CurrentScreen?.Root.Id == Node.Id;

    private bool IsLayout => Registry.TryGet(Node.Component, out var descriptor) &&
                             descriptor is not null &&
                             ComponentDropResolver.IsLayout(descriptor);

    private bool CanAcceptChildren => Registry.TryGet(Node.Component, out var descriptor) &&
                                     descriptor is not null &&
                                     ComponentDropResolver.GetPreferredContentSlot(descriptor) is not null;

    private string? ComponentIcon => Registry.TryGet(Node.Component, out var descriptor)
        ? descriptor?.Icon
        : null;

    private string NodeTitle => Node.Component +
        (IsLayout ? " layout" : string.Empty) + " — " + Node.Id;

    private bool CanMoveUp => _location is { Index: > 0 };

    private bool CanMoveDown => _location is { } location &&
        location.Parent is not null &&
        location.SlotName is not null &&
        location.Parent.Slots.TryGetValue(location.SlotName, out var slot) &&
        location.Index < slot.Children.Count - 1;

    private bool CanMoveOut
    {
        get
        {
            var screen = DesignerState.CurrentScreen;
            if (screen is null || _location?.Parent is null)
                return false;
            var parentLocation = ComponentTree.FindLocation(screen.Root, _location.Parent.Id);
            return parentLocation?.Parent is not null &&
                   ComponentDropResolver.TryResolve(
                       screen.Root, Registry, ComponentTree, Node.Id, null,
                       _location.Parent.Id, dropInside: false, insertAfter: true,
                       out _, out _);
        }
    }

    private bool CanMoveIntoPreviousLayout
    {
        get
        {
            var screen = DesignerState.CurrentScreen;
            var location = _location;
            if (screen is null || location?.Parent is null || location.SlotName is null || location.Index <= 0 ||
                !location.Parent.Slots.TryGetValue(location.SlotName, out var slot))
                return false;
            var previous = slot.Children[location.Index - 1];
            return Registry.TryGet(previous.Component, out var descriptor) && descriptor is not null &&
                   ComponentDropResolver.IsLayout(descriptor) &&
                   ComponentDropResolver.TryResolve(
                       screen.Root, Registry, ComponentTree, Node.Id, null,
                       previous.Id, dropInside: true, insertAfter: false,
                       out _, out _);
        }
    }

    protected override void OnParametersSet()
    {
        _location = DesignerState.CurrentScreen is { } screen
            ? ComponentTree.FindLocation(screen.Root, Node.Id)
            : null;
    }

    private bool HasChildren =>
        Node.Slots.Values.Any(slot => slot.Children.Count > 0);

    private void ToggleExpanded()
    {
        _isExpanded = !_isExpanded;
    }

    private void MoveBy(int offset)
    {
        var location = _location;
        if (location?.Parent is null || location.SlotName is null)
            return;

        var targetIndex = location.Index + offset;
        if (targetIndex < 0 || (offset > 0 && !CanMoveDown))
            return;

        History.Execute(new MoveComponentOperation(
            DesignerState,
            Registry,
            Node.Id,
            location.Parent.Id,
            location.SlotName,
            targetIndex));
    }

    private void MoveOutOneLevel() => MoveToTarget(_location?.Parent?.Id, false, true);

    private void MoveIntoPreviousLayout()
    {
        var location = _location;
        if (location?.Parent is null || location.SlotName is null || location.Index <= 0 ||
            !location.Parent.Slots.TryGetValue(location.SlotName, out var slot))
            return;
        MoveToTarget(slot.Children[location.Index - 1].Id, true, false);
    }

    private void MoveToTarget(string? targetId, bool inside, bool after)
    {
        var screen = DesignerState.CurrentScreen;
        if (screen is null || string.IsNullOrWhiteSpace(targetId) ||
            !ComponentDropResolver.TryResolve(
                screen.Root, Registry, ComponentTree, Node.Id, null,
                targetId, inside, after, out var destination, out _) || destination is null)
            return;

        if (destination.IsNoOp)
            return;
        History.Execute(new MoveComponentOperation(
            DesignerState, Registry, Node.Id,
            destination.ParentId, destination.SlotName, destination.Index));
        DesignerState.SelectComponent(Node.Id);
    }

    private string GetRowClass()
    {
        return SelectedComponentId == Node.Id
            ? "component-hierarchy-item__select component-hierarchy-item__select--active"
            : "component-hierarchy-item__select";
    }

    private static string GetInitials(string name)
    {
        return name.Length <= 2
            ? name.ToUpperInvariant()
            : name[..2].ToUpperInvariant();
    }
}
