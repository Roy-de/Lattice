using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.MenuBar;

public partial class MenuBarItem: ComponentBase
{
    private readonly string _generatedId =
        $"menu-bar-item-{Guid.NewGuid():N}";

    private string _resolvedId = string.Empty;

    [CascadingParameter]
    public MenuBar? Owner { get; set; }

    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public RenderFragment? TriggerContent { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool ShowChevron { get; set; } = true;

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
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