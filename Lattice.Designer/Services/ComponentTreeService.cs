using Lattice.SDUI.Definitions.Components;

namespace Lattice.Designer.Services;

/// <summary>
/// Provides read-only navigation and lookup operations
/// for a screen's component tree.
/// </summary>
public sealed class ComponentTreeService
{
    /// <summary>
    /// Finds a component by its ID.
    /// </summary>
    public ComponentNode? FindNode(
        ComponentNode root,
        string componentId)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);

        return FindLocation(root, componentId)?.Node;
    }

    /// <summary>
    /// Finds a component and its location in the tree.
    /// </summary>
    public ComponentNodeLocation? FindLocation(
        ComponentNode root,
        string componentId)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);

        if (root.Id == componentId)
        {
            return new ComponentNodeLocation(
                root,
                Parent: null,
                SlotName: null,
                Index: -1);
        }

        foreach (var slot in root.Slots)
        {
            for (var index = 0; index < slot.Value.Children.Count; index++)
            {
                var child = slot.Value.Children[index];

                var result = FindLocation(child, componentId);

                if (result is null)
                    continue;

                // The recursive result identifies the child.
                // Its parent and position are assigned here.
                if (result.Parent is null)
                {
                    return result with
                    {
                        Parent = root,
                        SlotName = slot.Key,
                        Index = index
                    };
                }

                return result;
            }
        }

        return null;
    }

    /// <summary>
    /// Enumerates all components in depth-first order.
    /// The root is included as the first item.
    /// </summary>
    public IEnumerable<ComponentNode> Traverse(ComponentNode root)
    {
        ArgumentNullException.ThrowIfNull(root);

        yield return root;

        foreach (var slot in root.Slots.Values)
        {
            foreach (var child in slot.Children)
            {
                foreach (var descendant in Traverse(child))
                {
                    yield return descendant;
                }
            }
        }
    }

    /// <summary>
    /// Determines whether candidateId is a strict descendant
    /// of ancestorId.
    /// </summary>
    public bool IsDescendant(
        ComponentNode root,
        string ancestorId,
        string candidateId)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentException.ThrowIfNullOrWhiteSpace(ancestorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(candidateId);

        if (ancestorId == candidateId)
            return false;

        var ancestor = FindNode(root, ancestorId);

        if (ancestor is null)
            return false;

        return Traverse(ancestor)
            .Skip(1)
            .Any(node => node.Id == candidateId);
    }
}

/// <summary>
/// Identifies a component's position in a component tree.
/// For the root node, Parent and SlotName are null and Index is -1.
/// </summary>
public sealed record ComponentNodeLocation(
    ComponentNode Node,
    ComponentNode? Parent,
    string? SlotName,
    int Index);