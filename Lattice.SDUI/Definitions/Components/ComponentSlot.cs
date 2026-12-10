namespace Lattice.SDUI.Definitions.Components;

public sealed class ComponentSlot
{
    public List<ComponentNode> Children { get; init; } = [];
    
    public string? TextContent { get; set; }
}