using System.Text.Json.Nodes;

namespace Lattice.SDUI.Definitions.Actions;

public class SduiActionContext
{
    public required string ComponentId { get; init; }

    public required string ComponentName { get; init; }

    public required string EventName { get; init; }

    public JsonObject Parameters { get; init; } = new();
}