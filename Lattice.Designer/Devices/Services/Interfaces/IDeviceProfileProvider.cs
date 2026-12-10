using Lattice.Designer.Devices.Models;

namespace Lattice.Designer.Devices.Services.Interfaces;

public interface IDeviceProfileProvider
{
    IReadOnlyList<DeviceProfile> GetAll();

    IReadOnlyList<DeviceProfile> GetByType(DeviceType type);

    DeviceProfile? GetById(string id);

    bool TryGetById(string id, out DeviceProfile? profile);
}