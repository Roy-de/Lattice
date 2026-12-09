using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.Rendering;

public sealed class ComponentParameterConverter
{
    private readonly JsonSerializerOptions _jsonOptions;

    public ComponentParameterConverter()
    {
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        _jsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    public IDictionary<string, object> Convert(ComponentDescriptor descriptor, ComponentNode node, Type componentType)
    {
        var parameters = new Dictionary<string, object>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var property in node.Properties)
        {
            var parameter = descriptor.Parameters.FirstOrDefault(
                x => x.Name.Equals(
                    property.Key,
                    StringComparison.OrdinalIgnoreCase));

            if (parameter is null)
            {
                throw new InvalidOperationException(
                    $"Component '{descriptor.Name}' does not accept parameter '{property.Key}'.");
            }

            if (parameter.Kind is not (
                ComponentParameterKind.Property or
                ComponentParameterKind.Binding))
            {
                throw new InvalidOperationException(
                    $"Parameter '{parameter.Name}' on component '{descriptor.Name}' " +
                    $"cannot be assigned through serialized properties. Its kind is '{parameter.Kind}'.");
            }

            // Event callbacks and expression parameters are runtime concerns.
            if (IsRuntimeBinding(parameter.Name))
                continue;

            var propertyInfo = componentType.GetProperty(
                parameter.Name,
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.IgnoreCase);

            var targetType = propertyInfo?.PropertyType
                ?? parameter.ParameterType;

            if (targetType.ContainsGenericParameters)
            {
                throw new InvalidOperationException(
                    $"Cannot determine the CLR type of parameter '{parameter.Name}' " +
                    $"on component '{descriptor.Name}'.");
            }

            if (property.Value is null)
            {
                if (targetType.IsValueType &&
                    Nullable.GetUnderlyingType(targetType) is null)
                {
                    throw new InvalidOperationException(
                        $"Parameter '{parameter.Name}' on component '{descriptor.Name}' " +
                        $"does not accept null.");
                }

                parameters[parameter.Name] = null!;
                continue;
            }

            try
            {
                var value = JsonSerializer.Deserialize(
                    property.Value.ToJsonString(),
                    targetType,
                    _jsonOptions);

                parameters[parameter.Name] = value!;
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    $"Value is not compatible with parameter '{parameter.Name}' " +
                    $"of type '{targetType.Name}' on component '{descriptor.Name}'.",
                    exception);
            }
        }

        AddContentSlots(descriptor, node, parameters);

        return parameters;
    }

    private static bool IsRuntimeBinding(string name)
    {
        return name.EndsWith("Changed", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith("Expression", StringComparison.OrdinalIgnoreCase);
    }

    private static void AddContentSlots(
        ComponentDescriptor descriptor,
        ComponentNode node,
        IDictionary<string, object> parameters)
    {
        foreach (var slot in node.Slots)
        {
            var parameter = descriptor.Parameters.FirstOrDefault(
                x => x.Name.Equals(
                    slot.Key,
                    StringComparison.OrdinalIgnoreCase));

            if (parameter is null ||
                parameter.Kind != ComponentParameterKind.Content)
            {
                throw new InvalidOperationException(
                    $"Slot '{slot.Key}' is not a content parameter of component '{descriptor.Name}'.");
            }

            if (parameter.ParameterType != typeof(RenderFragment))
            {
                throw new NotSupportedException(
                    $"Content parameter '{parameter.Name}' on component '{descriptor.Name}' " +
                    "is not a non-generic RenderFragment. Generic render fragments " +
                    "will be supported in a later iteration.");
            }

            var children = slot.Value.Children;

            RenderFragment fragment = builder =>
            {
                var sequence = 0;

                foreach (var child in children)
                {
                    builder.OpenComponent<SduiComponent>(sequence++);
                    builder.AddAttribute(
                        sequence++,
                        nameof(SduiComponent.Node),
                        child);
                    builder.CloseComponent();
                }
            };

            parameters[parameter.Name] = fragment;
        }
    }
}