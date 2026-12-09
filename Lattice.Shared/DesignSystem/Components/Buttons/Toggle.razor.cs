using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Toggle",
    Description = "Switches a boolean setting on or off.",
    Category = "Forms",
    Icon = "toggle-right")]
public partial class Toggle : LatticeComponentBase
{
    // Appearance configuration

    [Parameter, LatticeParameter("Sets the toggle's visual variant.")]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;

    [Parameter, LatticeParameter("Sets the toggle's size.")]
    public ButtonSize Size { get; set; } = ButtonSize.Medium;

    [Parameter, LatticeParameter("Sets the toggle's shape.")]
    public ButtonShape Shape { get; set; } = ButtonShape.Pill;

    // Content

    [Parameter, LatticeParameter("Sets the toggle's label.")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Renders custom toggle label content.")]
    public RenderFragment? ChildContent { get; set; }

    // State

    [Parameter, LatticeParameter("Sets whether the toggle is pressed.")]
    public bool Pressed { get; set; }

    [Parameter, LatticeParameter("Notifies when the pressed state changes.")]
    public EventCallback<bool> PressedChanged { get; set; }

    // Behavior

    [Parameter, LatticeParameter("Prevents the toggle from being changed.")]
    public bool Disabled { get; set; }

    // Accessibility

    [Parameter, LatticeParameter("Sets an accessible label for the toggle.")]
    public string? AccessibleLabel { get; set; }

    [Parameter, LatticeParameter("Sets explanatory text displayed as a tooltip.")]
    public string? Tooltip { get; set; }

    // Customization

    [Parameter, LatticeParameter("Adds CSS classes to the toggle.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the toggle.")]
    public string? Style { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the toggle root element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string AriaChecked => Pressed ? "true" : "false";

    private string CssClass => string.Join(" ",
        new[]
        {
            "toggle",
            $"toggle--{Variant.ToString().ToLowerInvariant()}",
            $"toggle--{Size.ToString().ToLowerInvariant()}",
            $"toggle--{Shape.ToString().ToLowerInvariant()}",
            Pressed ? "is-on" : "is-off",
            Disabled ? "is-disabled" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private async Task HandleClickAsync()
    {
        if (Disabled)
            return;

        await PressedChanged.InvokeAsync(!Pressed);
    }
}