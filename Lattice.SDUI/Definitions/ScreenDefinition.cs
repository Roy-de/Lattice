using Lattice.SDUI.Definitions.Components;

namespace Lattice.SDUI.Definitions;

public sealed class ScreenDefinition
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public int SchemaVersion { get; init; } = 1;

    public required ComponentNode Root { get; init; }
}