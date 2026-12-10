using Lattice.Designer.Devices.Models;
using Lattice.SDUI.Definitions;

namespace Lattice.Designer.Documents.Models;

public sealed class DesignerDocument
{
    public required ScreenDefinition Screen { get; init; }

    public DeviceConfiguration Device { get; set; } = new();
}