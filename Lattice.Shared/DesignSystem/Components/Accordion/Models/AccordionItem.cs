namespace Lattice.Shared.DesignSystem.Components.Accordion.Models;

public sealed class AccordionItem
{
    public required string Id { get; init; }

    public required string Title { get; init; }

    public string? Description { get; init; }

    public string? LeadingIcon { get; init; }

    public bool Disabled { get; set; }

    public bool DefaultExpanded { get; init; }
}