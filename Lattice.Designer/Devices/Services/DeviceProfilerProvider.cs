using Lattice.Designer.Devices.Models;
using Lattice.Designer.Devices.Services.Interfaces;

namespace Lattice.Designer.Devices.Services;

public sealed class DeviceProfileProvider : IDeviceProfileProvider
{
    private static readonly IReadOnlyList<DeviceProfile> Profiles =
    [
        // Mobile
        new()
        {
            Id = "mobile-standard",
            Name = "Mobile",
            Type = DeviceType.Mobile,
            Width = 390,
            Height = 844
        },

        // Tablet
        new()
        {
            Id = "tablet-standard",
            Name = "Tablet",
            Type = DeviceType.Tablet,
            Width = 768,
            Height = 1024
        },

        // Desktop
        new()
        {
            Id = "desktop-standard",
            Name = "Desktop",
            Type = DeviceType.Desktop,
            Width = 1440,
            Height = 900,
            ShowDeviceFrame = false,
            ShowStatusBar = false,
            ShowNavigationBar = false
        }
    ];

    public IReadOnlyList<DeviceProfile> GetAll()
    {
        return Profiles;
    }

    public IReadOnlyList<DeviceProfile> GetByType(DeviceType type)
    {
        return Profiles
            .Where(profile => profile.Type == type)
            .ToList();
    }

    public DeviceProfile? GetById(string id)
    {
        return Profiles.FirstOrDefault(profile =>
            string.Equals(profile.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public bool TryGetById(string id, out DeviceProfile? profile)
    {
        profile = GetById(id);
        return profile is not null;
    }
}