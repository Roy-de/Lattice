using Lattice.Shared.DesignSystem.Colors;
using Lattice.Shared.DesignSystem.Icons;
using Lattice.Shared.DesignSystem.Semantics;
using Lattice.Shared.DesignSystem.Typography;
using Lattice.Shared.Resource;
using Lattice.Shared.Services;
using Microsoft.Extensions.DependencyInjection;

public static class ResourceServiceExtension
{
    public static IServiceCollection AddLatticeResources(
        this IServiceCollection services)
    {
        // Resource infrastructure
        services.AddSingleton<IResourceLoader, EmbeddedResourceLoader>();

        // Colors
        services.AddSingleton<ColorInitializer>();
        services.AddSingleton<ColorToneGenerator>();
        services.AddSingleton<ColorRegistry>();

        services.AddScoped<PrimitiveColorCssGenerator>();
        services.AddScoped<PrimitiveColorCssRegistry>();

        // Typography
        services.AddSingleton<FontInitializer>();
        services.AddScoped<FontRegistry>();

        services.AddSingleton<TypographyScssGeneratorOptions>();
        services.AddSingleton<TypographyCssGenerator>();
        services.AddScoped<TypographyCssRegistry>();

        // Icons
        services.AddSingleton<IconRegistry>();

        // Tokens
        services.AddSingleton<TokenInitializer>();
        services.AddSingleton<TokenRegistry>();
        services.AddSingleton<TokenResolver>();
        services.AddSingleton<TokenCssGenerator>();
        services.AddScoped<TokenCssRegistry>();

        // Application startup
        services.AddHostedService<LatticeStartupService>();

        return services;
    }
}