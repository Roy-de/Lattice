using Lattice.SDUI.Component;
using Lattice.SDUI.Validation.Metadata;

namespace Lattice.SDUI.Registry;

public sealed class ComponentRegistryMetadataProvider : IComponentMetadataProvider
{
    private readonly Func<string, ComponentDescriptor?> _findComponent;

    public ComponentRegistryMetadataProvider(
        Func<string, ComponentDescriptor?> findComponent)
    {
        _findComponent = findComponent;
    }

    public bool TryGetComponent(
        string name,
        out ComponentMetadata? metadata)
    {
        var descriptor = _findComponent(name);

        if (descriptor is null)
        {
            metadata = null;
            return false;
        }

        var parameters = descriptor.Parameters.ToDictionary(
            parameter => parameter.Name,
            parameter => new ComponentParameterMetadata
            {
                Name = parameter.Name,
                ParameterType = parameter.ParameterType,
                IsRequired = parameter.IsRequired,
                IsNullable = parameter.IsNullable,

                Role = parameter.Kind.ToString() switch
                {
                    "Property" =>
                        ComponentParameterRole.Property,

                    "Content" =>
                        ComponentParameterRole.Content,

                    "Event" =>
                        ComponentParameterRole.Event,

                    "Binding" =>
                        ComponentParameterRole.Binding,

                    "UnmatchedAttributes" =>
                        ComponentParameterRole.UnmatchedAttributes,

                    _ => throw new InvalidOperationException(
                        $"Unknown parameter kind: {parameter.Kind}")
                }
            },
            StringComparer.OrdinalIgnoreCase);

        metadata = new ComponentMetadata
        {
            Name = descriptor.Name,
            Parameters = parameters
        };

        return true;
    }
}