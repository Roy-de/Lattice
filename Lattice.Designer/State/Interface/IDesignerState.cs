using Lattice.SDUI.Definitions;

namespace Lattice.Designer.State.Interface;

public interface IDesignerState
{
    ScreenDefinition? CurrentScreen { get; }

    string? SelectedComponentId { get; }

    event Action? StateChanged;

    void SetScreen(ScreenDefinition screen);

    void SelectComponent(string? componentId);

    void NotifyChanged();

    void ClearScreen();
}