using System.Text.Json.Nodes;

namespace Lattice.SDUI.Definitions.Components;

public sealed class ComponentNode
{
    public required string Id { get; init; }

    public required string Component { get; init; }

    public Dictionary<string, JsonNode?> Properties { get; init; } = [];

    public Dictionary<string, ComponentSlot> Slots { get; init; } = [];
    
    public Dictionary<string, ComponentEventDefinition> Events { get; init; } = [];
}