using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "ButtonGroupItem",
    Description = "Represents an item in a button group.",
    Category = "Actions",
    Icon = "circle-dot")]
public partial class ButtonGroupItem : LatticeComponentBase
{
    [CascadingParameter]
    public ButtonGroup? ParentGroup { get; set; }

    [Parameter, LatticeParameter("Sets the item's position within the button group.")]
    public ButtonGroupPosition Position { get; set; } = ButtonGroupPosition.Standalone;

    [Parameter, LatticeParameter("Renders the button group's item content.")]
    public RenderFragment? ChildContent { get; set; }

    private string CssClass =>
        $"button-group__item button-group__item--{Position.ToString().ToLowerInvariant()}";
}