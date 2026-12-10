
using System.Text.Json;
using System.Text.Json.Serialization;
using Lattice.SDUI.Definitions;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Validation.Metadata;

namespace Lattice.SDUI.Validation;

public sealed class ScreenDefinitionValidator
{
    private readonly IComponentMetadataProvider _metadataProvider;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public ScreenDefinitionValidator(
        IComponentMetadataProvider metadataProvider)
    {
        _metadataProvider = metadataProvider;
    }

    public ScreenValidationResult Validate(
        ScreenDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var result = new ScreenValidationResult();
        var componentIds = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(definition.Id))
        {
            result.Add(
                "MissingScreenId",
                "id",
                "The screen must have an ID.");
        }

        if (definition.Root is null)
        {
            result.Add(
                "MissingRoot",
                "root",
                "The screen must have a root component.");

            return result;
        }

        ValidateNode(
            definition.Root,
            "root",
            componentIds,
            result);

        return result;
    }

    private void ValidateNode(
        ComponentNode node,
        string path,
        HashSet<string> componentIds,
        ScreenValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(node.Id))
        {
            result.Add(
                "MissingComponentId",
                $"{path}.id",
                "Every component must have an ID.");
        }
        else if (!componentIds.Add(node.Id))
        {
            result.Add(
                "DuplicateComponentId",
                $"{path}.id",
                $"Component ID '{node.Id}' is already in use.");
        }

        if (string.IsNullOrWhiteSpace(node.Component))
        {
            result.Add(
                "MissingComponentName",
                $"{path}.component",
                "The component name cannot be empty.");

            ValidateChildren(node, path, componentIds, result);
            return;
        }

        if (!_metadataProvider.TryGetComponent(
                node.Component,
                out var metadata) ||
            metadata is null)
        {
            result.Add(
                "UnknownComponent",
                $"{path}.component",
                $"Component '{node.Component}' is not registered.");

            // Continue checking descendants even if this
            // component cannot be resolved.
            ValidateChildren(node, path, componentIds, result);
            return;
        }

        ValidateProperties(
            node,
            metadata,
            path,
            result);

        ValidateSlots(
            node,
            metadata,
            path,
            componentIds,
            result);

        ValidateRequiredParameters(
            node,
            metadata,
            path,
            result);
    }

    private void ValidateProperties(
        ComponentNode node,
        ComponentMetadata metadata,
        string path,
        ScreenValidationResult result)
    {
        foreach (var (propertyName, value) in node.Properties)
        {
            var propertyPath = $"{path}.properties.{propertyName}";

            if (!metadata.Parameters.TryGetValue(
                    propertyName,
                    out var parameter))
            {
                result.Add(
                    "UnknownProperty",
                    propertyPath,
                    $"Component '{node.Component}' does not accept parameter '{propertyName}'.");

                continue;
            }

            if (parameter.Role is not (
                ComponentParameterRole.Property or
                ComponentParameterRole.Binding))
            {
                result.Add(
                    "InvalidParameterRole",
                    propertyPath,
                    $"Parameter '{propertyName}' cannot be configured as a property.");

                continue;
            }

            ValidateValue(
                value,
                parameter,
                propertyPath,
                result);
        }
    }

    private void ValidateSlots(
        ComponentNode node,
        ComponentMetadata metadata,
        string path,
        HashSet<string> componentIds,
        ScreenValidationResult result)
    {
        foreach (var (slotName, slot) in node.Slots)
        {
            var slotPath = $"{path}.slots.{slotName}";

            if (!metadata.Parameters.TryGetValue(
                    slotName,
                    out var parameter))
            {
                result.Add(
                    "UnknownSlot",
                    slotPath,
                    $"Component '{node.Component}' does not define a content slot named '{slotName}'.");

                // Still validate the child components.
                ValidateSlotChildren(
                    slot,
                    slotPath,
                    componentIds,
                    result);

                continue;
            }
            
            if (slot.TextContent is not null &&
                parameter.ParameterType != typeof(Microsoft.AspNetCore.Components.RenderFragment))
            {
                result.Add(
                    "InvalidTextContent",
                    slotPath,
                    $"Parameter '{slotName}' does not support plain text content.");
            }

            if (parameter.Role != ComponentParameterRole.Content)
            {
                result.Add(
                    "InvalidSlot",
                    slotPath,
                    $"Parameter '{slotName}' is not a content parameter.");

                ValidateSlotChildren(
                    slot,
                    slotPath,
                    componentIds,
                    result);

                continue;
            }

            ValidateSlotChildren(
                slot,
                slotPath,
                componentIds,
                result);
        }
    }

    private void ValidateSlotChildren(
        ComponentSlot slot,
        string slotPath,
        HashSet<string> componentIds,
        ScreenValidationResult result)
    {
        for (var i = 0; i < slot.Children.Count; i++)
        {
            ValidateNode(
                slot.Children[i],
                $"{slotPath}.children[{i}]",
                componentIds,
                result);
        }
    }

    private void ValidateRequiredParameters(
        ComponentNode node,
        ComponentMetadata metadata,
        string path,
        ScreenValidationResult result)
    {
        foreach (var parameter in metadata.Parameters.Values)
        {
            if (!parameter.IsRequired)
                continue;

            var supplied = parameter.Role switch
            {
                ComponentParameterRole.Property or
                ComponentParameterRole.Binding =>
                    node.Properties.ContainsKey(parameter.Name),

                ComponentParameterRole.Content =>
                    node.Slots.ContainsKey(parameter.Name),

                _ => true
            };

            if (!supplied)
            {
                result.Add(
                    "MissingRequiredParameter",
                    path,
                    $"Component '{node.Component}' requires parameter '{parameter.Name}'.");
            }
        }
    }

    private void ValidateValue(
        System.Text.Json.Nodes.JsonNode? value,
        ComponentParameterMetadata parameter,
        string path,
        ScreenValidationResult result)
    {
        var targetType = parameter.ParameterType;

        if (value is null)
        {
            if (!parameter.IsNullable &&
                targetType.IsValueType &&
                Nullable.GetUnderlyingType(targetType) is null)
            {
                result.Add(
                    "NullNotAllowed",
                    path,
                    $"Parameter '{parameter.Name}' does not accept null.");
            }

            return;
        }

        // Open generic parameters cannot be checked until
        // the generic component has been closed.
        if (targetType.ContainsGenericParameters)
            return;

        try
        {
            var json = value.ToJsonString();

            JsonSerializer.Deserialize(
                json,
                targetType,
                _jsonOptions);
        }
        catch (Exception exception) when (
            exception is JsonException or
            NotSupportedException or
            FormatException or
            InvalidOperationException)
        {
            result.Add(
                "InvalidPropertyValue",
                path,
                $"Value is not compatible with parameter '{parameter.Name}' of type '{targetType.Name}'.");
        }
    }

    private void ValidateChildren(
        ComponentNode node,
        string path,
        HashSet<string> componentIds,
        ScreenValidationResult result)
    {
        foreach (var (slotName, slot) in node.Slots)
        {
            ValidateSlotChildren(
                slot,
                $"{path}.slots.{slotName}",
                componentIds,
                result);
        }
    }
}
