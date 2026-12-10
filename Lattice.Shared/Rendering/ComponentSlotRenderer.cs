using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.Rendering;

public sealed class ComponentSlotRenderer
{
    public IDictionary<string, object> RenderSlots(ComponentDescriptor descriptor, ComponentNode node)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(node);

        var parameters = new Dictionary<string, object>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var slot in node.Slots)
        {
            var parameter = descriptor.Parameters.FirstOrDefault(
                p => p.Name.Equals(
                    slot.Key,
                    StringComparison.OrdinalIgnoreCase));

            if (parameter is null)
            {
                throw new InvalidOperationException(
                    $"Slot '{slot.Key}' does not exist on component '{descriptor.Name}'.");
            }

            if (parameter.Kind != ComponentParameterKind.Content)
            {
                throw new InvalidOperationException(
                    $"Parameter '{parameter.Name}' on component '{descriptor.Name}' " +
                    "is not a content parameter.");
            }

            if (parameter.ParameterType == typeof(RenderFragment))
            {
                parameters[parameter.Name] = CreateFragment(slot.Value);
                continue;
            }

            if (IsGenericRenderFragment(parameter.ParameterType))
            {
                throw new NotSupportedException(
                    $"Slot '{parameter.Name}' on component '{descriptor.Name}' " +
                    "uses a generic RenderFragment<T>. Generic template context " +
                    "will be supported when SDUI data bindings are implemented.");
            }

            throw new NotSupportedException(
                $"Content parameter '{parameter.Name}' on component '{descriptor.Name}' " +
                $"has unsupported type '{parameter.ParameterType}'.");
        }

        return parameters;
    }

    private static RenderFragment CreateFragment(ComponentSlot slot)
    {
        return builder =>
        {
            var sequence = 0;

            if (!string.IsNullOrEmpty(slot.TextContent))
            {
                builder.AddContent(sequence++, slot.TextContent);
            }

            foreach (var child in slot.Children)
            {
                builder.OpenComponent<SduiComponent>(sequence++);
                builder.SetKey(child.Id);

                builder.AddAttribute(
                    sequence++,
                    nameof(SduiComponent.Node),
                    child);

                builder.CloseComponent();
            }
        };
    }

    private static bool IsGenericRenderFragment(Type type)
    {
        return type.IsGenericType &&
               type.GetGenericTypeDefinition() == typeof(RenderFragment<>);
    }
}