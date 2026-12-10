using Lattice.SDUI.Definitions.Components;
using Microsoft.AspNetCore.Components;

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

    private bool _isExpanded = true;

    private bool HasChildren =>
        Node.Slots.Values.Any(slot => slot.Children.Count > 0);

    private void ToggleExpanded()
    {
        _isExpanded = !_isExpanded;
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