using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Buttons;

public partial class ButtonGroupItem : ComponentBase
{
    [CascadingParameter]
    public ButtonGroup? ParentGroup { get; set; }

    [Parameter]
    public ButtonGroupPosition Position { get; set; } = ButtonGroupPosition.Standalone;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private string CssClass =>
        $"button-group__item button-group__item--{Position.ToString().ToLowerInvariant()}";
}