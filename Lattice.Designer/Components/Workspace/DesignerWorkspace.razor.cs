using System.Runtime.CompilerServices;
using Lattice.Designer.Devices.Services.Interfaces;
using Lattice.Designer.Documents.Interfaces;
using Lattice.Designer.History.Interfaces;
using Lattice.Designer.Operations;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;
using Microsoft.AspNetCore.Components;

namespace Lattice.Designer.Components.Workspace;

public partial class DesignerWorkspace
{
    [Inject]
    public IDesignerDocumentService DocumentService { get; set; } = default!;

    [Inject]
    public IDesignerHistory History { get; set; } = default!;

    [Inject]
    public IDesignerState DesignerState { get; set; } = default!;

    [Inject]
    public ComponentRegistry Registry { get; set; } = default!;
    
    [Inject]
    public IDeviceProfileProvider DeviceProfiles { get; set; } = null!;

    private void AddComponent(ComponentDescriptor descriptor)
    {
        var screen = DesignerState.CurrentScreen;

        if (screen is null)
        {
            Console.WriteLine("[DESIGNER] Cannot add component: no active screen.");
            return;
        }

        var root = screen.Root;

        var rootDescriptor = Registry.Get(root.Component);

        var contentSlot = rootDescriptor.Parameters.FirstOrDefault(
            parameter => parameter.Kind == ComponentParameterKind.Content);

        if (contentSlot is null)
        {
            Console.WriteLine(
                $"[DESIGNER] Root '{root.Component}' has no content slot.");
            return;
        }

        var component = new ComponentNode
        {
            Id = Guid.NewGuid().ToString("N"),
            Component = descriptor.Name
        };

        var operation = new AddComponentOperation(
            DesignerState,
            Registry,
            root.Id,
            contentSlot.Name,
            component);

        History.Execute(operation);
        
        DesignerState.SelectComponent(component.Id);

        Console.WriteLine($"[DESIGNER] Added {descriptor.Name} ({component.Id})");
    }
    private void CreateNewScreen()
    {
        var root = new ComponentNode
        {
            Id = Guid.NewGuid().ToString("N"),
            Component = "Stack"
        };

        DocumentService.CreateNew("Untitled Screen", root);

        Console.WriteLine("[DESIGNER] New screen created.");
    }
    private void Export()
    {
        var json = DocumentService.ExportJson();
        Console.WriteLine(json);
        // Export integration will be implemented separately.
    }
    
    protected override void OnInitialized()
    {
        foreach (var profile in DeviceProfiles.GetAll())
        {
            Console.WriteLine(
                $"[DEVICE] {profile.Name}: {profile.Width}x{profile.Height}");
        }
    }
}