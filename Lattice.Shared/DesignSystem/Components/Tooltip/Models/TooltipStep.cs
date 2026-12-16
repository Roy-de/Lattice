using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Tooltip.Models;

public sealed record TooltipStep
{
    public required string Id { get; init; }
    public required string Target { get; init; }

    public string? Eyebrow { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }

    public RenderFragment? Content { get; init; }

    public TooltipSide? Side { get; init; }
    public TooltipAlignment? Alignment { get; init; }

    public bool RequiresInteraction { get; init; }
    public string? InteractionTarget { get; init; }

    public TooltipInteractionTrigger InteractionTrigger { get; init; }
        = TooltipInteractionTrigger.Click;

    public string? InteractionKey { get; init; }
    public string? InteractionHint { get; init; }
    public string? ValidationMessage { get; init; }
}