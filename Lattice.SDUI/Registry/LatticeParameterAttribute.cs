namespace Lattice.SDUI.Registry;

[AttributeUsage(AttributeTargets.Property)]
public sealed class LatticeParameterAttribute(string description) : Attribute
{
    public string? Name { get; set; }

    public string Description { get; } = description;
}