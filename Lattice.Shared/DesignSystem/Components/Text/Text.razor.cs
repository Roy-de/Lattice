using Lattice.SDUI.Registry;
using Lattice.Shared.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lattice.Shared.DesignSystem.Components.Text;

[Lattice.SDUI.Registry.LatticeComponent(
    Name = "Text",
    Description = "Renders text with design-system typography options.",
    Category = "Typography",
    Icon = "type")]
public partial class Text : LatticeComponentBase
{
    // Typography

    [Parameter, LatticeParameter("Sets the typography style used to render the text.")]
    public TextVariant Variant { get; set; } = TextVariant.Body2;

    // HTML semantics

    [Parameter, LatticeParameter("Sets the HTML element used to render the text.")]
    public string? As { get; set; }

    // Content

    [Parameter, LatticeParameter("Sets the text value to render.")]
    public string? Value { get; set; }

    [Parameter, LatticeParameter("Renders the text content.")]
    public RenderFragment? ChildContent { get; set; }

    // Link behavior

    [Parameter, LatticeParameter("Sets the link destination.")]
    public string? Href { get; set; }

    [Parameter, LatticeParameter("Sets the link target.")]
    public string? Target { get; set; }

    [Parameter, LatticeParameter("Sets the link relationship.")]
    public string? Rel { get; set; }

    [Parameter, LatticeParameter("Sets a file name to use when downloading the linked resource.")]
    public string? Download { get; set; }

    // Interaction

    [Parameter, LatticeParameter("Notifies when the text element is clicked.")]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    [Parameter, LatticeParameter("Prevents link navigation and interaction.")]
    public bool Disabled { get; set; }

    // Presentation

    [Parameter, LatticeParameter("Adds CSS classes to the text element.")]
    public string? Class { get; set; }

    [Parameter, LatticeParameter("Sets inline CSS styles on the text element.")]
    public string? Style { get; set; }

    [Parameter, LatticeParameter("Sets the text color when the element is not a link.")]
    public string? Color { get; set; }

    [Parameter, LatticeParameter("Sets the title attribute for the rendered element.")]
    public string? Title { get; set; }

    // Accessibility

    [Parameter, LatticeParameter("Sets the rendered element's id.")]
    public string? Id { get; set; }

    [Parameter, LatticeParameter("Sets the ARIA role of the rendered element.")]
    public string? Role { get; set; }

    [Parameter, LatticeParameter("Sets an accessible label for the rendered element.")]
    public string? AccessibleLabel { get; set; }

    [Parameter, LatticeParameter("Sets the rendered element's tab order position.")]
    public int? TabIndex { get; set; }

    // Additional HTML attributes

    [Parameter(CaptureUnmatchedValues = true)]
    [LatticeParameter("Passes unmatched attributes to the rendered text element.")]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
    
    [Inject]
    private IInAppBrowserService BrowserService { get; set; } = default!;

    [Parameter, LatticeParameter("Opens the link using the in-app browser when available.")]
    public bool OpenInApp { get; set; }

    private string ResolvedElement =>
        !string.IsNullOrWhiteSpace(As)
            ? As
            : !string.IsNullOrWhiteSpace(Href)
                ? "a"
                : "span";

    private string TypographyClass => Variant switch
    {
        TextVariant.Display => "display",

        TextVariant.H1 => "h1",
        TextVariant.H2 => "h2",
        TextVariant.H3 => "h3",
        TextVariant.H4 => "h4",
        TextVariant.H5 => "h5",
        TextVariant.H6 => "h6",

        TextVariant.Body1 => "body1",
        TextVariant.Body2 => "body2",
        TextVariant.Body3 => "body3",

        TextVariant.Button1 => "button1",
        TextVariant.Button2 => "button2",
        TextVariant.Button3 => "button3",

        TextVariant.Caption1 => "caption1",
        TextVariant.Caption2 => "caption2",

        TextVariant.NumberSm => "number-sm",
        TextVariant.NumberMd => "number-md",
        TextVariant.NumberLg => "number-lg",

        TextVariant.Eyebrow => "ds-eyebrow",

        _ => "body2"
    };
    
    

    private string CssClass => string.Join(" ",
        new[]
        {
            "ds-text",
            TypographyClass,
            !string.IsNullOrWhiteSpace(Href) ? "ds-text--link" : null,
            Disabled ? "is-disabled" : null,
            Class
        }.Where(x => !string.IsNullOrWhiteSpace(x)));
    private string ResolvedStyle => string.Join("; ",
        new[]
        {
            Style,
            !IsLink && !string.IsNullOrWhiteSpace(Color)
                ? $"color: {Color}"
                : null
        }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private bool IsLink => !string.IsNullOrWhiteSpace(Href);
    private static bool IsReservedAttribute(string key)
    {
        return key.Equals("class", StringComparison.OrdinalIgnoreCase)
            || key.Equals("style", StringComparison.OrdinalIgnoreCase)
            || key.Equals("id", StringComparison.OrdinalIgnoreCase)
            || key.Equals("href", StringComparison.OrdinalIgnoreCase)
            || key.Equals("target", StringComparison.OrdinalIgnoreCase)
            || key.Equals("rel", StringComparison.OrdinalIgnoreCase)
            || key.Equals("download", StringComparison.OrdinalIgnoreCase)
            || key.Equals("onclick", StringComparison.OrdinalIgnoreCase)
            || key.Equals("role", StringComparison.OrdinalIgnoreCase)
            || key.Equals("tabindex", StringComparison.OrdinalIgnoreCase)
            || key.StartsWith("aria-", StringComparison.OrdinalIgnoreCase);
    }
    
    private async Task HandleLinkClickAsync(MouseEventArgs args)
    {
        if (Disabled || string.IsNullOrWhiteSpace(Href))
            return;

        if (OpenInApp)
        {
            await BrowserService.OpenAsync(Href);
            return;
        }

        await OnClick.InvokeAsync(args);
    }
}