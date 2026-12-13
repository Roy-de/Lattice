using Lattice.Designer.Documents.Models;
using Lattice.Designer.Devices.Models;
using Lattice.SDUI.Definitions;
using Lattice.SDUI.Definitions.Components;

namespace Lattice.Designer.Documents.Interfaces;

public interface IDesignerDocumentService
{
    DesignerDocument? CurrentDesignerDocument { get; }

    DeviceConfiguration? CurrentDevice { get; }

    bool HasDocument { get; }

    bool IsDirty { get; }

    event Action? DocumentChanged;

    event Action? DirtyStateChanged;

    void CreateNew(
        string name,
        ComponentNode root,
        DeviceConfiguration? device = null);

    void Open(ScreenDefinition screen);

    void Open(DesignerDocument document);

    void Replace(ScreenDefinition screen);

    void RenameScreen(string name);

    void UpdateDevice(DeviceConfiguration device);

    void OpenJson(string json);

    string ExportJson();

    void MarkSaved();

    void Close();
}
