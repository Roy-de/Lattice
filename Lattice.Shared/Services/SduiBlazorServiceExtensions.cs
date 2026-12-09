using Lattice.Shared.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace Lattice.Shared.Services;

public static class SduiBlazorServiceExtensions
{
    public static IServiceCollection AddLatticeSduiBlazor(
        this IServiceCollection services)
    {
        services.AddSingleton<ComponentTypeResolver>();
        services.AddSingleton<ComponentParameterConverter>();

        return services;
    }
}