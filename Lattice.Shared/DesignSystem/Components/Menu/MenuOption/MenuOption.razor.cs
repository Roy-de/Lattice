using Lattice.SDUI.Registry;
using Lattice.Shared.DesignSystem.Components.Menu.MenuOption.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Menu.MenuOption;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "MenuOption",
    Description = "Represents an actionable or selectable menu item.",
    Category = "Navigation",
    Icon = "list-checks")]
public partial class MenuOption : LatticeComponentBase
{
    // ── Interaction ─────────────────────────────────────

    [Parameter, LatticeParameter("Sets the semantic interaction mode for the menu option.")]
    public MenuOptionMode Mode { get; set; } = MenuOptionMode.Button;

    [Parameter, LatticeParameter("Notifies when the menu option is activated.")]
    public EventCallback OnClick { get; set; }

    [Parameter, LatticeParameter("Sets the navigation destination for link-mode options.")]
    public string? Href { get; set; }

    [Parameter, LatticeParameter("Sets the link target for link-mode options.")]
    public string? Target { get; set; }

    [Parameter, LatticeParameter("Sets the link relationship for link-mode options.")]
    public string? Rel { get; set; }

    [Parameter, LatticeParameter("Prevents the menu option from being activated.")]
    public bool Disabled { get; set; }

    // ── Presentation ────────────────────────────────────

    [Parameter, LatticeParameter("Sets the menu option's visual appearance.")]
    public MenuOptionAppearance Appearance { get; set; }
        = MenuOptionAppearance.Subtle;

    [Parameter, LatticeParameter("Sets the menu option's size.")]
    public MenuOptionSize Size { get; set; }
        = MenuOptionSize.Medium;

    [Parameter, LatticeParameter("Sets the menu option's shape.")]
    public MenuOptionShape Shape { get; set; }
        = MenuOptionShape.Rounded;

    [Parameter, LatticeParameter("Makes the menu option fill its available width.")]
    public bool FullWidth { get; set; }

    // ── Content ─────────────────────────────────────────

    [Parameter, LatticeParameter("Sets the menu option's primary label.")]
    public string? Label { get; set; }

    [Parameter, LatticeParameter("Sets supporting text shown with the menu option.")]
    public string? Description { get; set; }

    [Parameter, LatticeParameter("Sets the icon displayed before the menu option label.")]
    public string? LeadingIcon { get; set; }

    [Parameter, LatticeParameter("Sets the icon displayed after the menu option label.")]
    public string? TrailingIcon { get; set; }

    [Parameter, LatticeParameter("Sets the badge text displayed on the menu option.")]
    public string? Badge { get; set; }

    [Parameter, LatticeParameter("Sets the visual variant for the menu option badge.")]
    public string? BadgeVariant { get; set; }

    [Parameter, LatticeParameter("Renders custom content before the menu option label.")]
    public RenderFragment? LeadingContent { get; set; }

    [Parameter, LatticeParameter("Renders custom content after the menu option label.")]
    public RenderFragment? TrailingContent { get; set; }

    [Parameter, LatticeParameter("Renders the menu option's main content.")]
    public RenderFragment? ChildContent { get; set; }

    // ── State ───────────────────────────────────────────

    [Parameter, LatticeParameter("Sets whether the menu option is selected.")]
    public bool Selected { get; set; }

    [Parameter, LatticeParameter("Marks the menu option as the current item.")]
    public bool Current { get; set; }

    [Parameter, LatticeParameter("Sets whether the menu option's submenu is expanded.")]
    public bool Expanded { get; set; }

    [Parameter, LatticeParameter("Displays the menu option in a loading state.")]
    public bool Loading { get; set; }

    [Parameter, LatticeParameter("Sets the accessible text shown while loading.")]
    public string? LoadingText { get; set; }

    [Parameter, LatticeParameter("Renders custom content while the menu option is loading.")]
    public RenderFragment? LoadingContent { get; set; }

    // ── Accessibility ───────────────────────────────────

    [Parameter, LatticeParameter("Sets an accessible label for the menu option.")]
    public string? AccessibleLabel { get; set; }

    [Parameter, LatticeParameter("References elements that describe the menu option.")]
    public string? AriaDescribedBy { get; set; }

    [Parameter, LatticeParameter("References the element that labels the menu option.")]
    public string? AriaLabelledBy { get; set; }

    [Parameter, LatticeParameter("References an element controlled by the menu option.")]
    public string? AriaControls { get; set; }

    [Parameter, LatticeParameter("Sets the type of popup opened by the menu option.")]
    public string? AriaHasPopup { get; set; }

    [Parameter, LatticeParameter("Sets the menu option's tab order position.")]
    public int? TabIndex { get; set; }

    [Parameter, LatticeParameter("Sets explanatory text displayed as a tooltip.")]
    public string? Tooltip { get; set; }

    // ── Customization ────────────────────────────────────

    [Parameter, LatticeParameter("Adds CSS classes to the menu option.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the menu option.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Overrides the default size of menu option icons.")]
    public string? IconSizeOverride { get; set; }

    [Parameter, LatticeParameter("Sets the HTML button type for the menu option.")]
    public string? Type { get; set; } = "button";

    [Parameter, LatticeParameter("Sets the menu option's form field name.")]
    public string? Name { get; set; }

    [Parameter, LatticeParameter("Sets the value submitted with the menu option.")]
    public string? Value { get; set; }

    [Parameter, LatticeParameter("Associates the menu option with a form by its id.")]
    public string? Form { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the menu option element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    // ── Derived state ───────────────────────────────────
    
    [Parameter, LatticeParameter("Sets the menu option element's id.")] public string? Id { get; set; }

    private bool IsDisabled => Disabled || Loading;

    private bool IsIconOnly =>
        string.IsNullOrWhiteSpace(Label) &&
        ChildContent is null &&
        LeadingContent is null &&
        !string.IsNullOrWhiteSpace(LeadingIcon) &&
        string.IsNullOrWhiteSpace(TrailingIcon) &&
        TrailingContent is null;

    private bool IsInteractive =>
        Mode is MenuOptionMode.Button or MenuOptionMode.Link;

    private string ResolvedRole => Mode switch
    {
        MenuOptionMode.Option => "option",
        MenuOptionMode.MenuItem => "menuitem",
        _ => "presentation"
    };

    private int ResolvedTabIndex =>
        TabIndex ??
        (IsDisabled ? -1 :
            Mode is MenuOptionMode.Button or MenuOptionMode.Link ? 0 : -1);

    private string ResolvedIconSize =>
        !string.IsNullOrWhiteSpace(IconSizeOverride)
            ? IconSizeOverride
            : Size switch
            {
                MenuOptionSize.Small => "14",
                MenuOptionSize.Medium => "16",
                MenuOptionSize.Large => "20",
                _ => "16"
            };

    private string TypographyClass => Size switch
    {
        MenuOptionSize.Small => "body3",
        MenuOptionSize.Medium => "body2",
        MenuOptionSize.Large => "body1",
        _ => "body2"
    };

    private string CssClass =>
        string.Join(" ",
            new[]
            {
                "menuoption",
                $"menuoption--{Mode.ToString().ToLowerInvariant()}",
                $"menuoption--{Appearance.ToString().ToLowerInvariant()}",
                $"menuoption--{Size.ToString().ToLowerInvariant()}",
                $"menuoption--{Shape.ToString().ToLowerInvariant()}",

                FullWidth ? "menuoption--full-width" : null,
                IsIconOnly ? "menuoption--icon-only" : null,

                Selected ? "is-selected" : null,
                Current ? "is-current" : null,
                Expanded ? "is-expanded" : null,
                Loading ? "is-loading" : null,
                IsDisabled ? "is-disabled" : null,

                Class
            }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private string? ResolvedStyle => Style;

    // ── Interaction ─────────────────────────────────────
    
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private async Task HandleClickAsync()
    {
        if (IsDisabled)
            return;

        await OnClick.InvokeAsync();
        
        if (Mode == MenuOptionMode.Link &&
            !string.IsNullOrWhiteSpace(Href) &&
            string.IsNullOrWhiteSpace(Target))
        {
            Navigation.NavigateTo(Href);
        }
    }
}