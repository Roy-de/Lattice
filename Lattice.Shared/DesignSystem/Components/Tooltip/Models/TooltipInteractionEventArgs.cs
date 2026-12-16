namespace Lattice.Shared.DesignSystem.Components.Tooltip.Models;

public sealed record TooltipInteractionEventArgs
{
    public required string StepId { get; init; }

    public string? InteractionKey { get; init; }

    public required string Target { get; init; }

    public required TooltipInteractionTrigger Trigger { get; init; }
}