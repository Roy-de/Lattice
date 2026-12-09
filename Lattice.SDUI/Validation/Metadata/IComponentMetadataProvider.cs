namespace Lattice.SDUI.Validation.Metadata;

public interface IComponentMetadataProvider
{
    bool TryGetComponent(
        string name,
        out ComponentMetadata? metadata);
}

public sealed record ComponentMetadata
{
    public required string Name { get; init; }

    public IReadOnlyDictionary<string, ComponentParameterMetadata>
        Parameters { get; init; } =
        new Dictionary<string, ComponentParameterMetadata>(
            StringComparer.OrdinalIgnoreCase);
}

public sealed record ComponentParameterMetadata
{
    public required string Name { get; init; }

    public required Type ParameterType { get; init; }

    public ComponentParameterRole Role { get; init; }

    public bool IsRequired { get; init; }

    public bool IsNullable { get; init; }
}

public enum ComponentParameterRole
{
    Property,
    Content,
    Event,
    Binding,
    UnmatchedAttributes
}