using System.Text.Json.Nodes;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;

namespace Lattice.Shared.Rendering;

public sealed class ComponentTypeResolver
{
    public Type Resolve(ComponentDescriptor descriptor, ComponentNode node)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(node);

        var componentType = descriptor.ComponentType;

        if (!componentType.ContainsGenericParameters)
            return componentType;

        if (!componentType.IsGenericTypeDefinition)
        {
            throw new InvalidOperationException(
                $"Component '{descriptor.Name}' contains unresolved generic parameters.");
        }

        var genericArguments = componentType.GetGenericArguments();

        if (genericArguments.Length != 1)
        {
            throw new NotSupportedException(
                $"Component '{descriptor.Name}' has {genericArguments.Length} generic parameters. " +
                "Only single-parameter generic components are currently supported.");
        }

        var valueType = InferValueType(node);

        try
        {
            return componentType.MakeGenericType(valueType);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                $"Could not construct generic component '{descriptor.Name}' " +
                $"using value type '{valueType.Name}'.",
                exception);
        }
    }

    private static Type InferValueType(ComponentNode node)
    {
        var valueProperty = node.Properties.FirstOrDefault(
            x => x.Key.Equals("Value", StringComparison.OrdinalIgnoreCase));

        if (valueProperty.Value is null)
        {
            throw new InvalidOperationException(
                $"Cannot infer the generic value type for component '{node.Component}'. " +
                "Supply a non-null Value property.");
        }

        return InferType(valueProperty.Value);
    }

    private static Type InferType(JsonNode value)
    {
        var json = value.ToJsonString();

        using var document = System.Text.Json.JsonDocument.Parse(json);

        var element = document.RootElement;

        return element.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => typeof(string),
            System.Text.Json.JsonValueKind.True => typeof(bool),
            System.Text.Json.JsonValueKind.False => typeof(bool),
            System.Text.Json.JsonValueKind.Number => InferNumberType(element),

            _ => throw new NotSupportedException(
                $"Cannot infer a generic CLR type from JSON value '{json}'.")
        };
    }

    private static Type InferNumberType(System.Text.Json.JsonElement element)
    {
        if (element.TryGetInt32(out _))
            return typeof(int);

        if (element.TryGetInt64(out _))
            return typeof(long);

        if (element.TryGetDecimal(out _))
            return typeof(decimal);

        return typeof(double);
    }
}