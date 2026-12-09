using Lattice.SDUI.Registry;
using Lattice.SDUI.Service;
using Lattice.SDUI.Validation;
using Lattice.SDUI.Validation.Metadata;
using Lattice.Shared.DesignSystem.Components.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Lattice.Shared.Services;

public static class SDUIServiceExtension
{
    public static IServiceCollection AddLatticeSDUI(this IServiceCollection services)
    {
        services.AddSingleton<ComponentScanner>();

        services.AddSingleton<ComponentRegistry>(sp =>
        {
            var scanner =
                sp.GetRequiredService<ComponentScanner>();

            var registry = new ComponentRegistry();

            var componentAssembly =
                typeof(LatticeComponentsAssemblyMarker).Assembly;

            registry.RegisterAssembly(scanner, componentAssembly);
           
            return registry;
        });

        services.AddSingleton<IComponentMetadataProvider>(sp =>
        {
            var registry = sp.GetRequiredService<ComponentRegistry>();

            return new ComponentRegistryMetadataProvider(name =>
                registry.TryGet(name, out var descriptor)
                    ? descriptor
                    : null);
        });


        services.AddSingleton<ScreenDefinitionValidator>();

        return services;
    }
}