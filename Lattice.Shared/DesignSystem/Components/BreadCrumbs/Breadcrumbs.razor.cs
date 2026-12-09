using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Breadcrumbs.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Breadcrumbs;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Breadcrumbs",
    Description = "Shows the current page within a navigation hierarchy.",
    Category = "Navigation",
    Icon = "route")]
public partial class Breadcrumbs : LatticeComponentBase
{
    [Parameter, LatticeParameter("Provides the breadcrumb items to display.")]
    public IReadOnlyList<BreadcrumbItem> Items { get; set; }
        = Array.Empty<BreadcrumbItem>();

    [Parameter, LatticeParameter("Sets the separator displayed between breadcrumb items.")]
    public string Separator { get; set; } = "/";

    [Parameter, LatticeParameter("Sets the accessible label for the breadcrumb navigation.")]
    public string AriaLabel { get; set; } = "Breadcrumb";

    [Parameter, LatticeParameter("Sets the breadcrumb navigation root element's id.")]
    public string? Id { get; set; }

    [Parameter, LatticeParameter("Adds CSS classes to the breadcrumb navigation.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the breadcrumb navigation.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Renders each breadcrumb item with a custom template.")]
    public RenderFragment<BreadcrumbItem>? ItemTemplate { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the breadcrumb navigation.")]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string CssClass =>
        string.Join(" ", new[]
        {
            "breadcrumbs",
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string? ResolvedHref(BreadcrumbItem item)
    {
        if (item.IsCurrent || item.Disabled)
            return null;

        return item.Href;
    }
}