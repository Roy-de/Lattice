using Lattice.DesignSystem.DesignSystem.Colors;
using Lattice.DesignSystem.DesignSystem.Colors.Models.Services;
using Lattice.DesignSystem.DesignSystem.Icons;
using Lattice.DesignSystem.DesignSystem.Semantics;
using Lattice.DesignSystem.DesignSystem.Typography;
using Lattice.DesignSystem.Resource;
using Lattice.SDUI.Registry;
using Lattice.SDUI.Service;
using Lattice.SDUI.Validation;
using Lattice.SDUI.Validation.Metadata;
using Microsoft.Extensions.DependencyInjection;

public static class ResourceServiceExtension
{
    public static IServiceCollection AddLatticeResources(
        this IServiceCollection services)
    {
        // Resource infrastructure
        services.AddSingleton<IResourceLoader, EmbeddedResourceLoader>();

        // Colors
        services.AddScoped<ColorExplorerProvider>();
        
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
        //services.AddHostedService<LatticeStartupService>();
        
        services.AddSingleton<ScreenDefinitionValidator>();
        

        return services;
    }
}