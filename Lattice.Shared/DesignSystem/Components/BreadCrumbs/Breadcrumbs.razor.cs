using Lattice.Shared.DesignSystem.Components.Breadcrumbs.Model;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Breadcrumbs;

public partial class Breadcrumbs : ComponentBase
{
    [Parameter]
    public IReadOnlyList<BreadcrumbItem> Items { get; set; }
        = Array.Empty<BreadcrumbItem>();

    [Parameter]
    public string Separator { get; set; } = "/";

    [Parameter]
    public string AriaLabel { get; set; } = "Breadcrumb";

    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter]
    public RenderFragment<BreadcrumbItem>? ItemTemplate { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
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