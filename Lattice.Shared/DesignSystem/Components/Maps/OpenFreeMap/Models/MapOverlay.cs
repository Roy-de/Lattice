namespace Lattice.Shared.DesignSystem.Components.Maps.OpenFreeMap.Models;

public sealed record MapOverlay
{
    public required string Id { get; init; }
    public string? Label { get; init; }
    public IReadOnlyList<MapCoordinate> Boundary { get; init; } = [];
    public string FillColor { get; init; } = "#0077FF";
    public string LineColor { get; init; } = "#075056";
    public double Opacity { get; init; } = 0.22;
}
