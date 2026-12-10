using Lattice.Designer.State.Interface;
using Lattice.SDUI.Definitions;
using Lattice.SDUI.Definitions.Components;

namespace Lattice.Designer.State;

public sealed class DesignerState : IDesignerState
{
    public ScreenDefinition? CurrentScreen { get; private set; }

    public string? SelectedComponentId { get; private set; }

    public event Action? StateChanged;

    public void SetScreen(ScreenDefinition screen)
    {
        ArgumentNullException.ThrowIfNull(screen);

        CurrentScreen = screen;
        SelectedComponentId = null;

        NotifyChanged();
    }

    public void SelectComponent(string? componentId)
    {
        if (componentId is not null)
        {
            if (CurrentScreen is null)
            {
                throw new InvalidOperationException(
                    "Cannot select a component without an active screen.");
            }

            if (!ContainsComponent(CurrentScreen.Root, componentId))
            {
                throw new InvalidOperationException(
                    $"Component '{componentId}' does not exist in the current screen.");
            }
        }

        SelectedComponentId = componentId;

        NotifyChanged();
    }

    public void NotifyChanged()
    {
        StateChanged?.Invoke();
    }

    private static bool ContainsComponent(
        ComponentNode node,
        string componentId)
    {
        if (string.Equals(
                node.Id,
                componentId,
                StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var slot in node.Slots.Values)
        {
            foreach (var child in slot.Children)
            {
                if (ContainsComponent(child, componentId))
                {
                    return true;
                }
            }
        }

        return false;
    }
    
    public void ClearScreen()
    {
        CurrentScreen = null;
        SelectedComponentId = null;

        NotifyChanged();
    }
}