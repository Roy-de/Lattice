using Lattice.Shared.DesignSystem.Components.Menu.MenuOption.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.Shared.DesignSystem.Components.Menu.MenuOption;

public partial class MenuOption : ComponentBase
{
    // ── Interaction ─────────────────────────────────────

    [Parameter]
    public MenuOptionMode Mode { get; set; } = MenuOptionMode.Button;

    [Parameter]
    public EventCallback OnClick { get; set; }

    [Parameter]
    public string? Href { get; set; }

    [Parameter]
    public string? Target { get; set; }

    [Parameter]
    public string? Rel { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    // ── Presentation ────────────────────────────────────

    [Parameter]
    public MenuOptionAppearance Appearance { get; set; }
        = MenuOptionAppearance.Subtle;

    [Parameter]
    public MenuOptionSize Size { get; set; }
        = MenuOptionSize.Medium;

    [Parameter]
    public MenuOptionShape Shape { get; set; }
        = MenuOptionShape.Rounded;

    [Parameter]
    public bool FullWidth { get; set; }

    // ── Content ─────────────────────────────────────────

    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public string? Description { get; set; }

    [Parameter]
    public string? LeadingIcon { get; set; }

    [Parameter]
    public string? TrailingIcon { get; set; }

    [Parameter]
    public string? Badge { get; set; }

    [Parameter]
    public string? BadgeVariant { get; set; }

    [Parameter]
    public RenderFragment? LeadingContent { get; set; }

    [Parameter]
    public RenderFragment? TrailingContent { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // ── State ───────────────────────────────────────────

    [Parameter]
    public bool Selected { get; set; }

    [Parameter]
    public bool Current { get; set; }

    [Parameter]
    public bool Expanded { get; set; }

    [Parameter]
    public bool Loading { get; set; }

    [Parameter]
    public string? LoadingText { get; set; }

    [Parameter]
    public RenderFragment? LoadingContent { get; set; }

    // ── Accessibility ───────────────────────────────────

    [Parameter]
    public string? AccessibleLabel { get; set; }

    [Parameter]
    public string? AriaDescribedBy { get; set; }

    [Parameter]
    public string? AriaLabelledBy { get; set; }

    [Parameter]
    public string? AriaControls { get; set; }

    [Parameter]
    public string? AriaHasPopup { get; set; }

    [Parameter]
    public int? TabIndex { get; set; }

    [Parameter]
    public string? Tooltip { get; set; }

    // ── Customization ────────────────────────────────────

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter]
    public string? IconSizeOverride { get; set; }

    [Parameter]
    public string? Type { get; set; } = "button";

    [Parameter]
    public string? Name { get; set; }

    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public string? Form { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    // ── Derived state ───────────────────────────────────
    
    [Parameter] public string? Id { get; set; }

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