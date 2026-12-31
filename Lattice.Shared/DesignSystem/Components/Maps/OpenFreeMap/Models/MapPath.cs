namespace Lattice.Shared.DesignSystem.Components.Maps.OpenFreeMap.Models;

public sealed record MapPath
{
    public required string Id { get; init; }
    public IReadOnlyList<MapCoordinate> Points { get; init; } = [];
    public string Color { get; init; } = "#075056";
    public double Width { get; init; } = 4;
    public double Opacity { get; init; } = 0.9;
    public bool Dashed { get; init; }
}
