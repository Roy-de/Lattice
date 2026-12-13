using Lattice.SDUI.Component;
using Microsoft.AspNetCore.Components;

namespace Lattice.Designer.Components.Palette;

public partial class ComponentPalette : ComponentBase
{
    [Parameter]
    public EventCallback<ComponentDescriptor> OnComponentSelected { get; set; }

    [Parameter]
    public EventCallback<ComponentDescriptor> OnComponentDragStarted { get; set; }

    [Parameter]
    public EventCallback OnComponentDragEnded { get; set; }

    private string _searchText = string.Empty;

    private IReadOnlyList<ComponentDescriptor> Components =>
        Registry.GetAll();

    private IEnumerable<IGrouping<string, ComponentDescriptor>> FilteredGroups
    {
        get
        {
            var query = Components.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(_searchText))
            {
                query = query.Where(component =>
                    component.Name.Contains(
                        _searchText,
                        StringComparison.OrdinalIgnoreCase) ||
                    component.Description.Contains(
                        _searchText,
                        StringComparison.OrdinalIgnoreCase) ||
                    component.Category.ToString().Contains(
                        _searchText,
                        StringComparison.OrdinalIgnoreCase));
            }

            return query
                .OrderBy(component => component.Category.ToString())
                .ThenBy(component => component.Name)
                .GroupBy(component => component.Category.ToString());
        }
    }

    private Task SelectComponent(ComponentDescriptor component)
    {
        return OnComponentSelected.InvokeAsync(component);
    }

    private Task StartDrag(ComponentDescriptor component)
    {
        return OnComponentDragStarted.InvokeAsync(component);
    }

    private Task EndDrag()
    {
        return OnComponentDragEnded.InvokeAsync();
    }

    private static string GetInitials(string name)
    {
        return name.Length <= 2
            ? name.ToUpperInvariant()
            : name[..2].ToUpperInvariant();
    }
}
