namespace Lattice.Shared.DesignSystem.Components.Maps.OpenFreeMap.Models;

public sealed record MapPin
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required MapCoordinate Position { get; init; }
    public string? Description { get; init; }
    public string Color { get; init; } = "#075056";
}
