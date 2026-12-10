namespace Lattice.Shared.Rendering;

public sealed class SduiRenderContext
{
    public bool IsDesignMode { get; init; }

    public string? SelectedComponentId { get; init; }

    public Func<string, Task>? OnNodeSelected { get; init; }
}