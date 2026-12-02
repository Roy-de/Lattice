namespace Lattice.Shared.DesignSystem.Components.Input.States;

public sealed class InputState
{
    public bool IsHovered { get; private set; }

    public bool IsFocused { get; private set; }

    public bool IsDisabled { get; private set; }

    public bool IsReadOnly { get; private set; }

    public bool IsFilled { get; private set; }
    
    public bool IsPasswordVisible { get; private set; }

    public void SetHovered(bool value)
    {
        IsHovered = value;
    }

    public void SetFocused(bool value)
    {
        IsFocused = value;
    }

    public void SetDisabled(bool value)
    {
        IsDisabled = value;
    }

    public void SetReadOnly(bool value)
    {
        IsReadOnly = value;
    }

    public void SetFilled(bool value)
    {
        IsFilled = value;
    }
    
    public void TogglePasswordVisibility()
    {
        if (!IsDisabled)
        {
            IsPasswordVisible = !IsPasswordVisible;
        }
    }

    public void ResetInteraction()
    {
        IsHovered = false;
        IsFocused = false;
    }
}