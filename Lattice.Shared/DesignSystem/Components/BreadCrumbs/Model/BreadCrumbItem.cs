namespace Lattice.Shared.DesignSystem.Components.Breadcrumbs.Model;

public sealed class BreadcrumbItem
{
    public string Label { get; set; } = string.Empty;

    public string? Href { get; set; }

    public bool IsCurrent { get; set; }

    public bool Disabled { get; set; }

    public bool OpenInApp { get; set; }

    public string? Target { get; set; }

    public string? Rel { get; set; }

    public string? Title { get; set; }
}