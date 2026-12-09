using System.Reflection;

namespace Lattice.SDUI.Service;

public static class ComponentRegistryExtensions
{
    public static void RegisterAssembly(
        this ComponentRegistry registry,
        ComponentScanner scanner,
        Assembly assembly)
    {
        var descriptors = scanner.Scan(assembly);

        registry.RegisterRange(descriptors);
    }
}