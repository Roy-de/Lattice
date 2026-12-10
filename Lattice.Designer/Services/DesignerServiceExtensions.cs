using Lattice.Designer.Devices.Services;
using Lattice.Designer.Devices.Services.Interfaces;
using Lattice.Designer.Documents.Interfaces;
using Lattice.Designer.Documents.Services;
using Lattice.Designer.History;
using Lattice.Designer.History.Interfaces;
using Lattice.Designer.State;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace Lattice.Designer.Services;

public static class DesignerServiceExtensions
{
    public static IServiceCollection AddLatticeDesigner(
        this IServiceCollection services)
    {
        services.AddScoped<IDesignerState, DesignerState>();
        services.AddScoped<IDesignerHistory, DesignerHistory>();
        
        services.AddScoped<IDesignerDocumentService, DesignerDocumentService>();
        
        services.AddSingleton<ScreenDefinitionSerializer>();
        services.AddSingleton<ComponentTreeService>();
        services.AddSingleton<IDeviceProfileProvider, DeviceProfileProvider>();

        return services;
    }
}