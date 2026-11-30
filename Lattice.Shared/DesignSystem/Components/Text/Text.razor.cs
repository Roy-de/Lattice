using Lattice.Shared.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lattice.Shared.DesignSystem.Components.Text;

public partial class Text : ComponentBase
{
    // Typography

    [Parameter]
    public TextVariant Variant { get; set; } = TextVariant.Body2;

    // HTML semantics

    [Parameter]
    public string? As { get; set; }

    // Content

    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // Link behavior

    [Parameter]
    public string? Href { get; set; }

    [Parameter]
    public string? Target { get; set; }

    [Parameter]
    public string? Rel { get; set; }

    [Parameter]
    public string? Download { get; set; }

    // Interaction

    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    // Presentation

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter]
    public string? Color { get; set; }

    [Parameter]
    public string? Title { get; set; }

    // Accessibility

    [Parameter]
    public string? Id { get; set; }

    [Parameter]
    public string? Role { get; set; }

    [Parameter]
    public string? AccessibleLabel { get; set; }

    [Parameter]
    public int? TabIndex { get; set; }

    // Additional HTML attributes

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
    
    [Inject]
    private IInAppBrowserService BrowserService { get; set; } = default!;

    [Parameter]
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
        TextVariant.H7 => "h7",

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