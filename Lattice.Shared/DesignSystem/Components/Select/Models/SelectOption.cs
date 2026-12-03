namespace Lattice.Shared.DesignSystem.Components.Select.Models;

public sealed class SelectOption<TValue>
{
    public required TValue Value { get; init; }

    public required string Label { get; init; }

    public string? Description { get; init; }

    public string? Icon { get; init; }

    public bool Disabled { get; init; }
}