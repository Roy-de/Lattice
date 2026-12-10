namespace Lattice.Designer.Devices.Models;

public sealed class DeviceProfile
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required DeviceType Type { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    public bool ShowDeviceFrame { get; init; } = true;

    public bool ShowStatusBar { get; init; } = true;

    public bool ShowNavigationBar { get; init; } = true;

    public DeviceConfiguration ToConfiguration()
    {
        return new DeviceConfiguration
        {
            ProfileId = Id,
            Type = Type,
            Width = Width,
            Height = Height,
            ShowDeviceFrame = ShowDeviceFrame,
            ShowStatusBar = ShowStatusBar,
            ShowNavigationBar = ShowNavigationBar
        };
    }
}