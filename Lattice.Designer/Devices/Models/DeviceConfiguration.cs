namespace Lattice.Designer.Devices.Models;

public sealed class DeviceConfiguration
{
    public DeviceType Type { get; init; } = DeviceType.Mobile;

    public int Width { get; init; } = 390;

    public int Height { get; init; } = 844;

    public bool ShowDeviceFrame { get; init; } = true;

    public bool ShowStatusBar { get; init; } = true;

    public bool ShowNavigationBar { get; init; } = true;

    public string? ProfileId { get; init; }
}