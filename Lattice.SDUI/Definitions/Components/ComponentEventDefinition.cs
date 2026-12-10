using System.Text.Json.Nodes;

namespace Lattice.SDUI.Definitions.Components;

public class ComponentEventDefinition
{
    public required string Action { get; init; }

    public JsonObject Parameters { get; init; } = new();
}