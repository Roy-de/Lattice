namespace Lattice.Shared.DesignSystem.Components.Input.Model;

public sealed record InputRequirement
{
    public required string Id { get; init; }

    public required string Label { get; init; }

    public required string Pattern { get; init; }

    public bool IgnoreCase { get; init; }
}