using Lattice.SDUI.Registry;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.MenuBar;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "MenuBarItem",
    Description = "Represents an item in a menu bar.",
    Category = "Navigation",
    Icon = "square-menu")]
public partial class MenuBarItem: LatticeComponentBase
{
    private readonly string _generatedId =
        $"menu-bar-item-{Guid.NewGuid():N}";

    private string _resolvedId = string.Empty;

    [CascadingParameter]
    public MenuBar? Owner { get; set; }

    [Parameter, LatticeParameter("Sets the menu bar item's id.")]
    public string? Id { get; set; }

    [Parameter, LatticeParameter("Sets the menu bar item's label.")]
    public string Label { get; set; } = string.Empty;

    [Parameter, LatticeParameter("Renders custom content in the menu bar item trigger.")]
    public RenderFragment? TriggerContent { get; set; }

    [Parameter, LatticeParameter("Renders the menu bar item's menu content.")]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, LatticeParameter("Prevents the menu bar item from being opened.")]
    public bool Disabled { get; set; }

    [Parameter, LatticeParameter("Determines whether a chevron is displayed on the trigger.")]
    public bool ShowChevron { get; set; } = true;

    [Parameter, LatticeParameter("Adds CSS classes to the menu bar item trigger.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets the accessible label for the item's menu.")]
    public string? MenuAriaLabel { get; set; }

    private bool IsOpen =>
        Owner?.IsItemOpen(_resolvedId) ?? false;

    private string TriggerClass =>
        string.Join(" ",
            new[]
            {
                "menu-bar-item__trigger",
                IsOpen ? "menu-bar-item__trigger--open" : null,
                Disabled ? "menu-bar-item__trigger--disabled" : null,
                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    protected override void OnParametersSet()
    {
        _resolvedId = string.IsNullOrWhiteSpace(Id)
            ? _generatedId
            : Id;
    }

    private async Task HandleOpenChanged(bool open)
    {
        if (Disabled || Owner is null)
            return;

        await Owner.SetActiveItemAsync(
            open ? _resolvedId : null);
    }

    private async Task HandleTriggerFocus()
    {
        if (Disabled || Owner is null)
            return;

        await Owner.ActivateOnFocusAsync(_resolvedId);
    }
}