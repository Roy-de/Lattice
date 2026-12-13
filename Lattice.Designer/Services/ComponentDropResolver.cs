using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;

namespace Lattice.Designer.Services;

public sealed record ComponentDropDestination(
    string ParentId,
    string SlotName,
    int Index,
    bool IsNoOp);

/// <summary>Resolves and validates Designer drop locations against component metadata.</summary>
public static class ComponentDropResolver
{
    public static bool TryResolve(
        ComponentNode root,
        ComponentRegistry registry,
        ComponentTreeService tree,
        string? sourceComponentId,
        string? sourceComponentName,
        string? targetComponentId,
        bool dropInside,
        bool insertAfter,
        out ComponentDropDestination? destination,
        out string error)
    {
        destination = null;
        error = string.Empty;

        ComponentNode? source = null;
        ComponentNodeLocation? sourceLocation = null;
        if (!string.IsNullOrWhiteSpace(sourceComponentId))
        {
            sourceLocation = tree.FindLocation(root, sourceComponentId);
            if (sourceLocation is null)
                return Fail("The dragged component is no longer in this screen.", out error);
            if (sourceLocation.Parent is null)
                return Fail("The screen root cannot be moved.", out error);
            source = sourceLocation.Node;
        }
        else if (string.IsNullOrWhiteSpace(sourceComponentName) ||
                 !registry.Contains(sourceComponentName))
        {
            return Fail("The dragged component is not available in the registry.", out error);
        }

        var target = string.IsNullOrWhiteSpace(targetComponentId)
            ? root
            : tree.FindNode(root, targetComponentId);
        if (target is null)
            return Fail("The drop target is no longer in this screen.", out error);

        if (!registry.TryGet(target.Component, out var targetDescriptor) || targetDescriptor is null)
            return Fail($"'{target.Component}' is not registered.", out error);

        var contentSlot = GetPreferredContentSlot(targetDescriptor);
        string parentId;
        string slotName;
        int requestedIndex;

        if (contentSlot is not null && (dropInside || target.Id == root.Id))
        {
            parentId = target.Id;
            slotName = contentSlot.Name;
            requestedIndex = target.Slots.TryGetValue(slotName, out var targetSlot)
                ? targetSlot.Children.Count
                : 0;
        }
        else
        {
            var targetLocation = tree.FindLocation(root, target.Id);
            if (targetLocation?.Parent is null || targetLocation.SlotName is null)
                return Fail($"'{target.Component}' has no valid insertion position.", out error);

            parentId = targetLocation.Parent.Id;
            slotName = targetLocation.SlotName;
            requestedIndex = targetLocation.Index + (insertAfter ? 1 : 0);
        }

        if (source is not null &&
            (parentId == source.Id || tree.IsDescendant(root, source.Id, parentId)))
        {
            return Fail("A component cannot be moved into itself or one of its descendants.", out error);
        }

        var sameSlot = sourceLocation is not null &&
                       sourceLocation.Parent?.Id == parentId &&
                       string.Equals(sourceLocation.SlotName, slotName, StringComparison.Ordinal);
        var destinationCount = tree.FindNode(root, parentId) is { } parent &&
                               parent.Slots.TryGetValue(slotName, out var slot)
            ? slot.Children.Count
            : 0;
        var countAfterMove = destinationCount - (sameSlot ? 1 : 0);
        var insertIndex = requestedIndex -
                          (sameSlot && sourceLocation!.Index < requestedIndex ? 1 : 0);

        if (insertIndex < 0 || insertIndex > countAfterMove)
            return Fail("There is no valid insertion position at this drop location.", out error);

        destination = new ComponentDropDestination(
            parentId,
            slotName,
            insertIndex,
            sameSlot && sourceLocation!.Index == insertIndex);
        return true;
    }

    public static bool IsLayout(ComponentDescriptor descriptor) =>
        string.Equals(descriptor.Category, "Layout", StringComparison.OrdinalIgnoreCase) &&
        descriptor.Parameters.Any(parameter => parameter.Kind == ComponentParameterKind.Content);

    public static ComponentParameterDescriptor? GetPreferredContentSlot(ComponentDescriptor descriptor)
    {
        var contentSlots = descriptor.Parameters
            .Where(parameter => parameter.Kind == ComponentParameterKind.Content)
            .ToArray();
        return contentSlots.FirstOrDefault(parameter =>
                   string.Equals(parameter.Name, "ChildContent", StringComparison.OrdinalIgnoreCase))
               ?? (contentSlots.Length == 1 ? contentSlots[0] : null);
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }
}
