using System.Reflection;
using Lattice.SDUI.Registry.Models;

namespace Lattice.SDUI.Component;

public sealed class ComponentParameterDescriptor
{
    public required string Name { get; init; }

    public required Type ParameterType { get; init; }

    public required ComponentParameterKind Kind { get; init; }

    public string Description { get; init; } = string.Empty;

    public object? DefaultValue { get; init; }

    public bool IsRequired { get; init; }

    public bool IsNullable { get; init; }

    public bool IsGeneric { get; init; }

    public bool IsEnum =>
        Nullable.GetUnderlyingType(ParameterType)?.IsEnum
        ?? ParameterType.IsEnum;

    public IReadOnlyList<string> Options { get; init; } = [];

    public PropertyInfo PropertyInfo { get; init; } = null!;
}