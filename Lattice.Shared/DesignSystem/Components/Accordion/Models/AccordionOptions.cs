namespace Lattice.Shared.DesignSystem.Components.Accordion.Models;

public sealed class AccordionOptions
{
    public AccordionSelectionMode SelectionMode { get; init; } =
        AccordionSelectionMode.Single;

    public bool AllowCollapse { get; init; } = true;

    public int AnimationDuration { get; init; } = 200;

    public bool Disabled { get; set; }
}