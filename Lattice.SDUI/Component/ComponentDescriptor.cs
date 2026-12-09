using System.Reflection;
using Lattice.SDUI.Registry.Models;

namespace Lattice.SDUI.Component;

public sealed class ComponentDescriptor
{
    public required string Name { get; init; }

    public required string Description { get; init; }

    public required string Category { get; init; }

    public string? Icon { get; init; }

    public required Type ComponentType { get; init; }

    public required ComponentKind Kind { get; init; }

    public IReadOnlyList<ComponentParameterDescriptor> Parameters
    { get; init; } = [];
}