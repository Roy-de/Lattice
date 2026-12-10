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
            x => x.Key.Equals(
                "Value",
                StringComparison.OrdinalIgnoreCase));

        // Prefer the actual initial value when available.
        if (valueProperty.Value is not null)
            return InferType(valueProperty.Value);

        // Otherwise resolve from the component's declared input type.
        var inputTypeProperty = node.Properties.FirstOrDefault(
            x => x.Key.Equals(
                "Type",
                StringComparison.OrdinalIgnoreCase));

        var inputType = inputTypeProperty.Value?.ToString();

        return inputType?.Equals(
            "Number",
            StringComparison.OrdinalIgnoreCase) == true
            ? typeof(decimal)
            : typeof(string);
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