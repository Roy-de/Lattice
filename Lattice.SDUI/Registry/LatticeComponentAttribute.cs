namespace Lattice.SDUI.Registry;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class LatticeComponentAttribute : Attribute
{
    public string? Name { get; set; }

    public string? Description { get; set; }

    public string? Category { get; set; }

    public string? Icon { get; set; }
}